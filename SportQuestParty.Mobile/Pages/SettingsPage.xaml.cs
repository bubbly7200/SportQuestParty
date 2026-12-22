using SportQuestParty.Mobile.Services;

namespace SportQuestParty.Mobile.Pages;

public partial class SettingsPage : ContentPage
{
    public SettingsPage()
    {
        InitializeComponent();
        UrlEntry.Text = AppSettings.ServerUrl;
    }

    private bool ValidUrl(out string url)
    {
        url = (UrlEntry.Text ?? "").Trim().TrimEnd('/');
        return Uri.TryCreate(url, UriKind.Absolute, out var u) && (u.Scheme == "http" || u.Scheme == "https");
    }

    private async void OnTestClicked(object? sender, EventArgs e)
    {
        if (!ValidUrl(out var url)) { Show("Enter a full address like http://10.0.2.2:5296", false); return; }
        Show("Testing…", true);
        try
        {
            var modes = await new ApiClient(url).GetGameModes();
            Show($"Connected ✔  ({modes.Count} game modes found)", true);
        }
        catch (Exception ex)
        {
            Show(ex.Message, false);
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (!ValidUrl(out var url)) { Show("Enter a full address like http://10.0.2.2:5296", false); return; }
        AppSettings.ServerUrl = url;
        await Ui.Info(this, "Saved", $"The app will use {url}");
        await Navigation.PopAsync();
    }

    private void OnResetClicked(object? sender, EventArgs e)
    {
        AppSettings.ResetToDefault();
        UrlEntry.Text = AppSettings.ServerUrl;
        Show("Reset to the default address.", true);
    }

    private void Show(string text, bool ok)
    {
        StatusLabel.Text = text;
        StatusLabel.TextColor = ok ? Color.FromArgb("#2F6B53") : Color.FromArgb("#B5543E");
        StatusLabel.IsVisible = true;
    }
}
