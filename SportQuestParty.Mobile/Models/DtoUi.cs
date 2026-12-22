using SportQuestParty.Mobile.Services;

namespace SportQuestParty.Mobile.Models;

// MAUI-only helpers for showing DTOs on screen (colours need Microsoft.Maui.Graphics).
public partial class PlayerDto
{
    public Color AvatarColor => Ui.ToColor(Avatar?.BodyColor);
}
