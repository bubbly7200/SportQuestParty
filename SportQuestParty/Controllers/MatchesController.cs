using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SportQuestParty.Data;
using SportQuestParty.Helpers;
using SportQuestParty.Models;
using SportQuestParty.Services;

namespace SportQuestParty.Controllers
{
    /// <summary>
    /// MODULE 4 – Match History &amp; Leaderboard.
    /// Online games are saved automatically; the admin can also record (Create), correct (Edit) and remove (Delete) matches.
    /// </summary>
    [Authorize]
    public class MatchesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MatchesController(ApplicationDbContext context) => _context = context;

        // GET: Matches   (players see their own history, admin sees everything)
        public async Task<IActionResult> Index(string? player, int? modeId, string? status)
        {
            var q = _context.Matches.Include(m => m.GameMode).Include(m => m.Room)
                .Include(m => m.Players).ThenInclude(p => p.User).AsQueryable();

            bool mine = !User.IsAdmin();
            if (mine)
            {
                var me = User.GetUserId();
                q = q.Where(m => m.Players.Any(p => p.UserId == me));
            }
            if (!string.IsNullOrWhiteSpace(player))
                q = q.Where(m => m.Players.Any(p => p.User!.Username.Contains(player)));
            if (modeId != null) q = q.Where(m => m.GameModeId == modeId);
            if (Enum.TryParse<MatchStatus>(status, out var st)) q = q.Where(m => m.Status == st);

            ViewBag.Mine = mine;
            ViewBag.Player = player;
            ViewBag.Status = status;
            ViewBag.Modes = new SelectList(await _context.GameModes.ToListAsync(), "GameModeId", "ModeName", modeId);
            return View(await q.OrderByDescending(m => m.StartedAt).ToListAsync());
        }

