using SportQuestParty.Models;

namespace SportQuestParty.Services.Game
{
    public enum SessionState { Lobby, Aiming, Moving }

    /// <summary>Someone connected to a room: a competitor (Team set) or a spectator (Team null).</summary>
    public class SessionPlayer
    {
        public string ConnectionId { get; set; } = "";
        public int UserId { get; set; }
        public string Username { get; set; } = "";
        public Team? Team { get; set; }
        public bool IsReady { get; set; }
        public string BodyColor { get; set; } = "#7F77DD";
        public string Hat { get; set; } = "None";
        public string Face { get; set; } = "Smile";
        public string Emote { get; set; } = "GG!";

        // Lobby Plaza: where this player's avatar stands (0..1 of the plaza width/height)
        public double PlazaX { get; set; } = 0.2 + Random.Shared.NextDouble() * 0.6;
        public double PlazaY { get; set; } = 0.25 + Random.Shared.NextDouble() * 0.5;
    }

    /// <summary>
    /// Live state of one room, kept in server memory only (not in the database).
    /// Only the final result is written to Matches + MatchPlayers by MatchResultService.
    /// </summary>
    public class GameSession
    {
        public readonly object Sync = new();

        public string RoomCode { get; init; } = "";
        public int RoomId { get; init; }
        public int HostUserId { get; init; }
        public int GameModeId { get; init; }
        public string ModeName { get; init; } = "";
        public int GoalsToWin { get; init; } = 3;
        public int DurationSec { get; init; } = 300;
        public int WinXP { get; init; } = 100;
        public int WinCoins { get; init; } = 20;

        /// <summary>Same-device mode: one connection controls both teams (pass-and-play).</summary>
        public bool IsLocal { get; set; }

        public List<SessionPlayer> Players { get; } = new();
        public Body[] Bodies { get; } = SoccerEngine.CreateBodies();
        public Team Turn { get; set; } = Team.A;
        public int ScoreA { get; set; }
        public int ScoreB { get; set; }
        public SessionState State { get; set; } = SessionState.Lobby;
        public DateTime? StartedAt { get; set; }

        public IEnumerable<SessionPlayer> Competitors => Players.Where(p => p.Team != null);
        public SessionPlayer? Find(string connectionId) => Players.FirstOrDefault(p => p.ConnectionId == connectionId);
        public SessionPlayer? ByTeam(Team t) => Players.FirstOrDefault(p => p.Team == t);
        public bool InMatch => State != SessionState.Lobby;

        public bool CanStart => IsLocal
            ? Competitors.Any(p => p.IsReady)
            : Competitors.Count() == 2 && Competitors.All(p => p.IsReady);

        public double SecondsLeft => StartedAt == null
            ? DurationSec
            : Math.Max(0, DurationSec - (DateTime.Now - StartedAt.Value).TotalSeconds);

        public void StartMatch()
        {
            SoccerEngine.Reset(Bodies);
            ScoreA = ScoreB = 0;
            Turn = Team.A;
            State = SessionState.Aiming;
            StartedAt = DateTime.Now;
        }

        public void BackToLobby()
        {
            State = SessionState.Lobby;
            StartedAt = null;
            SoccerEngine.Reset(Bodies);
            foreach (var p in Players) p.IsReady = false;
        }

        /// <summary>Can this connection shoot the given disc right now?</summary>
        public string? ValidateShot(string connectionId, int discIndex)
        {
            if (State != SessionState.Aiming) return "Wait for the discs to stop.";
            var p = Find(connectionId);
            if (p?.Team == null) return "Spectators can't play.";
            if (!IsLocal && p.Team != Turn) return "It's not your turn.";
            if (!SoccerEngine.DiscBelongsTo(discIndex, Turn)) return "That's not your disc.";
            return null;
        }

        /// <summary>
        /// Copy of the current state for sending to clients. Taken under the session lock and fully
        /// materialised (ToList) so it can be serialised later even if players join/leave meanwhile.
        /// </summary>
        public object Snapshot()
        {
            lock (Sync)
            {
                return new
                {
                    roomCode = RoomCode,
                    modeName = ModeName,
                    state = State.ToString(),
                    isLocal = IsLocal,
                    turn = Turn.ToString(),
                    scoreA = ScoreA,
                    scoreB = ScoreB,
                    goalsToWin = GoalsToWin,
                    durationSec = DurationSec,
                    secondsLeft = Math.Round(SecondsLeft),
                    bodies = SoccerEngine.Snapshot(Bodies),
                    players = Players.Select(p => new
                    {
                        p.Username,
                        team = p.Team?.ToString(),
                        p.IsReady,
                        p.BodyColor,
                        hat = Avatar.HatEmoji(p.Hat),
                        face = Avatar.FaceEmoji(p.Face),
                        p.Emote,
                        x = Math.Round(p.PlazaX, 3),
                        y = Math.Round(p.PlazaY, 3)
                    }).ToList()
                };
            }
        }
    }
}
