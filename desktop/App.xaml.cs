using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace Gdm.Native;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        if (e.Args.SequenceEqual(new[] { "--check-connection" }))
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            int code = 0;
            try
            {
                using var service = new LocalService();
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(40));
                await service.Connect(timeout.Token);
            }
            catch (Exception) { code = 1; }
            Shutdown(code);
            return;
        }
        Palette();
        SystemEvents.UserPreferenceChanged += PreferencesChanged;
        base.OnStartup(e);
        new MainWindow().Show();
    }
    protected override void OnExit(ExitEventArgs e)
    {
        SystemEvents.UserPreferenceChanged -= PreferencesChanged;
        base.OnExit(e);
    }
    void PreferencesChanged(object sender, UserPreferenceChangedEventArgs e) => Dispatcher.BeginInvoke(Palette);
    public bool? DarkOverride { get; private set; }
    public void SelectTheme(bool? dark)
    {
        DarkOverride = dark;
#pragma warning disable WPF0001 // The .NET 10 preview uses the built-in Fluent theme for all standard controls.
        ThemeMode = dark switch { true => ThemeMode.Dark, false => ThemeMode.Light, _ => ThemeMode.System };
#pragma warning restore WPF0001
        Palette();
    }
    void Palette()
    {
        bool dark = DarkOverride ?? Equals(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1), 0);
        void Set(string key, string light, string night, Brush contrast) => Resources[key] = SystemParameters.HighContrast ? contrast : new SolidColorBrush((Color)ColorConverter.ConvertFromString(dark ? night : light));
        // Dark values are measured from linear.app; the light palette preserves their hierarchy.
        Set("Desk", "#F6F7F8", "#0F1011", SystemColors.WindowBrush);
        Set("Paper", "#FFFFFF", "#08090A", SystemColors.WindowBrush);
        Set("HoverSurface", "#EBECF0", "#1B1C20", SystemColors.ControlBrush);
        Set("ActiveSurface", "#E3E4EB", "#23252A", SystemColors.ControlBrush);
        Set("Ink", "#17181C", "#F7F8F8", SystemColors.WindowTextBrush);
        Set("Sub", "#585D68", "#8A8F98", SystemColors.WindowTextBrush);
        Set("Line", "#DCDEE4", "#23252A", SystemColors.ActiveBorderBrush);
        Set("Accent", "#4F59AE", "#8994F6", SystemColors.HighlightBrush);
        Set("PrimaryFill", "#24252A", "#E5E5E6", SystemColors.HighlightBrush);
        Set("PrimaryText", "#FFFFFF", "#08090A", SystemColors.HighlightTextBrush);
        Set("Error", "#A12D36", "#FFB8BF", SystemColors.WindowTextBrush);
    }
}
