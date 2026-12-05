using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Shapes;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace OpenBoard_Win;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
public partial class App : Application
{
    public static MainWindow? MainWindowInstance { get; internal set; }
    public static event Action? SearchRequested;
    public static event Action? NewTaskRequested;

    public static void RequestSearch() => SearchRequested?.Invoke();
    public static void RequestNewTask() => NewTaskRequested?.Invoke();

    private Window? _window;
    
    /// <summary>
    /// Initializes the singleton application object.  This is the first line of authored code
    /// executed, and as such is the logical equivalent of main() or WinMain().
    /// </summary>
    public App()
    {
        ApplyStartupApplicationTheme();
        InitializeComponent();
        UnhandledException += OnUnhandledException;
    }

    /// <summary>Must run before <see cref="InitializeComponent"/>; WinUI rejects <c>RequestedTheme</c> changes after that.</summary>
    private void ApplyStartupApplicationTheme()
    {
        var theme = Environment.GetEnvironmentVariable("OPENBOARD_APP_THEME");
        if (string.Equals(theme, "dark", StringComparison.OrdinalIgnoreCase))
        {
            RequestedTheme = ApplicationTheme.Dark;
            return;
        }

        if (string.Equals(theme, "light", StringComparison.OrdinalIgnoreCase))
        {
            RequestedTheme = ApplicationTheme.Light;
            return;
        }

        var pref = AppPreferences.AppAppearance;
        if (pref == WindowAppearance.Dark)
        {
            RequestedTheme = ApplicationTheme.Dark;
        }
        else if (pref == WindowAppearance.Light)
        {
            RequestedTheme = ApplicationTheme.Light;
        }
    }

    private void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        try
        {
            var log = global::System.IO.Path.Combine(global::System.IO.Path.GetTempPath(), "OpenBoard-win-crash.log");
            global::System.IO.File.AppendAllText(log, $"{DateTimeOffset.Now:u} {e.Exception}\n\n");
        }
        catch
        {
            // Best-effort logging only.
        }

        // Let markup and startup failures surface; swallow only after the window is up.
        var markup = e.Exception is Microsoft.UI.Xaml.Markup.XamlParseException;
        e.Handled = MainWindowInstance is not null && !markup;
    }

    /// <summary>
    /// Invoked when the application is launched.
    /// </summary>
    /// <param name="args">Details about the launch request and process.</param>
    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        var shell = new MainWindow();
        _window = shell;
        WindowAppearance.ApplyFromPreferences(shell);
        shell.Activate();
    }
}
