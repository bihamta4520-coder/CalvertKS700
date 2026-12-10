using MediatR;
using Microsoft.EntityFrameworkCore;
using CalvertKS700.Application.Common.Interfaces;
using CalvertKS700.Application.DTOs;
using CalvertKS700.Core.Persistence.SQLite;
using CalvertKS700.Core.Domain.Project;
using Serilog;

namespace CalvertKS700.Application.UseCases.Project;

/// <summary>
/// Handler for CreateProjectCommand
/// </summary>
public sealed class CreateProjectCommandHandler : IRequestHandler<CreateProjectCommand, Result<ProjectDto>>
{
    private readonly SQLiteDbContext _dbContext;
    private readonly ILogger _logger;

    public CreateProjectCommandHandler(SQLiteDbContext dbContext, ILogger logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result<ProjectDto>> Handle(CreateProjectCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var request = command.Request;
            var userId = command.UserId;

            // Generate ULID for new project
            var projectId = System.Ulid.NewUlid().ToString();

            // Create project directory structure
            var projectPath = Path.Combine(request.ProjectPath, projectId);
            Directory.CreateDirectory(projectPath);
            Directory.CreateDirectory(Path.Combine(projectPath, "archive"));
            Directory.CreateDirectory(Path.Combine(projectPath, "exports"));

            // Create database file
            var databaseFileName = $"{projectId}.db";
            var databasePath = Path.Combine(projectPath, databaseFileName);

            // Create project entity
            var project = new ProjectEntity
            {
                Id = projectId,
                Name = request.Name,
                Description = request.Description,
                ProjectPath = projectPath,
                DatabaseFileName = databaseFileName,
                ArchiveDirectoryName = "archive",
                ExportDirectoryName = "exports",
                DefaultCulture = request.DefaultCulture,
                Status = ProjectStatus.Active,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId,
                IsDeleted = false,
                Version = 1,
                Tags = request.Tags,
                Metadata = request.Metadata
            };

            _dbContext.Projects.Add(project);
            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.Information("Project created: {ProjectId} - {Name}", projectId, request.Name);

            return Result<ProjectDto>.Success(MapToDto(project));
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to create project");
            return Result<ProjectDto>.Failure($"Failed to create project: {ex.Message}");
        }
    }

    private static ProjectDto MapToDto(ProjectEntity entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        Description = entity.Description,
        ProjectPath = entity.ProjectPath,
        DefaultCulture = entity.DefaultCulture,
        Status = (ProjectStatusDto)entity.Status,
        CreatedAt = entity.CreatedAt,
        CreatedBy = entity.CreatedBy,
        ModifiedAt = entity.ModifiedAt,
        ModifiedBy = entity.ModifiedBy,
        Tags = entity.Tags,
        Metadata = entity.Metadata,
        SurveyCount = entity.Surveys?.Count ?? 0,
        DatasetCount = entity.Surveys?.SelectMany(s => s.Datasets).Count() ?? 0
    };
}

/// <summary>
/// Handler for UpdateProjectCommand
/// </summary>
public sealed class UpdateProjectCommandHandler : IRequestHandler<UpdateProjectCommand, Result<ProjectDto>>
{
    private readonly SQLiteDbContext _dbContext;
    private readonly ILogger _logger;

    public UpdateProjectCommandHandler(SQLiteDbContext dbContext, ILogger logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result<ProjectDto>> Handle(UpdateProjectCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var request = command.Request;
            var userId = command.UserId;

            var project = await _dbContext.Projects
                .FirstOrDefaultAsync(p => p.Id == request.Id && !p.IsDeleted, cancellationToken);

            if (project == null)
            {
                return Result<ProjectDto>.Failure("Project not found");
            }

            // Update fields
            if (request.Name != null) project.Name = request.Name;
            if (request.Description != null) project.Description = request.Description;
            if (request.Status.HasValue) project.Status = (ProjectStatus)request.Status.Value;
            if (request.Tags != null) project.Tags = request.Tags;
            if (request.Metadata != null) project.Metadata = request.Metadata;

            project.ModifiedAt = DateTime.UtcNow;
            project.ModifiedBy = userId;
            project.Version++;

            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.Information("Project updated: {ProjectId}", project.Id);

            return Result<ProjectDto>.Success(MapToDto(project));
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to update project");
            return Result<ProjectDto>.Failure($"Failed to update project: {ex.Message}");
        }
    }

    private static ProjectDto MapToDto(ProjectEntity entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        Description = entity.Description,
        ProjectPath = entity.ProjectPath,
        DefaultCulture = entity.DefaultCulture,
        Status = (ProjectStatusDto)entity.Status,
        CreatedAt = entity.CreatedAt,
        CreatedBy = entity.CreatedBy,
        ModifiedAt = entity.ModifiedAt,
        ModifiedBy = entity.ModifiedBy,
        Tags = entity.Tags,
        Metadata = entity.Metadata,
        SurveyCount = entity.Surveys?.Count ?? 0,
        DatasetCount = entity.Surveys?.SelectMany(s => s.Datasets).Count() ?? 0
    };
}

