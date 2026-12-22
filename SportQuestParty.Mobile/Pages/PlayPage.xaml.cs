using SportQuestParty.Mobile.Services;

namespace SportQuestParty.Mobile.Pages;

/// <summary>
/// The Finger Soccer game itself runs on the web server (SignalR), so the app shows it in a WebView.
/// The same game works in the browser, the Android app and the Windows app.
/// </summary>
public partial class PlayPage : ContentPage
{
    private readonly string _url;

    public PlayPage(string roomCode)
    {
        InitializeComponent();
        Title = $"Room {roomCode}";
        _url = $"{AppSettings.ServerUrl}/Rooms/Play?code={Uri.EscapeDataString(roomCode)}";
        Web.Source = _url;
    }

    private void OnNavigated(object? sender, WebNavigatedEventArgs e)
    {
        Busy.IsRunning = false;
        Busy.IsVisible = false;
        if (e.Result != WebNavigationResult.Success)
            HintLabel.Text = $"Couldn't open the game. Is the web app running at {AppSettings.ServerUrl}?";
        else
            HintLabel.Text = e.Url.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase)
                ? "Log in with the same account to enter the room."
                : "Drag one of your discs back and release to shoot.";
    }

    private void OnReloadClicked(object? sender, EventArgs e)
    {
        Busy.IsRunning = true;
        Busy.IsVisible = true;
        Web.Source = _url + "&t=" + DateTime.Now.Ticks;
    }
}
