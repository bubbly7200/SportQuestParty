using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportQuestParty.Data;
using SportQuestParty.Helpers;
using SportQuestParty.Models;

namespace SportQuestParty.Controllers
{
    /// <summary>MODULE 1 – Player Management (admin CRUD on player accounts).</summary>
    [Authorize(Roles = "Admin")]
    public class PlayersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordHasher<User> _hasher = new();

        public PlayersController(ApplicationDbContext context) => _context = context;

        // GET: Players
        public async Task<IActionResult> Index(string? search, string? role)
        {
            var q = _context.Users.Include(u => u.Avatar).AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(u => u.Username.Contains(search) || u.Email.Contains(search));
            if (Enum.TryParse<UserRole>(role, out var r))
                q = q.Where(u => u.Role == r);

            ViewBag.Search = search;
            ViewBag.Role = role;
            return View(await q.OrderBy(u => u.Role).ThenByDescending(u => u.TotalXP).ToListAsync());
        }

        // GET: Players/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var user = await _context.Users.Include(u => u.Avatar)
                .Include(u => u.HostedRooms)
                .Include(u => u.MatchPlayers).ThenInclude(mp => mp.Match).ThenInclude(m => m!.GameMode)
                .FirstOrDefaultAsync(u => u.UserId == id);
            return user == null ? NotFound() : View(user);
        }

        // GET: Players/Create
        public IActionResult Create() => View(new PlayerFormViewModel());

        // POST: Players/Create
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PlayerFormViewModel vm)
        {
            if (string.IsNullOrWhiteSpace(vm.Password))
                ModelState.AddModelError(nameof(vm.Password), "Password is required for a new player.");
            await CheckUnique(vm);
            if (!ModelState.IsValid) return View(vm);

            var user = new User { Avatar = new Avatar() };
            Copy(vm, user);
            user.PasswordHash = _hasher.HashPassword(user, vm.Password!);
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Player '{user.Username}' created.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Players/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var u = await _context.Users.FindAsync(id);
            if (u == null) return NotFound();
            return View(new PlayerFormViewModel
            {
                UserId = u.UserId, Username = u.Username, Email = u.Email, Role = u.Role,
                TotalXP = u.TotalXP, Coins = u.Coins, Wins = u.Wins, Losses = u.Losses, IsActive = u.IsActive
            });
        }

        // POST: Players/Edit/5
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PlayerFormViewModel vm)
        {
            if (id != vm.UserId) return NotFound();
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            await CheckUnique(vm);
            if (id == User.GetUserId() && (vm.Role != UserRole.Admin || !vm.IsActive))
                ModelState.AddModelError(string.Empty, "You can't remove your own admin role or deactivate yourself.");
            if (!ModelState.IsValid) return View(vm);

            Copy(vm, user);
            if (!string.IsNullOrWhiteSpace(vm.Password))
                user.PasswordHash = _hasher.HashPassword(user, vm.Password);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Player '{user.Username}' updated.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Players/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var user = await _context.Users.Include(u => u.Avatar).Include(u => u.HostedRooms)
                .Include(u => u.MatchPlayers).FirstOrDefaultAsync(u => u.UserId == id);
            return user == null ? NotFound() : View(user);
        }

        // POST: Players/Delete/5
        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (id == User.GetUserId())
            {
                TempData["Error"] = "You can't delete your own account.";
                return RedirectToAction(nameof(Index));
            }
            var user = await _context.Users.Include(u => u.HostedRooms).FirstOrDefaultAsync(u => u.UserId == id);
            if (user != null)
            {
                // Rooms are restricted on delete, so remove the rooms this player hosts first
                // (their matches stay in history, the RoomId just becomes empty).
                _context.Rooms.RemoveRange(user.HostedRooms);
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Player '{user.Username}' deleted.";
            }
            return RedirectToAction(nameof(Index));
        }

        private async Task CheckUnique(PlayerFormViewModel vm)
        {
            if (await _context.Users.AnyAsync(u => u.Username == vm.Username && u.UserId != vm.UserId))
                ModelState.AddModelError(nameof(vm.Username), "This username is already taken.");
            if (await _context.Users.AnyAsync(u => u.Email == vm.Email && u.UserId != vm.UserId))
                ModelState.AddModelError(nameof(vm.Email), "This email is already used.");
        }

        private static void Copy(PlayerFormViewModel vm, User u)
        {
            u.Username = vm.Username;
            u.Email = vm.Email;
            u.Role = vm.Role;
            u.TotalXP = vm.TotalXP;
            u.Coins = vm.Coins;
            u.Wins = vm.Wins;
            u.Losses = vm.Losses;
            u.IsActive = vm.IsActive;
            u.Level = u.CalculateLevel();
        }
    }
}
