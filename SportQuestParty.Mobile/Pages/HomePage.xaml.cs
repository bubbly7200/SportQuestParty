using SportQuestParty.Mobile.Services;

namespace SportQuestParty.Mobile.Pages;

public partial class HomePage : ContentPage
{
    public HomePage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await Ui.EnsureLoggedIn()) return;
        await LoadAsync();
    }

    private async void OnRefreshing(object? sender, EventArgs e)
    {
        await LoadAsync();
        Refresher.IsRefreshing = false;
    }

    private async Task LoadAsync()
    {
        ErrorLabel.IsVisible = false;
        try
        {
            var me = await Backend.Client.GetPlayer(Session.UserId);
            Session.CurrentUser = me;
            NameLabel.Text = me.Username;
            LevelLabel.Text = me.Level.ToString();
            LevelSpan.Text = me.Level.ToString();
            XpLabel.Text = me.TotalXP.ToString();
            CoinsLabel.Text = me.Coins.ToString();
            XpBar.Progress = me.XpProgress;
            XpText.Text = me.XpText;
            AvatarCircle.BackgroundColor = me.AvatarColor;
            FaceLabel.Text = me.FaceEmoji;
            HatLabel.Text = me.HatEmoji;

            var top = await Backend.Client.GetLeaderboard(5);
            BindableLayout.SetItemsSource(TopList, top);
        }
        catch (Exception ex)
        {
            ErrorLabel.Text = ex.Message;
            ErrorLabel.IsVisible = true;
        }
    }

    private async void OnCreateRoomClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new RoomFormPage(null));

    private async void OnJoinClicked(object? sender, EventArgs e) => await RoomsPage.JoinByCode(this);

    private async void OnLeaderboardClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new LeaderboardPage());
}
