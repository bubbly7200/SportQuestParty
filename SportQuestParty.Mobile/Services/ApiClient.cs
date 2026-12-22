using System.Net.Http.Json;
using System.Text.Json;
using SportQuestParty.Mobile.Models;

namespace SportQuestParty.Mobile.Services;

public class ApiException : Exception
{
    public int StatusCode { get; }
    public ApiException(int statusCode, string message) : base(message) => StatusCode = statusCode;
}

/// <summary>
/// Talks to the SportQuest Party web app (same database as the website).
/// Every CRUD screen in the mobile app goes through this class.
/// </summary>
public class ApiClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _http;

    public string BaseUrl { get; }

    public ApiClient(string baseUrl)
    {
        BaseUrl = baseUrl.Trim().TrimEnd('/');
        _http = new HttpClient { BaseAddress = new Uri(BaseUrl + "/"), Timeout = TimeSpan.FromSeconds(10) };
    }

    // ------------------------------------------------------------ core
    private async Task<T> Send<T>(HttpMethod method, string path, object? body = null)
    {
        using var req = new HttpRequestMessage(method, path);
        if (body != null) req.Content = JsonContent.Create(body, body.GetType(), options: Json);

        HttpResponseMessage res;
        try
        {
            res = await _http.SendAsync(req);
        }
        catch (Exception ex)
        {
            throw new ApiException(0, $"Can't reach the server at {BaseUrl}.\nIs the web app running?\n({ex.Message})");
        }

        var text = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode)
            throw new ApiException((int)res.StatusCode, ReadMessage(text) ?? $"Server error {(int)res.StatusCode}.");

        if (string.IsNullOrWhiteSpace(text) || typeof(T) == typeof(object)) return default!;
        return JsonSerializer.Deserialize<T>(text, Json)!;
    }

    private Task SendNoResult(HttpMethod method, string path, object? body = null) => Send<object>(method, path, body);

    private static string? ReadMessage(string text)
    {
        try
        {
            using var doc = JsonDocument.Parse(text);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
            if (doc.RootElement.TryGetProperty("message", out var m)) return m.GetString();
            if (doc.RootElement.TryGetProperty("title", out var t)) return t.GetString();
        }
        catch (JsonException) { }
        return null;
    }

    // ------------------------------------------------------------ auth & players
    public Task<PlayerDto> Login(string username, string password) =>
        Send<PlayerDto>(HttpMethod.Post, "api/auth/login", new { username, password });

    public Task<PlayerDto> Register(string username, string email, string password) =>
        Send<PlayerDto>(HttpMethod.Post, "api/auth/register", new { username, email, password });

    public Task<PlayerDto> GetPlayer(int id) => Send<PlayerDto>(HttpMethod.Get, $"api/players/{id}");

    public Task<List<PlayerDto>> GetPlayers() => Send<List<PlayerDto>>(HttpMethod.Get, "api/players");

    public Task UpdateAvatar(int userId, AvatarDto avatar) =>
        SendNoResult(HttpMethod.Put, $"api/players/{userId}/avatar", avatar);

    public Task<List<LeaderboardRow>> GetLeaderboard(int top = 20) =>
        Send<List<LeaderboardRow>>(HttpMethod.Get, $"api/leaderboard?top={top}");

    // ------------------------------------------------------------ MODULE: Game modes (CRUD)
    public Task<List<GameModeDto>> GetGameModes() => Send<List<GameModeDto>>(HttpMethod.Get, "api/gamemodes");
    public Task<GameModeDto> GetGameMode(int id) => Send<GameModeDto>(HttpMethod.Get, $"api/gamemodes/{id}");
    public Task<GameModeDto> CreateGameMode(GameModeDto m) => Send<GameModeDto>(HttpMethod.Post, "api/gamemodes", m);
    public Task<GameModeDto> UpdateGameMode(GameModeDto m) => Send<GameModeDto>(HttpMethod.Put, $"api/gamemodes/{m.GameModeId}", m);
    public Task DeleteGameMode(int id) => SendNoResult(HttpMethod.Delete, $"api/gamemodes/{id}");

    // ------------------------------------------------------------ MODULE: Rooms (CRUD)
    public Task<List<RoomDto>> GetRooms() => Send<List<RoomDto>>(HttpMethod.Get, "api/rooms");
    public Task<RoomDto> GetRoomByCode(string code) => Send<RoomDto>(HttpMethod.Get, $"api/rooms/code/{Uri.EscapeDataString(code)}");
    public Task<RoomDto> CreateRoom(RoomRequest r) => Send<RoomDto>(HttpMethod.Post, "api/rooms", r);
    public Task<RoomDto> UpdateRoom(int id, RoomRequest r) => Send<RoomDto>(HttpMethod.Put, $"api/rooms/{id}", r);
    public Task DeleteRoom(int id) => SendNoResult(HttpMethod.Delete, $"api/rooms/{id}");

    // ------------------------------------------------------------ MODULE: Matches (CRUD)
    public Task<List<MatchDto>> GetMatches(int? userId = null) =>
        Send<List<MatchDto>>(HttpMethod.Get, userId == null ? "api/matches" : $"api/matches?userId={userId}");
    public Task<MatchDto> GetMatch(int id) => Send<MatchDto>(HttpMethod.Get, $"api/matches/{id}");
    public Task<CreatedMatch> CreateMatch(MatchRequest r) => Send<CreatedMatch>(HttpMethod.Post, "api/matches", r);
    public Task UpdateMatch(int id, MatchRequest r) => SendNoResult(HttpMethod.Put, $"api/matches/{id}", r);
    public Task DeleteMatch(int id) => SendNoResult(HttpMethod.Delete, $"api/matches/{id}");
}
