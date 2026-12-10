using MediatR;
using Microsoft.EntityFrameworkCore;
using CalvertKS700.Application.Common.Interfaces;
using CalvertKS700.Application.DTOs;
using CalvertKS700.Core.Persistence.SQLite;
using CalvertKS700.Core.Domain.Survey;
using Serilog;

namespace CalvertKS700.Application.UseCases.Survey;

/// <summary>
/// Handler for GetSurveyQuery
/// </summary>
public sealed class GetSurveyQueryHandler : IRequestHandler<GetSurveyQuery, Result<SurveyDto>>
{
    private readonly SQLiteDbContext _dbContext;
    private readonly ILogger _logger;

    public GetSurveyQueryHandler(SQLiteDbContext dbContext, ILogger logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result<SurveyDto>> Handle(GetSurveyQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var survey = await _dbContext.Surveys
                .Include(s => s.Project)
                .Include(s => s.Datasets.Where(d => !d.IsDeleted))
                .FirstOrDefaultAsync(s => s.Id == query.SurveyId && !s.IsDeleted, cancellationToken);

            if (survey == null)
            {
                return Result<SurveyDto>.Failure("Survey not found");
            }

            return Result<SurveyDto>.Success(MapToDto(survey, survey.Project));
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to get survey: {SurveyId}", query.SurveyId);
            return Result<SurveyDto>.Failure($"Failed to get survey: {ex.Message}");
        }
    }

    private static SurveyDto MapToDto(SurveyEntity entity, ProjectEntity? project = null) => new()
    {
        Id = entity.Id,
        ProjectId = entity.ProjectId,
        Name = entity.Name,
        Description = entity.Description,
        AcquisitionDate = entity.AcquisitionDate,
        OperatorNotes = entity.OperatorNotes,
        Status = MapSurveyStatus(entity.Status),
        CreatedAt = entity.CreatedAt,
        CreatedBy = entity.CreatedBy,
        ModifiedAt = entity.ModifiedAt,
        ModifiedBy = entity.ModifiedBy,
        Tags = entity.Tags,
        Device = new DeviceMetadataDto
        {
            DeviceModel = entity.Device.Model,
            SerialNumber = entity.Device.SerialReference,
            FirmwareVersion = entity.Device.FirmwareVersion,
            CalibrationDate = entity.Device.ScanDateTime?.ToString("O") ?? string.Empty,
            CalibrationCertificate = entity.Device.CalibrationProfile,
            AdditionalProperties = entity.Device.AdditionalParameters ?? new Dictionary<string, string>()
        },
        Geometry = new SurveyGeometryDto
        {
            OriginX = entity.Geometry.MinX,
            OriginY = entity.Geometry.MinY,
            OriginZ = entity.Geometry.MinZ,
            RotationX = 0,
            RotationY = 0,
            RotationZ = 0,
            ScaleFactor = 1.0,
            CoordinateSystem = entity.Geometry.CoordinateUnit,
            Unit = entity.Geometry.CoordinateUnit
        },
        SourceReference = entity.SourceReference,
        SourceHash = entity.SourceHash,
        ParserVersion = entity.ParserVersion,
        DatasetCount = entity.Datasets?.Count ?? 0
    };

    private static SurveyStatusDto MapSurveyStatus(SurveyStatus status) => status switch
    {
        SurveyStatus.Imported => SurveyStatusDto.Imported,
        SurveyStatus.Processing => SurveyStatusDto.Processing,
        SurveyStatus.Processed => SurveyStatusDto.Completed,
        SurveyStatus.Error => SurveyStatusDto.Failed,
        SurveyStatus.Archived => SurveyStatusDto.Imported,
        _ => SurveyStatusDto.Imported
    };
}

/// <summary>
/// Handler for GetSurveysByProjectQuery
/// </summary>
public sealed class GetSurveysByProjectQueryHandler : IRequestHandler<GetSurveysByProjectQuery, Result<IReadOnlyList<SurveyListItem>>>
{
    private readonly SQLiteDbContext _dbContext;
    private readonly ILogger _logger;

    public GetSurveysByProjectQueryHandler(SQLiteDbContext dbContext, ILogger logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<SurveyListItem>>> Handle(GetSurveysByProjectQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var q = _dbContext.Surveys
                .Where(s => s.ProjectId == query.ProjectId && !s.IsDeleted)
                .Include(s => s.Datasets.Where(d => !d.IsDeleted))
                .AsQueryable();

            if (query.StatusFilter.HasValue)
            {
                var statusFilter = MapSurveyStatusReverse(query.StatusFilter.Value);
                q = q.Where(s => s.Status == statusFilter);
            }

            if (!string.IsNullOrWhiteSpace(query.SearchTerm))
            {
                var term = query.SearchTerm.ToLower();
                q = q.Where(s => s.Name.ToLower().Contains(term) || s.Description.ToLower().Contains(term));
            }

            // Apply sorting
            q = query.SortBy switch
            {
                "Name" => query.SortDescending ? q.OrderByDescending(s => s.Name) : q.OrderBy(s => s.Name),
                "ModifiedAt" => query.SortDescending ? q.OrderByDescending(s => s.ModifiedAt) : q.OrderBy(s => s.ModifiedAt),
                "AcquisitionDate" => query.SortDescending ? q.OrderByDescending(s => s.AcquisitionDate) : q.OrderBy(s => s.AcquisitionDate),
                _ => query.SortDescending ? q.OrderByDescending(s => s.CreatedAt) : q.OrderBy(s => s.CreatedAt)
            };

            var surveys = await q
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync(cancellationToken);

            var result = surveys.Select(MapToListItem).ToList();

            return Result<IReadOnlyList<SurveyListItem>>.Success(result);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to get surveys for project: {ProjectId}", query.ProjectId);
            return Result<IReadOnlyList<SurveyListItem>>.Failure($"Failed to get surveys: {ex.Message}");
        }
    }

    private static SurveyListItem MapToListItem(SurveyEntity entity) => new()
    {
        Id = entity.Id,
        ProjectId = entity.ProjectId,
        Name = entity.Name,
        Description = entity.Description,
        Status = MapSurveyStatus(entity.Status),
        CreatedAt = entity.CreatedAt,
        ModifiedAt = entity.ModifiedAt,
        DatasetCount = entity.Datasets?.Count ?? 0
    };

    private static SurveyStatusDto MapSurveyStatus(SurveyStatus status) => status switch
    {
        SurveyStatus.Imported => SurveyStatusDto.Imported,
        SurveyStatus.Processing => SurveyStatusDto.Processing,
        SurveyStatus.Processed => SurveyStatusDto.Completed,
        SurveyStatus.Error => SurveyStatusDto.Failed,
        SurveyStatus.Archived => SurveyStatusDto.Imported,
        _ => SurveyStatusDto.Imported
    };

    private static SurveyStatus MapSurveyStatusReverse(SurveyStatusDto status) => status switch
    {
        SurveyStatusDto.Imported => SurveyStatus.Imported,
        SurveyStatusDto.Processing => SurveyStatus.Processing,
        SurveyStatusDto.Completed => SurveyStatus.Processed,
        SurveyStatusDto.Failed => SurveyStatus.Error,
        _ => SurveyStatus.Imported
    };
}