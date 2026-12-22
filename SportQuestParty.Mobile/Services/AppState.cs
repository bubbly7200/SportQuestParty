using SportQuestParty.Mobile.Models;

namespace SportQuestParty.Mobile.Services;

/// <summary>Where the web server is. Saved on the device with Preferences.</summary>
public static class AppSettings
{
    private const string Key = "server_url";

    // Android emulator reaches the laptop through the special address 10.0.2.2.
    // 5296 = the "http" profile port of the SportQuestParty web project.
    public static string DefaultUrl =>
        DeviceInfo.Platform == DevicePlatform.Android ? "http://10.0.2.2:5296" : "http://localhost:5296";

    public static string ServerUrl
    {
        get => Preferences.Default.Get(Key, DefaultUrl);
        set => Preferences.Default.Set(Key, value.Trim().TrimEnd('/'));
    }

    public static void ResetToDefault() => Preferences.Default.Remove(Key);
}

/// <summary>Shared API client – recreated when the server address changes.</summary>
public static class Backend
{
    private static ApiClient? _client;

    public static ApiClient Client
    {
        get
        {
            if (_client == null || _client.BaseUrl != AppSettings.ServerUrl.TrimEnd('/'))
                _client = new ApiClient(AppSettings.ServerUrl);
            return _client;
        }
    }
}

/// <summary>The player who is logged in on this device.</summary>
public static class Session
{
    public static PlayerDto? CurrentUser { get; set; }
    public static bool IsAdmin => CurrentUser?.IsAdmin == true;
    public static int UserId => CurrentUser?.UserId ?? 0;
}
