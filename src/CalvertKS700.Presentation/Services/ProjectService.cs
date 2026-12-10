using System.IO;
using System.Windows;
using CalvertKS700.Presentation.Services;
using CalvertKS700.Application.DTOs;
using CalvertKS700.Application.Common.Interfaces;
using CalvertKS700.Application;
using MediatR;
using Serilog;

namespace CalvertKS700.Presentation.Services;

/// <summary>
/// Project service implementation
/// </summary>
public sealed class ProjectService : IProjectService
{
    private readonly IMediator _mediator;
    private readonly ILogger _logger;
    private ProjectDto? _currentProject;

    public ProjectService(IMediator mediator, ILogger logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    public ProjectDto? CurrentProject => _currentProject;

    public event EventHandler<ProjectDto?>? CurrentProjectChanged;

    public async Task<CalvertKS700.Application.Common.Interfaces.Result<ProjectDto>> CreateProjectAsync(CreateProjectRequest request)
    {
        try
        {
            var command = new CalvertKS700.Application.UseCases.Project.CreateProjectCommand
            {
                Request = request,
                UserId = Environment.UserName
            };

            var result = await _mediator.Send(command);

            if (result.IsSuccess && result.Value != null)
            {
                _currentProject = result.Value;
                CurrentProjectChanged?.Invoke(this, _currentProject);
                _logger.Information("Project created and set as current: {ProjectId}", result.Value.Id);
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to create project");
            return CalvertKS700.Application.Common.Interfaces.Result<ProjectDto>.Failure($"Failed to create project: {ex.Message}");
        }
    }

    public async Task<CalvertKS700.Application.Common.Interfaces.Result<ProjectDto>> OpenProjectAsync(string projectPath)
    {
        try
        {
            // For now, we'll try to find the project by path
            // In a real implementation, this would load from the database file
            var dbPath = Path.Combine(projectPath, "project.db");
            if (!File.Exists(dbPath))
            {
                return CalvertKS700.Application.Common.Interfaces.Result<ProjectDto>.Failure("Project database not found");
            }

            // This is a placeholder - real implementation would load from SQLite
            var project = new ProjectDto
            {
                Id = Path.GetFileName(projectPath),
                Name = Path.GetFileName(projectPath),
                ProjectPath = projectPath,
                Status = ProjectStatusDto.Active,
                CreatedAt = Directory.GetCreationTimeUtc(projectPath),
                CreatedBy = Environment.UserName
            };

            _currentProject = project;
            CurrentProjectChanged?.Invoke(this, _currentProject);
            _logger.Information("Project opened: {ProjectPath}", projectPath);

            return CalvertKS700.Application.Common.Interfaces.Result<ProjectDto>.Success(project);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to open project: {ProjectPath}", projectPath);
            return CalvertKS700.Application.Common.Interfaces.Result<ProjectDto>.Failure($"Failed to open project: {ex.Message}");
        }
    }

    public async Task<CalvertKS700.Application.Common.Interfaces.Result> CloseProjectAsync()
    {
        try
        {
            _currentProject = null;
            CurrentProjectChanged?.Invoke(this, null);
            _logger.Information("Project closed");
            return CalvertKS700.Application.Common.Interfaces.Result.Success();
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to close project");
            return CalvertKS700.Application.Common.Interfaces.Result.Failure($"Failed to close project: {ex.Message}");
        }
    }

    public async Task<CalvertKS700.Application.Common.Interfaces.Result> SaveProjectAsync()
    {
        // Project is saved automatically via EF Core
        return await Task.FromResult(CalvertKS700.Application.Common.Interfaces.Result.Success());
    }
}