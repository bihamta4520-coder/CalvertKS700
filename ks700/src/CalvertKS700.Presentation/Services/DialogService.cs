using System.Windows;
using Microsoft.Win32;
using CalvertKS700.Presentation.Services;
using CalvertKS700.Application.DTOs;
using Serilog;

namespace CalvertKS700.Presentation.Services;

/// <summary>
/// Dialog service implementation
/// </summary>
public sealed class DialogService : IDialogService
{
    private readonly ILogger _logger;

    public DialogService(ILogger logger)
    {
        _logger = logger;
    }

    public void ShowError(string message, string title = "Error")
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public void ShowWarning(string message, string title = "Warning")
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    public void ShowInformation(string message, string title = "Information")
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public bool ShowConfirmation(string message, string title = "Confirm")
    {
        var result = MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question);
        return result == MessageBoxResult.Yes;
    }

    public void ShowNewProjectDialog()
    {
        // This would open a custom dialog for creating a new project
        // For now, show a simple message
        ShowInformation("New Project dialog would open here", "New Project");
    }

    public void ShowOpenProjectDialog()
    {
        // This would open a custom dialog for opening a project
        ShowInformation("Open Project dialog would open here", "Open Project");
    }

    public void ShowUserMenu()
    {
        // This would show a user menu dropdown
        ShowInformation("User menu would open here", "User Menu");
    }

    public async Task<string?> ShowFileOpenDialogAsync(string filter = "All files (*.*)|*.*")
    {
        var dialog = new OpenFileDialog
        {
            Filter = filter,
            Multiselect = false
        };

        var result = dialog.ShowDialog();
        return result == true ? dialog.FileName : null;
    }

    public async Task<string?> ShowFileSaveDialogAsync(string filter = "All files (*.*)|*.*")
    {
        var dialog = new SaveFileDialog
        {
            Filter = filter
        };

        var result = dialog.ShowDialog();
        return result == true ? dialog.FileName : null;
    }

    public async Task<string?> ShowFolderDialogAsync()
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Select Folder"
        };

        var result = dialog.ShowDialog();
        return result == true ? dialog.FolderName : null;
    }
}