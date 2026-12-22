using SportQuestParty.Mobile.Models;
using SportQuestParty.Mobile.Services;

namespace SportQuestParty.Mobile.Pages;

/// <summary>MODULE: Game Mode Management – everyone can view, admin can create / edit / delete.</summary>
public partial class GameModesPage : ContentPage
{
    public GameModesPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await Ui.EnsureLoggedIn()) return;
        AddButton.IsVisible = Session.IsAdmin;
        HintLabel.Text = Session.IsAdmin
            ? "Tap a mode to edit or delete it."
            : "The sports games you can play. Tap a mode for details.";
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
            var modes = await Backend.Client.GetGameModes();
            ItemsList.ItemsSource = modes.OrderByDescending(m => m.IsActive).ThenBy(m => m.ModeName).ToList();
        }
        catch (Exception ex) { await Ui.Error(this, ex); }
    }

    private async void OnAddClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new GameModeFormPage(null));

    private async void OnSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not GameModeDto mode) return;
        ItemsList.SelectedItem = null;

        if (Session.IsAdmin)
        {
            await Navigation.PushAsync(new GameModeFormPage(mode));
        }
        else
        {
            await DisplayAlert(mode.ModeName,
                $"{mode.Description}\n\nSport: {mode.SportType}\nPlayers: {mode.MinPlayers}–{mode.MaxPlayers}\n" +
                $"Goals to win: {mode.GoalsToWin}\nTime limit: {mode.DurationSec} s\nReward: {mode.RewardText}\nStatus: {mode.StatusText}",
                "OK");
        }
    }
}
