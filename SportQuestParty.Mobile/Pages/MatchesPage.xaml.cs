using SportQuestParty.Mobile.Models;
using SportQuestParty.Mobile.Services;

namespace SportQuestParty.Mobile.Pages;

/// <summary>MODULE: Match History – players see their own matches, admin sees all and can record / edit / delete.</summary>
public partial class MatchesPage : ContentPage
{
    public MatchesPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await Ui.EnsureLoggedIn()) return;
        AddButton.IsVisible = Session.IsAdmin;
        HeaderLabel.Text = Session.IsAdmin ? "Match history" : "My match history";
        HintLabel.Text = Session.IsAdmin
            ? "Online games are saved automatically. Tap a match to view, edit or delete."
            : "Online games are saved automatically. Tap a match for details.";
        await LoadAsync();
    }

    private async void OnRefreshing(object? sender, EventArgs e)
    {
        await LoadAsync();
        Refresher.IsRefreshing = false;
    }

    private async Task LoadAsync()
    {
        try
        {
            ItemsList.ItemsSource = await Backend.Client.GetMatches(Session.IsAdmin ? null : Session.UserId);
        }
        catch (Exception ex) { await Ui.Error(this, ex); }
    }

    private async void OnAddClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new MatchFormPage(null));

    private async void OnSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not MatchDto match) return;
        ItemsList.SelectedItem = null;
        await Navigation.PushAsync(new MatchDetailPage(match.MatchId));
    }
}
