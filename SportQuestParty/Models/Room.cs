using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;

namespace SportQuestParty.Models
{
    public class Room
    {
        public int RoomId { get; set; }

        [Display(Name = "Host")]
        public int HostUserId { get; set; }

        [Display(Name = "Game mode")]
        public int GameModeId { get; set; }

        [Display(Name = "Room code"), StringLength(6)]
        public string RoomCode { get; set; } = string.Empty;

        [Display(Name = "Room name"), Required, StringLength(50)]
        public string RoomName { get; set; } = string.Empty;

        [Display(Name = "Max players"), Range(2, 10)]
        public int MaxPlayers { get; set; } = 2;

        [Display(Name = "Private")]
        public bool IsPrivate { get; set; }

        public RoomStatus Status { get; set; } = RoomStatus.Waiting;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public User? Host { get; set; }
        public GameMode? GameMode { get; set; }
        public ICollection<Match> Matches { get; set; } = new List<Match>();

        /// <summary>4-digit code that is easy to type on a phone, e.g. 4821.</summary>
        public static string GenerateCode() => RandomNumberGenerator.GetInt32(1000, 10000).ToString();

        public bool IsFull(int currentPlayers) => currentPlayers >= MaxPlayers;
    }
}
