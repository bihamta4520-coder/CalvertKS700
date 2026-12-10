using CalvertKS700.Core.Common;
using CalvertKS700.Core.Common.Interfaces;
using CalvertKS700.Core.Domain.CanonicalDataset;
using CalvertKS700.Core.Domain.CoordinateGeometry;

namespace CalvertKS700.Core.Domain.Anomaly;

/// <summary>
/// Represents a detected anomaly in the survey data
/// Anomalies are the primary units of analysis and interpretation
/// </summary>
public sealed record Anomaly : VersionedEntityBase<Anomaly>, IProvenanceTracked
{
    /// <summary>
    /// Parent dataset version identifier
    /// </summary>
    public string DatasetVersionId { get; init; } = string.Empty;

    /// <summary>
    /// Human-readable anomaly ID (e.g., "ANOMALY-0001")
    /// </summary>
    public string AnomalyId { get; init; } = string.Empty;

    /// <summary>
    /// Anomaly category/hypothesis class
    /// </summary>
    public AnomalyCategory Category { get; init; } = AnomalyCategory.Unclassified;

    /// <summary>
    /// Bounding region in analysis coordinates
    /// </summary>
    public BoundingBox3D BoundingBox { get; init; } = BoundingBox3D.Empty;

    /// <summary>
    /// Center point in analysis coordinates
    /// </summary>
    public Point3D Center { get; init; } = Point3D.Zero;

    /// <summary>
    /// Measured sample count within anomaly
    /// </summary>
    public int MeasuredSampleCount { get; init; }

    /// <summary>
    /// Source row indices from canonical dataset
    /// </summary>
    public IReadOnlyList<int> SourceRowIndices { get; init; } = [];

    /// <summary>
    /// Canonical sample IDs that constitute this anomaly
    /// </summary>
    public IReadOnlyList<string> SampleIds { get; init; } = [];

    /// <summary>
    /// Signal range within anomaly
    /// </summary>
    public ValueRange IntensityRange { get; init; } = new();

    /// <summary>
    /// Signal statistics within anomaly
    /// </summary>
    public ValueStatistics IntensityStats { get; init; } = new();

    /// <summary>
    /// Shape descriptors
    /// </summary>
    public ShapeDescriptors Shape { get; init; } = new();

    /// <summary>
    /// Spatial continuity metrics
    /// </summary>
    public ContinuityMetrics Continuity { get; init; } = new();

    /// <summary>
    /// Data quality score (0.0 to 1.0)
    /// </summary>
    public double QualityScore { get; init; }

    /// <summary>
    /// Uncertainty score (0.0 to 1.0, higher = more uncertain)
    /// </summary>
    public double UncertaintyScore { get; init; }

    /// <summary>
    /// Detection algorithm identifier
    /// </summary>
    public string DetectionAlgorithm { get; init; } = string.Empty;

    /// <summary>
    /// Detection algorithm version
    /// </summary>
    public string DetectionAlgorithmVersion { get; init; } = string.Empty;

    /// <summary>
    /// Detection parameters used
    /// </summary>
    public IReadOnlyDictionary<string, object> DetectionParameters { get; init; } = new Dictionary<string, object>();

    /// <summary>
    /// Alternative explanations for this anomaly
    /// </summary>
    public IReadOnlyList<AlternativeExplanation> AlternativeExplanations { get; init; } = [];

    /// <summary>
    /// Current review status
    /// </summary>
    public AnomalyReviewStatus ReviewStatus { get; init; } = AnomalyReviewStatus.Pending;

    /// <summary>
    /// Review notes
    /// </summary>
    public string ReviewNotes { get; init; } = string.Empty;

    /// <summary>
    /// Tags for categorization
    /// </summary>
    public IReadOnlyList<string> Tags { get; init; } = [];

    // IProvenanceTracked implementation
    public string SourceReference { get; init; } = string.Empty;
    public string SourceHash { get; init; } = string.Empty;
    public string ParserVersion { get; init; } = string.Empty;

