using SportQuestParty.Mobile.Models;
using SportQuestParty.Mobile.Services;

namespace SportQuestParty.Mobile.Pages;

/// <summary>MODULE: Game Mode Management – Create (mode == null) or Update / Delete.</summary>
public partial class GameModeFormPage : ContentPage
{
    private readonly GameModeDto? _mode;

    public GameModeFormPage(GameModeDto? mode)
    {
        InitializeComponent();
        _mode = mode;
        var m = mode ?? new GameModeDto();

        NameEntry.Text = m.ModeName;
        SportPicker.SelectedItem = m.SportType;
        if (SportPicker.SelectedIndex < 0) SportPicker.SelectedIndex = 0;
        DescEditor.Text = m.Description;
        MinEntry.Text = m.MinPlayers.ToString();
        MaxEntry.Text = m.MaxPlayers.ToString();
        GoalsEntry.Text = m.GoalsToWin.ToString();
        DurationEntry.Text = m.DurationSec.ToString();
        XpEntry.Text = m.WinXP.ToString();
        CoinsEntry.Text = m.WinCoins.ToString();
        ActiveSwitch.IsToggled = m.IsActive;

        if (mode != null)
        {
            Title = "Edit game mode";
            HeaderLabel.Text = "Edit game mode";
            SaveButton.Text = "Save changes";
            DeleteButton.IsVisible = true;
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;
        var dto = new GameModeDto
        {
            GameModeId = _mode?.GameModeId ?? 0,
            ModeName = NameEntry.Text?.Trim() ?? "",
            SportType = SportPicker.SelectedItem as string ?? "Football",
            Description = DescEditor.Text?.Trim(),
            MinPlayers = Ui.ParseInt(MinEntry.Text, -1),
            MaxPlayers = Ui.ParseInt(MaxEntry.Text, -1),
            GoalsToWin = Ui.ParseInt(GoalsEntry.Text, -1),
            DurationSec = Ui.ParseInt(DurationEntry.Text, -1),
            WinXP = Ui.ParseInt(XpEntry.Text, -1),
            WinCoins = Ui.ParseInt(CoinsEntry.Text, -1),
            ThumbnailUrl = _mode?.ThumbnailUrl,
            IsActive = ActiveSwitch.IsToggled
        };

        string? error = null;
        if (dto.ModeName.Length == 0) error = "Mode name is required.";
        else if (dto.MinPlayers is < 1 or > 10) error = "Min players must be 1–10.";
        else if (dto.MaxPlayers is < 2 or > 10) error = "Max players must be 2–10.";
        else if (dto.MinPlayers > dto.MaxPlayers) error = "Min players can't be more than max players.";
        else if (dto.GoalsToWin is < 1 or > 20) error = "Goals to win must be 1–20.";
        else if (dto.DurationSec is < 30 or > 3600) error = "Time limit must be 30–3600 seconds.";
        else if (dto.WinXP is < 0 or > 5000 || dto.WinCoins is < 0 or > 5000) error = "XP and coins must be 0–5000.";
        if (error != null) { ShowError(error); return; }

        SaveButton.IsEnabled = false;
        try
        {
            if (_mode == null) await Backend.Client.CreateGameMode(dto);
            else await Backend.Client.UpdateGameMode(dto);
            await Navigation.PopAsync();
        }
        catch (Exception ex) { ShowError(ex.Message); }
        finally { SaveButton.IsEnabled = true; }
    }

    private async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (_mode == null) return;
        if (!await DisplayAlert("Delete game mode?", $"Delete '{_mode.ModeName}'?", "Delete", "Cancel")) return;
        try
        {
            await Backend.Client.DeleteGameMode(_mode.GameModeId);
            await Navigation.PopAsync();
        }
        catch (Exception ex) { ShowError(ex.Message); }   // e.g. "Mode has rooms or matches. Deactivate it instead."
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }
}
