using Microsoft.EntityFrameworkCore;
using SportQuestParty.Data;
using SportQuestParty.Models;
using SportQuestParty.Services.Game;

namespace SportQuestParty.Services
{
    public record PlayerReward(string Username, string Team, string Result, int XP, int Coins, int Level, bool LeveledUp, int TotalXP);

    public record MatchSummary(int MatchId, string Status, string Winner, int ScoreA, int ScoreB, List<PlayerReward> Players);

    /// <summary>Saves a finished match to the database and gives XP / coins to the players.</summary>
    public class MatchResultService
    {
        private readonly ApplicationDbContext _context;

        public MatchResultService(ApplicationDbContext context) => _context = context;

        public static int XpFor(MatchResult r, int winXp) =>
            r == MatchResult.Win ? winXp : r == MatchResult.Draw ? winXp / 2 : winXp / 4;

        public async Task<MatchSummary> SaveResultAsync(
            int roomId, int gameModeId, int scoreA, int scoreB, DateTime startedAt,
            MatchStatus status, bool isLocal, int winXp, int winCoins,
            IEnumerable<(int userId, Team team)> competitors)
        {
            var match = new Match
            {
                RoomId = roomId,
                GameModeId = gameModeId,
                TeamAScore = scoreA,
                TeamBScore = scoreB,
                Status = status,
                StartedAt = startedAt,
                EndedAt = DateTime.Now
            };
            match.WinningTeam = status == MatchStatus.Finished ? match.DecideWinner() : null;

            var rewards = new List<PlayerReward>();
            var list = competitors.ToList();
            var ids = list.Select(c => c.userId).ToList();
            var users = await _context.Users.Where(u => ids.Contains(u.UserId)).ToListAsync();

            foreach (var (userId, team) in list)
            {
                var user = users.FirstOrDefault(u => u.UserId == userId);
                if (user == null) continue;

                MatchResult result;
                int xp = 0, coins = 0;
                if (status == MatchStatus.Abandoned)
                {
                    result = MatchResult.Draw;   // no rewards for abandoned games
                }
                else
                {
                    result = match.WinningTeam == null ? MatchResult.Draw
                           : match.WinningTeam == team ? MatchResult.Win : MatchResult.Lose;
                    xp = XpFor(result, winXp);
                    coins = result == MatchResult.Win ? winCoins : 0;
                    if (isLocal) { xp /= 2; coins /= 2; }          // practice on one device = half rewards
                    if (result == MatchResult.Win) user.Wins++;
                    if (result == MatchResult.Lose) user.Losses++;
                }

                int oldLevel = user.Level;
                user.AddReward(xp, coins);

                match.Players.Add(new MatchPlayer
                {
                    UserId = userId,
                    Team = team,
                    Goals = team == Team.A ? scoreA : scoreB,
                    Result = result,
                    XPEarned = xp,
                    CoinsEarned = coins
                });
                rewards.Add(new PlayerReward(user.Username, team.ToString(), result.ToString(), xp, coins,
                                             user.Level, user.Level > oldLevel, user.TotalXP));
            }

            _context.Matches.Add(match);

            var room = await _context.Rooms.FindAsync(roomId);
            if (room != null && room.Status == RoomStatus.Playing) room.Status = RoomStatus.Waiting;

            await _context.SaveChangesAsync();
            return new MatchSummary(match.MatchId, status.ToString(), Match.TeamName(match.WinningTeam),
                                    scoreA, scoreB, rewards);
        }

        public Task<List<User>> GetLeaderboardAsync(int top) =>
            _context.Users.Include(u => u.Avatar)
                .Where(u => u.Role == UserRole.Player && u.IsActive)
                .OrderByDescending(u => u.TotalXP).ThenByDescending(u => u.Wins)
                .Take(top).ToListAsync();
    }
}