/// <summary>
/// Handler for DeleteProjectCommand
/// </summary>
public sealed class DeleteProjectCommandHandler : IRequestHandler<DeleteProjectCommand, Result>
{
    private readonly SQLiteDbContext _dbContext;
    private readonly ILogger _logger;

    public DeleteProjectCommandHandler(SQLiteDbContext dbContext, ILogger logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result> Handle(DeleteProjectCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var project = await _dbContext.Projects
                .FirstOrDefaultAsync(p => p.Id == command.ProjectId && !p.IsDeleted, cancellationToken);

            if (project == null)
            {
                return Result.Failure("Project not found");
            }

            project.IsDeleted = true;
            project.ModifiedAt = DateTime.UtcNow;
            project.ModifiedBy = command.UserId;
            project.Version++;

            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.Information("Project deleted: {ProjectId}", command.ProjectId);

            return Result.Success();
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to delete project");
            return Result.Failure($"Failed to delete project: {ex.Message}");
        }
    }
}

/// <summary>
/// Handler for ArchiveProjectCommand
/// </summary>
public sealed class ArchiveProjectCommandHandler : IRequestHandler<ArchiveProjectCommand, Result<ProjectDto>>
{
    private readonly SQLiteDbContext _dbContext;
    private readonly ILogger _logger;

    public ArchiveProjectCommandHandler(SQLiteDbContext dbContext, ILogger logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result<ProjectDto>> Handle(ArchiveProjectCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var project = await _dbContext.Projects
                .FirstOrDefaultAsync(p => p.Id == command.ProjectId && !p.IsDeleted, cancellationToken);

            if (project == null)
            {
                return Result<ProjectDto>.Failure("Project not found");
            }

            project.Status = ProjectStatus.Archived;
            project.ModifiedAt = DateTime.UtcNow;
            project.ModifiedBy = command.UserId;
            project.Version++;

            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.Information("Project archived: {ProjectId}", command.ProjectId);

            return Result<ProjectDto>.Success(MapToDto(project));
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to archive project");
            return Result<ProjectDto>.Failure($"Failed to archive project: {ex.Message}");
        }
    }

    private static ProjectDto MapToDto(ProjectEntity entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        Description = entity.Description,
        ProjectPath = entity.ProjectPath,
        DefaultCulture = entity.DefaultCulture,
        Status = (ProjectStatusDto)entity.Status,
        CreatedAt = entity.CreatedAt,
        CreatedBy = entity.CreatedBy,
        ModifiedAt = entity.ModifiedAt,
        ModifiedBy = entity.ModifiedBy,
        Tags = entity.Tags,
        Metadata = entity.Metadata,
        SurveyCount = entity.Surveys?.Count ?? 0,
        DatasetCount = entity.Surveys?.SelectMany(s => s.Datasets).Count() ?? 0
    };
}

/// <summary>
/// Handler for RestoreProjectCommand
/// </summary>
public sealed class RestoreProjectCommandHandler : IRequestHandler<RestoreProjectCommand, Result<ProjectDto>>
{
    private readonly SQLiteDbContext _dbContext;
    private readonly ILogger _logger;

    public RestoreProjectCommandHandler(SQLiteDbContext dbContext, ILogger logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result<ProjectDto>> Handle(RestoreProjectCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var project = await _dbContext.Projects
                .FirstOrDefaultAsync(p => p.Id == command.ProjectId && !p.IsDeleted, cancellationToken);

            if (project == null)
            {
                return Result<ProjectDto>.Failure("Project not found");
            }

            project.Status = ProjectStatus.Active;
            project.ModifiedAt = DateTime.UtcNow;
            project.ModifiedBy = command.UserId;
            project.Version++;

            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.Information("Project restored: {ProjectId}", command.ProjectId);

            return Result<ProjectDto>.Success(MapToDto(project));
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to restore project");
            return Result<ProjectDto>.Failure($"Failed to restore project: {ex.Message}");
        }
    }

    private static ProjectDto MapToDto(ProjectEntity entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        Description = entity.Description,
        ProjectPath = entity.ProjectPath,
        DefaultCulture = entity.DefaultCulture,
        Status = (ProjectStatusDto)entity.Status,
        CreatedAt = entity.CreatedAt,
        CreatedBy = entity.CreatedBy,
        ModifiedAt = entity.ModifiedAt,
        ModifiedBy = entity.ModifiedBy,
        Tags = entity.Tags,
        Metadata = entity.Metadata,
        SurveyCount = entity.Surveys?.Count ?? 0,
        DatasetCount = entity.Surveys?.SelectMany(s => s.Datasets).Count() ?? 0
    };
}