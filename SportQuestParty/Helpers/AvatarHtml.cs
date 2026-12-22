using System.Net;
using Microsoft.AspNetCore.Html;
using SportQuestParty.Models;

namespace SportQuestParty.Helpers
{
    /// <summary>Draws a player's round avatar (colour + face + hat) as HTML.</summary>
    public static class AvatarHtml
    {
        public static IHtmlContent Render(Avatar? a, int size = 40)
        {
            var color = WebUtility.HtmlEncode(a?.BodyColor ?? "#7F77DD");
            var face = Avatar.FaceEmoji(a?.FaceStyle);
            var hat = Avatar.HatEmoji(a?.HatStyle);
            var hatHtml = string.IsNullOrEmpty(hat) ? "" :
                $"<span class=\"sq-hat\" style=\"font-size:{size * 0.5}px\">{hat}</span>";
            return new HtmlString(
                $"<span class=\"sq-avatar\" style=\"width:{size}px;height:{size}px;background:{color};font-size:{size * 0.5}px\">" +
                $"{hatHtml}<span>{face}</span></span>");
        }
    }
}
