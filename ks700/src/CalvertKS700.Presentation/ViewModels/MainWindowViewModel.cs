using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CalvertKS700.Presentation.Services;
using CalvertKS700.Presentation.Views;
using CalvertKS700.Presentation.Views.Project;
using CalvertKS700.Visualization3D.Views;

namespace CalvertKS700.Presentation.ViewModels;

/// <summary>
/// Module descriptor for navigation
/// </summary>
public sealed record ModuleDescriptor
{
    public string Id { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Icon { get; init; } = string.Empty;
    public string ViewTypeName { get; init; } = string.Empty;
}

/// <summary>
/// Culture info for localization
/// </summary>
public sealed record CultureInfo
{
    public string Name { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string NativeName { get; init; } = string.Empty;
    public FlowDirection FlowDirection { get; init; }
}

/// <summary>
/// Main window view model
/// </summary>
public partial class MainWindowViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IThemeService _themeService;
    private readonly ILocalizationService _localizationService;
    private readonly IDialogService _dialogService;
    private readonly IProjectService _projectService;

    [ObservableProperty]
    private ObservableCollection<ModuleDescriptor> _modules = new();

    [ObservableProperty]
    private ModuleDescriptor? _selectedModule;

    [ObservableProperty]
    private object? _currentView;

    [ObservableProperty]
    private bool _isDrawerOpen = false;

    [ObservableProperty]
    private bool _hasCurrentProject = false;

    [ObservableProperty]
    private string _currentProjectName = string.Empty;

    [ObservableProperty]
    private string _currentProjectPath = string.Empty;

    [ObservableProperty]
    private string _statusMessage = "Ready";

    [ObservableProperty]
    private string _databaseStatus = "Connected";

    [ObservableProperty]
    private string _memoryUsage = "0 MB";

    [ObservableProperty]
    private bool _isDarkTheme = false;

    [ObservableProperty]
    private string _themeIcon = "WeatherNight";

    [ObservableProperty]
    private string _themeToggleTooltip = "Switch to dark theme";

    [ObservableProperty]
    private ObservableCollection<CultureInfo> _availableCultures = new();

    [ObservableProperty]
    private CultureInfo? _currentCulture;

    [ObservableProperty]
    private FlowDirection _flowDirection = FlowDirection.LeftToRight;

    public MainWindowViewModel(
        INavigationService navigationService,
        IThemeService themeService,
        ILocalizationService localizationService,
        IDialogService dialogService,
        IProjectService projectService)
    {
        _navigationService = navigationService;
        _themeService = themeService;
        _localizationService = localizationService;
        _dialogService = dialogService;
        _projectService = projectService;

        InitializeModules();
        InitializeCultures();
        InitializeTheme();
        InitializeLocalization();

        // Subscribe to project changes
        _projectService.CurrentProjectChanged += OnCurrentProjectChanged;
    }

    private void InitializeModules()
    {
        Modules = new ObservableCollection<ModuleDescriptor>
        {
            new() { Id = "Dashboard", DisplayName = "Dashboard", Icon = "ViewDashboard", ViewTypeName = "DashboardView" },
            new() { Id = "Projects", DisplayName = "Projects", Icon = "FolderMultiple", ViewTypeName = "ProjectListView" },
            new() { Id = "Surveys", DisplayName = "Surveys", Icon = "MapMarkerMultiple", ViewTypeName = "SurveyListView" },
            new() { Id = "Import", DisplayName = "Import", Icon = "FileImport", ViewTypeName = "ImportView" },
            new() { Id = "Dataset", DisplayName = "Dataset", Icon = "Database", ViewTypeName = "DatasetView" },
            new() { Id = "Anomalies", DisplayName = "Anomalies", Icon = "AlertOctagon", ViewTypeName = "AnomalyView" },
            new() { Id = "Hypotheses", DisplayName = "Hypotheses", Icon = "LightbulbQuestion", ViewTypeName = "HypothesisView" },
            new() { Id = "Processing", DisplayName = "Processing", Icon = "CogOutline", ViewTypeName = "ProcessingView" },
            new() { Id = "3D", DisplayName = "3D View", Icon = "CubeOutline", ViewTypeName = "View3DView" },
            new() { Id = "Export", DisplayName = "Export", Icon = "FileExport", ViewTypeName = "ExportView" },
            new() { Id = "Reports", DisplayName = "Reports", Icon = "FileDocumentOutline", ViewTypeName = "ReportsView" },
            new() { Id = "Settings", DisplayName = "Settings", Icon = "Cog", ViewTypeName = "SettingsView" },
            new() { Id = "Help", DisplayName = "Help", Icon = "HelpCircle", ViewTypeName = "HelpView" },
            new() { Id = "About", DisplayName = "About", Icon = "Information", ViewTypeName = "AboutView" }
        };

        SelectedModule = Modules.FirstOrDefault(m => m.Id == "Dashboard");
    }

