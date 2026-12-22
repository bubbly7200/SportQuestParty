namespace SportQuestParty.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                // Same font and icon set as the website
                fonts.AddFont("Jakarta-Regular.ttf", "Jakarta");
                fonts.AddFont("Jakarta-SemiBold.ttf", "JakartaSemi");
                fonts.AddFont("Jakarta-Bold.ttf", "JakartaBold");
                fonts.AddFont("bootstrap-icons.ttf", "Icons");
            });
        return builder.Build();
    }
}
