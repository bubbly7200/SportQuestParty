using SportQuestParty.Mobile.Models;
using SportQuestParty.Mobile.Services;

namespace SportQuestParty.Mobile.Pages;

/// <summary>MODULE: Match History – Read one match (+ admin Update / Delete).</summary>
public partial class MatchDetailPage : ContentPage
{
    private readonly int _matchId;
    private MatchDto? _match;

    public MatchDetailPage(int matchId)
    {
        InitializeComponent();
        _matchId = matchId;
        AdminBox.IsVisible = Session.IsAdmin;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            _match = await Backend.Client.GetMatch(_matchId);
            var m = _match;
            Title = $"Match #{m.MatchId}";
            TitleLabel.Text = $"Match #{m.MatchId}";
            InfoLabel.Text = $"{m.Mode} · {m.DateText} · {m.Status}";
            RedLabel.Text = m.RedName;
            BlueLabel.Text = m.BlueName;
            ScoreLabel.Text = m.ScoreText;
            WinnerLabel.Text = m.Winner == "Draw" ? "Draw" : $"Winner · {m.Winner}";
            BindableLayout.SetItemsSource(PlayersList, m.Players);
        }
        catch (ApiException ex) when (ex.StatusCode == 404)
        {
            await Navigation.PopAsync();   // deleted elsewhere
        }
        catch (Exception ex) { await Ui.Error(this, ex); }
    }

    private async void OnEditClicked(object? sender, EventArgs e)
    {
        if (_match != null) await Navigation.PushAsync(new MatchFormPage(_match));
    }

    private async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (_match == null) return;
        if (!await DisplayAlert("Delete match?", $"Delete match #{_match.MatchId}? Players keep the XP they already earned.", "Delete", "Cancel"))
            return;
        try
        {
            await Backend.Client.DeleteMatch(_match.MatchId);
            await Navigation.PopAsync();
        }
        catch (Exception ex) { await Ui.Error(this, ex); }
    }
}