    private void InitializeCultures()
    {
        AvailableCultures = new ObservableCollection<CultureInfo>
        {
            new() { Name = "fa-IR", DisplayName = "Persian (فارسی)", NativeName = "فارسی", FlowDirection = FlowDirection.RightToLeft },
            new() { Name = "en-US", DisplayName = "English", NativeName = "English", FlowDirection = FlowDirection.LeftToRight }
        };

        CurrentCulture = AvailableCultures.FirstOrDefault(c => c.Name == "fa-IR") ?? AvailableCultures[0];
    }

    private void InitializeTheme()
    {
        IsDarkTheme = _themeService.IsDarkTheme;
        UpdateThemeIcons();
        _themeService.ThemeChanged += OnThemeChanged;
    }

    private void InitializeLocalization()
    {
        _localizationService.CultureChanged += OnCultureChanged;
        FlowDirection = CurrentCulture?.FlowDirection ?? FlowDirection.LeftToRight;
    }

    private void OnThemeChanged(object? sender, bool isDark)
    {
        IsDarkTheme = isDark;
        UpdateThemeIcons();
    }

    private void UpdateThemeIcons()
    {
        ThemeIcon = IsDarkTheme ? "WeatherSunny" : "WeatherNight";
        ThemeToggleTooltip = IsDarkTheme ? "Switch to light theme" : "Switch to dark theme";
    }

    private void OnCultureChanged(object? sender, CultureInfo culture)
    {
        CurrentCulture = culture;
        FlowDirection = culture.FlowDirection;
    }

    private void OnCurrentProjectChanged(object? sender, CalvertKS700.Application.DTOs.ProjectDto? project)
    {
        HasCurrentProject = project != null;
        CurrentProjectName = project?.Name ?? string.Empty;
        CurrentProjectPath = project?.ProjectPath ?? string.Empty;
    }

    partial void OnSelectedModuleChanged(ModuleDescriptor? value)
    {
        if (value == null) return;

        NavigateToModule(value);
    }

    private void NavigateToModule(ModuleDescriptor module)
    {
        try
        {
            StatusMessage = $"Loading {module.DisplayName}...";

            object view = module.Id switch
            {
                "Dashboard" => new DashboardView(),
                "Projects" => new ProjectListView(),
                "3D" => new View3DView(),
                _ => new DashboardView()
            };

            CurrentView = view;
            StatusMessage = $"{module.DisplayName} loaded";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error loading {module.DisplayName}: {ex.Message}";
            _dialogService.ShowError($"Failed to load module: {ex.Message}");
        }
    }

    // Commands
    [RelayCommand]
    private void NewProject()
    {
        _dialogService.ShowNewProjectDialog();
    }

    [RelayCommand]
    private void OpenProject()
    {
        _dialogService.ShowOpenProjectDialog();
    }

    [RelayCommand]
    private void NavigateToImport()
    {
        SelectedModule = Modules.FirstOrDefault(m => m.Id == "Import");
    }

    [RelayCommand]
    private void NavigateToDataset()
    {
        SelectedModule = Modules.FirstOrDefault(m => m.Id == "Dataset");
    }

    [RelayCommand]
    private void NavigateToAnomaly()
    {
        SelectedModule = Modules.FirstOrDefault(m => m.Id == "Anomalies");
    }

    [RelayCommand]
    private void NavigateTo3D()
    {
        SelectedModule = Modules.FirstOrDefault(m => m.Id == "3D");
    }

    [RelayCommand]
    private void NavigateToSettings()
    {
        SelectedModule = Modules.FirstOrDefault(m => m.Id == "Settings");
    }

    [RelayCommand]
    private void ToggleDrawer()
    {
        IsDrawerOpen = !IsDrawerOpen;
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        _themeService.ToggleTheme();
    }

    [RelayCommand]
    private void ShowUserMenu()
    {
        _dialogService.ShowUserMenu();
    }

    [RelayCommand]
    private void Exit()
    {
        System.Windows.Application.Current.Shutdown();
    }
}