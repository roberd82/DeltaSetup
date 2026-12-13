using Avalonia;
using Avalonia.Media;
using Avalonia.Threading;

namespace DeltaSetup.Gui;

// Feeds the operating system's accent color into the theme resources.
public static class SystemAccent
{
    public static void Attach(Application app)
    {
        var settings = app.PlatformSettings;

        if (settings == null)
        {
            return;
        }

        Apply(app, settings.GetColorValues().AccentColor1);

        // The user can change the accent while the installer is open.
        settings.ColorValuesChanged += (sender, values) =>
            Dispatcher.UIThread.Post(() => Apply(app, values.AccentColor1));
    }

    private static void Apply(Application app, Color accent)
    {
        var onAccent = IsLight(accent) ? Colors.Black : Colors.White;

        // Our own keys (see ClassicStyles.axaml)
        app.Resources["ClassicAccent"] = new SolidColorBrush(accent);
        app.Resources["ClassicAccentText"] = new SolidColorBrush(onAccent);
        app.Resources["ClassicAccentHover"] = new SolidColorBrush(accent, 0.12);
        app.Resources["ClassicAccentPressed"] = new SolidColorBrush(accent, 0.28);

        // Simple's accent brushes (text selection and the controls we don't restyle).
        // They have to be replaced as brushes, because the theme's brushes keep
        // their own reference to its fixed colors.
        app.Resources["HighlightBrush"] = new SolidColorBrush(accent);
        app.Resources["HighlightForegroundBrush"] = new SolidColorBrush(onAccent);
        app.Resources["ThemeAccentBrush"] = new SolidColorBrush(accent, 0.8);
        app.Resources["ThemeAccentBrush2"] = new SolidColorBrush(accent, 0.6);
        app.Resources["ThemeAccentBrush3"] = new SolidColorBrush(accent, 0.4);
        app.Resources["ThemeAccentBrush4"] = new SolidColorBrush(accent, 0.2);
    }

    // Perceived brightness; on light accents (yellow, say) black text reads better.
    private static bool IsLight(Color color)
    {
        var luma = (0.299 * color.R + 0.587 * color.G + 0.114 * color.B) / 255.0;
        return luma > 0.6;
    }
}