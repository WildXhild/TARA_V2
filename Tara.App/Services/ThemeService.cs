using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Tara.App.Data;

namespace Tara.App.Services
{
    public static class ThemeService
    {
        public sealed class ThemeChangedEventArgs : EventArgs
        {
            public System.Windows.Media.Color Primary { get; }
            public System.Windows.Media.Color Accent { get; }
            public System.Windows.Media.Color Light { get; }
            public System.Windows.Media.Color Muted { get; }
            public System.Windows.Media.Color Dark { get; }

            public ThemeChangedEventArgs(System.Windows.Media.Color primary, System.Windows.Media.Color accent, System.Windows.Media.Color light, System.Windows.Media.Color muted, System.Windows.Media.Color dark)
            {
                Primary = primary;
                Accent = accent;
                Light = light;
                Muted = muted;
                Dark = dark;
            }
        }

        public static event EventHandler<ThemeChangedEventArgs>? ThemeChanged;

        // Default creator palette (from provided image)
        private static readonly string[] CreatorPalette = new[]
        {
            "#224560", // deep blue
            "#F0F5F7",
            "#7B7E7F",
            "#A5B6C1",
            "#607684",
            "#BCBCBC",
            "#849CB4",
            "#764DF6", // purple accent
            "#5140CC",
            "#1D44B8"  // bright blue
        };

        public static void ApplyTheme(string dbPath)
        {
            try
            {
                var settings = new SettingsService(dbPath);
                var bc = settings.Get("BrandColors");
                string? primary = null;
                string? accent = null;
                if (!string.IsNullOrEmpty(bc))
                {
                    var parts = bc.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToArray();
                    if (parts.Length > 0) primary = parts[0];
                    if (parts.Length > 1) accent = parts[1];
                }

                if (string.IsNullOrEmpty(primary)) primary = CreatorPalette[0];
                if (string.IsNullOrEmpty(accent)) accent = CreatorPalette[7];

                // parse colors robustly
                if (!TryParseColor(primary, out var primaryColor))
                    primaryColor = (Color)ColorConverter.ConvertFromString(CreatorPalette[0]);
                if (!TryParseColor(accent, out var accentColor))
                    accentColor = (Color)ColorConverter.ConvertFromString(CreatorPalette[7]);
                TryParseColor(CreatorPalette[1], out var lightColor);
                TryParseColor(CreatorPalette[2], out var mutedColor);
                TryParseColor(CreatorPalette[9], out var darkColor);

                void ApplyToResources()
                {
                    if (Application.Current == null) return;

                    void UpsertBrush(string key, Color color)
                    {
                        if (Application.Current.Resources[key] is SolidColorBrush existing)
                        {
                            existing.Color = color;
                        }
                        else
                        {
                            Application.Current.Resources[key] = new SolidColorBrush(color);
                        }
                    }

                    UpsertBrush("BrandPrimaryBrush", primaryColor);
                    UpsertBrush("BrandAccentBrush", accentColor);
                    UpsertBrush("BrandLightBrush", lightColor);
                    UpsertBrush("BrandMutedBrush", mutedColor);
                    UpsertBrush("BrandDarkBrush", darkColor);
                    // create a darker header brush (mix with black) so header is very dark
                    try
                    {
                        var headerColor = System.Windows.Media.Color.FromRgb((byte)(darkColor.R / 6), (byte)(darkColor.G / 6), (byte)(darkColor.B / 6));
                        UpsertBrush("HeaderDarkBrush", headerColor);
                    }
                    catch { }
                }

                if (Application.Current?.Dispatcher != null && !Application.Current.Dispatcher.CheckAccess())
                {
                    Application.Current.Dispatcher.Invoke(ApplyToResources);
                }
                else
                {
                    ApplyToResources();
                }

                // Raise ThemeChanged with the parsed colors so consumers (view-models) can react
                try
                {
                    var args = new ThemeChangedEventArgs(primaryColor, accentColor, lightColor, mutedColor, darkColor);
                    ThemeChanged?.Invoke(null, args);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"ThemeService.ThemeChanged invoke failed: {ex}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ThemeService.ApplyTheme error: {ex}");
            }
        }

        private static bool TryParseColor(string? hex, out Color color)
        {
            color = default;
            try
            {
                if (string.IsNullOrWhiteSpace(hex)) return false;
                var input = hex.Trim();
                if (!input.StartsWith("#")) input = "#" + input;
                var obj = ColorConverter.ConvertFromString(input);
                if (obj is Color c)
                {
                    color = c;
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"TryParseColor failed for '{hex}': {ex.Message}");
            }

            return false;
        }
    }
}
