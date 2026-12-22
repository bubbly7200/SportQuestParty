using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportQuestParty.Data;
using SportQuestParty.Models;
using SportQuestParty.Services;

// =====================================================================================
//  JSON Web API for the .NET MAUI mobile app.
//  Base URL: http://<laptop-ip>:<port>/api/...
//  NOTE: kept simple for the coursework demo (no token auth). The mobile app logs in
//  with /api/auth/login and then sends its userId in requests where needed.
// =====================================================================================
namespace SportQuestParty.Controllers.Api
{
    public record LoginRequest(string Username, string Password);
    public record RegisterRequest(string Username, string Email, string Password);
    public record GameModeDto(int GameModeId, string ModeName, string SportType, string? Description,
        int MinPlayers, int MaxPlayers, int DurationSec, int GoalsToWin, int WinXP, int WinCoins,
        string? ThumbnailUrl, bool IsActive);
    public record RoomRequest(int HostUserId, int GameModeId, string RoomName, int MaxPlayers, bool IsPrivate, string? Status);
    public record MatchRequest(int GameModeId, int? RoomId, int PlayerAId, int PlayerBId, int TeamAScore, int TeamBScore, string Status);

    // ---------------------------------------------------------------- AUTH
    [ApiController, Route("api/auth")]
    public class AuthApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly PasswordHasher<User> _hasher = new();
        public AuthApiController(ApplicationDbContext db) => _db = db;

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest req)
        {
            var u = await _db.Users.Include(x => x.Avatar).FirstOrDefaultAsync(x => x.Username == req.Username);
            if (u == null || !u.IsActive ||
                _hasher.VerifyHashedPassword(u, u.PasswordHash, req.Password) == PasswordVerificationResult.Failed)
                return Unauthorized(new { message = "Wrong username or password." });
            return Ok(PlayersApiController.ToDto(u));
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.Username) || req.Password.Length < 6)
                return BadRequest(new { message = "Username required and password must be at least 6 characters." });
            if (await _db.Users.AnyAsync(x => x.Username == req.Username || x.Email == req.Email))
                return Conflict(new { message = "Username or email already used." });
            var u = new User { Username = req.Username, Email = req.Email, Avatar = new Avatar() };
            u.PasswordHash = _hasher.HashPassword(u, req.Password);
            _db.Users.Add(u);
            await _db.SaveChangesAsync();
            return Ok(PlayersApiController.ToDto(u));
        }
    }

    // ---------------------------------------------------------------- PLAYERS (read + update profile)
    [ApiController, Route("api/players")]
    public class PlayersApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        public PlayersApiController(ApplicationDbContext db) => _db = db;

        public static object ToDto(User u) => new
        {
            u.UserId, u.Username, u.Email, role = u.Role.ToString(), u.Level, u.TotalXP, u.Coins, u.Wins, u.Losses,
            winRate = u.WinRate(),
            avatar = u.Avatar == null ? null : new { u.Avatar.BodyColor, u.Avatar.HatStyle, u.Avatar.FaceStyle, u.Avatar.Emote }
        };

        [HttpGet]
        public async Task<IActionResult> GetAll() =>
            Ok((await _db.Users.Include(u => u.Avatar).Where(u => u.Role == UserRole.Player).ToListAsync()).Select(ToDto));

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            var u = await _db.Users.Include(x => x.Avatar).FirstOrDefaultAsync(x => x.UserId == id);
            return u == null ? NotFound() : Ok(ToDto(u));
        }

        public record AvatarRequest(string BodyColor, string HatStyle, string FaceStyle, string Emote);

        [HttpPut("{id:int}/avatar")]
        public async Task<IActionResult> UpdateAvatar(int id, AvatarRequest req)
        {
            var a = await _db.Avatars.FirstOrDefaultAsync(x => x.UserId == id);
            if (a == null) { a = new Avatar { UserId = id }; _db.Avatars.Add(a); }
            if (!Avatar.HatOptions.Contains(req.HatStyle) || !Avatar.FaceOptions.Contains(req.FaceStyle) ||
                !Avatar.EmoteOptions.Contains(req.Emote))
                return BadRequest(new { message = "Invalid avatar option." });
            a.BodyColor = req.BodyColor; a.HatStyle = req.HatStyle; a.FaceStyle = req.FaceStyle; a.Emote = req.Emote;
            a.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }

    // ---------------------------------------------------------------- GAME MODES (full CRUD)
    [ApiController, Route("api/gamemodes")]
    public class GameModesApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        public GameModesApiController(ApplicationDbContext db) => _db = db;

        static GameModeDto ToDto(GameMode g) => new(g.GameModeId, g.ModeName, g.SportType, g.Description,
            g.MinPlayers, g.MaxPlayers, g.DurationSec, g.GoalsToWin, g.WinXP, g.WinCoins, g.ThumbnailUrl, g.IsActive);

        static void Copy(GameModeDto d, GameMode g)
        {
            g.ModeName = d.ModeName; g.SportType = d.SportType; g.Description = d.Description;
            g.MinPlayers = d.MinPlayers; g.MaxPlayers = d.MaxPlayers; g.DurationSec = d.DurationSec;
            g.GoalsToWin = d.GoalsToWin; g.WinXP = d.WinXP; g.WinCoins = d.WinCoins;
            g.ThumbnailUrl = d.ThumbnailUrl; g.IsActive = d.IsActive;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok((await _db.GameModes.ToListAsync()).Select(ToDto));

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            var g = await _db.GameModes.FindAsync(id);
            return g == null ? NotFound() : Ok(ToDto(g));
        }

        [HttpPost]
        public async Task<IActionResult> Create(GameModeDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.ModeName)) return BadRequest(new { message = "Mode name is required." });
            var g = new GameMode();
            Copy(dto, g);
            _db.GameModes.Add(g);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = g.GameModeId }, ToDto(g));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, GameModeDto dto)
        {
            var g = await _db.GameModes.FindAsync(id);
            if (g == null) return NotFound();
            Copy(dto, g);
            await _db.SaveChangesAsync();
            return Ok(ToDto(g));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var g = await _db.GameModes.FindAsync(id);
            if (g == null) return NotFound();
            if (await _db.Rooms.AnyAsync(r => r.GameModeId == id) || await _db.Matches.AnyAsync(m => m.GameModeId == id))
                return Conflict(new { message = "Mode has rooms or matches. Deactivate it instead." });
            _db.GameModes.Remove(g);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }

    // ---------------------------------------------------------------- ROOMS (full CRUD)
    [ApiController, Route("api/rooms")]
    public class RoomsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        public RoomsApiController(ApplicationDbContext db) => _db = db;

        static object ToDto(Room r) => new
        {
            r.RoomId, r.RoomCode, r.RoomName, r.MaxPlayers, r.IsPrivate, status = r.Status.ToString(), r.CreatedAt,
            r.HostUserId, host = r.Host?.Username, r.GameModeId, mode = r.GameMode?.ModeName
        };

        [HttpGet]
        public async Task<IActionResult> GetAll() =>
            Ok((await _db.Rooms.Include(r => r.Host).Include(r => r.GameMode)
                .Where(r => r.Status != RoomStatus.Closed).OrderByDescending(r => r.CreatedAt).ToListAsync()).Select(ToDto));

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            var r = await _db.Rooms.Include(x => x.Host).Include(x => x.GameMode).FirstOrDefaultAsync(x => x.RoomId == id);
            return r == null ? NotFound() : Ok(ToDto(r));
        }

        [HttpGet("code/{code}")]
        public async Task<IActionResult> GetByCode(string code)
        {
            var r = await _db.Rooms.Include(x => x.Host).Include(x => x.GameMode).FirstOrDefaultAsync(x => x.RoomCode == code);
            return r == null ? NotFound() : Ok(ToDto(r));
        }

        [HttpPost]
        public async Task<IActionResult> Create(RoomRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.RoomName)) return BadRequest(new { message = "Room name is required." });
            if (!await _db.Users.AnyAsync(u => u.UserId == req.HostUserId)) return BadRequest(new { message = "Host not found." });
            if (!await _db.GameModes.AnyAsync(g => g.GameModeId == req.GameModeId && g.IsActive)) return BadRequest(new { message = "Choose an active game mode." });

            string code;
            do { code = Room.GenerateCode(); } while (await _db.Rooms.AnyAsync(r => r.RoomCode == code));
            var room = new Room
            {
                HostUserId = req.HostUserId, GameModeId = req.GameModeId, RoomName = req.RoomName,
                MaxPlayers = Math.Clamp(req.MaxPlayers, 2, 10), IsPrivate = req.IsPrivate, RoomCode = code
            };
            _db.Rooms.Add(room);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = room.RoomId }, ToDto(room));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, RoomRequest req)
        {
            var r = await _db.Rooms.FindAsync(id);
            if (r == null) return NotFound();
            if (r.HostUserId != req.HostUserId) return Forbid();
            r.RoomName = req.RoomName;
            r.GameModeId = req.GameModeId;
            r.MaxPlayers = Math.Clamp(req.MaxPlayers, 2, 10);
            r.IsPrivate = req.IsPrivate;
            if (Enum.TryParse<RoomStatus>(req.Status, out var st)) r.Status = st;
            await _db.SaveChangesAsync();
            return Ok(ToDto(r));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var r = await _db.Rooms.FindAsync(id);
            if (r == null) return NotFound();
            _db.Rooms.Remove(r);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }

    // ---------------------------------------------------------------- MATCHES (full CRUD) + LEADERBOARD
    [ApiController, Route("api/matches")]
    public class MatchesApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        public MatchesApiController(ApplicationDbContext db) => _db = db;

        static object ToDto(Match m) => new
        {
            m.MatchId, m.RoomId, m.GameModeId, mode = m.GameMode?.ModeName, m.TeamAScore, m.TeamBScore,
            winner = Match.TeamName(m.WinningTeam), status = m.Status.ToString(), m.StartedAt, m.EndedAt,
            players = m.Players.Select(p => new
            {
                p.UserId, username = p.User?.Username, team = p.Team.ToString(), result = p.Result.ToString(),
                p.Goals, p.XPEarned, p.CoinsEarned
            })
        };

        IQueryable<Match> Query() => _db.Matches.Include(m => m.GameMode).Include(m => m.Players).ThenInclude(p => p.User);

        [HttpGet]
        public async Task<IActionResult> GetAll(int? userId) =>
            Ok((await Query().Where(m => userId == null || m.Players.Any(p => p.UserId == userId))
                .OrderByDescending(m => m.StartedAt).ToListAsync()).Select(ToDto));

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            var m = await Query().FirstOrDefaultAsync(x => x.MatchId == id);
            return m == null ? NotFound() : Ok(ToDto(m));
        }

        [HttpPost]
        public async Task<IActionResult> Create(MatchRequest req)
        {
            if (req.PlayerAId == req.PlayerBId) return BadRequest(new { message = "Players must be different." });
            var m = new Match();
            Apply(req, m);
            _db.Matches.Add(m);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = m.MatchId }, new { m.MatchId });
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, MatchRequest req)
        {
            var m = await _db.Matches.Include(x => x.Players).FirstOrDefaultAsync(x => x.MatchId == id);
            if (m == null) return NotFound();
            Apply(req, m);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var m = await _db.Matches.FindAsync(id);
            if (m == null) return NotFound();
            _db.Matches.Remove(m);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        static void Apply(MatchRequest req, Match m)
        {
            m.GameModeId = req.GameModeId;
            m.RoomId = req.RoomId;
            m.TeamAScore = req.TeamAScore;
            m.TeamBScore = req.TeamBScore;
            m.Status = Enum.TryParse<MatchStatus>(req.Status, out var st) ? st : MatchStatus.Finished;
            m.EndedAt = m.Status == MatchStatus.InProgress ? null : DateTime.Now;
            m.WinningTeam = m.Status == MatchStatus.Finished ? m.DecideWinner() : null;
            foreach (var (uid, team) in new[] { (req.PlayerAId, Team.A), (req.PlayerBId, Team.B) })
            {
                var p = m.Players.FirstOrDefault(x => x.Team == team);
                if (p == null) { p = new MatchPlayer { Team = team }; m.Players.Add(p); }
                p.UserId = uid;
                p.Goals = team == Team.A ? m.TeamAScore : m.TeamBScore;
                p.Result = m.WinningTeam == null ? MatchResult.Draw : m.WinningTeam == team ? MatchResult.Win : MatchResult.Lose;
            }
        }
    }

    [ApiController, Route("api/leaderboard")]
    public class LeaderboardApiController : ControllerBase
    {
        private readonly MatchResultService _results;
        public LeaderboardApiController(MatchResultService results) => _results = results;

        [HttpGet]
        public async Task<IActionResult> Get(int top = 20)
        {
            var list = await _results.GetLeaderboardAsync(top);
            return Ok(list.Select((u, i) => new { rank = i + 1, u.UserId, u.Username, u.Level, u.TotalXP, u.Wins, u.Losses, color = u.Avatar?.BodyColor }));
        }
    }
}
