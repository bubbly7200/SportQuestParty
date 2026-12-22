// Data shapes returned by the web app's JSON API (http://<server>/api/...).
// Kept free of MAUI types so they can be unit-tested on their own.
namespace SportQuestParty.Mobile.Models;

public partial class PlayerDto
{
    public int UserId { get; set; }
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "Player";
    public int Level { get; set; }
    public int TotalXP { get; set; }
    public int Coins { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public double WinRate { get; set; }
    public AvatarDto? Avatar { get; set; }

    public bool IsAdmin => Role == "Admin";
    public double XpProgress => (TotalXP % 500) / 500.0;
    public string XpText => $"{TotalXP % 500} / 500 XP to level {Level + 1}";
    public string RecordText => $"{Wins}W · {Losses}L · {WinRate}%";
    public string FaceEmoji => AvatarDto.Face(Avatar?.FaceStyle);
    public string HatEmoji => AvatarDto.Hat(Avatar?.HatStyle);
    public override string ToString() => Username;
}

public class AvatarDto
{
    public static readonly string[] Hats = { "None", "Cap", "Crown", "Headband", "Beanie" };
    public static readonly string[] Faces = { "Smile", "Cool", "Wink", "Fierce" };
    public static readonly string[] Emotes = { "GG!", "Nice shot!", "Haha", "Oops", "Let's go!" };
    public static readonly (string Name, string Hex)[] Colors =
    {
        ("Purple", "#7F77DD"), ("Blue", "#378ADD"), ("Teal", "#1D9E75"), ("Green", "#639922"),
        ("Orange", "#D85A30"), ("Amber", "#BA7517"), ("Pink", "#D4537E"), ("Red", "#E24B4A"), ("Black", "#2C2C2A")
    };

    public string BodyColor { get; set; } = "#7F77DD";
    public string HatStyle { get; set; } = "None";
    public string FaceStyle { get; set; } = "Smile";
    public string Emote { get; set; } = "GG!";

    public static string Hat(string? h) => h switch
    {
        "Cap" => "🧢", "Crown" => "👑", "Headband" => "🎽", "Beanie" => "🎿", _ => ""
    };

    public static string Face(string? f) => f switch
    {
        "Cool" => "😎", "Wink" => "😉", "Fierce" => "😤", _ => "🙂"
    };
}

public class LeaderboardRow
{
    public int Rank { get; set; }
    public int UserId { get; set; }
    public string Username { get; set; } = "";
    public int Level { get; set; }
    public int TotalXP { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public string? Color { get; set; }

    public string RankText => $"#{Rank}";
    public string Subtitle => $"Level {Level} · {Wins}W {Losses}L";
    public string XpText => $"{TotalXP} XP";
}

public class GameModeDto
{
    public int GameModeId { get; set; }
    public string ModeName { get; set; } = "";
    public string SportType { get; set; } = "Football";
    public string? Description { get; set; }
    public int MinPlayers { get; set; } = 1;
    public int MaxPlayers { get; set; } = 2;
    public int DurationSec { get; set; } = 300;
    public int GoalsToWin { get; set; } = 3;
    public int WinXP { get; set; } = 100;
    public int WinCoins { get; set; } = 20;
    public string? ThumbnailUrl { get; set; }
    public bool IsActive { get; set; } = true;

    public string Subtitle => $"{SportType} · first to {GoalsToWin} · {DurationSec / 60} min";
    public string RewardText => $"+{WinXP} XP · {WinCoins} coins";
    public string StatusText => IsActive ? "Active" : "Coming soon";
    public override string ToString() => ModeName;
}

public class RoomDto
{
    public int RoomId { get; set; }
    public string RoomCode { get; set; } = "";
    public string RoomName { get; set; } = "";
    public int MaxPlayers { get; set; } = 2;
    public bool IsPrivate { get; set; }
    public string Status { get; set; } = "Waiting";
    public DateTime CreatedAt { get; set; }
    public int HostUserId { get; set; }
    public string? Host { get; set; }
    public int GameModeId { get; set; }
    public string? Mode { get; set; }

    public string Subtitle => $"{Mode} · host {Host}";
    public string Badges => $"{Status}{(IsPrivate ? " · Private" : "")} · max {MaxPlayers}";
}

public class MatchPlayerDto
{
    public int UserId { get; set; }
    public string? Username { get; set; }
    public string Team { get; set; } = "A";
    public string Result { get; set; } = "Draw";
    public int Goals { get; set; }
    public int XPEarned { get; set; }
    public int CoinsEarned { get; set; }

    public string TeamName => Team == "A" ? "Red" : "Blue";
    public string Line => $"{TeamName} · {Username} · {Result} · +{XPEarned} XP · {CoinsEarned} coins";
}

public class MatchDto
{
    public int MatchId { get; set; }
    public int? RoomId { get; set; }
    public int GameModeId { get; set; }
    public string? Mode { get; set; }
    public int TeamAScore { get; set; }
    public int TeamBScore { get; set; }
    public string Winner { get; set; } = "Draw";
    public string Status { get; set; } = "Finished";
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public List<MatchPlayerDto> Players { get; set; } = new();

    public MatchPlayerDto? Red => Players.FirstOrDefault(p => p.Team == "A");
    public MatchPlayerDto? Blue => Players.FirstOrDefault(p => p.Team == "B");
    public string RedName => Red?.Username ?? "–";
    public string BlueName => Blue?.Username ?? "Guest";
    public string ScoreText => $"{TeamAScore} – {TeamBScore}";
    public string DateText => StartedAt.ToString("dd MMM yyyy, HH:mm");
    public string Subtitle => $"#{MatchId} · {Mode} · {StartedAt:dd MMM HH:mm} · {Status}";
}

// ----- request bodies
public class RoomRequest
{
    public int HostUserId { get; set; }
    public int GameModeId { get; set; }
    public string RoomName { get; set; } = "";
    public int MaxPlayers { get; set; } = 2;
    public bool IsPrivate { get; set; }
    public string? Status { get; set; }
}

public class MatchRequest
{
    public int GameModeId { get; set; }
    public int? RoomId { get; set; }
    public int PlayerAId { get; set; }
    public int PlayerBId { get; set; }
    public int TeamAScore { get; set; }
    public int TeamBScore { get; set; }
    public string Status { get; set; } = "Finished";
}

public class CreatedMatch
{
    public int MatchId { get; set; }
}
