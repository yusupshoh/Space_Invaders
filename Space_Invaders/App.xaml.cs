namespace Space_Invaders;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // 1. Asosiy sahifani NavigationPage ichiga o'raymiz
        // Bu "SettingsPage" ga o'tish (PushAsync) imkonini beradi
        var navigationPage = new NavigationPage(new MainPage());

        
        NavigationPage.SetHasNavigationBar(navigationPage.CurrentPage, false);
        return new Window(navigationPage);
    }
}