using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SportQuestParty.Data;
using SportQuestParty.Helpers;
using SportQuestParty.Models;
using SportQuestParty.Services;
using SportQuestParty.Services.Game;

namespace SportQuestParty.Hubs
{
    /// <summary>
    /// Real-time connection between the server and every device in a room.
    /// Client → server: JoinRoom, LeaveRoom, SetReady, Flick, SendEmote, ClaimTimeUp, Move
    /// Server → client: Joined, State, MatchStarted, ShotPlayed, MatchFinished, MatchAbandoned, Emote, Moved
    /// </summary>
    [Authorize]
    public class GameHub : Hub
    {
        private readonly GameRoomManager _rooms;
        private readonly ApplicationDbContext _context;
        private readonly MatchResultService _results;

        public GameHub(GameRoomManager rooms, ApplicationDbContext context, MatchResultService results)
        {
            _rooms = rooms;
            _context = context;
            _results = results;
        }

        private int UserId => Context.User!.GetUserId();

        // ------------------------------------------------------------------ lobby
        public async Task JoinRoom(string code, bool local)
        {
            var room = await _context.Rooms.Include(r => r.GameMode)
                                           .FirstOrDefaultAsync(r => r.RoomCode == code);
            if (room == null || room.GameMode == null) throw new HubException("Room not found.");
            if (room.Status == RoomStatus.Closed) throw new HubException("This room is closed.");
            if (!room.GameMode.IsActive) throw new HubException("This game mode is currently disabled by the admin.");

            var user = await _context.Users.Include(u => u.Avatar).FirstOrDefaultAsync(u => u.UserId == UserId)
                       ?? throw new HubException("User not found.");

            var mode = room.GameMode;
            var session = _rooms.GetOrCreate(code, () => new GameSession
            {
                RoomCode = code,
                RoomId = room.RoomId,
                HostUserId = room.HostUserId,
                GameModeId = mode.GameModeId,
                ModeName = mode.ModeName,
                GoalsToWin = mode.GoalsToWin,
                DurationSec = mode.DurationSec,
                WinXP = mode.WinXP,
                WinCoins = mode.WinCoins
            });

            SessionPlayer me;
            lock (session.Sync)
            {
                // Same user reconnecting (page refresh) keeps their seat
                var existing = session.Players.FirstOrDefault(p => p.UserId == user.UserId);
                if (existing != null)
                {
                    existing.ConnectionId = Context.ConnectionId;
                    me = existing;
                }
                else
                {
                    me = new SessionPlayer
                    {
                        ConnectionId = Context.ConnectionId,
                        UserId = user.UserId,
                        Username = user.Username,
                        BodyColor = user.Avatar?.BodyColor ?? "#7F77DD",
                        Hat = user.Avatar?.HatStyle ?? "None",
                        Face = user.Avatar?.FaceStyle ?? "Smile",
                        Emote = user.Avatar?.Emote ?? "GG!"
                    };
                    bool noCompetitors = !session.Competitors.Any();
                    if (local && noCompetitors && !session.InMatch)
                    {
                        session.IsLocal = true;
                        me.Team = Team.A;               // controls both teams on one device
                    }
                    else if (!session.IsLocal && !session.InMatch && session.Competitors.Count() < 2)
                    {
                        me.Team = session.ByTeam(Team.A) == null ? Team.A : Team.B;
                    }
                    // otherwise: spectator (Team = null), e.g. the projector laptop
                    session.Players.Add(me);
                }
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, code);
            await Clients.Caller.SendAsync("Joined", new { myTeam = me.Team?.ToString(), isLocal = session.IsLocal });
            await BroadcastState(session);
        }

