using SportQuestParty.Mobile.Models;
using SportQuestParty.Mobile.Services;

namespace SportQuestParty.Mobile.Pages;

/// <summary>MODULE: Match History – Create (match == null) or Update an existing match (admin).</summary>
public partial class MatchFormPage : ContentPage
{
    private readonly MatchDto? _match;
    private bool _loaded;

    public MatchFormPage(MatchDto? match)
    {
        InitializeComponent();
        _match = match;
        StatusPicker.SelectedItem = match?.Status ?? "Finished";
        if (match != null)
        {
            Title = $"Edit match #{match.MatchId}";
            HeaderLabel.Text = $"Edit match #{match.MatchId}";
            RedScoreEntry.Text = match.TeamAScore.ToString();
            BlueScoreEntry.Text = match.TeamBScore.ToString();
            SaveButton.Text = "Save changes";
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_loaded) return;
        try
        {
            var modes = await Backend.Client.GetGameModes();
            var players = (await Backend.Client.GetPlayers()).OrderBy(p => p.Username).ToList();
            ModePicker.ItemsSource = modes;
            RedPicker.ItemsSource = players;
            BluePicker.ItemsSource = players;

            if (_match != null)
            {
                ModePicker.SelectedIndex = modes.FindIndex(m => m.GameModeId == _match.GameModeId);
                RedPicker.SelectedIndex = players.FindIndex(p => p.UserId == _match.Red?.UserId);
                BluePicker.SelectedIndex = players.FindIndex(p => p.UserId == _match.Blue?.UserId);
            }
            else if (modes.Count > 0) ModePicker.SelectedIndex = 0;
            _loaded = true;
        }
        catch (Exception ex) { await Ui.Error(this, ex); }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;
        var mode = ModePicker.SelectedItem as GameModeDto;
        var red = RedPicker.SelectedItem as PlayerDto;
        var blue = BluePicker.SelectedItem as PlayerDto;
        if (mode == null) { ShowError("Choose a game mode."); return; }
        if (red == null) { ShowError("Choose the red player."); return; }
        if (blue == null) { ShowError("Choose the blue player."); return; }
        if (red.UserId == blue.UserId) { ShowError("Red and blue must be different players."); return; }

        int a = Ui.ParseInt(RedScoreEntry.Text, -1), b = Ui.ParseInt(BlueScoreEntry.Text, -1);
        if (a is < 0 or > 99 || b is < 0 or > 99) { ShowError("Scores must be 0–99."); return; }

        var req = new MatchRequest
        {
            GameModeId = mode.GameModeId,
            RoomId = _match?.RoomId,
            PlayerAId = red.UserId,
            PlayerBId = blue.UserId,
            TeamAScore = a,
            TeamBScore = b,
            Status = StatusPicker.SelectedItem as string ?? "Finished"
        };

        SaveButton.IsEnabled = false;
        try
        {
            if (_match == null) await Backend.Client.CreateMatch(req);
            else await Backend.Client.UpdateMatch(_match.MatchId, req);
            await Navigation.PopAsync();
        }
        catch (Exception ex) { ShowError(ex.Message); }
        finally { SaveButton.IsEnabled = true; }
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }
}
