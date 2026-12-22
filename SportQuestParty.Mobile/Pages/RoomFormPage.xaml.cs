using SportQuestParty.Mobile.Models;
using SportQuestParty.Mobile.Services;

namespace SportQuestParty.Mobile.Pages;

/// <summary>MODULE: Room Management – Create (room == null) or Update / Delete (room given).</summary>
public partial class RoomFormPage : ContentPage
{
    private readonly RoomDto? _room;
    private List<GameModeDto> _modes = new();

    public RoomFormPage(RoomDto? room)
    {
        InitializeComponent();
        _room = room;

        if (room == null)
        {
            Title = "New room";
            NameEntry.Text = $"{Session.CurrentUser?.Username}'s Room";
        }
        else
        {
            Title = "Edit room";
            HeaderLabel.Text = "Edit room";
            CodeLabel.Text = $"Room code {room.RoomCode}";
            CodeLabel.IsVisible = true;
            NameEntry.Text = room.RoomName;
            MaxStepper.Value = room.MaxPlayers;
            PrivateSwitch.IsToggled = room.IsPrivate;
            StatusBox.IsVisible = true;
            StatusPicker.SelectedItem = room.Status;
            SaveButton.Text = "Save changes";
            DeleteButton.IsVisible = true;
        }
        MaxLabel.Text = ((int)MaxStepper.Value).ToString();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_modes.Count > 0) return;
        try
        {
            _modes = (await Backend.Client.GetGameModes())
                .Where(m => m.IsActive || m.GameModeId == _room?.GameModeId).ToList();
            ModePicker.ItemsSource = _modes;
            ModePicker.SelectedIndex = _room == null ? (_modes.Count > 0 ? 0 : -1)
                                                     : _modes.FindIndex(m => m.GameModeId == _room.GameModeId);
        }
        catch (Exception ex) { await Ui.Error(this, ex); }
    }

    private void OnMaxChanged(object? sender, ValueChangedEventArgs e) =>
        MaxLabel.Text = ((int)e.NewValue).ToString();

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;
        var name = NameEntry.Text?.Trim() ?? "";
        if (name.Length == 0) { ShowError("Room name is required."); return; }
        if (ModePicker.SelectedItem is not GameModeDto mode) { ShowError("Choose a game mode."); return; }

        var req = new RoomRequest
        {
            HostUserId = _room?.HostUserId ?? Session.UserId,
            GameModeId = mode.GameModeId,
            RoomName = name,
            MaxPlayers = (int)MaxStepper.Value,
            IsPrivate = PrivateSwitch.IsToggled,
            Status = _room == null ? null : StatusPicker.SelectedItem as string
        };

        SaveButton.IsEnabled = false;
        try
        {
            if (_room == null)
            {
                var created = await Backend.Client.CreateRoom(req);
                var play = await DisplayAlert("Room created",
                    $"Your room code is {created.RoomCode}.\nShare it with a friend so they can join.", "Play now", "Later");
                if (play)
                {
                    Navigation.InsertPageBefore(new PlayPage(created.RoomCode), this);
                    await Navigation.PopAsync();
                }
                else await Navigation.PopAsync();
            }
            else
            {
                await Backend.Client.UpdateRoom(_room.RoomId, req);
                await Navigation.PopAsync();
            }
        }
        catch (Exception ex) { ShowError(ex.Message); }
        finally { SaveButton.IsEnabled = true; }
    }

    private async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (_room == null) return;
        if (!await DisplayAlert("Delete room?", $"Delete '{_room.RoomName}'?", "Delete", "Cancel")) return;
        try
        {
            await Backend.Client.DeleteRoom(_room.RoomId);
            await Navigation.PopAsync();
        }
        catch (Exception ex) { ShowError(ex.Message); }
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }
}
