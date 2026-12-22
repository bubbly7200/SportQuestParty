namespace SportQuestParty.Mobile;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Light;   // keep the light design even when the phone is in dark mode
    }

    // Newer MAUI versions open the first window here (replaces the old MainPage = ...).
    protected override Window CreateWindow(IActivationState? activationState) => new Window(new AppShell());
}
