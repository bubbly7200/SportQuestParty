using System.ComponentModel.DataAnnotations;

namespace SportQuestParty.Models
{
    public class GameMode
    {
        public int GameModeId { get; set; }

        [Display(Name = "Mode name"), Required, StringLength(50)]
        public string ModeName { get; set; } = string.Empty;

        [Display(Name = "Sport"), Required, StringLength(30)]
        public string SportType { get; set; } = "Football";

        [StringLength(255)]
        public string? Description { get; set; }

        [Display(Name = "Min players"), Range(1, 10)]
        public int MinPlayers { get; set; } = 2;

        [Display(Name = "Max players"), Range(2, 10)]
        public int MaxPlayers { get; set; } = 2;

        [Display(Name = "Time limit (seconds)"), Range(30, 3600)]
        public int DurationSec { get; set; } = 300;

        [Display(Name = "Goals to win"), Range(1, 20)]
        public int GoalsToWin { get; set; } = 3;

        [Display(Name = "Win XP"), Range(0, 5000)]
        public int WinXP { get; set; } = 100;

        [Display(Name = "Win coins"), Range(0, 5000)]
        public int WinCoins { get; set; } = 20;

        [Display(Name = "Thumbnail URL"), StringLength(255)]
        public string? ThumbnailUrl { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        public ICollection<Room> Rooms { get; set; } = new List<Room>();
        public ICollection<Match> Matches { get; set; } = new List<Match>();
    }
}
