using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CalvertKS700.Presentation.Services;
using CalvertKS700.Application.DTOs;
using CalvertKS700.Application.UseCases.Project;
using MediatR;
using Serilog;

namespace CalvertKS700.Presentation.ViewModels;

/// <summary>
/// Project list view model
/// </summary>
public partial class ProjectListViewModel : ObservableObject
{
    private readonly IMediator _mediator;
    private readonly IProjectService _projectService;
    private readonly IDialogService _dialogService;
    private readonly ILogger _logger;

    [ObservableProperty]
    private ObservableCollection<ProjectListItem> _projects = new();

    [ObservableProperty]
    private ProjectListItem? _selectedProject;

    [ObservableProperty]
    private bool _isLoading = false;

    [ObservableProperty]
    private string _searchTerm = string.Empty;

    [ObservableProperty]
    private ProjectStatusDto? _statusFilter;

    public ProjectListViewModel(
        IMediator mediator,
        IProjectService projectService,
        IDialogService dialogService,
        ILogger logger)
    {
        _mediator = mediator;
        _projectService = projectService;
        _dialogService = dialogService;
        _logger = logger;

        LoadProjects();
    }

    [RelayCommand]
    private async Task LoadProjects()
    {
        IsLoading = true;
        try
        {
            var query = new GetProjectListQuery
            {
                StatusFilter = StatusFilter,
                SearchTerm = SearchTerm,
                Page = 1,
                PageSize = 100
            };

            var result = await _mediator.Send(query);
            if (result.IsSuccess && result.Value != null)
            {
                Projects.Clear();
                foreach (var project in result.Value)
                {
                    Projects.Add(project);
                }
            }
            else
            {
                _dialogService.ShowError(result.Error ?? "Failed to load projects");
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to load projects");
            _dialogService.ShowError($"Failed to load projects: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void NewProject()
    {
        _dialogService.ShowNewProjectDialog();
    }

    [RelayCommand]
    private void OpenProject(ProjectListItem? project)
    {
        if (project == null) return;
        // Navigate to project detail or open project
        _dialogService.ShowInformation($"Opening project: {project.Name}", "Open Project");
    }

    [RelayCommand]
    private void EditProject(ProjectListItem? project)
    {
        if (project == null) return;
        _dialogService.ShowInformation($"Editing project: {project.Name}", "Edit Project");
    }

    [RelayCommand]
    private async Task ArchiveProject(ProjectListItem? project)
    {
        if (project == null) return;

        if (_dialogService.ShowConfirmation($"Archive project '{project.Name}'?", "Archive Project"))
        {
            try
            {
                var command = new ArchiveProjectCommand
                {
                    ProjectId = project.Id,
                    UserId = Environment.UserName
                };

                var result = await _mediator.Send(command);
                if (result.IsSuccess)
                {
                    await LoadProjects();
                }
                else
                {
                    _dialogService.ShowError(result.Error ?? "Failed to archive project");
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to archive project");
                _dialogService.ShowError($"Failed to archive project: {ex.Message}");
            }
        }
    }

    [RelayCommand]
    private async Task DeleteProject(ProjectListItem? project)
    {
        if (project == null) return;

        if (_dialogService.ShowConfirmation($"Delete project '{project.Name}'? This action cannot be undone.", "Delete Project"))
        {
            try
            {
                var command = new DeleteProjectCommand
                {
                    ProjectId = project.Id,
                    UserId = Environment.UserName
                };

                var result = await _mediator.Send(command);
                if (result.IsSuccess)
                {
                    await LoadProjects();
                }
                else
                {
                    _dialogService.ShowError(result.Error ?? "Failed to delete project");
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to delete project");
                _dialogService.ShowError($"Failed to delete project: {ex.Message}");
            }
        }
    }

    partial void OnSearchTermChanged(string value)
    {
        // Debounced search would be better in production
        _ = Task.Run(async () => await LoadProjects());
    }

    partial void OnStatusFilterChanged(ProjectStatusDto? value)
    {
        _ = Task.Run(async () => await LoadProjects());
    }
}