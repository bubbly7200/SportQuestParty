using System.ComponentModel.DataAnnotations;

namespace SportQuestParty.Models
{
    public class MatchPlayer
    {
        public int MatchPlayerId { get; set; }

        public int MatchId { get; set; }

        public int UserId { get; set; }

        public Team Team { get; set; }

        [Range(0, 99)]
        public int Goals { get; set; }

        public MatchResult Result { get; set; }

        [Display(Name = "XP earned")]
        public int XPEarned { get; set; }

        [Display(Name = "Coins earned")]
        public int CoinsEarned { get; set; }

        public Match? Match { get; set; }
        public User? User { get; set; }
    }
}
