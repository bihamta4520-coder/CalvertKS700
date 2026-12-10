using System.IO;
using System.Windows;
using CalvertKS700.Presentation.Services;
using Serilog;
using MaterialDesignThemes.Wpf;

namespace CalvertKS700.Presentation.Services;

/// <summary>
/// Theme service implementation
/// </summary>
public sealed class ThemeService : IThemeService
{
    private readonly ILogger _logger;
    private bool _isDarkTheme;

    public ThemeService(ILogger logger)
    {
        _logger = logger;
        _isDarkTheme = false;
    }

    public bool IsDarkTheme => _isDarkTheme;

    public event EventHandler<bool>? ThemeChanged;

    public void SetTheme(bool isDark)
    {
        if (_isDarkTheme == isDark) return;

        _isDarkTheme = isDark;
        ApplyTheme(isDark);
        ThemeChanged?.Invoke(this, isDark);
        _logger.Information("Theme changed to {Theme}", isDark ? "Dark" : "Light");
    }

    public void ToggleTheme()
    {
        SetTheme(!_isDarkTheme);
    }

    public void Initialize()
    {
        // Load saved theme preference from application settings
        var savedTheme = LoadThemeSetting();
        _isDarkTheme = savedTheme == "Dark";
        ApplyTheme(_isDarkTheme);
    }

    private void ApplyTheme(bool isDark)
    {
        // Update Material Design theme - MaterialDesign 5.x API
        try
        {
            var paletteHelper = new PaletteHelper();
            var theme = paletteHelper.GetTheme();
            theme.SetBaseTheme(isDark ? BaseTheme.Dark : BaseTheme.Light);
            paletteHelper.SetTheme(theme);
        }
        catch (Exception ex)
        {
            _logger.Warning(ex, "Failed to apply MaterialDesign theme");
        }

        // Save preference
        SaveThemeSetting(isDark ? "Dark" : "Light");
    }

    private string LoadThemeSetting()
    {
        try
        {
            var configPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CalvertKS700", "Settings", "theme.json");
            if (File.Exists(configPath))
            {
                var json = File.ReadAllText(configPath);
                var obj = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                return obj?.GetValueOrDefault("Theme", "Light") ?? "Light";
            }
        }
        catch { }
        return "Light";
    }

    private void SaveThemeSetting(string theme)
    {
        try
        {
            var configDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CalvertKS700", "Settings");
            Directory.CreateDirectory(configDir);
            var configPath = Path.Combine(configDir, "theme.json");
            var obj = new Dictionary<string, string> { ["Theme"] = theme };
            var json = System.Text.Json.JsonSerializer.Serialize(obj);
            File.WriteAllText(configPath, json);
        }
        catch { }
    }
}