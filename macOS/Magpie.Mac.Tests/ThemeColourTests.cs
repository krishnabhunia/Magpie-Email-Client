using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Magpie.Mac.ViewModels;

namespace Magpie.Mac.Tests;

// The same test class keeps AppServices and Avalonia windows serial with the existing headless fixtures.
public partial class HeadlessTests
{
    private static Color MacColour(string key, ThemeVariant theme)
    {
        Assert.True(Application.Current!.TryGetResource(key, theme, out var found), key + " is missing from App.axaml");
        return Assert.IsType<SolidColorBrush>(found).Color;
    }

    private static double Luminance(Color colour)
    {
        static double Part(byte value)
        {
            var v = value / 255.0;
            return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Part(colour.R) + 0.7152 * Part(colour.G) + 0.0722 * Part(colour.B);
    }

    private static double MacContrast(string words, string surface, ThemeVariant theme)
    {
        double a = Luminance(MacColour(words, theme)), b = Luminance(MacColour(surface, theme));
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    /// <summary>
    /// Design UX1 (28.0.0): the Mac's colours are written out in App.axaml, where the Windows check
    /// (theme-contrast in windows/build/xaml_check.py) cannot see them. Each pair of words and the surface they stand
    /// on must be easy to read in Light and in Dark: 7 for the main text, 4.5 for other words.
    /// </summary>
    [AvaloniaTheory]
    [InlineData("Magpie.Ink", "Magpie.Pane", 7)]
    [InlineData("Magpie.Ink", "Magpie.Sidebar", 7)]
    [InlineData("Magpie.Ink", "Magpie.TopBar", 7)]
    [InlineData("Magpie.Ink", "Magpie.AccentSoft", 7)]
    [InlineData("Magpie.Muted", "Magpie.Pane", 4.5)]
    [InlineData("Magpie.Muted", "Magpie.Sidebar", 4.5)]
    [InlineData("Magpie.Muted", "Magpie.TopBar", 4.5)]
    [InlineData("Magpie.Accent", "Magpie.Pane", 4.5)]
    [InlineData("Magpie.Accent", "Magpie.Sidebar", 4.5)]
    [InlineData("Magpie.Accent", "Magpie.TopBar", 4.5)]
    [InlineData("Magpie.Accent", "Magpie.AccentSoft", 4.5)]       // a link on a soft accent box
    [InlineData("Magpie.Error", "Magpie.Pane", 4.5)]
    [InlineData("Magpie.ToastText", "Magpie.Toast", 7)]
    [InlineData("Magpie.ToastLink", "Magpie.Toast", 4.5)]        // Undo, Send now, the group button, the cross
    [InlineData("Magpie.UpdateText", "Magpie.Update", 4.5)]      // "Update to vx.y.z"
    [InlineData("Magpie.UpdateText", "Magpie.Accent", 4.5)]      // the same button under the pointer
    public void Words_can_be_read_on_the_surface_they_stand_on(string words, string surface, double least)
    {
        foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
        {
            var ratio = MacContrast(words, surface, theme);
            Assert.True(ratio >= least, $"{theme}: {words} on {surface} has a contrast of {ratio:0.00}; the least is {least}");
        }
    }

    [AvaloniaFact]
    public void A_link_on_the_toast_does_not_take_the_link_colour_of_the_panes()
    {
        // The toast is dark in Light and light in Dark, so the panes' link colour cannot be read on it.
        foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            Assert.True(MacContrast("Magpie.Accent", "Magpie.Toast", theme) < 4.5, $"{theme}: if this ever passes, the toast no longer needs its own link colour");

        TestEngine.Ensure();
        var window = new MainWindow();
        window.Show();
        try
        {
            var vm = (MainViewModel)window.DataContext!;
            vm.ShowUndo(7, 10, "Rent", null);
            Dispatcher.UIThread.RunJobs();
            var links = window.GetVisualDescendants().OfType<Button>().Where(b => b.Classes.Contains("onToast")).ToList();
            Assert.NotEmpty(links);
            Assert.All(links, b => Assert.Contains("link", b.Classes));
            // The colour they really get: the toast's own link colour, not the panes' (the style must come after Button.link).
            var theme = window.ActualThemeVariant;
            Assert.All(links, b => Assert.Equal(MacColour("Magpie.ToastLink", theme), Assert.IsAssignableFrom<ISolidColorBrush>(b.Foreground).Color));
            Assert.All(links, b => Assert.NotEqual(MacColour("Magpie.Accent", theme), Assert.IsAssignableFrom<ISolidColorBrush>(b.Foreground).Color));
        }
        finally { window.Close(); }
    }
}
