using CalvertKS700.Core.Common;
using CalvertKS700.Core.Common.Interfaces;

namespace CalvertKS700.Core.Domain.CanonicalDataset;

/// <summary>
/// Represents a single sample in the Canonical Analysis Dataset
/// This is the single source of truth for all analysis outputs
/// </summary>
public sealed record CanonicalSample : EntityBase<CanonicalSample>, IProvenanceTracked
{
    /// <summary>
    /// Parent dataset version identifier
    /// </summary>
    public string DatasetVersionId { get; init; } = string.Empty;

    /// <summary>
    /// Parent survey identifier
    /// </summary>
    public string SurveyId { get; init; } = string.Empty;

    /// <summary>
    /// Original row index in source file (0-based)
    /// </summary>
    public int OriginalRowIndex { get; init; }

    /// <summary>
    /// Source file identifier
    /// </summary>
    public string SourceFileId { get; init; } = string.Empty;

    /// <summary>
    /// Original raw X coordinate value from source
    /// </summary>
    public double OriginalX { get; init; }

    /// <summary>
    /// Original raw Y coordinate value from source
    /// </summary>
    public double OriginalY { get; init; }

    /// <summary>
    /// Original raw Z coordinate value from source
    /// </summary>
    public double OriginalZ { get; init; }

    /// <summary>
    /// Original raw intensity value from source
    /// </summary>
    public double OriginalIntensity { get; init; }

    /// <summary>
    /// Normalized X coordinate (analysis coordinate system)
    /// </summary>
    public double NormalizedX { get; init; }

    /// <summary>
    /// Normalized Y coordinate (analysis coordinate system)
    /// </summary>
    public double NormalizedY { get; init; }

    /// <summary>
    /// Normalized Z coordinate (analysis coordinate system)
    /// </summary>
    public double NormalizedZ { get; init; }

    /// <summary>
    /// Normalized intensity (analysis scale)
    /// </summary>
    public double NormalizedIntensity { get; init; }

    /// <summary>
    /// Display X coordinate (rendering coordinate system)
    /// </summary>
    public double DisplayX { get; init; }

    /// <summary>
    /// Display Y coordinate (rendering coordinate system)
    /// </summary>
    public double DisplayY { get; init; }

    /// <summary>
    /// Display Z coordinate (rendering coordinate system)
    /// </summary>
    public double DisplayZ { get; init; }

    /// <summary>
    /// Sample validity flag
    /// </summary>
    public SampleValidity Validity { get; init; } = SampleValidity.Valid;

    /// <summary>
    /// Quality score (0.0 to 1.0), null if not assessed
    /// </summary>
    public double? QualityScore { get; init; }

    /// <summary>
    /// Intensity unit from source (if known), otherwise "UNKNOWN"
    /// </summary>
    public string IntensityUnit { get; init; } = "UNKNOWN";

    /// <summary>
    /// Coordinate unit (if known), otherwise "UNKNOWN"
    /// </summary>
    public string CoordinateUnit { get; init; } = "UNKNOWN";

    /// <summary>
    /// Processing lineage - which processing runs affected this sample
    /// </summary>
    public IReadOnlyList<string> ProcessingRunIds { get; init; } = [];

    /// <summary>
    /// Whether this sample is interpolated (derived) vs measured
    /// </summary>
    public bool IsInterpolated { get; init; }

    /// <summary>
    /// Interpolation method used (if interpolated)
    /// </summary>
    public string? InterpolationMethod { get; init; }

    /// <summary>
    /// Confidence in interpolated value (0.0 to 1.0)
    /// </summary>
    public double? InterpolationConfidence { get; init; }

    /// <summary>
    /// Additional metadata from source row
    /// </summary>
    public IReadOnlyDictionary<string, string> AdditionalMetadata { get; init; } = new Dictionary<string, string>();

    // IProvenanceTracked implementation
    public string SourceReference { get; init; } = string.Empty;
    public string SourceHash { get; init; } = string.Empty;
    public string ParserVersion { get; init; } = string.Empty;