        // GET: Matches/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var match = await _context.Matches.Include(m => m.GameMode).Include(m => m.Room)
                .Include(m => m.Players).ThenInclude(p => p.User).ThenInclude(u => u!.Avatar)
                .FirstOrDefaultAsync(m => m.MatchId == id);
            return match == null ? NotFound() : View(match);
        }

        // GET: Matches/Create
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            await LoadLists();
            return View(new MatchFormViewModel());
        }

        // POST: Matches/Create
        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(MatchFormViewModel vm)
        {
            await ValidateForm(vm);
            if (!ModelState.IsValid) { await LoadLists(vm); return View(vm); }

            var mode = (await _context.GameModes.FindAsync(vm.GameModeId))!;
            var match = new Match();
            ApplyForm(vm, match);

            foreach (var (userId, team) in new[] { (vm.PlayerAId, Team.A), (vm.PlayerBId, Team.B) })
            {
                var result = ResultFor(match, team);
                int xp = 0, coins = 0;
                if (vm.ApplyRewards && match.Status == MatchStatus.Finished)
                {
                    xp = MatchResultService.XpFor(result, mode.WinXP);
                    coins = result == MatchResult.Win ? mode.WinCoins : 0;
                    var user = await _context.Users.FindAsync(userId);
                    if (user != null)
                    {
                        user.AddReward(xp, coins);
                        if (result == MatchResult.Win) user.Wins++;
                        if (result == MatchResult.Lose) user.Losses++;
                    }
                }
                match.Players.Add(new MatchPlayer
                {
                    UserId = userId, Team = team, Result = result, XPEarned = xp, CoinsEarned = coins,
                    Goals = team == Team.A ? match.TeamAScore : match.TeamBScore
                });
            }

            _context.Matches.Add(match);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Match #{match.MatchId} recorded.";
            return RedirectToAction(nameof(Details), new { id = match.MatchId });
        }

        // GET: Matches/Edit/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var m = await _context.Matches.Include(x => x.Players).FirstOrDefaultAsync(x => x.MatchId == id);
            if (m == null) return NotFound();
            var vm = new MatchFormViewModel
            {
                MatchId = m.MatchId, GameModeId = m.GameModeId, RoomId = m.RoomId,
                PlayerAId = m.Players.FirstOrDefault(p => p.Team == Team.A)?.UserId ?? 0,
                PlayerBId = m.Players.FirstOrDefault(p => p.Team == Team.B)?.UserId ?? 0,
                TeamAScore = m.TeamAScore, TeamBScore = m.TeamBScore, Status = m.Status,
                StartedAt = m.StartedAt, EndedAt = m.EndedAt, ApplyRewards = false
            };
            await LoadLists(vm);
            return View(vm);
        }

        // POST: Matches/Edit/5   (corrects the score/result; XP already given is not changed)
        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, MatchFormViewModel vm)
        {
            if (id != vm.MatchId) return NotFound();
            var match = await _context.Matches.Include(m => m.Players).FirstOrDefaultAsync(m => m.MatchId == id);
            if (match == null) return NotFound();

            await ValidateForm(vm);
            if (!ModelState.IsValid) { await LoadLists(vm); return View(vm); }

            ApplyForm(vm, match);
            foreach (var (userId, team) in new[] { (vm.PlayerAId, Team.A), (vm.PlayerBId, Team.B) })
            {
                var mp = match.Players.FirstOrDefault(p => p.Team == team);
                if (mp == null) { mp = new MatchPlayer { Team = team }; match.Players.Add(mp); }
                mp.UserId = userId;
                mp.Goals = team == Team.A ? match.TeamAScore : match.TeamBScore;
                mp.Result = ResultFor(match, team);
            }
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Match #{match.MatchId} updated.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Matches/Delete/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var match = await _context.Matches.Include(m => m.GameMode)
                .Include(m => m.Players).ThenInclude(p => p.User).FirstOrDefaultAsync(m => m.MatchId == id);
            return match == null ? NotFound() : View(match);
        }

        // POST: Matches/Delete/5
        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var match = await _context.Matches.FindAsync(id);
            if (match != null)
            {
                _context.Matches.Remove(match);   // MatchPlayers are removed by cascade
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Match #{id} deleted.";
            }
            return RedirectToAction(nameof(Index));
        }

        // ------------------------------------------------------------------
        private static MatchResult ResultFor(Match m, Team team) =>
            m.Status != MatchStatus.Finished || m.WinningTeam == null ? MatchResult.Draw
            : m.WinningTeam == team ? MatchResult.Win : MatchResult.Lose;

        private static void ApplyForm(MatchFormViewModel vm, Match m)
        {
            m.GameModeId = vm.GameModeId;
            m.RoomId = vm.RoomId;
            m.TeamAScore = vm.TeamAScore;
            m.TeamBScore = vm.TeamBScore;
            m.Status = vm.Status;
            m.StartedAt = vm.StartedAt;
            m.EndedAt = vm.Status == MatchStatus.InProgress ? null : (vm.EndedAt ?? DateTime.Now);
            m.WinningTeam = m.Status == MatchStatus.Finished ? m.DecideWinner() : null;
        }

        private async Task ValidateForm(MatchFormViewModel vm)
        {
            if (vm.PlayerAId == vm.PlayerBId)
                ModelState.AddModelError(nameof(vm.PlayerBId), "Red and Blue must be different players.");
            if (!await _context.GameModes.AnyAsync(g => g.GameModeId == vm.GameModeId))
                ModelState.AddModelError(nameof(vm.GameModeId), "Choose a game mode.");
            if (!await _context.Users.AnyAsync(u => u.UserId == vm.PlayerAId))
                ModelState.AddModelError(nameof(vm.PlayerAId), "Choose the red player.");
            if (!await _context.Users.AnyAsync(u => u.UserId == vm.PlayerBId))
                ModelState.AddModelError(nameof(vm.PlayerBId), "Choose the blue player.");
            if (vm.RoomId != null && !await _context.Rooms.AnyAsync(r => r.RoomId == vm.RoomId))
                ModelState.AddModelError(nameof(vm.RoomId), "Room not found.");
            if (vm.EndedAt != null && vm.EndedAt < vm.StartedAt)
                ModelState.AddModelError(nameof(vm.EndedAt), "End time can't be before the start time.");
        }

        private async Task LoadLists(MatchFormViewModel? vm = null)
        {
            var players = await _context.Users.Where(u => u.Role == UserRole.Player)
                .OrderBy(u => u.Username).ToListAsync();
            ViewBag.Modes = new SelectList(await _context.GameModes.ToListAsync(), "GameModeId", "ModeName", vm?.GameModeId);
            ViewBag.Rooms = new SelectList(await _context.Rooms.ToListAsync(), "RoomId", "RoomName", vm?.RoomId);
            ViewBag.PlayersA = new SelectList(players, "UserId", "Username", vm?.PlayerAId);
            ViewBag.PlayersB = new SelectList(players, "UserId", "Username", vm?.PlayerBId);
        }
    }
}
