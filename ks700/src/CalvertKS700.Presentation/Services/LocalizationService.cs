using System.Globalization;
using System.IO;
using System.Resources;
using System.Windows;
using CalvertKS700.Presentation.Services;
using CalvertKS700.Presentation.ViewModels;
using Serilog;

namespace CalvertKS700.Presentation.Services;

/// <summary>
/// Localization service implementation
/// </summary>
public sealed class LocalizationService : ILocalizationService
{
    private readonly ILogger _logger;
    private System.Globalization.CultureInfo _currentCulture;
    private ResourceManager? _resourceManager;

    public LocalizationService(ILogger logger)
    {
        _logger = logger;
        _currentCulture = new System.Globalization.CultureInfo("fa-IR");
    }

    public ViewModels.CultureInfo CurrentCulture => new ViewModels.CultureInfo
    {
        Name = _currentCulture.Name,
        DisplayName = _currentCulture.DisplayName,
        NativeName = _currentCulture.NativeName,
        FlowDirection = _currentCulture.TextInfo.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight
    };

    public event EventHandler<ViewModels.CultureInfo>? CultureChanged;

    public void SetCulture(string cultureName)
    {
        try
        {
            var culture = new System.Globalization.CultureInfo(cultureName);
            if (_currentCulture.Name == culture.Name) return;

            _currentCulture = culture;
            System.Globalization.CultureInfo.CurrentCulture = culture;
            System.Globalization.CultureInfo.CurrentUICulture = culture;

            // Update flow direction for RTL languages
            var flowDirection = culture.TextInfo.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

            CultureChanged?.Invoke(this, new ViewModels.CultureInfo
            {
                Name = culture.Name,
                DisplayName = culture.DisplayName,
                NativeName = culture.NativeName,
                FlowDirection = flowDirection
            });

            _logger.Information("Culture changed to {Culture}", culture.Name);

            // Save preference
            SaveCultureSetting(culture.Name);
        }
        catch (CultureNotFoundException ex)
        {
            _logger.Error(ex, "Culture not found: {CultureName}", cultureName);
        }
    }

    public string GetString(string key)
    {
        // For now, return the key itself. In a real implementation, this would use ResourceManager
        return _resourceManager?.GetString(key, _currentCulture) ?? key;
    }

    public void Initialize()
    {
        // Load saved culture preference
        var savedCulture = LoadCultureSetting();
        SetCulture(savedCulture);
    }

    private string LoadCultureSetting()
    {
        try
        {
            var configPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CalvertKS700", "Settings", "culture.json");
            if (File.Exists(configPath))
            {
                var json = File.ReadAllText(configPath);
                var obj = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                return obj?.GetValueOrDefault("Culture", "fa-IR") ?? "fa-IR";
            }
        }
        catch { }
        return "fa-IR";
    }

    private void SaveCultureSetting(string culture)
    {
        try
        {
            var configDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CalvertKS700", "Settings");
            Directory.CreateDirectory(configDir);
            var configPath = Path.Combine(configDir, "culture.json");
            var obj = new Dictionary<string, string> { ["Culture"] = culture };
            var json = System.Text.Json.JsonSerializer.Serialize(obj);
            File.WriteAllText(configPath, json);
        }
        catch { }
    }
}