    /// <summary>
    /// Creates a measured (non-interpolated) sample
    /// </summary>
    public static CanonicalSample CreateMeasured(
        string datasetVersionId,
        string surveyId,
        string sourceFileId,
        int originalRowIndex,
        double originalX, double originalY, double originalZ, double originalIntensity,
        double normalizedX, double normalizedY, double normalizedZ, double normalizedIntensity,
        double displayX, double displayY, double displayZ,
        string intensityUnit,
        string coordinateUnit,
        string sourceReference,
        string sourceHash,
        string parserVersion,
        string createdBy,
        IReadOnlyDictionary<string, string>? additionalMetadata = null,
        SampleValidity validity = SampleValidity.Valid)
    {
        return new CanonicalSample
        {
            DatasetVersionId = datasetVersionId,
            SurveyId = surveyId,
            SourceFileId = sourceFileId,
            OriginalRowIndex = originalRowIndex,
            OriginalX = originalX,
            OriginalY = originalY,
            OriginalZ = originalZ,
            OriginalIntensity = originalIntensity,
            NormalizedX = normalizedX,
            NormalizedY = normalizedY,
            NormalizedZ = normalizedZ,
            NormalizedIntensity = normalizedIntensity,
            DisplayX = displayX,
            DisplayY = displayY,
            DisplayZ = displayZ,
            Validity = validity,
            IntensityUnit = intensityUnit,
            CoordinateUnit = coordinateUnit,
            SourceReference = sourceReference,
            SourceHash = sourceHash,
            ParserVersion = parserVersion,
            CreatedBy = createdBy,
            IsInterpolated = false,
            AdditionalMetadata = additionalMetadata ?? new Dictionary<string, string>()
        };
    }

    /// <summary>
    /// Creates an interpolated (derived) sample
    /// </summary>
    public static CanonicalSample CreateInterpolated(
        string datasetVersionId,
        string surveyId,
        double normalizedX, double normalizedY, double normalizedZ, double normalizedIntensity,
        double displayX, double displayY, double displayZ,
        string interpolationMethod,
        double interpolationConfidence,
        string coordinateUnit,
        string createdBy,
        IReadOnlyList<string>? sourceSampleIds = null)
    {
        return new CanonicalSample
        {
            DatasetVersionId = datasetVersionId,
            SurveyId = surveyId,
            NormalizedX = normalizedX,
            NormalizedY = normalizedY,
            NormalizedZ = normalizedZ,
            NormalizedIntensity = normalizedIntensity,
            DisplayX = displayX,
            DisplayY = displayY,
            DisplayZ = displayZ,
            Validity = SampleValidity.Interpolated,
            CoordinateUnit = coordinateUnit,
            CreatedBy = createdBy,
            IsInterpolated = true,
            InterpolationMethod = interpolationMethod,
            InterpolationConfidence = interpolationConfidence,
            ProcessingRunIds = sourceSampleIds ?? []
        };
    }

    /// <summary>
    /// Creates a missing sample placeholder (for grid completeness tracking)
    /// </summary>
    public static CanonicalSample CreateMissing(
        string datasetVersionId,
        string surveyId,
        double normalizedX, double normalizedY, double normalizedZ,
        double displayX, double displayY, double displayZ,
        string coordinateUnit,
        string createdBy)
    {
        return new CanonicalSample
        {
            DatasetVersionId = datasetVersionId,
            SurveyId = surveyId,
            NormalizedX = normalizedX,
            NormalizedY = normalizedY,
            NormalizedZ = normalizedZ,
            DisplayX = displayX,
            DisplayY = displayY,
            DisplayZ = displayZ,
            Validity = SampleValidity.Missing,
            CoordinateUnit = coordinateUnit,
            CreatedBy = createdBy,
            IsInterpolated = false
        };
    }

    /// <summary>
    /// Returns a new sample with updated processing lineage
    /// </summary>
    public CanonicalSample WithProcessingRun(string processingRunId, string modifiedBy)
    {
        var newProcessingRuns = ProcessingRunIds.Append(processingRunId).Distinct().ToArray();
        return this with
        {
            ProcessingRunIds = newProcessingRuns,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }
}

/// <summary>
/// Sample validity states
/// </summary>
public enum SampleValidity
{
    /// <summary>
    /// Valid measured sample
    /// </summary>
    Valid,

    /// <summary>
    /// Sample is missing from source data (grid gap)
    /// </summary>
    Missing,

    /// <summary>
    /// Sample was interpolated from neighbors
    /// </summary>
    Interpolated,

    /// <summary>
    /// Sample is a duplicate of another
    /// </summary>
    Duplicate,

    /// <summary>
    /// Sample has invalid/non-finite values
    /// </summary>
    Invalid,

    /// <summary>
    /// Sample is saturated (at sensor limit)
    /// </summary>
    Saturated,

    /// <summary>
    /// Sample is an outlier
    /// </summary>
    Outlier
}