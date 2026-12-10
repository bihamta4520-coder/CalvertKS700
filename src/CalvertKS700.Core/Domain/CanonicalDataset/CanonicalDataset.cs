using CalvertKS700.Core.Common;
using CalvertKS700.Core.Common.Interfaces;

namespace CalvertKS700.Core.Domain.CanonicalDataset;

/// <summary>
/// Represents a versioned Canonical Analysis Dataset
/// This is the single source of truth for all downstream outputs
/// </summary>
public sealed record CanonicalDataset : VersionedEntityBase<CanonicalDataset>, IProvenanceTracked
{
    /// <summary>
    /// Parent survey identifier
    /// </summary>
    public string SurveyId { get; init; } = string.Empty;

    /// <summary>
    /// Dataset version identifier (human-readable, e.g., "v1.0", "v2.3")
    /// </summary>
    public string VersionLabel { get; init; } = "v1.0";

    /// <summary>
    /// Description of this dataset version
    /// </summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>
    /// Parent dataset version ID (for lineage tracking)
    /// </summary>
    public string? ParentDatasetVersionId { get; init; }

    /// <summary>
    /// Import configuration that produced this dataset
    /// </summary>
    public ImportConfiguration ImportConfig { get; init; } = new();

    /// <summary>
    /// Coordinate system information
    /// </summary>
    public CoordinateSystemInfo CoordinateSystem { get; init; } = new();

    /// <summary>
    /// Dataset statistics
    /// </summary>
    public DatasetStatistics Statistics { get; init; } = new();

    /// <summary>
    /// Missing data mask - coordinates that have no measured samples
    /// </summary>
    public MissingDataMask MissingDataMask { get; init; } = new();

    /// <summary>
    /// Processing runs applied to this dataset
    /// </summary>
    public IReadOnlyList<string> ProcessingRunIds { get; init; } = [];

    /// <summary>
    /// Dataset status
    /// </summary>
    public DatasetStatus Status { get; init; } = DatasetStatus.Ready;

    // IProvenanceTracked implementation
    public string SourceReference { get; init; } = string.Empty;
    public string SourceHash { get; init; } = string.Empty;
    public string ParserVersion { get; init; } = string.Empty;

    /// <summary>
    /// Creates a new canonical dataset from import
    /// </summary>
    public static CanonicalDataset CreateFromImport(
        string surveyId,
        ImportConfiguration importConfig,
        CoordinateSystemInfo coordinateSystem,
        DatasetStatistics statistics,
        MissingDataMask missingDataMask,
        string sourceReference,
        string sourceHash,
        string parserVersion,
        string createdBy)
    {
        return new CanonicalDataset
        {
            SurveyId = surveyId,
            ImportConfig = importConfig,
            CoordinateSystem = coordinateSystem,
            Statistics = statistics,
            MissingDataMask = missingDataMask,
            SourceReference = sourceReference,
            SourceHash = sourceHash,
            ParserVersion = parserVersion,
            CreatedBy = createdBy,
            VersionLabel = "v1.0",
            Status = DatasetStatus.Ready
        };
    }

    /// <summary>
    /// Creates a new dataset version from a processing run (derived dataset)
    /// </summary>
    public static CanonicalDataset CreateDerived(
        string surveyId,
        string parentDatasetVersionId,
        CanonicalDataset parentDataset,
        ImportConfiguration importConfig,
        CoordinateSystemInfo coordinateSystem,
        DatasetStatistics statistics,
        MissingDataMask missingDataMask,
        string processingRunId,
        string description,
        string createdBy)
    {
        // Parse parent version and increment
        var parentVersion = parentDataset.VersionLabel;
        var newVersionLabel = IncrementVersion(parentVersion);

        return new CanonicalDataset
        {
            SurveyId = surveyId,
            ParentDatasetVersionId = parentDatasetVersionId,
            VersionLabel = newVersionLabel,
            Description = description,
            ImportConfig = importConfig,
            CoordinateSystem = coordinateSystem,
            Statistics = statistics,
            MissingDataMask = missingDataMask,
            ProcessingRunIds = parentDataset.ProcessingRunIds.Append(processingRunId).ToArray(),
            SourceReference = parentDataset.SourceReference,
            SourceHash = parentDataset.SourceHash,
            ParserVersion = parentDataset.ParserVersion,
            CreatedBy = createdBy,
            Status = DatasetStatus.Ready
        };
    }