        public async Task LeaveRoom(string code)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, code);
            var session = _rooms.GetGame(code);
            if (session != null) await RemoveFromSession(session, Context.ConnectionId);
        }

        public async Task SetReady(string code)
        {
            var session = GetSessionOrThrow(code);
            bool started = false;
            lock (session.Sync)
            {
                var p = session.Find(Context.ConnectionId);
                if (p?.Team == null) throw new HubException("Spectators can't play.");
                if (session.InMatch) return;
                p.IsReady = !p.IsReady;
                if (session.CanStart)
                {
                    session.StartMatch();
                    started = true;
                }
            }

            if (started)
            {
                var room = await _context.Rooms.FindAsync(session.RoomId);
                if (room != null) { room.Status = RoomStatus.Playing; await _context.SaveChangesAsync(); }
                await Clients.Group(code).SendAsync("MatchStarted", session.Snapshot());
            }
            else
            {
                await BroadcastState(session);
            }
        }

        // ------------------------------------------------------------------ gameplay
        public async Task Flick(string code, int discIndex, double vx, double vy)
        {
            var session = GetSessionOrThrow(code);
            ShotResult shot;
            Team shooter;
            bool finished;
            object after;

            lock (session.Sync)
            {
                var error = session.ValidateShot(Context.ConnectionId, discIndex);
                if (error != null) throw new HubException(error);
                if (Math.Sqrt(vx * vx + vy * vy) < SoccerEngine.MinPower) return;

                shooter = session.Turn;
                session.State = SessionState.Moving;
                shot = SoccerEngine.Shoot(session.Bodies, discIndex, vx, vy);

                if (shot.GoalBy == Team.A) session.ScoreA++;
                if (shot.GoalBy == Team.B) session.ScoreB++;

                if (shot.GoalBy != null)
                {
                    SoccerEngine.Reset(session.Bodies);
                    session.Turn = shot.GoalBy == Team.A ? Team.B : Team.A;   // team that conceded kicks off
                }
                else
                {
                    session.Turn = shooter == Team.A ? Team.B : Team.A;
                }

                finished = session.ScoreA >= session.GoalsToWin
                        || session.ScoreB >= session.GoalsToWin
                        || session.SecondsLeft <= 0;
                session.State = SessionState.Aiming;
                after = session.Snapshot();
            }

            await Clients.Group(code).SendAsync("ShotPlayed", new
            {
                shooter = shooter.ToString(),
                discIndex,
                goalBy = shot.GoalBy?.ToString(),
                frames = shot.Frames,
                state = after
            });

            if (finished) await FinishMatch(session, MatchStatus.Finished);
        }

        /// <summary>Called by a client when the match clock reaches zero.</summary>
        public async Task ClaimTimeUp(string code)
        {
            var session = GetSessionOrThrow(code);
            lock (session.Sync)
            {
                if (session.State != SessionState.Aiming || session.SecondsLeft > 1) return;
                if (session.Find(Context.ConnectionId)?.Team == null) return;
                session.State = SessionState.Moving;   // block further shots while saving
            }
            await FinishMatch(session, MatchStatus.Finished);
        }

        public async Task SendEmote(string code, string text)
        {
            var session = GetSessionOrThrow(code);
            if (!Avatar.EmoteOptions.Contains(text)) return;
            string name;
            string? team;
            lock (session.Sync)
            {
                var p = session.Find(Context.ConnectionId);
                if (p == null) return;
                name = p.Username;
                team = p.Team?.ToString();
            }
            await Clients.Group(code).SendAsync("Emote", new { username = name, team, text });
        }

        /// <summary>Lobby Plaza: walk my avatar to (x, y), both 0..1 of the plaza size.</summary>
        public async Task Move(string code, double x, double y)
        {
            var session = GetSessionOrThrow(code);
            if (double.IsNaN(x) || double.IsNaN(y)) return;
            x = Math.Clamp(x, 0.05, 0.95);
            y = Math.Clamp(y, 0.08, 0.92);
            string name;
            lock (session.Sync)
            {
                var p = session.Find(Context.ConnectionId);
                if (p == null) return;
                p.PlazaX = x;
                p.PlazaY = y;
                name = p.Username;
            }
            await Clients.Group(code).SendAsync("Moved", new { username = name, x = Math.Round(x, 3), y = Math.Round(y, 3) });
        }

        // ------------------------------------------------------------------ connection lifecycle
        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            foreach (var session in _rooms.FindByConnection(Context.ConnectionId))
                await RemoveFromSession(session, Context.ConnectionId);
            await base.OnDisconnectedAsync(exception);
        }

        // ------------------------------------------------------------------ helpers
        private GameSession GetSessionOrThrow(string code) =>
            _rooms.GetGame(code) ?? throw new HubException("Room is not open. Please re-join.");

        private Task BroadcastState(GameSession session) =>
            Clients.Group(session.RoomCode).SendAsync("State", session.Snapshot());

        private async Task FinishMatch(GameSession session, MatchStatus status)
        {
            int scoreA, scoreB;
            DateTime started;
            List<(int, Team)> competitors;
            bool isLocal;
            lock (session.Sync)
            {
                scoreA = session.ScoreA;
                scoreB = session.ScoreB;
                started = session.StartedAt ?? DateTime.Now;
                isLocal = session.IsLocal;
                competitors = session.Competitors.Select(p => (p.UserId, p.Team!.Value)).ToList();
                session.BackToLobby();
            }

            var summary = await _results.SaveResultAsync(session.RoomId, session.GameModeId, scoreA, scoreB,
                started, status, isLocal, session.WinXP, session.WinCoins, competitors);

            await Clients.Group(session.RoomCode).SendAsync(
                status == MatchStatus.Abandoned ? "MatchAbandoned" : "MatchFinished",
                new { summary, state = session.Snapshot() });
        }

        private async Task RemoveFromSession(GameSession session, string connectionId)
        {
            bool abandon = false, empty;
            lock (session.Sync)
            {
                var p = session.Find(connectionId);
                if (p == null) return;
                abandon = p.Team != null && session.InMatch && !session.IsLocal;
                if (!abandon) session.Players.Remove(p);
                empty = session.Players.Count == 0;
            }

            if (abandon)
            {
                await FinishMatch(session, MatchStatus.Abandoned);
                lock (session.Sync)
                {
                    session.Players.RemoveAll(x => x.ConnectionId == connectionId);
                    empty = session.Players.Count == 0;
                }
            }

            lock (session.Sync)
            {
                // A local game ends when its only player leaves; free the seat logic
                if (session.IsLocal && !session.Competitors.Any())
                {
                    session.IsLocal = false;
                    session.BackToLobby();
                }
            }

            if (empty)
            {
                _rooms.RemoveGame(session.RoomCode);
                var room = await _context.Rooms.FindAsync(session.RoomId);
                if (room != null && room.Status == RoomStatus.Playing)
                {
                    room.Status = RoomStatus.Waiting;
                    await _context.SaveChangesAsync();
                }
            }
            else
            {
                await BroadcastState(session);
            }
        }
    }
}
