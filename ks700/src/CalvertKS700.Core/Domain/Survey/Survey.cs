using CalvertKS700.Core.Common;
using CalvertKS700.Core.Common.Interfaces;

namespace CalvertKS700.Core.Domain.Survey;

/// <summary>
/// Represents a single survey within a project
/// A survey corresponds to a data acquisition session with specific device settings
/// </summary>
public sealed record Survey : VersionedEntityBase<Survey>, IProvenanceTracked
{
    /// <summary>
    /// Parent project identifier
    /// </summary>
    public string ProjectId { get; init; } = string.Empty;

    /// <summary>
    /// Human-readable survey name
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Optional survey description
    /// </summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>
    /// Survey acquisition date/time (UTC)
    /// </summary>
    public DateTime? AcquisitionDate { get; init; }

    /// <summary>
    /// Device metadata
    /// </summary>
    public DeviceMetadata Device { get; init; } = new();

    /// <summary>
    /// Survey geometry and coordinate information
    /// </summary>
    public SurveyGeometry Geometry { get; init; } = new();

    /// <summary>
    /// Operator notes
    /// </summary>
    public string OperatorNotes { get; init; } = string.Empty;

    /// <summary>
    /// Survey status
    /// </summary>
    public SurveyStatus Status { get; init; } = SurveyStatus.Imported;

    /// <summary>
    /// Tags for categorization
    /// </summary>
    public IReadOnlyList<string> Tags { get; init; } = [];

    // IProvenanceTracked implementation
    public string SourceReference { get; init; } = string.Empty;
    public string SourceHash { get; init; } = string.Empty;
    public string ParserVersion { get; init; } = string.Empty;

    /// <summary>
    /// Creates a new survey
    /// </summary>
    public static Survey Create(string projectId, string name, string sourceReference, string sourceHash, string parserVersion, string createdBy)
    {
        return new Survey
        {
            ProjectId = projectId,
            Name = name,
            SourceReference = sourceReference,
            SourceHash = sourceHash,
            ParserVersion = parserVersion,
            CreatedBy = createdBy,
            Status = SurveyStatus.Imported
        };
    }

    /// <summary>
    /// Returns a new survey with updated device metadata
    /// </summary>
    public Survey WithDevice(DeviceMetadata device, string modifiedBy)
    {
        return this with
        {
            Device = device,
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }

    /// <summary>
    /// Returns a new survey with updated geometry
    /// </summary>
    public Survey WithGeometry(SurveyGeometry geometry, string modifiedBy)
    {
        return this with
        {
            Geometry = geometry,
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }

    /// <summary>
    /// Returns a new survey with updated status
    /// </summary>
    public Survey WithStatus(SurveyStatus status, string modifiedBy)
    {
        return this with
        {
            Status = status,
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }

    /// <summary>
    /// Returns a new survey with updated operator notes
    /// </summary>
    public Survey WithOperatorNotes(string notes, string modifiedBy)
    {
        return this with
        {
            OperatorNotes = notes,
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }
}

/// <summary>
/// Device metadata for KS700 surveys
/// All fields are optional - unknown values remain UNKNOWN
/// </summary>
public sealed record DeviceMetadata
{
    /// <summary>
    /// Device model (e.g., "KS700")
    /// </summary>
    public string Model { get; init; } = "UNKNOWN";

    /// <summary>
    /// Serial number or reference
    /// </summary>
    public string SerialReference { get; init; } = "UNKNOWN";

    /// <summary>
    /// Firmware/software version
    /// </summary>
    public string FirmwareVersion { get; init; } = "UNKNOWN";

    /// <summary>
    /// Scan date/time as reported by device
    /// </summary>
    public DateTime? ScanDateTime { get; init; }

    /// <summary>
    /// Row spacing (distance between scan lines)
    /// </summary>
    public double? RowSpacing { get; init; }

    /// <summary>
    /// Point spacing (distance between points along a line)
    /// </summary>
    public double? PointSpacing { get; init; }

    /// <summary>
    /// Scan orientation
    /// </summary>
    public string ScanOrientation { get; init; } = "UNKNOWN";

    /// <summary>
    /// Frequency settings
    /// </summary>
    public string FrequencySettings { get; init; } = "UNKNOWN";

    /// <summary>
    /// Delta parameter
    /// </summary>
    public string Delta { get; init; } = "UNKNOWN";

    /// <summary>
    /// Kb/Ground profile
    /// </summary>
    public string KbProfile { get; init; } = "UNKNOWN";

    /// <summary>
    /// Calibration profile
    /// </summary>
    public string CalibrationProfile { get; init; } = "UNKNOWN";

    /// <summary>
    /// Additional device-specific parameters
    /// </summary>
    public IReadOnlyDictionary<string, string> AdditionalParameters { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// Creates default UNKNOWN device metadata
    /// </summary>
    public static DeviceMetadata Unknown() => new();
}

/// <summary>
/// Survey geometry and coordinate bounds
/// </summary>
public sealed record SurveyGeometry
{
    /// <summary>
    /// Minimum X coordinate
    /// </summary>
    public double MinX { get; init; }

    /// <summary>
    /// Maximum X coordinate
    /// </summary>
    public double MaxX { get; init; }

    /// <summary>
    /// Minimum Y coordinate
    /// </summary>
    public double MinY { get; init; }

    /// <summary>
    /// Maximum Y coordinate
    /// </summary>
    public double MaxY { get; init; }

    /// <summary>
    /// Minimum Z coordinate
    /// </summary>
    public double MinZ { get; init; }

    /// <summary>
    /// Maximum Z coordinate
    /// </summary>
    public double MaxZ { get; init; }

    /// <summary>
    /// Number of unique X positions
    /// </summary>
    public int UniqueXCount { get; init; }

    /// <summary>
    /// Number of unique Y positions
    /// </summary>
    public int UniqueYCount { get; init; }

    /// <summary>
    /// Number of unique Z positions
    /// </summary>
    public int UniqueZCount { get; init; }

    /// <summary>
    /// Total sample count
    /// </summary>
    public int SampleCount { get; init; }

    /// <summary>
    /// Estimated grid spacing in X direction (if regular)
    /// </summary>
    public double? EstimatedGridSpacingX { get; init; }

    /// <summary>
    /// Estimated grid spacing in Y direction (if regular)
    /// </summary>
    public double? EstimatedGridSpacingY { get; init; }

    /// <summary>
    /// Whether the survey appears to be on a regular grid
    /// </summary>
    public bool IsRegularGrid { get; init; }

    /// <summary>
    /// Coordinate unit (if known), otherwise "UNKNOWN"
    /// </summary>
    public string CoordinateUnit { get; init; } = "UNKNOWN";

    /// <summary>
    /// Z axis meaning (if known), otherwise "UNKNOWN"
    /// </summary>
    public string ZAxisMeaning { get; init; } = "UNKNOWN";

    /// <summary>
    /// Creates empty geometry
    /// </summary>
    public static SurveyGeometry Empty() => new();
}

/// <summary>
/// Survey processing status
/// </summary>
public enum SurveyStatus
{
    /// <summary>
    /// Survey data imported but not yet processed
    /// </summary>
    Imported,

    /// <summary>
    /// Survey is being processed
    /// </summary>
    Processing,

    /// <summary>
    /// Survey has been processed and has canonical dataset
    /// </summary>
    Processed,

    /// <summary>
    /// Survey has processing errors
    /// </summary>
    Error,

    /// <summary>
    /// Survey is archived
    /// </summary>
    Archived
}