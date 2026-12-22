using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SportQuestParty.Models
{
    public class User
    {
        public const int XpPerLevel = 500;

        public int UserId { get; set; }

        [Required, StringLength(50, MinimumLength = 3)]
        [RegularExpression(@"^[a-zA-Z0-9_]+$", ErrorMessage = "Username can only contain letters, numbers and _")]
        public string Username { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [StringLength(255), ValidateNever]
        public string PasswordHash { get; set; } = string.Empty;

        public UserRole Role { get; set; } = UserRole.Player;

        public int Level { get; set; } = 1;

        [Display(Name = "Total XP"), Range(0, int.MaxValue)]
        public int TotalXP { get; set; }

        [Range(0, int.MaxValue)]
        public int Coins { get; set; }

        [Range(0, int.MaxValue)]
        public int Wins { get; set; }

        [Range(0, int.MaxValue)]
        public int Losses { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Joined")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation
        public Avatar? Avatar { get; set; }
        public ICollection<Room> HostedRooms { get; set; } = new List<Room>();
        public ICollection<MatchPlayer> MatchPlayers { get; set; } = new List<MatchPlayer>();

        public void AddReward(int xp, int coins)
        {
            TotalXP += xp;
            Coins += coins;
            Level = CalculateLevel();
        }

        public int CalculateLevel() => 1 + TotalXP / XpPerLevel;

        public double WinRate() =>
            Wins + Losses == 0 ? 0 : Math.Round(100.0 * Wins / (Wins + Losses), 1);

        public int XpIntoLevel() => TotalXP % XpPerLevel;
    }
}
