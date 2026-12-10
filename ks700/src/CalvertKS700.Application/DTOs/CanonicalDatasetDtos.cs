using System.ComponentModel.DataAnnotations;

namespace CalvertKS700.Application.DTOs;

/// <summary>
/// Canonical dataset version DTO
/// </summary>
public sealed record CanonicalDatasetVersionDto
{
    public string Id { get; init; } = string.Empty;
    public string SurveyId { get; init; } = string.Empty;
    public string VersionLabel { get; init; } = "v1.0";
    public string Description { get; init; } = string.Empty;
    public string? ParentDatasetVersionId { get; init; }
    public DatasetStatusDto Status { get; init; }
    public DateTime CreatedAt { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
    public DateTime? ModifiedAt { get; init; }
    public string? ModifiedBy { get; init; }

    // Import configuration
    public ImportConfigurationDto ImportConfig { get; init; } = new();
    // Coordinate system
    public CoordinateSystemInfoDto CoordinateSystem { get; init; } = new();
    // Statistics
    public DatasetStatisticsDto Statistics { get; init; } = new();
    // Missing data mask
    public MissingDataMaskDto MissingDataMask { get; init; } = new();
    // Processing run IDs
    public IReadOnlyList<string> ProcessingRunIds { get; init; } = [];

    // Provenance
    public string SourceReference { get; init; } = string.Empty;
    public string SourceHash { get; init; } = string.Empty;
    public string ParserVersion { get; init; } = string.Empty;

    public int AnomalyCount { get; init; }
    public int HypothesisCount { get; init; }
}

/// <summary>
/// Dataset status DTO
/// </summary>
public enum DatasetStatusDto
{
    Pending = 0,
    Ready = 1,
    Processing = 2,
    Validated = 3,
    Archived = 4,
    Failed = 5
}

/// <summary>
/// Import configuration DTO
/// </summary>
public sealed record ImportConfigurationDto
{
    public string FileName { get; init; } = string.Empty;
    public string Encoding { get; init; } = "UTF-8";
    public char Delimiter { get; init; } = ',';
    public bool HasHeader { get; init; } = true;
    public ColumnMappingDto ColumnMapping { get; init; } = new();
    public CoordinateSystemDto CoordinateSystem { get; init; } = new();
    public string IntensityUnit { get; init; } = "UNKNOWN";
    public string CoordinateUnit { get; init; } = "mm";
    public IReadOnlyDictionary<string, string> Metadata { get; init; } = new Dictionary<string, string>();
}

/// <summary>
/// Create dataset version request
/// </summary>
public sealed record CreateDatasetVersionRequest
{
    [Required]
    public string SurveyId { get; init; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string VersionLabel { get; init; } = "v1.0";

    [MaxLength(2000)]
    public string Description { get; init; } = string.Empty;

    public string? ParentDatasetVersionId { get; init; }

    [Required]
    public ImportConfigurationDto ImportConfig { get; init; } = new();
}

/// <summary>
/// Update dataset version request
/// </summary>
public sealed record UpdateDatasetVersionRequest
{
    public string Id { get; init; } = string.Empty;

    [MaxLength(50)]
    public string? VersionLabel { get; init; }

    [MaxLength(2000)]
    public string? Description { get; init; }

    public DatasetStatusDto? Status { get; init; }
}

/// <summary>
/// Dataset version list item
/// </summary>
public sealed record DatasetVersionListItem
{
    public string Id { get; init; } = string.Empty;
    public string SurveyId { get; init; } = string.Empty;
    public string VersionLabel { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public DatasetStatusDto Status { get; init; }
    public DateTime CreatedAt { get; init; }
    public int SampleCount { get; init; }
    public int AnomalyCount { get; init; }
    public int HypothesisCount { get; init; }
}