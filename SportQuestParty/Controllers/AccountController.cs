using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportQuestParty.Data;
using SportQuestParty.Helpers;
using SportQuestParty.Models;

namespace SportQuestParty.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordHasher<User> _hasher = new();

        public AccountController(ApplicationDbContext context) => _context = context;

        // GET: /Account/Login
        [HttpGet]
        public IActionResult Login(string? returnUrl = null) =>
            View(new LoginViewModel { ReturnUrl = returnUrl });

        // POST: /Account/Login
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == vm.Username);
            if (user == null || _hasher.VerifyHashedPassword(user, user.PasswordHash, vm.Password) == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(string.Empty, "Wrong username or password.");
                return View(vm);
            }
            if (!user.IsActive)
            {
                ModelState.AddModelError(string.Empty, "This account has been deactivated by the admin.");
                return View(vm);
            }

            await SignIn(user, vm.RememberMe);
            TempData["Success"] = $"Welcome back, {user.Username}!";
            if (!string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl)) return Redirect(vm.ReturnUrl);
            return RedirectToAction("Index", "Home");
        }

        // GET: /Account/Register
        [HttpGet]
        public IActionResult Register() => View(new RegisterViewModel());

        // POST: /Account/Register
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel vm)
        {
            if (await _context.Users.AnyAsync(u => u.Username == vm.Username))
                ModelState.AddModelError(nameof(vm.Username), "This username is already taken.");
            if (await _context.Users.AnyAsync(u => u.Email == vm.Email))
                ModelState.AddModelError(nameof(vm.Email), "This email is already registered.");
            if (!ModelState.IsValid) return View(vm);

            var user = new User
            {
                Username = vm.Username,
                Email = vm.Email,
                Role = UserRole.Player,
                Avatar = new Avatar { BodyColor = vm.BodyColor }
            };
            user.PasswordHash = _hasher.HashPassword(user, vm.Password);
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            await SignIn(user, false);
            TempData["Success"] = "Account created! Customise your avatar, then jump into a room.";
            return RedirectToAction("Edit", "Avatar");
        }

        // POST: /Account/Logout
        [HttpPost, ValidateAntiForgeryToken, Authorize]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        // GET: /Account/Profile
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var id = User.GetUserId();
            var user = await _context.Users.Include(u => u.Avatar).FirstOrDefaultAsync(u => u.UserId == id);
            if (user == null) return NotFound();

            ViewBag.Recent = await _context.MatchPlayers
                .Include(p => p.Match).ThenInclude(m => m!.GameMode)
                .Where(p => p.UserId == id)
                .OrderByDescending(p => p.Match!.StartedAt).Take(8).ToListAsync();
            ViewBag.Rank = await _context.Users.CountAsync(u => u.Role == UserRole.Player && u.TotalXP > user.TotalXP) + 1;
            return View(user);
        }

        public IActionResult AccessDenied() => View();

        private async Task SignIn(User user, bool persistent)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new(ClaimTypes.Name, user.Username),
                new(ClaimTypes.Role, user.Role.ToString())
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = persistent });
        }
    }
}
