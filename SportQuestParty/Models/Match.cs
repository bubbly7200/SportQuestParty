using System.ComponentModel.DataAnnotations;

namespace SportQuestParty.Models
{
    public class Match
    {
        public int MatchId { get; set; }

        // Nullable: an admin can record an offline/tournament match that had no online room
        [Display(Name = "Room")]
        public int? RoomId { get; set; }

        [Display(Name = "Game mode")]
        public int GameModeId { get; set; }

        [Display(Name = "Red score"), Range(0, 99)]
        public int TeamAScore { get; set; }

        [Display(Name = "Blue score"), Range(0, 99)]
        public int TeamBScore { get; set; }

        [Display(Name = "Winner")]
        public Team? WinningTeam { get; set; }

        public MatchStatus Status { get; set; } = MatchStatus.InProgress;

        [Display(Name = "Started")]
        public DateTime StartedAt { get; set; } = DateTime.Now;

        [Display(Name = "Ended")]
        public DateTime? EndedAt { get; set; }

        public Room? Room { get; set; }
        public GameMode? GameMode { get; set; }
        public ICollection<MatchPlayer> Players { get; set; } = new List<MatchPlayer>();

        public TimeSpan Duration() => (EndedAt ?? DateTime.Now) - StartedAt;

        public Team? DecideWinner() =>
            TeamAScore > TeamBScore ? Team.A : TeamBScore > TeamAScore ? Team.B : null;

        public static string TeamName(Team? t) => t switch
        {
            Team.A => "Red",
            Team.B => "Blue",
            _ => "Draw"
        };
    }
}
