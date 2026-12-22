using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportQuestParty.Data;
using SportQuestParty.Helpers;
using SportQuestParty.Models;

namespace SportQuestParty.Controllers
{
    /// <summary>Player Management sub-module: each player edits their own avatar.</summary>
    [Authorize]
    public class AvatarController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AvatarController(ApplicationDbContext context) => _context = context;

        private async Task<Avatar> GetOrCreateMine()
        {
            var id = User.GetUserId();
            var avatar = await _context.Avatars.FirstOrDefaultAsync(a => a.UserId == id);
            if (avatar == null)
            {
                avatar = new Avatar { UserId = id };
                _context.Avatars.Add(avatar);
                await _context.SaveChangesAsync();
            }
            return avatar;
        }

        // GET: /Avatar/Edit
        public async Task<IActionResult> Edit() => View(await GetOrCreateMine());

        // POST: /Avatar/Edit
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([Bind("BodyColor,HatStyle,FaceStyle,Emote")] Avatar input)
        {
            if (!Avatar.HatOptions.Contains(input.HatStyle)) ModelState.AddModelError(nameof(input.HatStyle), "Invalid hat.");
            if (!Avatar.FaceOptions.Contains(input.FaceStyle)) ModelState.AddModelError(nameof(input.FaceStyle), "Invalid face.");
            if (!Avatar.EmoteOptions.Contains(input.Emote)) ModelState.AddModelError(nameof(input.Emote), "Invalid emote.");
            if (!ModelState.IsValid) return View(input);

            var avatar = await GetOrCreateMine();
            avatar.BodyColor = input.BodyColor;
            avatar.HatStyle = input.HatStyle;
            avatar.FaceStyle = input.FaceStyle;
            avatar.Emote = input.Emote;
            avatar.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();
            TempData["Success"] = "Avatar saved.";
            return RedirectToAction("Profile", "Account");
        }

        // POST: /Avatar/Reset
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Reset()
        {
            var avatar = await GetOrCreateMine();
            avatar.ResetToDefault();
            await _context.SaveChangesAsync();
            TempData["Success"] = "Avatar reset to default.";
            return RedirectToAction(nameof(Edit));
        }
    }
}
