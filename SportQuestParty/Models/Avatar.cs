using System.ComponentModel.DataAnnotations;

namespace SportQuestParty.Models
{
    public class Avatar
    {
        public static readonly string[] HatOptions = { "None", "Cap", "Crown", "Headband", "Beanie" };
        public static readonly string[] FaceOptions = { "Smile", "Cool", "Wink", "Fierce" };
        public static readonly string[] EmoteOptions = { "GG!", "Nice shot!", "Haha", "Oops", "Let's go!" };

        public int AvatarId { get; set; }

        public int UserId { get; set; }

        [Display(Name = "Body colour")]
        [Required, RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "Pick a colour like #7F77DD")]
        [StringLength(7)]
        public string BodyColor { get; set; } = "#7F77DD";

        [Display(Name = "Hat"), Required, StringLength(30)]
        public string HatStyle { get; set; } = "None";

        [Display(Name = "Face"), Required, StringLength(30)]
        public string FaceStyle { get; set; } = "Smile";

        [Display(Name = "Favourite emote"), Required, StringLength(30)]
        public string Emote { get; set; } = "GG!";

        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        public User? User { get; set; }

        public void ResetToDefault()
        {
            BodyColor = "#7F77DD";
            HatStyle = "None";
            FaceStyle = "Smile";
            Emote = "GG!";
            UpdatedAt = DateTime.Now;
        }

        public static string HatEmoji(string? hat) => hat switch
        {
            "Cap" => "🧢",
            "Crown" => "👑",
            "Headband" => "🎽",
            "Beanie" => "🎿",
            _ => ""
        };

        public static string FaceEmoji(string? face) => face switch
        {
            "Cool" => "😎",
            "Wink" => "😉",
            "Fierce" => "😤",
            _ => "🙂"
        };
    }
}
