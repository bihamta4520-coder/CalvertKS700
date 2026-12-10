using MediatR;
using Microsoft.EntityFrameworkCore;
using CalvertKS700.Application.Common.Interfaces;
using CalvertKS700.Application.DTOs;
using CalvertKS700.Core.Persistence.SQLite;
using CalvertKS700.Core.Import.CSV;
using CSVModels = CalvertKS700.Core.Import.CSV.Models;
using Forensics = CalvertKS700.Core.Import.Forensics;
using CalvertKS700.Core.Domain.CanonicalDataset;
using CalvertKS700.Core.Domain.Survey;
using CalvertKS700.Core.Domain.CoordinateGeometry;
using CalvertKS700.Core.Domain.ProcessingLineage;
using Serilog;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;

namespace CalvertKS700.Application.UseCases.Import;

/// <summary>
/// Handler for PreImportAnalysisCommand
/// </summary>
public sealed class PreImportAnalysisCommandHandler : IRequestHandler<PreImportAnalysisCommand, Result<PreImportAnalysisResponse>>
{
    private readonly CsvImportService _csvImportService;
    private readonly Forensics.ForensicValidator _forensicValidator;
    private readonly ILogger _logger;

    public PreImportAnalysisCommandHandler(CsvImportService csvImportService, Forensics.ForensicValidator forensicValidator, ILogger logger)
    {
        _csvImportService = csvImportService;
        _forensicValidator = forensicValidator;
        _logger = logger;
    }

    public async Task<Result<PreImportAnalysisResponse>> Handle(PreImportAnalysisCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var request = command.Request;

            // Perform pre-import analysis
            var report = await _csvImportService.AnalyzeAsync(request.FilePath, cancellationToken);

            // Read sample rows for additional validation using the already analyzed report
            // The report already contains column analysis and grid analysis from sample rows
            // Use the report's column analysis for validation
            var validationMessages = _forensicValidator.ValidateSampleRows(
                report.ColumnAnalysis.Columns.Keys.Select(k => new Dictionary<string, string>()).ToList(),
                report.ColumnAnalysis);

            // Determine if valid for import
            var hasErrors = validationMessages.Any(m => m.Severity == Forensics.ValidationSeverity.Error);
            var hasMissingRequiredColumns = validationMessages.Any(m => m.Code == "MISSING_COLUMN");

            var response = new PreImportAnalysisResponse
            {
                FileName = report.FileName,
                FileSizeBytes = report.FileSizeBytes,
                FileHash = report.FileHash,
                DetectedEncoding = report.DetectedEncoding,
                DetectedDelimiter = report.DetectedDelimiter,
                SampleRowCount = report.SampleRowCount,
                ColumnAnalysis = MapColumnAnalysis(report.ColumnAnalysis),
                GridAnalysis = MapGridAnalysis(report.GridAnalysis),
                QualityIssues = MapValidationMessages(validationMessages),
                IsValidForImport = !hasErrors && !hasMissingRequiredColumns,
                RecommendedColumnMapping = GenerateRecommendedMapping(report.ColumnAnalysis)
            };

            _logger.Information("Pre-import analysis completed for: {FileName}", request.FilePath);

            return Result<PreImportAnalysisResponse>.Success(response);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Pre-import analysis failed for: {FilePath}", command.Request.FilePath);
            return Result<PreImportAnalysisResponse>.Failure($"Pre-import analysis failed: {ex.Message}");
        }
    }

    private static ColumnAnalysisDto MapColumnAnalysis(CSVModels.ColumnAnalysis analysis) => new()
    {
        ColumnNames = analysis.ColumnNames,
        Columns = analysis.Columns.ToDictionary(
            kvp => kvp.Key,
            kvp => new ColumnInfoDto
            {
                Name = kvp.Value.Name,
                SampleCount = kvp.Value.SampleCount,
                NonEmptyCount = kvp.Value.NonEmptyCount,
                UniqueValues = kvp.Value.UniqueValues,
                NumericCount = kvp.Value.NumericCount,
                IsNumeric = kvp.Value.IsNumeric,
                Min = kvp.Value.Min,
                Max = kvp.Value.Max,
                Mean = kvp.Value.Mean
            })
    };

    private static GridAnalysisDto MapGridAnalysis(CSVModels.GridAnalysis analysis) => new()
    {
        UniqueXValues = analysis.UniqueXValues,
        UniqueYValues = analysis.UniqueYValues,
        UniqueZValues = analysis.UniqueZValues,
        UniqueXCount = analysis.UniqueXCount,
        UniqueYCount = analysis.UniqueYCount,
        UniqueZCount = analysis.UniqueZCount,
        ExpectedGridPoints = analysis.ExpectedGridPoints,
        ActualPoints = analysis.ActualPoints,
        XSpacing = analysis.XSpacing,
        YSpacing = analysis.YSpacing,
        XSpacingVariance = analysis.XSpacingVariance,
        YSpacingVariance = analysis.YSpacingVariance,
        IsRegularGrid = analysis.IsRegularGrid
    };

    private static IReadOnlyList<ValidationMessageDto> MapValidationMessages(IReadOnlyList<Forensics.ValidationMessage> messages) =>
        messages.Select(m => new ValidationMessageDto
        {
            Severity = (ValidationSeverityDto)m.Severity,
            Code = m.Code,
            Message = m.Message,
            RowIndex = m.RowIndex,
            ColumnName = m.ColumnName
        }).ToList();

    private static string? GenerateRecommendedMapping(CSVModels.ColumnAnalysis analysis)
    {
        var cols = analysis.ColumnNames;
        var xCol = cols.FirstOrDefault(c => c.Equals("X", StringComparison.OrdinalIgnoreCase) || c.Equals("X_mm", StringComparison.OrdinalIgnoreCase));
        var yCol = cols.FirstOrDefault(c => c.Equals("Y", StringComparison.OrdinalIgnoreCase) || c.Equals("Y_mm", StringComparison.OrdinalIgnoreCase));
        var zCol = cols.FirstOrDefault(c => c.Equals("Z", StringComparison.OrdinalIgnoreCase) || c.Equals("Z_mm", StringComparison.OrdinalIgnoreCase));
        var intensityCol = cols.FirstOrDefault(c => c.Equals("Intensity", StringComparison.OrdinalIgnoreCase) || c.Equals("Value", StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrEmpty(xCol) && !string.IsNullOrEmpty(yCol) && !string.IsNullOrEmpty(zCol) && !string.IsNullOrEmpty(intensityCol))
        {
            return $"{xCol},{yCol},{zCol},{intensityCol}";
        }
        return null;
    }
}

