using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SportQuestParty.Data;
using SportQuestParty.Helpers;
using SportQuestParty.Models;
using SportQuestParty.Services.Game;

namespace SportQuestParty.Controllers
{
    /// <summary>MODULE 2 – Room Management (create / join / edit / delete game rooms) + the Play page.</summary>
    [Authorize]
    public class RoomsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly GameRoomManager _live;

        public RoomsController(ApplicationDbContext context, GameRoomManager live)
        {
            _context = context;
            _live = live;
        }

        // GET: Rooms
        public async Task<IActionResult> Index(int? modeId)
        {
            var me = User.GetUserId();
            var isAdmin = User.IsAdmin();
            var q = _context.Rooms.Include(r => r.Host).Include(r => r.GameMode)
                .Where(r => r.Status != RoomStatus.Closed && (!r.IsPrivate || r.HostUserId == me || isAdmin));
            if (modeId != null) q = q.Where(r => r.GameModeId == modeId);

            var rooms = await q.OrderByDescending(r => r.CreatedAt).ToListAsync();
            ViewBag.Online = rooms.ToDictionary(r => r.RoomId, r => _live.PlayersOnline(r.RoomCode));
            ViewBag.Modes = new SelectList(await _context.GameModes.ToListAsync(), "GameModeId", "ModeName", modeId);
            ViewBag.ModeId = modeId;
            ViewBag.MyClosed = await _context.Rooms.Include(r => r.GameMode)
                .Where(r => r.HostUserId == me && r.Status == RoomStatus.Closed).ToListAsync();
            return View(rooms);
        }

        // GET: Rooms/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var room = await _context.Rooms.Include(r => r.Host).Include(r => r.GameMode)
                .Include(r => r.Matches).ThenInclude(m => m.Players).ThenInclude(p => p.User)
                .FirstOrDefaultAsync(r => r.RoomId == id);
            if (room == null) return NotFound();
            ViewBag.Online = _live.PlayersOnline(room.RoomCode);
            return View(room);
        }

        // GET: Rooms/Create
        public async Task<IActionResult> Create()
        {
            await LoadModes();
            return View(new Room { RoomName = $"{User.Identity?.Name}'s Room" });
        }

        // POST: Rooms/Create
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("RoomName,GameModeId,MaxPlayers,IsPrivate")] Room room, string? playMode)
        {
            var mode = await _context.GameModes.FindAsync(room.GameModeId);
            if (mode == null || !mode.IsActive) ModelState.AddModelError(nameof(room.GameModeId), "Please choose an active game mode.");
            else if (room.MaxPlayers > mode.MaxPlayers) room.MaxPlayers = mode.MaxPlayers;
            if (!ModelState.IsValid) { await LoadModes(room.GameModeId); return View(room); }

            room.HostUserId = User.GetUserId();
            room.RoomCode = await UniqueCode();
            room.Status = RoomStatus.Waiting;
            room.CreatedAt = DateTime.Now;
            _context.Rooms.Add(room);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Room created! Code: {room.RoomCode}";
            return RedirectToAction(nameof(Play), new { code = room.RoomCode, local = playMode == "local" });
        }

        // GET: Rooms/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var room = await _context.Rooms.FindAsync(id);
            if (room == null) return NotFound();
            if (!CanManage(room)) return Forbid();
            await LoadModes(room.GameModeId);
            return View(room);
        }

        // POST: Rooms/Edit/5
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("RoomId,RoomName,GameModeId,MaxPlayers,IsPrivate,Status")] Room input)
        {
            if (id != input.RoomId) return NotFound();
            var room = await _context.Rooms.FindAsync(id);
            if (room == null) return NotFound();
            if (!CanManage(room)) return Forbid();
            if (!await _context.GameModes.AnyAsync(g => g.GameModeId == input.GameModeId))
                ModelState.AddModelError(nameof(input.GameModeId), "Invalid game mode.");
            if (_live.PlayersOnline(room.RoomCode) > 0 && input.GameModeId != room.GameModeId)
                ModelState.AddModelError(nameof(input.GameModeId), "Players are inside this room – change the mode after they leave.");
            if (!ModelState.IsValid)
            {
                input.RoomCode = room.RoomCode;
                await LoadModes(input.GameModeId);
                return View(input);
            }

            room.RoomName = input.RoomName;
            room.GameModeId = input.GameModeId;
            room.MaxPlayers = input.MaxPlayers;
            room.IsPrivate = input.IsPrivate;
            room.Status = input.Status;
            await _context.SaveChangesAsync();
            TempData["Success"] = "Room updated.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Rooms/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var room = await _context.Rooms.Include(r => r.Host).Include(r => r.GameMode)
                .Include(r => r.Matches).FirstOrDefaultAsync(r => r.RoomId == id);
            if (room == null) return NotFound();
            if (!CanManage(room)) return Forbid();
            return View(room);
        }

        // POST: Rooms/Delete/5
        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var room = await _context.Rooms.FindAsync(id);
            if (room == null) return RedirectToAction(nameof(Index));
            if (!CanManage(room)) return Forbid();
            if (_live.PlayersOnline(room.RoomCode) > 0)
            {
                TempData["Error"] = "Someone is still inside this room. Try again after they leave.";
                return RedirectToAction(nameof(Index));
            }
            _context.Rooms.Remove(room);          // matches keep their history (RoomId -> NULL)
            await _context.SaveChangesAsync();
            TempData["Success"] = "Room deleted.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Rooms/Join
        public IActionResult Join() => View();

        // POST: Rooms/Join
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Join(string code)
        {
            code = (code ?? "").Trim();
            var room = await _context.Rooms.FirstOrDefaultAsync(r => r.RoomCode == code);
            if (room == null || room.Status == RoomStatus.Closed)
            {
                ModelState.AddModelError(string.Empty, "No open room with that code.");
                return View();
            }
            return RedirectToAction(nameof(Play), new { code });
        }

        // GET: Rooms/Play?code=4821&local=false
        public async Task<IActionResult> Play(string code, bool local = false)
        {
            var room = await _context.Rooms.Include(r => r.GameMode).Include(r => r.Host)
                .FirstOrDefaultAsync(r => r.RoomCode == code);
            if (room == null) return NotFound();
            if (room.Status == RoomStatus.Closed)
            {
                TempData["Error"] = "This room is closed.";
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Local = local;
            ViewBag.JoinUrl = $"{Request.Scheme}://{Request.Host}{Url.Action(nameof(Play), new { code })}";
            ViewBag.Emotes = Avatar.EmoteOptions;
            return View(room);
        }

        private bool CanManage(Room room) => room.HostUserId == User.GetUserId() || User.IsAdmin();

        private async Task LoadModes(int? selected = null) =>
            ViewBag.GameModeId = new SelectList(await _context.GameModes.Where(g => g.IsActive).ToListAsync(),
                                                "GameModeId", "ModeName", selected);

        private async Task<string> UniqueCode()
        {
            string code;
            do { code = Room.GenerateCode(); }
            while (await _context.Rooms.AnyAsync(r => r.RoomCode == code));
            return code;
        }
    }
}