    /// <summary>
    /// Increments a semantic version label (e.g., "v1.0" -> "v1.1", "v2.3" -> "v2.4")
    /// </summary>
    private static string IncrementVersion(string versionLabel)
    {
        if (string.IsNullOrWhiteSpace(versionLabel) || !versionLabel.StartsWith("v"))
            return "v1.0";

        var versionPart = versionLabel[1..];
        var parts = versionPart.Split('.');

        if (parts.Length >= 2 && int.TryParse(parts[^1], out var minor))
        {
            parts[^1] = (minor + 1).ToString();
            return "v" + string.Join(".", parts);
        }

        return versionLabel + ".1";
    }

    /// <summary>
    /// Returns a new dataset with updated statistics
    /// </summary>
    public CanonicalDataset WithStatistics(DatasetStatistics statistics, string modifiedBy)
    {
        return this with
        {
            Statistics = statistics,
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }

    /// <summary>
    /// Returns a new dataset with added processing run
    /// </summary>
    public CanonicalDataset WithProcessingRun(string processingRunId, string modifiedBy)
    {
        return this with
        {
            ProcessingRunIds = ProcessingRunIds.Append(processingRunId).Distinct().ToArray(),
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }

    /// <summary>
    /// Returns a new dataset with updated status
    /// </summary>
    public CanonicalDataset WithStatus(DatasetStatus status, string modifiedBy)
    {
        return this with
        {
            Status = status,
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }
}

/// <summary>
/// Import configuration used to create a dataset
/// </summary>
public sealed record ImportConfiguration
{
    /// <summary>
    /// Column mapping used during import
    /// </summary>
    public ColumnMapping ColumnMapping { get; init; } = new();

    /// <summary>
    /// CSV parsing options
    /// </summary>
    public CsvParsingOptions CsvOptions { get; init; } = new();

    /// <summary>
    /// Coordinate normalization applied
    /// </summary>
    public NormalizationOptions Normalization { get; init; } = new();

    /// <summary>
    /// Validation rules applied
    /// </summary>
    public ValidationOptions Validation { get; init; } = new();

    /// <summary>
    /// User-declared metadata at import time
    /// </summary>
    public IReadOnlyDictionary<string, string> UserDeclaredMetadata { get; init; } = new Dictionary<string, string>();
}

/// <summary>
/// Column mapping from source CSV to canonical fields
/// </summary>
public sealed record ColumnMapping
{
    /// <summary>
    /// Source column name for X coordinate
    /// </summary>
    public string XColumn { get; init; } = "X";

    /// <summary>
    /// Source column name for Y coordinate
    /// </summary>
    public string YColumn { get; init; } = "Y";

    /// <summary>
    /// Source column name for Z coordinate
    /// </summary>
    public string ZColumn { get; init; } = "Z";

    /// <summary>
    /// Source column name for intensity
    /// </summary>
    public string IntensityColumn { get; init; } = "Intensity";

    /// <summary>
    /// Additional metadata columns
    /// </summary>
    public IReadOnlyDictionary<string, string> MetadataColumns { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// Whether mapping was user-confirmed
    /// </summary>
    public bool UserConfirmed { get; init; }
}

/// <summary>
/// CSV parsing options
/// </summary>
public sealed record CsvParsingOptions
{
    /// <summary>
    /// Detected encoding
    /// </summary>
    public string Encoding { get; init; } = "UTF-8";

    /// <summary>
    /// Detected delimiter
    /// </summary>
    public char Delimiter { get; init; } = ',';

    /// <summary>
    /// Decimal separator
    /// </summary>
    public char DecimalSeparator { get; init; } = '.';

    /// <summary>
    /// Whether file has header row
    /// </summary>
    public bool HasHeader { get; init; } = true;

    /// <summary>
    /// Number of header rows to skip
    /// </summary>
    public int HeaderRowCount { get; init; } = 1;

    /// <summary>
    /// Comment character
    /// </summary>
    public char? CommentChar { get; init; }
}

/// <summary>
/// Coordinate normalization options
/// </summary>
public sealed record NormalizationOptions
{
    /// <summary>
    /// Whether to center coordinates at origin
    /// </summary>
    public bool CenterAtOrigin { get; init; } = false;

    /// <summary>
    /// Whether to scale coordinates
    /// </summary>
    public bool ScaleCoordinates { get; init; } = false;

    /// <summary>
    /// Scale factor if scaling enabled
    /// </summary>
    public double ScaleFactor { get; init; } = 1.0;

    /// <summary>
    /// Axis swap/inversion mapping
    /// </summary>
    public AxisMapping AxisMapping { get; init; } = new();
}

/// <summary>
/// Axis mapping for coordinate transformation
/// </summary>
public sealed record AxisMapping
{
    /// <summary>
    /// Source axis for output X
    /// </summary>
    public SourceAxis OutputX { get; init; } = SourceAxis.X;

    /// <summary>
    /// Source axis for output Y
    /// </summary>
    public SourceAxis OutputY { get; init; } = SourceAxis.Y;

    /// <summary>
    /// Source axis for output Z
    /// </summary>
    public SourceAxis OutputZ { get; init; } = SourceAxis.Z;

    /// <summary>
    /// Whether to invert X axis
    /// </summary>
    public bool InvertX { get; init; } = false;

    /// <summary>
    /// Whether to invert Y axis
    /// </summary>
    public bool InvertY { get; init; } = false;

    /// <summary>
    /// Whether to invert Z axis
    /// </summary>
    public bool InvertZ { get; init; } = false;
}

/// <summary>
/// Source axis enumeration
/// </summary>
public enum SourceAxis
{
    X, Y, Z
}

/// <summary>
/// Validation options
/// </summary>
public sealed record ValidationOptions
{
    /// <summary>
    /// Whether to check for duplicates
    /// </summary>
    public bool CheckDuplicates { get; init; } = true;

    /// <summary>
    /// Whether to check for non-finite values
    /// </summary>
    public bool CheckNonFinite { get; init; } = true;

    /// <summary>
    /// Whether to check grid completeness
    /// </summary>
    public bool CheckGridCompleteness { get; init; } = true;

    /// <summary>
    /// Outlier detection method
    /// </summary>
    public OutlierDetectionMethod OutlierDetection { get; init; } = OutlierDetectionMethod.None;

    /// <summary>
    /// Outlier threshold (e.g., 3.0 for 3-sigma)
    /// </summary>
    public double OutlierThreshold { get; init; } = 3.0;
}

/// <summary>
/// Outlier detection methods
/// </summary>
public enum OutlierDetectionMethod
{
    None,
    ZScore,
    ModifiedZScore,
    IQR,
    IsolationForest
}

/// <summary>
/// Coordinate system information
/// </summary>
public sealed record CoordinateSystemInfo
{
    /// <summary>
    /// Coordinate unit (e.g., "m", "cm", "ft", "UNKNOWN")
    /// </summary>
    public string Unit { get; init; } = "UNKNOWN";

    /// <summary>
    /// X axis meaning (e.g., "Easting", "Column", "UNKNOWN")
    /// </summary>
    public string XAxisMeaning { get; init; } = "UNKNOWN";

    /// <summary>
    /// Y axis meaning (e.g., "Northing", "Row", "UNKNOWN")
    /// </summary>
    public string YAxisMeaning { get; init; } = "UNKNOWN";

    /// <summary>
    /// Z axis meaning (e.g., "Depth", "Time", "Elevation", "UNKNOWN")
    /// </summary>
    public string ZAxisMeaning { get; init; } = "UNKNOWN";

    /// <summary>
    /// Whether Z represents physical depth (validated)
    /// </summary>
    public bool ZIsValidatedDepth { get; init; } = false;

    /// <summary>
    /// Depth calibration reference (if Z is validated depth)
    /// </summary>
    public DepthCalibration? DepthCalibration { get; init; }

    /// <summary>
    /// Coordinate reference system (if known)
    /// </summary>
    public string? CRS { get; init; }
}

/// <summary>
/// Depth calibration information
/// </summary>
public sealed record DepthCalibration
{
    /// <summary>
    /// Calibration method used
    /// </summary>
    public string Method { get; init; } = string.Empty;

    /// <summary>
    /// Propagation velocity (m/ns) for radar
    /// </summary>
    public double? PropagationVelocity { get; init; }

    /// <summary>
    /// Time-zero offset (ns)
    /// </summary>
    public double? TimeZeroOffset { get; init; }

    /// <summary>
    /// Calibration date
    /// </summary>
    public DateTime? CalibrationDate { get; init; }

    /// <summary>
    /// Calibration reference/standard
    /// </summary>
    public string Reference { get; init; } = string.Empty;

    /// <summary>
    /// Uncertainty estimate
    /// </summary>
    public double? Uncertainty { get; init; }
}

/// <summary>
/// Dataset statistics
/// </summary>
public sealed record DatasetStatistics
{
    /// <summary>
    /// Total sample count
    /// </summary>
    public int TotalSamples { get; init; }

    /// <summary>
    /// Measured sample count
    /// </summary>
    public int MeasuredSamples { get; init; }

    /// <summary>
    /// Missing sample count
    /// </summary>
    public int MissingSamples { get; init; }

    /// <summary>
    /// Interpolated sample count
    /// </summary>
    public int InterpolatedSamples { get; init; }

    /// <summary>
    /// Duplicate sample count
    /// </summary>
    public int DuplicateSamples { get; init; }

    /// <summary>
    /// Invalid sample count
    /// </summary>
    public int InvalidSamples { get; init; }

    /// <summary>
    /// Intensity statistics
    /// </summary>
    public ValueStatistics IntensityStats { get; init; } = new();

    /// <summary>
    /// X coordinate statistics
    /// </summary>
    public ValueStatistics XStats { get; init; } = new();

    /// <summary>
    /// Y coordinate statistics
    /// </summary>
    public ValueStatistics YStats { get; init; } = new();

    /// <summary>
    /// Z coordinate statistics
    /// </summary>
    public ValueStatistics ZStats { get; init; } = new();

    /// <summary>
    /// Unique coordinate counts
    /// </summary>
    public int UniqueXCount { get; init; }
    public int UniqueYCount { get; init; }
    public int UniqueZCount { get; init; }

    /// <summary>
    /// Grid regularity score (0.0 to 1.0)
    /// </summary>
    public double GridRegularityScore { get; init; }
}

/// <summary>
/// Basic value statistics
/// </summary>
public sealed record ValueStatistics
{
    public double Min { get; init; }
    public double Max { get; init; }
    public double Mean { get; init; }
    public double Median { get; init; }
    public double StdDev { get; init; }
    public double Variance { get; init; }
    public double Q1 { get; init; }
    public double Q3 { get; init; }
    public double IQR { get; init; }
}

/// <summary>
/// Missing data mask for tracking grid completeness
/// </summary>
public sealed record MissingDataMask
{
    /// <summary>
    /// Missing coordinate combinations (X, Y, Z)
    /// </summary>
    public IReadOnlyList<MissingCoordinate> MissingCoordinates { get; init; } = [];

    /// <summary>
    /// Total expected grid positions
    /// </summary>
    public int ExpectedGridPositions { get; init; }

    /// <summary>
    /// Actually measured positions
    /// </summary>
    public int MeasuredPositions { get; init; }

    /// <summary>
    /// Coverage ratio (0.0 to 1.0)
    /// </summary>
    public double CoverageRatio { get; init; }

    /// <summary>
    /// Whether the grid is regular enough for structured representation
    /// </summary>
    public bool SupportsStructuredGrid { get; init; }
}

/// <summary>
/// A missing coordinate position
/// </summary>
public sealed record MissingCoordinate
{
    public double X { get; init; }
    public double Y { get; init; }
    public double Z { get; init; }
    public MissingReason Reason { get; init; } = MissingReason.Unknown;
}

/// <summary>
/// Reason for missing data
/// </summary>
public enum MissingReason
{
    Unknown,
    NotAcquired,
    AcquisitionError,
    FilteredOut,
    OutlierRemoved,
    UserExcluded
}

/// <summary>
/// Dataset status
/// </summary>
public enum DatasetStatus
{
    Ready,
    Processing,
    Error,
    Archived,
    Superseded
}