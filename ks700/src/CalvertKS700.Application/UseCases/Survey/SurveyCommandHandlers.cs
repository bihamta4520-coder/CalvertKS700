using MediatR;
using Microsoft.EntityFrameworkCore;
using CalvertKS700.Application.Common.Interfaces;
using CalvertKS700.Application.DTOs;
using CalvertKS700.Core.Persistence.SQLite;
using CalvertKS700.Core.Domain.Survey;
using Serilog;

namespace CalvertKS700.Application.UseCases.Survey;

/// <summary>
/// Handler for CreateSurveyCommand
/// </summary>
public sealed class CreateSurveyCommandHandler : IRequestHandler<CreateSurveyCommand, Result<SurveyDto>>
{
    private readonly SQLiteDbContext _dbContext;
    private readonly ILogger _logger;

    public CreateSurveyCommandHandler(SQLiteDbContext dbContext, ILogger logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result<SurveyDto>> Handle(CreateSurveyCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var request = command.Request;
            var userId = command.UserId;

            // Verify project exists
            var project = await _dbContext.Projects
                .FirstOrDefaultAsync(p => p.Id == request.ProjectId && !p.IsDeleted, cancellationToken);

            if (project == null)
            {
                return Result<SurveyDto>.Failure("Project not found");
            }

            // Generate ULID for new survey
            var surveyId = System.Ulid.NewUlid().ToString();

            // Create survey entity with proper mapping from DTO to domain
            var device = new CalvertKS700.Core.Domain.Survey.DeviceMetadata
            {
                Model = request.Device.DeviceModel,
                SerialReference = request.Device.SerialNumber,
                FirmwareVersion = request.Device.FirmwareVersion,
                ScanDateTime = string.IsNullOrEmpty(request.Device.CalibrationDate) ? null : DateTime.Parse(request.Device.CalibrationDate),
                CalibrationProfile = request.Device.CalibrationCertificate,
                AdditionalParameters = request.Device.AdditionalProperties ?? new Dictionary<string, string>()
            };

            var geometry = new CalvertKS700.Core.Domain.Survey.SurveyGeometry
            {
                MinX = request.Geometry.OriginX,
                MaxX = request.Geometry.OriginX,
                MinY = request.Geometry.OriginY,
                MaxY = request.Geometry.OriginY,
                MinZ = request.Geometry.OriginZ,
                MaxZ = request.Geometry.OriginZ,
                CoordinateUnit = request.Geometry.Unit
            };

            var survey = new SurveyEntity
            {
                Id = surveyId,
                ProjectId = request.ProjectId,
                Name = request.Name,
                Description = request.Description,
                AcquisitionDate = request.AcquisitionDate,
                OperatorNotes = request.OperatorNotes,
                Status = SurveyStatus.Imported,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId,
                IsDeleted = false,
                Version = 1,
                SourceReference = request.SourceReference,
                SourceHash = request.SourceHash,
                ParserVersion = request.ParserVersion,
                Device = device,
                Geometry = geometry,
                Tags = request.Tags
            };

            _dbContext.Surveys.Add(survey);
            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.Information("Survey created: {SurveyId} - {Name} for Project: {ProjectId}", surveyId, request.Name, request.ProjectId);

            return Result<SurveyDto>.Success(MapToDto(survey, project));
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to create survey");
            return Result<SurveyDto>.Failure($"Failed to create survey: {ex.Message}");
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
/// Handler for UpdateSurveyCommand
/// </summary>
public sealed class UpdateSurveyCommandHandler : IRequestHandler<UpdateSurveyCommand, Result<SurveyDto>>
{
    private readonly SQLiteDbContext _dbContext;
    private readonly ILogger _logger;

    public UpdateSurveyCommandHandler(SQLiteDbContext dbContext, ILogger logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result<SurveyDto>> Handle(UpdateSurveyCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var request = command.Request;
            var userId = command.UserId;

            var survey = await _dbContext.Surveys
                .Include(s => s.Project)
                .FirstOrDefaultAsync(s => s.Id == request.Id && !s.IsDeleted, cancellationToken);

            if (survey == null)
            {
                return Result<SurveyDto>.Failure("Survey not found");
            }

            // Update fields
            if (request.Name != null) survey.Name = request.Name;
            if (request.Description != null) survey.Description = request.Description;
            if (request.AcquisitionDate.HasValue) survey.AcquisitionDate = request.AcquisitionDate;
            if (request.OperatorNotes != null) survey.OperatorNotes = request.OperatorNotes;
            if (request.Status.HasValue) survey.Status = MapSurveyStatus(request.Status.Value);
            if (request.Device != null)
            {
                survey.Device = new CalvertKS700.Core.Domain.Survey.DeviceMetadata
                {
                    Model = request.Device.DeviceModel,
                    SerialReference = request.Device.SerialNumber,
                    FirmwareVersion = request.Device.FirmwareVersion,
                    ScanDateTime = string.IsNullOrEmpty(request.Device.CalibrationDate) ? null : DateTime.Parse(request.Device.CalibrationDate),
                    CalibrationProfile = request.Device.CalibrationCertificate,
                    AdditionalParameters = request.Device.AdditionalProperties ?? new Dictionary<string, string>()
                };
            }
            if (request.Geometry != null)
            {
                survey.Geometry = new CalvertKS700.Core.Domain.Survey.SurveyGeometry
                {
                    MinX = request.Geometry.OriginX,
                    MaxX = request.Geometry.OriginX,
                    MinY = request.Geometry.OriginY,
                    MaxY = request.Geometry.OriginY,
                    MinZ = request.Geometry.OriginZ,
                    MaxZ = request.Geometry.OriginZ,
                    CoordinateUnit = request.Geometry.Unit
                };
            }
            if (request.Tags != null) survey.Tags = request.Tags;

            survey.ModifiedAt = DateTime.UtcNow;
            survey.ModifiedBy = userId;
            survey.Version++;

            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.Information("Survey updated: {SurveyId}", survey.Id);

            return Result<SurveyDto>.Success(MapToDto(survey, survey.Project));
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to update survey");
            return Result<SurveyDto>.Failure($"Failed to update survey: {ex.Message}");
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

    private static SurveyStatus MapSurveyStatus(SurveyStatusDto status) => status switch
    {
        SurveyStatusDto.Imported => SurveyStatus.Imported,
        SurveyStatusDto.Processing => SurveyStatus.Processing,
        SurveyStatusDto.Completed => SurveyStatus.Processed,
        SurveyStatusDto.Failed => SurveyStatus.Error,
        _ => SurveyStatus.Imported
    };
}

/// <summary>
/// Handler for DeleteSurveyCommand
/// </summary>
public sealed class DeleteSurveyCommandHandler : IRequestHandler<DeleteSurveyCommand, Result>
{
    private readonly SQLiteDbContext _dbContext;
    private readonly ILogger _logger;

    public DeleteSurveyCommandHandler(SQLiteDbContext dbContext, ILogger logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result> Handle(DeleteSurveyCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var survey = await _dbContext.Surveys
                .FirstOrDefaultAsync(s => s.Id == command.SurveyId && !s.IsDeleted, cancellationToken);

            if (survey == null)
            {
                return Result.Failure("Survey not found");
            }

            survey.IsDeleted = true;
            survey.ModifiedAt = DateTime.UtcNow;
            survey.ModifiedBy = command.UserId;
            survey.Version++;

            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.Information("Survey deleted: {SurveyId}", command.SurveyId);

            return Result.Success();
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to delete survey");
            return Result.Failure($"Failed to delete survey: {ex.Message}");
        }
    }
}

/// <summary>
/// Handler for ValidateSurveyCommand
/// </summary>
public sealed class ValidateSurveyCommandHandler : IRequestHandler<ValidateSurveyCommand, Result<SurveyDto>>
{
    private readonly SQLiteDbContext _dbContext;
    private readonly ILogger _logger;

    public ValidateSurveyCommandHandler(SQLiteDbContext dbContext, ILogger logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result<SurveyDto>> Handle(ValidateSurveyCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var survey = await _dbContext.Surveys
                .Include(s => s.Project)
                .FirstOrDefaultAsync(s => s.Id == command.SurveyId && !s.IsDeleted, cancellationToken);

            if (survey == null)
            {
                return Result<SurveyDto>.Failure("Survey not found");
            }

            // Check if survey has datasets
            var hasDatasets = await _dbContext.CanonicalDatasets
                .AnyAsync(d => d.SurveyId == survey.Id && !d.IsDeleted, cancellationToken);

            if (!hasDatasets)
            {
                return Result<SurveyDto>.Failure("Survey has no datasets to validate");
            }

            survey.Status = SurveyStatus.Processed;
            survey.ModifiedAt = DateTime.UtcNow;
            survey.ModifiedBy = command.UserId;
            survey.Version++;

            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.Information("Survey validated: {SurveyId}", survey.Id);

            return Result<SurveyDto>.Success(MapToDto(survey, survey.Project));
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to validate survey");
            return Result<SurveyDto>.Failure($"Failed to validate survey: {ex.Message}");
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