namespace SportQuestParty.Mobile.Services;

public static class Ui
{
    public static Task Error(Page page, Exception ex) =>
        page.DisplayAlert("Oops", ex.Message, "OK");

    public static Task Info(Page page, string title, string message) =>
        page.DisplayAlert(title, message, "OK");

    public static Color ToColor(string? hex)
    {
        try { return Color.FromArgb(string.IsNullOrWhiteSpace(hex) ? "#7F77DD" : hex); }
        catch { return Color.FromArgb("#7F77DD"); }
    }

    /// <summary>If nobody is logged in (e.g. app restarted), go back to the login screen.</summary>
    public static async Task<bool> EnsureLoggedIn()
    {
        if (Session.CurrentUser != null) return true;
        await Shell.Current.GoToAsync("//login");
        return false;
    }

    public static int ParseInt(string? text, int fallback = 0) =>
        int.TryParse(text, out var v) ? v : fallback;
}
