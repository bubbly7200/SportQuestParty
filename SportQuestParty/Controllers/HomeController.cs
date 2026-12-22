using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportQuestParty.Data;
using SportQuestParty.Helpers;
using SportQuestParty.Models;

namespace SportQuestParty.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context) => _context = context;

        public async Task<IActionResult> Index()
        {
            var vm = new HomeViewModel
            {
                TopPlayers = await _context.Users.Include(u => u.Avatar)
                    .Where(u => u.Role == UserRole.Player && u.IsActive)
                    .OrderByDescending(u => u.TotalXP).Take(5).ToListAsync(),
                OpenRooms = await _context.Rooms.Include(r => r.Host).Include(r => r.GameMode)
                    .Where(r => !r.IsPrivate && r.Status != RoomStatus.Closed)
                    .OrderByDescending(r => r.CreatedAt).Take(4).ToListAsync(),
                Modes = await _context.GameModes.Where(g => g.IsActive).ToListAsync(),
                RecentMatches = await _context.Matches.Include(m => m.GameMode)
                    .Include(m => m.Players).ThenInclude(p => p.User)
                    .Where(m => m.Status == MatchStatus.Finished)
                    .OrderByDescending(m => m.EndedAt).Take(5).ToListAsync(),
                TotalPlayers = await _context.Users.CountAsync(u => u.Role == UserRole.Player),
                TotalMatches = await _context.Matches.CountAsync()
            };
            if (User.Identity?.IsAuthenticated == true)
            {
                var id = User.GetUserId();
                vm.Me = await _context.Users.Include(u => u.Avatar).FirstOrDefaultAsync(u => u.UserId == id);
            }
            return View(vm);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