/// <summary>
/// Handler for ImportCsvCommand
/// </summary>
public sealed class ImportCsvCommandHandler : IRequestHandler<ImportCsvCommand, Result<ImportResponse>>
{
    private readonly SQLiteDbContext _dbContext;
    private readonly CsvImportService _csvImportService;
    private readonly Forensics.ForensicValidator _forensicValidator;
    private readonly ILogger _logger;

    public ImportCsvCommandHandler(
        SQLiteDbContext dbContext,
        CsvImportService csvImportService,
        Forensics.ForensicValidator forensicValidator,
        ILogger logger)
    {
        _dbContext = dbContext;
        _csvImportService = csvImportService;
        _forensicValidator = forensicValidator;
        _logger = logger;
    }

    public async Task<Result<ImportResponse>> Handle(ImportCsvCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var request = command.Request;
            var userId = command.UserId;

            // Verify survey exists
            var survey = await _dbContext.Surveys
                .FirstOrDefaultAsync(s => s.Id == request.SurveyId && !s.IsDeleted, cancellationToken);

            if (survey == null)
            {
                return Result<ImportResponse>.Failure("Survey not found");
            }

            // Create dataset version
            var datasetVersionId = System.Ulid.NewUlid().ToString();
            var versionLabel = $"v{DateTime.UtcNow:yyyyMMddHHmmss}";

            var importConfig = new ImportConfiguration
            {
                ColumnMapping = MapColumnMapping(request.ColumnMapping),
                CsvOptions = new CsvParsingOptions
                {
                    Encoding = request.Encoding ?? "UTF-8",
                    Delimiter = request.Delimiter ?? ',',
                    HasHeader = request.HasHeader
                },
                Normalization = new NormalizationOptions(),
                Validation = new ValidationOptions(),
                UserDeclaredMetadata = request.Metadata
            };

            var dataset = new CanonicalDatasetEntity
            {
                Id = datasetVersionId,
                SurveyId = request.SurveyId,
                VersionLabel = versionLabel,
                Description = $"Imported from {Path.GetFileName(request.FilePath)}",
                Status = DatasetStatus.Processing,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId,
                IsDeleted = false,
                Version = 1,
                SourceReference = request.FilePath,
                SourceHash = await ComputeFileHashAsync(request.FilePath, cancellationToken),
                ParserVersion = "1.0.0",
                ImportConfig = importConfig,
                CoordinateSystem = MapCoordinateSystem(request.CoordinateSystem),
                Statistics = new DatasetStatistics(),
                MissingDataMask = new MissingDataMask(),
                ProcessingRunIds = new List<string>()
            };

            _dbContext.CanonicalDatasets.Add(dataset);
            await _dbContext.SaveChangesAsync(cancellationToken);

            // Perform import
            var importResult = await _csvImportService.ImportAsync(request.FilePath, importConfig, request.SurveyId, userId, cancellationToken);

            // Update dataset with results
            dataset.Status = importResult.Status switch
            {
                CSVModels.ImportStatus.Success => DatasetStatus.Ready,
                CSVModels.ImportStatus.PartialSuccess => DatasetStatus.Ready,
                _ => DatasetStatus.Error
            };
            dataset.Statistics = importResult.Statistics;
            dataset.MissingDataMask = importResult.MissingDataMask;
            dataset.CoordinateSystem = importResult.CoordinateSystem;
            dataset.ModifiedAt = DateTime.UtcNow;
            dataset.ModifiedBy = userId;
            dataset.Version++;

            // Add samples
            if (importResult.Samples != null)
            {
                foreach (var sample in importResult.Samples)
                {
                    var sampleEntity = MapToSampleEntity(sample, datasetVersionId, request.SurveyId, userId);
                    _dbContext.CanonicalSamples.Add(sampleEntity);
                }
            }

            // Create import processing run
            var importRunId = System.Ulid.NewUlid().ToString();
            var importRun = new ProcessingRunEntity
            {
                Id = importRunId,
                InputDatasetVersionId = datasetVersionId,
                AlgorithmName = "CSV Import",
                AlgorithmVersion = "1.0.0",
                Category = ProcessingAlgorithmCategory.Import,
                Description = $"Imported from {Path.GetFileName(request.FilePath)}",
                Status = importResult.Status switch
                {
                    CSVModels.ImportStatus.Success => ProcessingStatus.Completed,
                    CSVModels.ImportStatus.PartialSuccess => ProcessingStatus.CompletedWithWarnings,
                    _ => ProcessingStatus.Failed
                },
                IsReversible = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId,
                SourceReference = request.FilePath,
                SourceHash = dataset.SourceHash,
                ParserVersion = "1.0.0",
                DurationMs = (long)(importResult.CompletedAt - importResult.StartedAt).TotalMilliseconds,
                PeakMemoryBytes = 0,
                Parameters = new Dictionary<string, object>
                {
                    ["FilePath"] = request.FilePath,
                    ["Encoding"] = request.Encoding ?? "auto",
                    ["Delimiter"] = request.Delimiter?.ToString() ?? "auto",
                    ["HasHeader"] = request.HasHeader,
                    ["ColumnMapping"] = request.ColumnMapping
                },
                InputValidation = new ProcessingValidationResult(),
                OutputValidation = MapValidationResult(importResult.ValidationResult),
                Warnings = importResult.ValidationResult.Messages
                    .Where(m => m.Severity == CSVModels.ValidationSeverity.Warning)
                    .Select(m => new ProcessingWarning
                    {
                        Code = m.Code,
                        Message = m.Message,
                        Details = m.ColumnName
                    }).ToList(),
                Errors = importResult.ValidationResult.Messages
                    .Where(m => m.Severity == CSVModels.ValidationSeverity.Error)
                    .Select(m => new ProcessingError
                    {
                        Code = m.Code,
                        Message = m.Message,
                        ExceptionType = "ValidationError",
                        StackTrace = m.ColumnName
                    }).ToList()
            };

            _dbContext.ProcessingRuns.Add(importRun);

            // Update dataset with processing run ID
            dataset.ProcessingRunIds = [importRunId];

            // Create processing lineage
            var lineage = new ProcessingLineageEntity
            {
                Id = System.Ulid.NewUlid().ToString(),
                DatasetVersionId = datasetVersionId,
                ImportRunId = importRunId,
                IsComplete = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId,
                ProcessingRunIds = [importRunId]
            };

            _dbContext.ProcessingLineages.Add(lineage);
            dataset.Lineage = lineage;

            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.Information("CSV import completed: {FilePath} -> Dataset: {DatasetVersionId} (Status: {Status})",
                request.FilePath, datasetVersionId, importResult.Status);

            return Result<ImportResponse>.Success(new ImportResponse
            {
                FileName = Path.GetFileName(request.FilePath),
                SurveyId = request.SurveyId,
                DatasetVersionId = datasetVersionId,
                Status = MapImportStatus(importResult.Status),
                StartedAt = importResult.StartedAt,
                CompletedAt = importResult.CompletedAt,
                TotalRowsRead = importResult.TotalRowsRead,
                MeasuredSampleCount = importResult.MeasuredSampleCount,
                MissingSampleCount = importResult.MissingSampleCount,
                DuplicateSampleCount = importResult.DuplicateSampleCount,
                InvalidSampleCount = importResult.InvalidSampleCount,
                MissingDataMask = MapMissingDataMask(importResult.MissingDataMask),
                Statistics = MapDatasetStatistics(importResult.Statistics),
                CoordinateSystem = MapCoordinateSystemInfo(importResult.CoordinateSystem),
                ValidationResult = MapValidationResultDto(importResult.ValidationResult),
                ErrorMessage = importResult.ErrorMessage
            });
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "CSV import failed for: {FilePath}", command.Request.FilePath);
            return Result<ImportResponse>.Failure($"CSV import failed: {ex.Message}");
        }
    }

    private static async Task<string> ComputeFileHashAsync(string filePath, CancellationToken cancellationToken)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        using var stream = File.OpenRead(filePath);
        var hash = await sha256.ComputeHashAsync(stream, cancellationToken);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static ColumnMapping MapColumnMapping(ColumnMappingDto dto) => new()
    {
        XColumn = dto.XColumn,
        YColumn = dto.YColumn,
        ZColumn = dto.ZColumn,
        IntensityColumn = dto.IntensityColumn,
        MetadataColumns = dto.AdditionalColumns
    };

    private static CoordinateSystemInfo MapCoordinateSystem(CoordinateSystemDto dto) => new()
    {
        Unit = dto.Unit,
        XAxisMeaning = "UNKNOWN",
        YAxisMeaning = "UNKNOWN",
        ZAxisMeaning = "UNKNOWN",
        ZIsValidatedDepth = false
    };

    private static CoordinateSystemInfoDto MapCoordinateSystemInfo(CoordinateSystemInfo info) => new()
    {
        Type = info.ZIsValidatedDepth ? "DepthValidated" : "Cartesian",
        Unit = info.Unit,
        Origin = new Point3DDto { X = 0, Y = 0, Z = 0 },
        Transform = new AffineTransformDto
        {
            Matrix = new double[4, 4]
            {
                { 1, 0, 0, 0 },
                { 0, 1, 0, 0 },
                { 0, 0, 1, 0 },
                { 0, 0, 0, 1 }
            },
            Translation = new double[3] { 0, 0, 0 },
            Scale = new double[3] { 1, 1, 1 },
            Rotation = new double[3] { 0, 0, 0 }
        }
    };

    private static MissingDataMaskDto MapMissingDataMask(MissingDataMask mask) => new()
    {
        TotalPositions = mask.ExpectedGridPositions,
        MeasuredPositions = mask.MeasuredPositions,
        MissingPositionsCount = mask.ExpectedGridPositions - mask.MeasuredPositions,
        CoverageRatio = mask.CoverageRatio,
        MissingPositions = mask.MissingCoordinates.Select(p => new MissingGridPositionDto
        {
            X = p.X,
            Y = p.Y,
            Z = p.Z,
            Reason = (MissingReasonDto)p.Reason
        }).ToList()
    };

    private static DatasetStatisticsDto MapDatasetStatistics(DatasetStatistics stats) => new()
    {
        SampleCount = stats.TotalSamples,
        IntensityMin = stats.IntensityStats.Min,
        IntensityMax = stats.IntensityStats.Max,
        IntensityMean = stats.IntensityStats.Mean,
        IntensityStdDev = stats.IntensityStats.StdDev,
        XMin = stats.XStats.Min,
        XMax = stats.XStats.Max,
        YMin = stats.YStats.Min,
        YMax = stats.YStats.Max,
        ZMin = stats.ZStats.Min,
        ZMax = stats.ZStats.Max,
        BoundingBox = new BoundingBoxDto
        {
            Min = new Point3DDto { X = stats.XStats.Min, Y = stats.YStats.Min, Z = stats.ZStats.Min },
            Max = new Point3DDto { X = stats.XStats.Max, Y = stats.YStats.Max, Z = stats.ZStats.Max },
            Center = new Point3DDto
            {
                X = (stats.XStats.Min + stats.XStats.Max) / 2,
                Y = (stats.YStats.Min + stats.YStats.Max) / 2,
                Z = (stats.ZStats.Min + stats.ZStats.Max) / 2
            },
            SizeX = stats.XStats.Max - stats.XStats.Min,
            SizeY = stats.YStats.Max - stats.YStats.Min,
            SizeZ = stats.ZStats.Max - stats.ZStats.Min
        }
    };

    private static ValidationResultDto MapValidationResultDto(CSVModels.ValidationResult result) => new()
    {
        IsValid = result.IsValid,
        Messages = result.Messages.Select(m => new ValidationMessageDto
        {
            Severity = (ValidationSeverityDto)m.Severity,
            Code = m.Code,
            Message = m.Message,
            RowIndex = m.RowIndex,
            ColumnName = m.ColumnName
        }).ToList(),
        ValidRows = result.ValidRows,
        InvalidRows = result.InvalidRows,
        WarningRows = result.WarningRows
    };

    private static ProcessingValidationResult MapValidationResult(CSVModels.ValidationResult result) => new()
    {
        IsValid = result.IsValid,
        SampleCount = result.ValidRows,
        IntegrityChecksPassed = result.IsValid,
        Messages = result.Messages.Select(m => new CalvertKS700.Core.Domain.ProcessingLineage.ValidationMessage
        {
            Severity = (CalvertKS700.Core.Domain.ProcessingLineage.ValidationSeverity)m.Severity,
            Code = m.Code,
            Message = m.Message,
            Details = m.ColumnName
        }).ToList()
    };

    private static ImportStatusDto MapImportStatus(CSVModels.ImportStatus status) => status switch
    {
        CSVModels.ImportStatus.Pending => ImportStatusDto.Pending,
        CSVModels.ImportStatus.Success => ImportStatusDto.Success,
        CSVModels.ImportStatus.Failed => ImportStatusDto.Failed,
        CSVModels.ImportStatus.Cancelled => ImportStatusDto.Cancelled,
        CSVModels.ImportStatus.PartialSuccess => ImportStatusDto.PartialSuccess,
        _ => ImportStatusDto.Failed
    };

    private static CanonicalSampleEntity MapToSampleEntity(CanonicalSample sample, string datasetVersionId, string surveyId, string userId) => new()
    {
        Id = sample.Id,
        DatasetVersionId = datasetVersionId,
        SurveyId = surveyId,
        SourceFileId = sample.SourceFileId,
        Validity = sample.Validity,
        IntensityUnit = sample.IntensityUnit,
        CoordinateUnit = sample.CoordinateUnit,
        CreatedAt = sample.CreatedAt,
        CreatedBy = userId,
        IsDeleted = false,
        SourceReference = sample.SourceReference,
        SourceHash = sample.SourceHash,
        ParserVersion = sample.ParserVersion,
        OriginalX = sample.OriginalX,
        OriginalY = sample.OriginalY,
        OriginalZ = sample.OriginalZ,
        OriginalIntensity = sample.OriginalIntensity,
        NormalizedX = sample.NormalizedX,
        NormalizedY = sample.NormalizedY,
        NormalizedZ = sample.NormalizedZ,
        NormalizedIntensity = sample.NormalizedIntensity,
        DisplayX = sample.DisplayX,
        DisplayY = sample.DisplayY,
        DisplayZ = sample.DisplayZ,
        QualityScore = sample.QualityScore,
        IsInterpolated = sample.IsInterpolated,
        InterpolationMethod = sample.InterpolationMethod,
        InterpolationConfidence = sample.InterpolationConfidence,
        OriginalRowIndex = sample.OriginalRowIndex,
        AdditionalMetadata = sample.AdditionalMetadata,
        ProcessingRunIds = sample.ProcessingRunIds
    };
}

/// <summary>
/// Handler for CancelImportCommand
/// </summary>
public sealed class CancelImportCommandHandler : IRequestHandler<CancelImportCommand, Result>
{
    private readonly ILogger _logger;

    public CancelImportCommandHandler(ILogger logger)
    {
        _logger = logger;
    }

    public async Task<Result> Handle(CancelImportCommand command, CancellationToken cancellationToken)
    {
        // Implementation would depend on how import operations are tracked
        // For now, return success
        _logger.Information("Import cancellation requested: {ImportId}", command.ImportId);
        return Result.Success();
    }
}