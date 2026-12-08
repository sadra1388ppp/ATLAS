using System.IO;
using System.Windows;
using System.Windows.Media;

namespace ATLAS.Desktop.Services;

public static class ThemeService
{
    private static readonly string ThemeFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ATLAS",
        "settings",
        "theme.txt");

    public static IReadOnlyList<string> ThemeOptions { get; } =
    [
        "Executive",
        "Graphite",
        "Forest",
        "Midnight"
    ];

    public static string LoadThemeName()
    {
        try
        {
            if (File.Exists(ThemeFilePath))
            {
                var savedTheme = File.ReadAllText(ThemeFilePath).Trim();

                if (IsSupported(savedTheme))
                {
                    return savedTheme;
                }
            }
        }
        catch (IOException)
        {
            // Use the default theme when settings cannot be read.
        }
        catch (UnauthorizedAccessException)
        {
            // Use the default theme when settings cannot be read.
        }

        return "Executive";
    }

    public static bool IsSupported(string? themeName) =>
        !string.IsNullOrWhiteSpace(themeName) &&
        ThemeOptions.Contains(themeName, StringComparer.OrdinalIgnoreCase);

    public static void SaveThemeName(string themeName)
    {
        if (!IsSupported(themeName))
        {
            return;
        }

        try
        {
            var directory = Path.GetDirectoryName(ThemeFilePath)!;
            Directory.CreateDirectory(directory);
            File.WriteAllText(ThemeFilePath, themeName);
        }
        catch (IOException)
        {
            // The selected theme remains active for the current session.
        }
        catch (UnauthorizedAccessException)
        {
            // The selected theme remains active for the current session.
        }
    }

    public static void Apply(string themeName)
    {
        if (!IsSupported(themeName))
        {
            themeName = "Executive";
        }

        var palette = themeName switch
        {
            "Graphite" => new Dictionary<string, string>
            {
                ["CanvasBrush"] = "#EEF0F3",
                ["SurfaceBrush"] = "#FFFFFF",
                ["SidebarBrush"] = "#20252D",
                ["SidebarHoverBrush"] = "#323A46",
                ["SidebarSelectedBrush"] = "#3C4B5D",
                ["TextPrimaryBrush"] = "#252B34",
                ["TextSecondaryBrush"] = "#646E7A",
                ["TextMutedBrush"] = "#8D97A3",
                ["BorderBrush"] = "#DDE1E6",
                ["AccentBrush"] = "#426D9C",
                ["AccentHoverBrush"] = "#345D89",
                ["AccentSoftBrush"] = "#E8EEF6",
                ["PositiveBrush"] = "#26805B",
                ["PositiveSoftBrush"] = "#E8F3ED",
                ["WarningBrush"] = "#A8752B",
                ["WarningSoftBrush"] = "#F8F0E3",
                ["NegativeBrush"] = "#B65353",
                ["NegativeSoftBrush"] = "#F8ECEC"
            },
            "Forest" => new Dictionary<string, string>
            {
                ["CanvasBrush"] = "#F1F4F0",
                ["SurfaceBrush"] = "#FFFFFF",
                ["SidebarBrush"] = "#192D28",
                ["SidebarHoverBrush"] = "#29443B",
                ["SidebarSelectedBrush"] = "#315F4D",
                ["TextPrimaryBrush"] = "#1E2D27",
                ["TextSecondaryBrush"] = "#66776E",
                ["TextMutedBrush"] = "#91A097",
                ["BorderBrush"] = "#DFE7E1",
                ["AccentBrush"] = "#3E8065",
                ["AccentHoverBrush"] = "#306E55",
                ["AccentSoftBrush"] = "#E8F2EC",
                ["PositiveBrush"] = "#2D825B",
                ["PositiveSoftBrush"] = "#E8F3EC",
                ["WarningBrush"] = "#A8752B",
                ["WarningSoftBrush"] = "#F8F0E3",
                ["NegativeBrush"] = "#B65353",
                ["NegativeSoftBrush"] = "#F8ECEC"
            },
            "Midnight" => new Dictionary<string, string>
            {
                ["CanvasBrush"] = "#101820",
                ["SurfaceBrush"] = "#18232E",
                ["SidebarBrush"] = "#0B1118",
                ["SidebarHoverBrush"] = "#1C2A37",
                ["SidebarSelectedBrush"] = "#243D50",
                ["TextPrimaryBrush"] = "#E6EDF3",
                ["TextSecondaryBrush"] = "#A5B4C3",
                ["TextMutedBrush"] = "#8192A2",
                ["BorderBrush"] = "#2A3A49",
                ["AccentBrush"] = "#54B6A1",
                ["AccentHoverBrush"] = "#3FA18D",
                ["AccentSoftBrush"] = "#1D3A37",
                ["PositiveBrush"] = "#62C99B",
                ["PositiveSoftBrush"] = "#1D382F",
                ["WarningBrush"] = "#E2B66A",
                ["WarningSoftBrush"] = "#3B3020",
                ["NegativeBrush"] = "#E07E7E",
                ["NegativeSoftBrush"] = "#3A2528"
            },
            _ => new Dictionary<string, string>
            {
                ["CanvasBrush"] = "#F2F5F8",
                ["SurfaceBrush"] = "#FFFFFF",
                ["SidebarBrush"] = "#15263A",
                ["SidebarHoverBrush"] = "#213B54",
                ["SidebarSelectedBrush"] = "#234B66",
                ["TextPrimaryBrush"] = "#182A3A",
                ["TextSecondaryBrush"] = "#65788A",
                ["TextMutedBrush"] = "#92A1AF",
                ["BorderBrush"] = "#E1E7EC",
                ["AccentBrush"] = "#247D72",
                ["AccentHoverBrush"] = "#1B6C62",
                ["AccentSoftBrush"] = "#E4F2EF",
                ["PositiveBrush"] = "#22845F",
                ["PositiveSoftBrush"] = "#E9F5EF",
                ["WarningBrush"] = "#AA762A",
                ["WarningSoftBrush"] = "#FBF3E5",
                ["NegativeBrush"] = "#B65353",
                ["NegativeSoftBrush"] = "#F9ECEC"
            }
        };

        if (Application.Current is null)
        {
            return;
        }

        foreach (var (resourceKey, colorValue) in palette)
        {
            var color = (Color)ColorConverter.ConvertFromString(colorValue)!;
            Application.Current.Resources[resourceKey] = new SolidColorBrush(color);
        }
    }
}
