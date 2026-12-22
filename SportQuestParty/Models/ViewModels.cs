using System.ComponentModel.DataAnnotations;

namespace SportQuestParty.Models
{
    public class LoginViewModel
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Remember me")]
        public bool RememberMe { get; set; }

        public string? ReturnUrl { get; set; }
    }

    public class RegisterViewModel
    {
        [Required, StringLength(50, MinimumLength = 3)]
        [RegularExpression(@"^[a-zA-Z0-9_]+$", ErrorMessage = "Username can only contain letters, numbers and _")]
        public string Username { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required, StringLength(100, MinimumLength = 6), DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Confirm password"), DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Passwords do not match")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Display(Name = "Body colour")]
        [RegularExpression("^#[0-9A-Fa-f]{6}$")]
        public string BodyColor { get; set; } = "#7F77DD";
    }

    /// <summary>Used by the admin to create / edit players (Player Management module).</summary>
    public class PlayerFormViewModel
    {
        public int UserId { get; set; }

        [Required, StringLength(50, MinimumLength = 3)]
        [RegularExpression(@"^[a-zA-Z0-9_]+$", ErrorMessage = "Username can only contain letters, numbers and _")]
        public string Username { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [StringLength(100, MinimumLength = 6), DataType(DataType.Password)]
        [Display(Name = "Password (leave blank to keep current)")]
        public string? Password { get; set; }

        public UserRole Role { get; set; } = UserRole.Player;

        [Display(Name = "Total XP"), Range(0, 1_000_000)]
        public int TotalXP { get; set; }

        [Range(0, 1_000_000)]
        public int Coins { get; set; }

        [Range(0, 100_000)]
        public int Wins { get; set; }

        [Range(0, 100_000)]
        public int Losses { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }

    /// <summary>Used by the admin to record / correct a match manually (Match History module).</summary>
    public class MatchFormViewModel
    {
        public int MatchId { get; set; }

        [Display(Name = "Game mode"), Required]
        public int GameModeId { get; set; }

        [Display(Name = "Room (optional)")]
        public int? RoomId { get; set; }

        [Display(Name = "Red player"), Required]
        public int PlayerAId { get; set; }

        [Display(Name = "Blue player"), Required]
        public int PlayerBId { get; set; }

        [Display(Name = "Red score"), Range(0, 99)]
        public int TeamAScore { get; set; }

        [Display(Name = "Blue score"), Range(0, 99)]
        public int TeamBScore { get; set; }

        public MatchStatus Status { get; set; } = MatchStatus.Finished;

        [Display(Name = "Started"), DataType(DataType.DateTime)]
        public DateTime StartedAt { get; set; } = DateTime.Now;

        [Display(Name = "Ended"), DataType(DataType.DateTime)]
        public DateTime? EndedAt { get; set; } = DateTime.Now;

        [Display(Name = "Give XP & coins to players")]
        public bool ApplyRewards { get; set; } = true;
    }

    public class HomeViewModel
    {
        public User? Me { get; set; }
        public List<User> TopPlayers { get; set; } = new();
        public List<Room> OpenRooms { get; set; } = new();
        public List<GameMode> Modes { get; set; } = new();
        public List<Match> RecentMatches { get; set; } = new();
        public int TotalPlayers { get; set; }
        public int TotalMatches { get; set; }
    }
}
