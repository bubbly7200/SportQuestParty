using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportQuestParty.Data;
using SportQuestParty.Models;

namespace SportQuestParty.Controllers
{
    /// <summary>MODULE 4 (sub-module) – Leaderboard: all-time and this week.</summary>
    public class LeaderboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LeaderboardController(ApplicationDbContext context) => _context = context;

        // GET: Leaderboard?sort=xp|wins|winrate
        public async Task<IActionResult> Index(string sort = "xp")
        {
            var players = await _context.Users.Include(u => u.Avatar)
                .Where(u => u.Role == UserRole.Player && u.IsActive).ToListAsync();

            players = sort switch
            {
                "wins" => players.OrderByDescending(u => u.Wins).ThenByDescending(u => u.TotalXP).ToList(),
                "winrate" => players.OrderByDescending(u => u.WinRate()).ThenByDescending(u => u.Wins).ToList(),
                _ => players.OrderByDescending(u => u.TotalXP).ThenByDescending(u => u.Wins).ToList()
            };

            // Weekly ranking = XP earned from matches in the last 7 days
            var since = DateTime.Now.AddDays(-7);
            ViewBag.Weekly = await _context.MatchPlayers
                .Where(p => p.Match!.StartedAt >= since && p.User!.Role == UserRole.Player)
                .GroupBy(p => p.User!.Username)
                .Select(g => new WeeklyRow { Username = g.Key, XP = g.Sum(x => x.XPEarned), Wins = g.Count(x => x.Result == MatchResult.Win) })
                .OrderByDescending(r => r.XP).Take(10).ToListAsync();

            ViewBag.Sort = sort;
            return View(players);
        }
    }

    public class WeeklyRow
    {
        public string Username { get; set; } = "";
        public int XP { get; set; }
        public int Wins { get; set; }
    }
}
