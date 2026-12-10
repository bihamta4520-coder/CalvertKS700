using CalvertKS700.Application.Common.Interfaces;
using CalvertKS700.Application.DTOs;

namespace CalvertKS700.Presentation.Services;

/// <summary>
/// Navigation service interface
/// </summary>
public interface INavigationService
{
    void NavigateTo(string viewName);
    void NavigateTo<T>() where T : class;
    void GoBack();
    bool CanGoBack { get; }
}

/// <summary>
/// Theme service interface
/// </summary>
public interface IThemeService
{
    bool IsDarkTheme { get; }
    void SetTheme(bool isDark);
    void ToggleTheme();
    void Initialize();
    event EventHandler<bool>? ThemeChanged;
}

/// <summary>
/// Localization service interface
/// </summary>
public interface ILocalizationService
{
    CalvertKS700.Presentation.ViewModels.CultureInfo CurrentCulture { get; }
    void SetCulture(string cultureName);
    string GetString(string key);
    void Initialize();
    event EventHandler<CalvertKS700.Presentation.ViewModels.CultureInfo>? CultureChanged;
}

/// <summary>
/// Dialog service interface
/// </summary>
public interface IDialogService
{
    void ShowError(string message, string title = "Error");
    void ShowWarning(string message, string title = "Warning");
    void ShowInformation(string message, string title = "Information");
    bool ShowConfirmation(string message, string title = "Confirm");
    void ShowNewProjectDialog();
    void ShowOpenProjectDialog();
    void ShowUserMenu();
    Task<string?> ShowFileOpenDialogAsync(string filter = "All files (*.*)|*.*");
    Task<string?> ShowFileSaveDialogAsync(string filter = "All files (*.*)|*.*");
    Task<string?> ShowFolderDialogAsync();
}

/// <summary>
/// File service interface
/// </summary>
public interface IFileService
{
    Task<string> ReadTextAsync(string path);
    Task WriteTextAsync(string path, string content);
    Task<byte[]> ReadBytesAsync(string path);
    Task WriteBytesAsync(string path, byte[] content);
    bool Exists(string path);
    void Delete(string path);
    void Copy(string source, string destination);
    void Move(string source, string destination);
    string GetFileName(string path);
    string GetDirectoryName(string path);
    string Combine(params string[] paths);
}

/// <summary>
/// Project service interface
/// </summary>
public interface IProjectService
{
    ProjectDto? CurrentProject { get; }
    event EventHandler<ProjectDto?>? CurrentProjectChanged;
    Task<CalvertKS700.Application.Common.Interfaces.Result<ProjectDto>> CreateProjectAsync(CreateProjectRequest request);
    Task<CalvertKS700.Application.Common.Interfaces.Result<ProjectDto>> OpenProjectAsync(string projectPath);
    Task<CalvertKS700.Application.Common.Interfaces.Result> CloseProjectAsync();
    Task<CalvertKS700.Application.Common.Interfaces.Result> SaveProjectAsync();
}