using System.ComponentModel.DataAnnotations;

namespace CalvertKS700.Application.DTOs;

/// <summary>
/// Anomaly DTO
/// </summary>
public sealed record AnomalyDto
{
    public string Id { get; init; } = string.Empty;
    public string DatasetVersionId { get; init; } = string.Empty;
    public string AnomalyId { get; init; } = string.Empty;
    public AnomalyCategoryDto Category { get; init; }
    public AnomalyReviewStatusDto ReviewStatus { get; init; }
    public string ReviewNotes { get; init; } = string.Empty;
    public string DetectionAlgorithm { get; init; } = string.Empty;
    public string DetectionAlgorithmVersion { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
    public DateTime? ModifiedAt { get; init; }
    public string? ModifiedBy { get; init; }
    public long Version { get; init; } = 1;

    // Provenance
    public string SourceReference { get; init; } = string.Empty;
    public string SourceHash { get; init; } = string.Empty;
    public string ParserVersion { get; init; } = string.Empty;

    // Geometry
    public BoundingBoxDto BoundingBox { get; init; } = new();
    public Point3DDto Center { get; init; } = new();
    public int MeasuredSampleCount { get; init; }
    public double QualityScore { get; init; }
    public double UncertaintyScore { get; init; }

    // Intensity
    public ValueRangeDto IntensityRange { get; init; } = new();
    public ValueStatisticsDto IntensityStats { get; init; } = new();

    // Shape and continuity
    public ShapeDescriptorsDto Shape { get; init; } = new();
    public ContinuityMetricsDto Continuity { get; init; } = new();

    // Source data
    public IReadOnlyList<int> SourceRowIndices { get; init; } = [];
    public IReadOnlyList<string> SampleIds { get; init; } = [];
    public IReadOnlyDictionary<string, object> DetectionParameters { get; init; } = new Dictionary<string, object>();
    public IReadOnlyList<AlternativeExplanationDto> AlternativeExplanations { get; init; } = [];
    public IReadOnlyList<string> Tags { get; init; } = [];
}

/// <summary>
/// Anomaly category DTO
/// </summary>
public enum AnomalyCategoryDto
{
    Unclassified = 0,
    GeometricDistortion = 1,
    IntensitySpike = 2,
    IntensityDropout = 3,
    MissingDataCluster = 4,
    GridIrregularity = 5,
    EdgeArtifact = 6,
    CalibrationDrift = 7,
    ThermalAnomaly = 8,
    MechanicalVibration = 9,
    SensorNoise = 10,
    EnvironmentalInterference = 11,
    DataCorruption = 12,
    SystematicBias = 13,
    Unknown = 14
}

/// <summary>
/// Anomaly review status DTO
/// </summary>
public enum AnomalyReviewStatusDto
{
    Pending = 0,
    UnderReview = 1,
    Confirmed = 2,
    Rejected = 3,
    NeedsMoreData = 4
}

/// <summary>
/// Value range DTO
/// </summary>
public sealed record ValueRangeDto
{
    public double Min { get; init; }
    public double Max { get; init; }
}

/// <summary>
/// Value statistics DTO
/// </summary>
public sealed record ValueStatisticsDto
{
    public double Mean { get; init; }
    public double StdDev { get; init; }
    public double Median { get; init; }
    public double Skewness { get; init; }
    public double Kurtosis { get; init; }
}

/// <summary>
/// Shape descriptors DTO
/// </summary>
public sealed record ShapeDescriptorsDto
{
    public double Volume { get; init; }
    public double SurfaceArea { get; init; }
    public double Sphericity { get; init; }
    public double Elongation { get; init; }
    public double Flatness { get; init; }
    public PrincipalAxesDto PrincipalAxes { get; init; } = new();
}

/// <summary>
/// Principal axes DTO
/// </summary>
public sealed record PrincipalAxesDto
{
    public double[] Axis1 { get; init; } = new double[3];
    public double[] Axis2 { get; init; } = new double[3];
    public double[] Axis3 { get; init; } = new double[3];
    public double[] Eigenvalues { get; init; } = new double[3];
}

/// <summary>
/// Continuity metrics DTO
/// </summary>
public sealed record ContinuityMetricsDto
{
    public double ConnectedComponentRatio { get; init; }
    public int HoleCount { get; init; }
    public double EulerCharacteristic { get; init; }
    public double FractalDimension { get; init; }
}

/// <summary>
/// Alternative explanation DTO
/// </summary>
public sealed record AlternativeExplanationDto
{
    public string Description { get; init; } = string.Empty;
    public double Probability { get; init; }
    public IReadOnlyList<string> SupportingEvidence { get; init; } = [];
}

/// <summary>
/// Anomaly list item
/// </summary>
public sealed record AnomalyListItem
{
    public string Id { get; init; } = string.Empty;
    public string AnomalyId { get; init; } = string.Empty;
    public AnomalyCategoryDto Category { get; init; }
    public AnomalyReviewStatusDto ReviewStatus { get; init; }
    public DateTime CreatedAt { get; init; }
    public int MeasuredSampleCount { get; init; }
    public double QualityScore { get; init; }
    public double UncertaintyScore { get; init; }
}

/// <summary>
/// Create anomaly request
/// </summary>
public sealed record CreateAnomalyRequest
{
    [Required]
    public string DatasetVersionId { get; init; } = string.Empty;

    [Required]
    public AnomalyCategoryDto Category { get; init; }

    [Required]
    public string DetectionAlgorithm { get; init; } = string.Empty;

    [Required]
    public string DetectionAlgorithmVersion { get; init; } = string.Empty;

    [Required]
    public BoundingBoxDto BoundingBox { get; init; } = new();

    [Required]
    public Point3DDto Center { get; init; } = new();

    public int MeasuredSampleCount { get; init; }
    public double QualityScore { get; init; }
    public double UncertaintyScore { get; init; }
    public ValueRangeDto IntensityRange { get; init; } = new();
    public ValueStatisticsDto IntensityStats { get; init; } = new();
    public ShapeDescriptorsDto Shape { get; init; } = new();
    public ContinuityMetricsDto Continuity { get; init; } = new();
    public IReadOnlyList<int> SourceRowIndices { get; init; } = [];
    public IReadOnlyList<string> SampleIds { get; init; } = [];
    public IReadOnlyDictionary<string, object> DetectionParameters { get; init; } = new Dictionary<string, object>();
    public IReadOnlyList<AlternativeExplanationDto> AlternativeExplanations { get; init; } = [];
    public IReadOnlyList<string> Tags { get; init; } = [];

    // Provenance
    public string SourceReference { get; init; } = string.Empty;
    public string SourceHash { get; init; } = string.Empty;
    public string ParserVersion { get; init; } = string.Empty;
}

/// <summary>
/// Update anomaly request
/// </summary>
public sealed record UpdateAnomalyRequest
{
    public string Id { get; init; } = string.Empty;

    public AnomalyCategoryDto? Category { get; init; }
    public AnomalyReviewStatusDto? ReviewStatus { get; init; }
    public string? ReviewNotes { get; init; }
    public double? QualityScore { get; init; }
    public double? UncertaintyScore { get; init; }
    public IReadOnlyList<string>? Tags { get; init; }
}