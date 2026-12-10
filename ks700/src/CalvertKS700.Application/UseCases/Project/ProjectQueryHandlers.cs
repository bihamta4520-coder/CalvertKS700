using MediatR;
using Microsoft.EntityFrameworkCore;
using CalvertKS700.Application.Common.Interfaces;
using CalvertKS700.Application.DTOs;
using CalvertKS700.Core.Persistence.SQLite;
using CalvertKS700.Core.Domain.Project;
using Serilog;

namespace CalvertKS700.Application.UseCases.Project;

/// <summary>
/// Handler for GetProjectQuery
/// </summary>
public sealed class GetProjectQueryHandler : IRequestHandler<GetProjectQuery, Result<ProjectDto>>
{
    private readonly SQLiteDbContext _dbContext;
    private readonly ILogger _logger;

    public GetProjectQueryHandler(SQLiteDbContext dbContext, ILogger logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result<ProjectDto>> Handle(GetProjectQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var project = await _dbContext.Projects
                .Include(p => p.Surveys.Where(s => !s.IsDeleted))
                .ThenInclude(s => s.Datasets.Where(d => !d.IsDeleted))
                .FirstOrDefaultAsync(p => p.Id == query.ProjectId && !p.IsDeleted, cancellationToken);

            if (project == null)
            {
                return Result<ProjectDto>.Failure("Project not found");
            }

            return Result<ProjectDto>.Success(MapToDto(project));
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to get project: {ProjectId}", query.ProjectId);
            return Result<ProjectDto>.Failure($"Failed to get project: {ex.Message}");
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
/// Handler for GetProjectListQuery
/// </summary>
public sealed class GetProjectListQueryHandler : IRequestHandler<GetProjectListQuery, Result<IReadOnlyList<ProjectListItem>>>
{
    private readonly SQLiteDbContext _dbContext;
    private readonly ILogger _logger;

    public GetProjectListQueryHandler(SQLiteDbContext dbContext, ILogger logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<ProjectListItem>>> Handle(GetProjectListQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var q = _dbContext.Projects
                .Where(p => !p.IsDeleted)
                .Include(p => p.Surveys.Where(s => !s.IsDeleted))
                .ThenInclude(s => s.Datasets.Where(d => !d.IsDeleted))
                .AsQueryable();

            if (query.StatusFilter.HasValue)
            {
                q = q.Where(p => p.Status == (ProjectStatus)query.StatusFilter.Value);
            }

            if (!string.IsNullOrWhiteSpace(query.SearchTerm))
            {
                var term = query.SearchTerm.ToLower();
                q = q.Where(p => p.Name.ToLower().Contains(term) || p.Description.ToLower().Contains(term));
            }

            // Apply sorting
            q = query.SortBy switch
            {
                "Name" => query.SortDescending ? q.OrderByDescending(p => p.Name) : q.OrderBy(p => p.Name),
                "ModifiedAt" => query.SortDescending ? q.OrderByDescending(p => p.ModifiedAt) : q.OrderBy(p => p.ModifiedAt),
                _ => query.SortDescending ? q.OrderByDescending(p => p.CreatedAt) : q.OrderBy(p => p.CreatedAt)
            };

            var projects = await q
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync(cancellationToken);

            var result = projects.Select(MapToListItem).ToList();

            return Result<IReadOnlyList<ProjectListItem>>.Success(result);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to get project list");
            return Result<IReadOnlyList<ProjectListItem>>.Failure($"Failed to get project list: {ex.Message}");
        }
    }

    private static ProjectListItem MapToListItem(ProjectEntity entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        Description = entity.Description,
        Status = (ProjectStatusDto)entity.Status,
        CreatedAt = entity.CreatedAt,
        ModifiedAt = entity.ModifiedAt,
        SurveyCount = entity.Surveys?.Count ?? 0,
        DatasetCount = entity.Surveys?.SelectMany(s => s.Datasets).Count() ?? 0
    };
}

/// <summary>
/// Handler for GetProjectWithSurveysQuery
/// </summary>
public sealed class GetProjectWithSurveysQueryHandler : IRequestHandler<GetProjectWithSurveysQuery, Result<ProjectDto>>
{
    private readonly SQLiteDbContext _dbContext;
    private readonly ILogger _logger;

    public GetProjectWithSurveysQueryHandler(SQLiteDbContext dbContext, ILogger logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result<ProjectDto>> Handle(GetProjectWithSurveysQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var project = await _dbContext.Projects
                .Include(p => p.Surveys.Where(s => !s.IsDeleted))
                .ThenInclude(s => s.Datasets.Where(d => !d.IsDeleted))
                .FirstOrDefaultAsync(p => p.Id == query.ProjectId && !p.IsDeleted, cancellationToken);

            if (project == null)
            {
                return Result<ProjectDto>.Failure("Project not found");
            }

            return Result<ProjectDto>.Success(MapToDto(project));
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to get project with surveys: {ProjectId}", query.ProjectId);
            return Result<ProjectDto>.Failure($"Failed to get project with surveys: {ex.Message}");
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
/// Handler for GetProjectStatisticsQuery
/// </summary>
public sealed class GetProjectStatisticsQueryHandler : IRequestHandler<GetProjectStatisticsQuery, Result<ProjectStatisticsDto>>
{
    private readonly SQLiteDbContext _dbContext;
    private readonly ILogger _logger;

    public GetProjectStatisticsQueryHandler(SQLiteDbContext dbContext, ILogger logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result<ProjectStatisticsDto>> Handle(GetProjectStatisticsQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var project = await _dbContext.Projects
                .Include(p => p.Surveys.Where(s => !s.IsDeleted))
                .ThenInclude(s => s.Datasets.Where(d => !d.IsDeleted))
                .ThenInclude(d => d.Anomalies.Where(a => !a.IsDeleted))
                .Include(p => p.Surveys.Where(s => !s.IsDeleted))
                .ThenInclude(s => s.Datasets.Where(d => !d.IsDeleted))
                .ThenInclude(d => d.Hypotheses.Where(h => !h.IsDeleted))
                .Include(p => p.Surveys.Where(s => !s.IsDeleted))
                .ThenInclude(s => s.Datasets.Where(d => !d.IsDeleted))
                .ThenInclude(d => d.Samples.Where(s => !s.IsDeleted))
                .FirstOrDefaultAsync(p => p.Id == query.ProjectId && !p.IsDeleted, cancellationToken);

            if (project == null)
            {
                return Result<ProjectStatisticsDto>.Failure("Project not found");
            }

            var surveys = project.Surveys ?? [];
            var datasets = surveys.SelectMany(s => s.Datasets).ToList();
            var anomalies = datasets.SelectMany(d => d.Anomalies).ToList();
            var hypotheses = datasets.SelectMany(d => d.Hypotheses).ToList();
            var samples = datasets.SelectMany(d => d.Samples).ToList();

            // Calculate data size from database file
            var dbPath = Path.Combine(project.ProjectPath, project.DatabaseFileName);
            var dataSize = File.Exists(dbPath) ? new FileInfo(dbPath).Length : 0;

            var stats = new ProjectStatisticsDto
            {
                TotalSurveys = surveys.Count,
                TotalDatasets = datasets.Count,
                TotalAnomalies = anomalies.Count,
                TotalHypotheses = hypotheses.Count,
                TotalSamples = samples.Count,
                TotalDataSizeBytes = dataSize,
                LastImportDate = surveys.Where(s => s.CreatedAt > DateTime.MinValue).Max(s => (DateTime?)s.CreatedAt),
                LastProcessingDate = anomalies.Where(a => a.CreatedAt > DateTime.MinValue).Max(a => (DateTime?)a.CreatedAt) ??
                                   hypotheses.Where(h => h.CreatedAt > DateTime.MinValue).Max(h => (DateTime?)h.CreatedAt)
            };

            return Result<ProjectStatisticsDto>.Success(stats);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to get project statistics: {ProjectId}", query.ProjectId);
            return Result<ProjectStatisticsDto>.Failure($"Failed to get project statistics: {ex.Message}");
        }
    }
}