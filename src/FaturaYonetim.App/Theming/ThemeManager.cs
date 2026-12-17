using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using MaterialDesignThemes.Wpf;

namespace FaturaYonetim.App.Theming;

public static class ThemeManager
{
    private static readonly TimeSpan Transition = TimeSpan.FromMilliseconds(200);
    private static readonly Dictionary<string, SolidColorBrush> LiveBrushes = new();

    private static readonly ThemeSwatch Light = new(
        Brand: Color.FromRgb(0x1A, 0x5A, 0x68),
        BrandStrong: Color.FromRgb(0x13, 0x46, 0x50),
        BrandSoft: Color.FromRgb(0xE3, 0xEE, 0xF0),
        OnBrand: Colors.White,
        Background: Color.FromRgb(0xF6, 0xF5, 0xF2),
        Sidebar: Color.FromRgb(0xEE, 0xED, 0xE8),
        Surface: Colors.White,
        Hover: Color.FromRgb(0xE4, 0xE2, 0xDB),
        Border: Color.FromRgb(0xD4, 0xD0, 0xC8),
        MutedText: Color.FromRgb(0x7A, 0x75, 0x6C),
        SecondaryText: Color.FromRgb(0x53, 0x4F, 0x49),
        PrimaryText: Color.FromRgb(0x1C, 0x19, 0x16));

    private static readonly ThemeSwatch Dark = new(
        Brand: Color.FromRgb(0x4F, 0xA3, 0xB0),
        BrandStrong: Color.FromRgb(0x3A, 0x86, 0x92),
        BrandSoft: Color.FromRgb(0x1A, 0x33, 0x3A),
        OnBrand: Color.FromRgb(0x0E, 0x1A, 0x1C),
        Background: Color.FromRgb(0x16, 0x18, 0x1D),
        Sidebar: Color.FromRgb(0x12, 0x14, 0x1A),
        Surface: Color.FromRgb(0x1E, 0x21, 0x28),
        Hover: Color.FromRgb(0x26, 0x2A, 0x33),
        Border: Color.FromRgb(0x32, 0x36, 0x3F),
        MutedText: Color.FromRgb(0x8B, 0x91, 0x9C),
        SecondaryText: Color.FromRgb(0xC4, 0xC8, 0xD0),
        PrimaryText: Color.FromRgb(0xEC, 0xEE, 0xF1));

    public static void Apply(bool isDark, bool animate = true)
    {
        var swatch = isDark ? Dark : Light;
        var duration = animate ? Transition : TimeSpan.Zero;

        Set(swatch.Brand, duration, "BrandBrush");
        Set(swatch.BrandStrong, duration, "BrandStrongBrush");
        Set(swatch.BrandSoft, duration, "BrandSoftBrush", "SidebarActiveBackgroundBrush");
        Set(swatch.OnBrand, duration, "OnBrandBrush");
        Set(swatch.Background, duration, "AppBackgroundBrush");
        Set(swatch.Sidebar, duration, "AppSidebarBrush", "SidebarBackgroundBrush");
        Set(swatch.Surface, duration, "AppSurfaceBrush");
        Set(swatch.Hover, duration, "AppHoverBrush", "SidebarHoverBrush");
        Set(swatch.Border, duration, "AppBorderBrush");
        Set(swatch.MutedText, duration, "AppMutedTextBrush");
        Set(swatch.SecondaryText, duration, "AppSecondaryTextBrush", "SidebarMutedBrush");
        Set(swatch.PrimaryText, duration, "AppTextBrush", "SidebarTextBrush");
        Set(swatch.Brand, duration, "SidebarActiveTextBrush");

        var paletteHelper = new PaletteHelper();
        var theme = paletteHelper.GetTheme();
        theme.SetBaseTheme(isDark ? BaseTheme.Dark : BaseTheme.Light);
        theme.SetPrimaryColor(swatch.Brand);
        paletteHelper.SetTheme(theme);
    }

    private static void Set(Color color, TimeSpan duration, params string[] keys)
    {
        foreach (var key in keys)
        {
            var brush = EnsureMutableBrush(key, color);
            if (brush is null || brush.IsFrozen)
            {
                Application.Current.Resources[key] = new SolidColorBrush(color);
                continue;
            }

            if (duration == TimeSpan.Zero)
            {
                brush.Color = color;
                continue;
            }

            try
            {
                brush.BeginAnimation(SolidColorBrush.ColorProperty, null);
                brush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(color, duration)
                {
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
                });
            }
            catch (InvalidOperationException)
            {
                Application.Current.Resources[key] = new SolidColorBrush(color);
            }
        }
    }

    private static SolidColorBrush? EnsureMutableBrush(string key, Color fallback)
    {
        if (LiveBrushes.TryGetValue(key, out var cached) && !cached.IsFrozen)
        {
            return cached;
        }

        var resources = Application.Current.Resources;
        var current = resources[key] as SolidColorBrush;
        var live = new SolidColorBrush(current?.Color ?? fallback);
        resources[key] = live;

        if (live.IsFrozen)
        {
            LiveBrushes.Remove(key);
            return null;
        }

        LiveBrushes[key] = live;
        return live;
    }

    private readonly record struct ThemeSwatch(
        Color Brand,
        Color BrandStrong,
        Color BrandSoft,
        Color OnBrand,
        Color Background,
        Color Sidebar,
        Color Surface,
        Color Hover,
        Color Border,
        Color MutedText,
        Color SecondaryText,
        Color PrimaryText);
}
