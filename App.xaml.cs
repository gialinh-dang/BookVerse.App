using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using BookVerse.App.Services;
using BookVerse.App.ViewModels;
using BookVerse.App.Views;

namespace BookVerse.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Svenska format för datum och priser i hela appen (t.ex. 2024-05-01 och 199,00 kr).
        var culture = new CultureInfo("sv-SE");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));

        // Sista skyddsnätet: ett oväntat fel visas som meddelande i stället för att appen stängs.
        DispatcherUnhandledException += (_, args) =>
        {
            DialogService.ShowError(args.Exception);
            args.Handled = true;
        };

        var mainViewModel = new MainViewModel();
        var window = new Views.MainWindow { DataContext = mainViewModel };
        window.Show();

        // Ladda översikten asynkront när fönstret visas (UI-tråden blockeras inte).
        _ = mainViewModel.InitializeAsync();
    }
}