    /// <summary>
    /// Creates a new anomaly
    /// </summary>
    public static Anomaly Create(
        string datasetVersionId,
        string anomalyId,
        AnomalyCategory category,
        BoundingBox3D boundingBox,
        IReadOnlyList<string> sampleIds,
        IReadOnlyList<int> sourceRowIndices,
        ValueRange intensityRange,
        ValueStatistics intensityStats,
        ShapeDescriptors shape,
        ContinuityMetrics continuity,
        double qualityScore,
        double uncertaintyScore,
        string detectionAlgorithm,
        string detectionAlgorithmVersion,
        IReadOnlyDictionary<string, object> detectionParameters,
        string createdBy)
    {
        var center = boundingBox.Center;

        return new Anomaly
        {
            DatasetVersionId = datasetVersionId,
            AnomalyId = anomalyId,
            Category = category,
            BoundingBox = boundingBox,
            Center = center,
            MeasuredSampleCount = sampleIds.Count,
            SampleIds = sampleIds,
            SourceRowIndices = sourceRowIndices,
            IntensityRange = intensityRange,
            IntensityStats = intensityStats,
            Shape = shape,
            Continuity = continuity,
            QualityScore = qualityScore,
            UncertaintyScore = uncertaintyScore,
            DetectionAlgorithm = detectionAlgorithm,
            DetectionAlgorithmVersion = detectionAlgorithmVersion,
            DetectionParameters = detectionParameters,
            CreatedBy = createdBy,
            ReviewStatus = AnomalyReviewStatus.Pending
        };
    }

