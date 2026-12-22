using SportQuestParty.Mobile.Models;
using SportQuestParty.Mobile.Services;

namespace SportQuestParty.Mobile.Pages;

/// <summary>MODULE: Room Management – Read (list) + open Create / Update / Delete.</summary>
public partial class RoomsPage : ContentPage
{
    public RoomsPage()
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
        try
        {
            var rooms = await Backend.Client.GetRooms();
            // public rooms + my own private rooms (admin sees all)
            ItemsList.ItemsSource = rooms.Where(r => !r.IsPrivate || r.HostUserId == Session.UserId || Session.IsAdmin).ToList();
        }
        catch (Exception ex) { await Ui.Error(this, ex); }
    }

    private async void OnAddClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new RoomFormPage(null));

    private async void OnJoinClicked(object? sender, EventArgs e) => await JoinByCode(this);

    private async void OnSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not RoomDto room) return;
        ItemsList.SelectedItem = null;

        bool canManage = room.HostUserId == Session.UserId || Session.IsAdmin;
        var options = canManage ? new[] { "Play", "Edit", "Delete" } : new[] { "Play" };
        var choice = await DisplayActionSheet($"{room.RoomName} ({room.RoomCode})", "Cancel", null, options);

        if (choice == "Play")
            await Navigation.PushAsync(new PlayPage(room.RoomCode));
        else if (choice == "Edit")
            await Navigation.PushAsync(new RoomFormPage(room));
        else if (choice == "Delete")
            await DeleteAsync(room);
    }

    private async Task DeleteAsync(RoomDto room)
    {
        if (!await DisplayAlert("Delete room?", $"Delete '{room.RoomName}'? Its match history is kept.", "Delete", "Cancel"))
            return;
        try
        {
            await Backend.Client.DeleteRoom(room.RoomId);
            await LoadAsync();
        }
        catch (Exception ex) { await Ui.Error(this, ex); }
    }

    /// <summary>Shared by Home and Rooms: ask for a 4-digit code and open the game.</summary>
    public static async Task JoinByCode(Page page)
    {
        var code = await page.DisplayPromptAsync("Join a room", "Enter the 4-digit room code",
            "Join", "Cancel", "4821", maxLength: 6, keyboard: Keyboard.Numeric);
        if (string.IsNullOrWhiteSpace(code)) return;
        try
        {
            var room = await Backend.Client.GetRoomByCode(code.Trim());
            if (room.Status == "Closed")
            {
                await Ui.Info(page, "Room closed", "This room is closed.");
                return;
            }
            await page.Navigation.PushAsync(new PlayPage(room.RoomCode));
        }
        catch (ApiException ex) when (ex.StatusCode == 404)
        {
            await Ui.Info(page, "Not found", "No room with that code.");
        }
        catch (Exception ex) { await Ui.Error(page, ex); }
    }
}
