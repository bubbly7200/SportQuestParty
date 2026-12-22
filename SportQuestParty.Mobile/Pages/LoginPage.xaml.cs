using SportQuestParty.Mobile.Services;

namespace SportQuestParty.Mobile.Pages;

public partial class LoginPage : ContentPage
{
    public LoginPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        ServerLabel.Text = $"Server: {AppSettings.ServerUrl}";
    }

    private async void OnLoginClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;
        var username = UsernameEntry.Text?.Trim() ?? "";
        var password = PasswordEntry.Text ?? "";
        if (username.Length == 0 || password.Length == 0)
        {
            ShowError("Enter your username and password.");
            return;
        }

        SetBusy(true);
        try
        {
            Session.CurrentUser = await Backend.Client.Login(username, password);
            PasswordEntry.Text = "";
            await Shell.Current.GoToAsync("//main/home");
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void OnRegisterClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new RegisterPage());

    private async void OnSettingsClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new SettingsPage());

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }

    private void SetBusy(bool busy)
    {
        Busy.IsRunning = busy;
        Busy.IsVisible = busy;
        LoginButton.IsEnabled = !busy;
    }
}
