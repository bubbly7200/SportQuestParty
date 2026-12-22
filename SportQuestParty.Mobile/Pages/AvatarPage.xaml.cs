using SportQuestParty.Mobile.Models;
using SportQuestParty.Mobile.Services;

namespace SportQuestParty.Mobile.Pages;

/// <summary>Player Management sub-module: edit my avatar (same data as the website).</summary>
public partial class AvatarPage : ContentPage
{
    public AvatarPage()
    {
        InitializeComponent();
        ColorPicker.ItemsSource = AvatarDto.Colors.Select(c => c.Name).ToList();
        HatPicker.ItemsSource = AvatarDto.Hats;
        FacePicker.ItemsSource = AvatarDto.Faces;
        EmotePicker.ItemsSource = AvatarDto.Emotes;

        var a = Session.CurrentUser?.Avatar ?? new AvatarDto();
        var colorIndex = Array.FindIndex(AvatarDto.Colors, c => c.Hex.Equals(a.BodyColor, StringComparison.OrdinalIgnoreCase));
        ColorPicker.SelectedIndex = colorIndex >= 0 ? colorIndex : 0;
        HatPicker.SelectedIndex = Math.Max(0, Array.IndexOf(AvatarDto.Hats, a.HatStyle));
        FacePicker.SelectedIndex = Math.Max(0, Array.IndexOf(AvatarDto.Faces, a.FaceStyle));
        EmotePicker.SelectedIndex = Math.Max(0, Array.IndexOf(AvatarDto.Emotes, a.Emote));
        UpdatePreview();
    }

    private void OnChanged(object? sender, EventArgs e) => UpdatePreview();

    private AvatarDto Current() => new()
    {
        BodyColor = AvatarDto.Colors[Math.Max(0, ColorPicker.SelectedIndex)].Hex,
        HatStyle = AvatarDto.Hats[Math.Max(0, HatPicker.SelectedIndex)],
        FaceStyle = AvatarDto.Faces[Math.Max(0, FacePicker.SelectedIndex)],
        Emote = AvatarDto.Emotes[Math.Max(0, EmotePicker.SelectedIndex)]
    };

    private void UpdatePreview()
    {
        if (PreviewCircle == null) return;   // called while the page is still being built
        var a = Current();
        PreviewCircle.BackgroundColor = Ui.ToColor(a.BodyColor);
        PreviewFace.Text = AvatarDto.Face(a.FaceStyle);
        PreviewHat.Text = AvatarDto.Hat(a.HatStyle);
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        SaveButton.IsEnabled = false;
        try
        {
            var avatar = Current();
            await Backend.Client.UpdateAvatar(Session.UserId, avatar);
            if (Session.CurrentUser != null) Session.CurrentUser.Avatar = avatar;
            await Ui.Info(this, "Saved", "Your avatar has been updated.");
            await Navigation.PopAsync();
        }
        catch (Exception ex) { await Ui.Error(this, ex); }
        finally { SaveButton.IsEnabled = true; }
    }
}
