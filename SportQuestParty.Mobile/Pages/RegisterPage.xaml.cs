using System.Text.RegularExpressions;
using SportQuestParty.Mobile.Services;

namespace SportQuestParty.Mobile.Pages;

public partial class RegisterPage : ContentPage
{
    public RegisterPage()
    {
        InitializeComponent();
    }

    private async void OnSignUpClicked(object? sender, EventArgs e)
    {
        var username = UsernameEntry.Text?.Trim() ?? "";
        var email = EmailEntry.Text?.Trim() ?? "";
        var password = PasswordEntry.Text ?? "";

        string? error = null;
        if (!Regex.IsMatch(username, "^[a-zA-Z0-9_]{3,50}$")) error = "Username must be 3–50 letters, numbers or _.";
        else if (!email.Contains('@') || !email.Contains('.')) error = "Enter a valid email.";
        else if (password.Length < 6) error = "Password must be at least 6 characters.";
        else if (password != ConfirmEntry.Text) error = "Passwords do not match.";
        if (error != null)
        {
            ErrorLabel.Text = error;
            ErrorLabel.IsVisible = true;
            return;
        }

        SaveButton.IsEnabled = false;
        try
        {
            Session.CurrentUser = await Backend.Client.Register(username, email, password);
            await Ui.Info(this, "Welcome!", $"Account '{username}' created.");
            await Navigation.PopToRootAsync();
            await Shell.Current.GoToAsync("//main/home");
        }
        catch (Exception ex)
        {
            ErrorLabel.Text = ex.Message;
            ErrorLabel.IsVisible = true;
        }
        finally
        {
            SaveButton.IsEnabled = true;
        }
    }
}
