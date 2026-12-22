using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportQuestParty.Data;
using SportQuestParty.Models;

namespace SportQuestParty.Controllers
{
    /// <summary>MODULE 3 – Game Mode Management (everyone can browse, only admin can create/edit/delete).</summary>
    [Authorize]
    public class GameModesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public GameModesController(ApplicationDbContext context) => _context = context;

        // GET: GameModes
        [AllowAnonymous]
        public async Task<IActionResult> Index(string? sport)
        {
            var q = _context.GameModes.Include(g => g.Matches).AsQueryable();
            if (!string.IsNullOrWhiteSpace(sport)) q = q.Where(g => g.SportType == sport);
            ViewBag.Sports = await _context.GameModes.Select(g => g.SportType).Distinct().ToListAsync();
            ViewBag.Sport = sport;
            return View(await q.OrderByDescending(g => g.IsActive).ThenBy(g => g.ModeName).ToListAsync());
        }

        // GET: GameModes/Details/5
        [AllowAnonymous]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var mode = await _context.GameModes.Include(g => g.Rooms)
                .Include(g => g.Matches).FirstOrDefaultAsync(g => g.GameModeId == id);
            return mode == null ? NotFound() : View(mode);
        }

        // GET: GameModes/Create
        [Authorize(Roles = "Admin")]
        public IActionResult Create() => View(new GameMode());

        // POST: GameModes/Create
        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([Bind("ModeName,SportType,Description,MinPlayers,MaxPlayers,DurationSec,GoalsToWin,WinXP,WinCoins,ThumbnailUrl,IsActive")] GameMode mode)
        {
            Validate(mode);
            if (!ModelState.IsValid) return View(mode);
            _context.GameModes.Add(mode);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Game mode '{mode.ModeName}' created.";
            return RedirectToAction(nameof(Index));
        }

        // GET: GameModes/Edit/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var mode = await _context.GameModes.FindAsync(id);
            return mode == null ? NotFound() : View(mode);
        }

        // POST: GameModes/Edit/5
        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, [Bind("GameModeId,ModeName,SportType,Description,MinPlayers,MaxPlayers,DurationSec,GoalsToWin,WinXP,WinCoins,ThumbnailUrl,IsActive")] GameMode mode)
        {
            if (id != mode.GameModeId) return NotFound();
            Validate(mode);
            if (!ModelState.IsValid) return View(mode);
            if (!await _context.GameModes.AnyAsync(g => g.GameModeId == id)) return NotFound();

            _context.GameModes.Update(mode);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Game mode '{mode.ModeName}' updated.";
            return RedirectToAction(nameof(Index));
        }

        // GET: GameModes/Delete/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var mode = await _context.GameModes.Include(g => g.Rooms).Include(g => g.Matches)
                .FirstOrDefaultAsync(g => g.GameModeId == id);
            return mode == null ? NotFound() : View(mode);
        }

        // POST: GameModes/Delete/5
        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var mode = await _context.GameModes.Include(g => g.Rooms).Include(g => g.Matches)
                .FirstOrDefaultAsync(g => g.GameModeId == id);
            if (mode == null) return RedirectToAction(nameof(Index));
            if (mode.Rooms.Any() || mode.Matches.Any())
            {
                TempData["Error"] = "This mode already has rooms or match history. Deactivate it instead of deleting.";
                return RedirectToAction(nameof(Delete), new { id });
            }
            _context.GameModes.Remove(mode);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Game mode deleted.";
            return RedirectToAction(nameof(Index));
        }

        private void Validate(GameMode m)
        {
            if (m.MinPlayers > m.MaxPlayers)
                ModelState.AddModelError(nameof(m.MinPlayers), "Min players can't be more than max players.");
        }
    }
}
