using FastSnip.App.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace FastSnip.App.Pages;

public sealed partial class AboutPage : Page
{
    public AboutPage()
    {
        InitializeComponent();
        NavigationCacheMode = Microsoft.UI.Xaml.Navigation.NavigationCacheMode.Required;
        Version.Text = $"Version {AppVersion()}";
    }

    /// The installed package's version (what Windows shows), or the build's when not packaged.
    public static string AppVersion()
    {
        try
        {
            var v = Windows.ApplicationModel.Package.Current.Id.Version;
            return $"{v.Major}.{v.Minor}.{v.Build}";
        }
        catch
        {
            var v = typeof(AboutPage).Assembly.GetName().Version;
            return $"{v?.Major}.{v?.Minor}.{v?.Build} (development)";
        }
    }

    private Updater.Release? _release;

    private async void Update_Click(object sender, RoutedEventArgs e)
    {
        UpdateBtn.IsEnabled = false;
        try
        {
            if (_release == null)
            {
                UpdateText.Text = "Checking...";
                _release = await Updater.CheckAsync();
                UpdateText.Text = _release == null ? "You're up to date." : $"Version {_release.Version.ToString(3)} is available.";
                if (_release != null) UpdateBtn.Content = "Install update";
            }
            else
            {
                UpdateText.Text = "Downloading...";
                await Updater.InstallAsync(_release);
                UpdateText.Text = "Installing. FastSnip will restart.";
            }
        }
        catch (Exception ex)
        {
            UpdateText.Text = $"Update failed: {ex.Message}";
        }
        UpdateBtn.IsEnabled = true;
    }

    private async void OpenShots_Click(object sender, RoutedEventArgs e)
    {
        var dir = Captures.ScreenshotsDir(App.Settings);
        Directory.CreateDirectory(dir);
        await Windows.System.Launcher.LaunchFolderPathAsync(dir);
    }

    private async void OpenConfig_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(Config.Dir);
        await Windows.System.Launcher.LaunchFolderPathAsync(Config.RealDir);
    }

    private void Setup_Click(object sender, RoutedEventArgs e) => App.Window?.Show("setup");

    private void Quit_Click(object sender, RoutedEventArgs e)
    {
        // The core stops itself and its listener, and closes this window too.
        Core.Run("--quit");
        App.Window?.Close();
    }
}
