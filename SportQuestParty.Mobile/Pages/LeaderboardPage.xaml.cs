using SportQuestParty.Mobile.Services;

namespace SportQuestParty.Mobile.Pages;

public partial class LeaderboardPage : ContentPage
{
    public LeaderboardPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async void OnRefreshing(object? sender, EventArgs e)
    {
        await LoadAsync();
        Refresher.IsRefreshing = false;
    }

    private async Task LoadAsync()
    {
        try { ItemsList.ItemsSource = await Backend.Client.GetLeaderboard(50); }
        catch (Exception ex) { await Ui.Error(this, ex); }
    }
}