    /// <summary>
    /// Returns a new anomaly with updated category
    /// </summary>
    public Anomaly WithCategory(AnomalyCategory category, string modifiedBy)
    {
        return this with
        {
            Category = category,
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }

    /// <summary>
    /// Returns a new anomaly with updated review status
    /// </summary>
    public Anomaly WithReviewStatus(AnomalyReviewStatus status, string notes, string modifiedBy)
    {
        return this with
        {
            ReviewStatus = status,
            ReviewNotes = notes,
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }

    /// <summary>
    /// Returns a new anomaly with added alternative explanation
    /// </summary>
    public Anomaly WithAlternativeExplanation(AlternativeExplanation explanation, string modifiedBy)
    {
        return this with
        {
            AlternativeExplanations = AlternativeExplanations.Append(explanation).ToArray(),
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }

    /// <summary>
    /// Returns a new anomaly with added tag
    /// </summary>
    public Anomaly WithTagAdded(string tag, string modifiedBy)
    {
        if (Tags.Contains(tag))
            return this;

        return this with
        {
            Tags = Tags.Append(tag).ToArray(),
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }

    /// <summary>
    /// Gets the dimensions of the anomaly bounding box
    /// </summary>
    public Point3D GetDimensions() => BoundingBox.Size;

    /// <summary>
    /// Gets the approximate volume of the anomaly
    /// </summary>
    public double GetVolume() => BoundingBox.Volume;
}

/// <summary>
/// Anomaly category/hypothesis class
/// </summary>
public enum AnomalyCategory
{
    /// <summary>
    /// Not yet classified - neutral state
    /// </summary>
    Unclassified,

    /// <summary>
    /// Possible void or cavity
    /// </summary>
    VoidCavity,

    /// <summary>
    /// Possible room or chamber
    /// </summary>
    RoomChamber,

    /// <summary>
    /// Possible corridor or tunnel
    /// </summary>
    CorridorTunnel,

    /// <summary>
    /// Possible well or shaft
    /// </summary>
    WellShaft,

    /// <summary>
    /// Buried object-like response
    /// </summary>
    BuriedObject,

    /// <summary>
    /// Metal-like signal response
    /// </summary>
    MetalLike,

    /// <summary>
    /// Geological layer or boundary
    /// </summary>
    GeologicalLayer,

    /// <summary>
    /// Geological fracture or fault
    /// </summary>
    GeologicalFracture,

    /// <summary>
    /// Heterogeneous geological zone
    /// </summary>
    HeterogeneousZone,

    /// <summary>
    /// Linear pattern
    /// </summary>
    LinearPattern,

    /// <summary>
    /// Planar pattern
    /// </summary>
    PlanarPattern,

    /// <summary>
    /// Volumetric pattern
    /// </summary>
    VolumetricPattern,

    /// <summary>
    /// Possible historical/constructed feature
    /// </summary>
    HistoricalStructure
}

/// <summary>
/// Anomaly review status
/// </summary>
public enum AnomalyReviewStatus
{
    /// <summary>
    /// Awaiting review
    /// </summary>
    Pending,

    /// <summary>
    /// Under active review
    /// </summary>
    InReview,

    /// <summary>
    /// Accepted as valid anomaly
    /// </summary>
    Accepted,

    /// <summary>
    /// Rejected as false positive
    /// </summary>
    Rejected,

    /// <summary>
    /// Needs more data
    /// </summary>
    NeedsMoreData,

    /// <summary>
    /// Merged with another anomaly
    /// </summary>
    Merged
}

/// <summary>
/// Value range (min/max)
/// </summary>
public readonly record struct ValueRange(double Min, double Max)
{
    public double Min { get; } = Min;
    public double Max { get; } = Max;

    public double Range => Max - Min;
    public double Mid => (Min + Max) / 2;

    public static ValueRange Empty => new(double.NaN, double.NaN);

    public static ValueRange FromValues(IEnumerable<double> values)
    {
        var vals = values.Where(v => !double.IsNaN(v) && !double.IsInfinity(v)).ToArray();
        if (vals.Length == 0) return Empty;
        return new ValueRange(vals.Min(), vals.Max());
    }

    public bool Contains(double value) => value >= Min && value <= Max;
}

/// <summary>
/// Shape descriptors for anomaly geometry
/// </summary>
public sealed record ShapeDescriptors
{
    /// <summary>
    /// Principal axis lengths (sorted descending)
    /// </summary>
    public double[] PrincipalAxes { get; init; } = [0, 0, 0];

    /// <summary>
    /// Elongation ratio (major/minor axis)
    /// </summary>
    public double ElongationRatio { get; init; }

    /// <summary>
    /// Flatness ratio (medium/minor axis)
    /// </summary>
    public double FlatnessRatio { get; init; }

    /// <summary>
    /// Sphericity (0 to 1, 1 = perfect sphere)
    /// </summary>
    public double Sphericity { get; init; }

    /// <summary>
    /// Planarity (0 to 1, 1 = perfect plane)
    /// </summary>
    public double Planarity { get; init; }

    /// <summary>
    /// Linearity (0 to 1, 1 = perfect line)
    /// </summary>
    public double Linearity { get; init; }

    /// <summary>
    /// Volume equivalent sphere radius
    /// </summary>
    public double EquivalentRadius { get; init; }

    /// <summary>
    /// Surface area estimate
    /// </summary>
    public double SurfaceArea { get; init; }

    /// <summary>
    /// Convexity (0 to 1)
    /// </summary>
    public double Convexity { get; init; }
}

/// <summary>
/// Spatial continuity metrics
/// </summary>
public sealed record ContinuityMetrics
{
    /// <summary>
    /// Fraction of expected grid positions that are measured
    /// </summary>
    public double GridCompleteness { get; init; }

    /// <summary>
    /// Average distance to nearest neighbor
    /// </summary>
    public double MeanNeighborDistance { get; init; }

    /// <summary>
    /// Standard deviation of neighbor distances
    /// </summary>
    public double NeighborDistanceStdDev { get; init; }

    /// <summary>
    /// Connectivity score (0 to 1)
    /// </summary>
    public double ConnectivityScore { get; init; }

    /// <summary>
    /// Number of connected components
    /// </summary>
    public int ConnectedComponents { get; init; }

    /// <summary>
    /// Largest component size
    /// </summary>
    public int LargestComponentSize { get; init; }

    /// <summary>
    /// Anisotropy ratio (directional dependence)
    /// </summary>
    public double AnisotropyRatio { get; init; }

    /// <summary>
    /// Dominant orientation (degrees from X axis)
    /// </summary>
    public double? DominantOrientation { get; init; }
}

/// <summary>
/// Alternative explanation for an anomaly
/// </summary>
public sealed record AlternativeExplanation
{
    /// <summary>
    /// Explanation category
    /// </summary>
    public AnomalyCategory Category { get; init; }

    /// <summary>
    /// Description of the alternative
    /// </summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>
    /// Supporting evidence
    /// </summary>
    public string SupportingEvidence { get; init; } = string.Empty;

    /// <summary>
    /// Contradicting evidence
    /// </summary>
    public string ContradictingEvidence { get; init; } = string.Empty;

    /// <summary>
    /// Confidence in this alternative (0.0 to 1.0)
    /// </summary>
    public double Confidence { get; init; }

    /// <summary>
    /// Who proposed this alternative
    /// </summary>
    public string ProposedBy { get; init; } = string.Empty;

    /// <summary>
    /// When this alternative was proposed
    /// </summary>
    public DateTime ProposedAt { get; init; } = DateTime.UtcNow;
}