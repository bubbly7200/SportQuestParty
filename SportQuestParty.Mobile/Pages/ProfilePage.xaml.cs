using SportQuestParty.Mobile.Services;

namespace SportQuestParty.Mobile.Pages;

public partial class ProfilePage : ContentPage
{
    public ProfilePage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await Ui.EnsureLoggedIn()) return;
        try
        {
            var me = await Backend.Client.GetPlayer(Session.UserId);
            Session.CurrentUser = me;
            NameLabel.Text = me.Username;
            EmailLabel.Text = me.Email;
            RoleLabel.Text = me.Role;
            LevelLabel.Text = me.Level.ToString();
            XpLabel.Text = me.TotalXP.ToString();
            CoinsLabel.Text = me.Coins.ToString();
            RecordLabel.Text = me.RecordText;
            AvatarCircle.BackgroundColor = me.AvatarColor;
            FaceLabel.Text = me.FaceEmoji;
            HatLabel.Text = me.HatEmoji;
        }
        catch (Exception ex) { await Ui.Error(this, ex); }
    }

    private async void OnAvatarClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new AvatarPage());

    private async void OnLeaderboardClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new LeaderboardPage());

    private async void OnSettingsClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new SettingsPage());

    private async void OnLogoutClicked(object? sender, EventArgs e)
    {
        if (!await DisplayAlert("Log out?", "You'll need to log in again.", "Log out", "Cancel")) return;
        Session.CurrentUser = null;
        await Shell.Current.GoToAsync("//login");
    }
}
