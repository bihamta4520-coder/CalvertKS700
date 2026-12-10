using System.ComponentModel.DataAnnotations;

namespace CalvertKS700.Application.DTOs;

/// <summary>
/// Survey data transfer object
/// </summary>
public sealed record SurveyDto
{
    public string Id { get; init; } = string.Empty;
    public string ProjectId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public DateTime? AcquisitionDate { get; init; }
    public string OperatorNotes { get; init; } = string.Empty;
    public SurveyStatusDto Status { get; init; }
    public DateTime CreatedAt { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
    public DateTime? ModifiedAt { get; init; }
    public string? ModifiedBy { get; init; }
    public IReadOnlyList<string> Tags { get; init; } = [];

    // Device metadata
    public DeviceMetadataDto Device { get; init; } = new();
    // Survey geometry
    public SurveyGeometryDto Geometry { get; init; } = new();

    // Provenance
    public string SourceReference { get; init; } = string.Empty;
    public string SourceHash { get; init; } = string.Empty;
    public string ParserVersion { get; init; } = string.Empty;

    public int DatasetCount { get; init; }
}

/// <summary>
/// Survey status for DTO
/// </summary>
public enum SurveyStatusDto
{
    Imported = 0,
    Validated = 1,
    Processing = 2,
    Completed = 3,
    Failed = 4
}

/// <summary>
/// Device metadata DTO
/// </summary>
public sealed record DeviceMetadataDto
{
    public string DeviceModel { get; init; } = string.Empty;
    public string SerialNumber { get; init; } = string.Empty;
    public string FirmwareVersion { get; init; } = string.Empty;
    public string CalibrationDate { get; init; } = string.Empty;
    public string CalibrationCertificate { get; init; } = string.Empty;
    public IReadOnlyDictionary<string, string> AdditionalProperties { get; init; } = new Dictionary<string, string>();
}

/// <summary>
/// Survey geometry DTO
/// </summary>
public sealed record SurveyGeometryDto
{
    public double OriginX { get; init; }
    public double OriginY { get; init; }
    public double OriginZ { get; init; }
    public double RotationX { get; init; }
    public double RotationY { get; init; }
    public double RotationZ { get; init; }
    public double ScaleFactor { get; init; } = 1.0;
    public string CoordinateSystem { get; init; } = string.Empty;
    public string Unit { get; init; } = "mm";
}

/// <summary>
/// Create survey request
/// </summary>
public sealed record CreateSurveyRequest
{
    [Required]
    public string ProjectId { get; init; } = string.Empty;

    [Required]
    [MaxLength(256)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(2000)]
    public string Description { get; init; } = string.Empty;

    public DateTime? AcquisitionDate { get; init; }

    [MaxLength(5000)]
    public string OperatorNotes { get; init; } = string.Empty;

    public DeviceMetadataDto Device { get; init; } = new();
    public SurveyGeometryDto Geometry { get; init; } = new();

    public IReadOnlyList<string> Tags { get; init; } = [];

    // Provenance
    public string SourceReference { get; init; } = string.Empty;
    public string SourceHash { get; init; } = string.Empty;
    public string ParserVersion { get; init; } = string.Empty;
}

/// <summary>
/// Update survey request
/// </summary>
public sealed record UpdateSurveyRequest
{
    public string Id { get; init; } = string.Empty;

    [MaxLength(256)]
    public string? Name { get; init; }

    [MaxLength(2000)]
    public string? Description { get; init; }

    public DateTime? AcquisitionDate { get; init; }

    [MaxLength(5000)]
    public string? OperatorNotes { get; init; }

    public SurveyStatusDto? Status { get; init; }

    public DeviceMetadataDto? Device { get; init; }
    public SurveyGeometryDto? Geometry { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }
}

/// <summary>
/// Survey list item for listings
/// </summary>
public sealed record SurveyListItem
{
    public string Id { get; init; } = string.Empty;
    public string ProjectId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public SurveyStatusDto Status { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? ModifiedAt { get; init; }
    public int DatasetCount { get; init; }
}