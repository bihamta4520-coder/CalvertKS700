using CalvertKS700.Core.Common;
using CalvertKS700.Core.Common.Interfaces;
using CalvertKS700.Core.Domain.Anomaly;
using CalvertKS700.Core.Domain.CanonicalDataset;

namespace CalvertKS700.Core.Domain.Hypothesis;

/// <summary>
/// Represents an interpretation hypothesis for an anomaly or group of anomalies
/// Hypotheses are evidence-based and never presented as confirmed facts
/// </summary>
public sealed record Hypothesis : VersionedEntityBase<Hypothesis>, IProvenanceTracked
{
    /// <summary>
    /// Parent dataset version identifier
    /// </summary>
    public string DatasetVersionId { get; init; } = string.Empty;

    /// <summary>
    /// Human-readable hypothesis ID
    /// </summary>
    public string HypothesisId { get; init; } = string.Empty;

    /// <summary>
    /// Hypothesis type/domain
    /// </summary>
    public HypothesisType Type { get; init; } = HypothesisType.Unknown;

    /// <summary>
    /// Title/short description
    /// </summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// Detailed description in plain language
    /// </summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>
    /// Anomaly IDs this hypothesis addresses
    /// </summary>
    public IReadOnlyList<string> AnomalyIds { get; init; } = [];

    /// <summary>
    /// Evidence supporting this hypothesis
    /// </summary>
    public IReadOnlyList<EvidenceReference> SupportingEvidence { get; init; } = [];

    /// <summary>
    /// Evidence contradicting this hypothesis
    /// </summary>
    public IReadOnlyList<EvidenceReference> ContradictingEvidence { get; init; } = [];

    /// <summary>
    /// Alternative hypotheses
    /// </summary>
    public IReadOnlyList<string> AlternativeHypothesisIds { get; init; } = [];

    /// <summary>
    /// Assumptions made for this hypothesis
    /// </summary>
    public IReadOnlyList<Assumption> Assumptions { get; init; } = [];

    /// <summary>
    /// Unknowns and calibration gaps
    /// </summary>
    public IReadOnlyList<UnknownGap> Unknowns { get; init; } = [];

    /// <summary>
    /// Evidence strength score (0.0 to 1.0) - must be calibrated
    /// </summary>
    public double EvidenceStrength { get; init; }

    /// <summary>
    /// Confidence label with explicit meaning
    /// </summary>
    public ConfidenceLabel Confidence { get; init; } = new();

    /// <summary>
    /// Recommended verification steps
    /// </summary>
    public IReadOnlyList<VerificationStep> VerificationSteps { get; init; } = [];

    /// <summary>
    /// Language of this hypothesis (fa-IR, en-US)
    /// </summary>
    public string Language { get; init; } = "fa-IR";

    /// <summary>
    /// Review status
    /// </summary>
    public HypothesisReviewStatus ReviewStatus { get; init; } = HypothesisReviewStatus.Draft;

    /// <summary>
    /// Review notes
    /// </summary>
    public string ReviewNotes { get; init; } = string.Empty;

    /// <summary>
    /// Source of hypothesis (Human, AI-Local, AI-External)
    /// </summary>
    public HypothesisSource Source { get; init; } = HypothesisSource.Human;

    /// <summary>
    /// AI model info if AI-generated
    /// </summary>
    public AIModelInfo? AIModelInfo { get; init; }

    // IProvenanceTracked implementation
    public string SourceReference { get; init; } = string.Empty;
    public string SourceHash { get; init; } = string.Empty;
    public string ParserVersion { get; init; } = string.Empty;

    /// <summary>
    /// Creates a new hypothesis
    /// </summary>
    public static Hypothesis Create(
        string datasetVersionId,
        string hypothesisId,
        HypothesisType type,
        string title,
        string description,
        IReadOnlyList<string> anomalyIds,
        IReadOnlyList<EvidenceReference> supportingEvidence,
        IReadOnlyList<EvidenceReference> contradictingEvidence,
        IReadOnlyList<Assumption> assumptions,
        IReadOnlyList<UnknownGap> unknowns,
        double evidenceStrength,
        ConfidenceLabel confidence,
        IReadOnlyList<VerificationStep> verificationSteps,
        string language,
        HypothesisSource source,
        AIModelInfo? aiModelInfo,
        string createdBy)
    {
        return new Hypothesis
        {
            DatasetVersionId = datasetVersionId,
            HypothesisId = hypothesisId,
            Type = type,
            Title = title,
            Description = description,
            AnomalyIds = anomalyIds,
            SupportingEvidence = supportingEvidence,
            ContradictingEvidence = contradictingEvidence,
            Assumptions = assumptions,
            Unknowns = unknowns,
            EvidenceStrength = evidenceStrength,
            Confidence = confidence,
            VerificationSteps = verificationSteps,
            Language = language,
            Source = source,
            AIModelInfo = aiModelInfo,
            CreatedBy = createdBy,
            ReviewStatus = HypothesisReviewStatus.Draft
        };
    }

    /// <summary>
    /// Returns a new hypothesis with updated review status
    /// </summary>
    public Hypothesis WithReviewStatus(HypothesisReviewStatus status, string notes, string modifiedBy)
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
    /// Returns a new hypothesis with added supporting evidence
    /// </summary>
    public Hypothesis WithSupportingEvidence(EvidenceReference evidence, string modifiedBy)
    {
        return this with
        {
            SupportingEvidence = SupportingEvidence.Append(evidence).ToArray(),
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }

    /// <summary>
    /// Returns a new hypothesis with added contradicting evidence
    /// </summary>
    public Hypothesis WithContradictingEvidence(EvidenceReference evidence, string modifiedBy)
    {
        return this with
        {
            ContradictingEvidence = ContradictingEvidence.Append(evidence).ToArray(),
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }

    /// <summary>
    /// Returns a new hypothesis with added alternative
    /// </summary>
    public Hypothesis WithAlternativeHypothesis(string alternativeHypothesisId, string modifiedBy)
    {
        if (AlternativeHypothesisIds.Contains(alternativeHypothesisId))
            return this;

        return this with
        {
            AlternativeHypothesisIds = AlternativeHypothesisIds.Append(alternativeHypothesisId).ToArray(),
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }
}

/// <summary>
/// Hypothesis type/domain
/// </summary>
public enum HypothesisType
{
    Unknown,
    VoidCavity,
    RoomChamber,
    CorridorTunnel,
    WellShaft,
    BuriedObject,
    MetalLikeResponse,
    GeologicalLayer,
    GeologicalFracture,
    HeterogeneousZone,
    LinearPattern,
    PlanarPattern,
    VolumetricPattern,
    HistoricalStructure
}

/// <summary>
/// Hypothesis review status
/// </summary>
public enum HypothesisReviewStatus
{
    Draft,
    InReview,
    Accepted,
    Rejected,
    NeedsRevision,
    Superseded
}

/// <summary>
/// Hypothesis source
/// </summary>
public enum HypothesisSource
{
    Human,
    AI_Local,
    AI_External
}

/// <summary>
/// AI model information for AI-generated hypotheses
/// </summary>
public sealed record AIModelInfo
{
    public string Provider { get; init; } = string.Empty;
    public string ModelName { get; init; } = string.Empty;
    public string ModelVersion { get; init; } = string.Empty;
    public bool IsLocal { get; init; }
    public DateTime RequestTimestamp { get; init; } = DateTime.UtcNow;
    public string RequestId { get; init; } = string.Empty;
    public IReadOnlyDictionary<string, object> RequestParameters { get; init; } = new Dictionary<string, object>();
}

/// <summary>
/// Reference to a piece of evidence
/// </summary>
public sealed record EvidenceReference
{
    /// <summary>
    /// Type of evidence
    /// </summary>
    public EvidenceType Type { get; init; }

    /// <summary>
    /// Referenced entity ID (anomaly, sample, processing run, etc.)
    /// </summary>
    public string EntityId { get; init; } = string.Empty;

    /// <summary>
    /// Entity type
    /// </summary>
    public string EntityType { get; init; } = string.Empty;

    /// <summary>
    /// Description of what this evidence shows
    /// </summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>
    /// Quantitative measure if applicable
    /// </summary>
    public double? QuantitativeValue { get; init; }

    /// <summary>
    /// Units of quantitative value
    /// </summary>
    public string? Units { get; init; }

    /// <summary>
    /// Weight of this evidence (0.0 to 1.0)
    /// </summary>
    public double Weight { get; init; } = 1.0;
}

/// <summary>
/// Evidence types
/// </summary>
public enum EvidenceType
{
    MeasuredSample,
    ComputedFeature,
    DetectedAnomaly,
    GeometricPattern,
    SignalCharacteristic,
    SpatialRelationship,
    StatisticalResult,
    PriorKnowledge,
    IndependentVerification
}

/// <summary>
/// Assumption made for a hypothesis
/// </summary>
public sealed record Assumption
{
    public string Description { get; init; } = string.Empty;
    public string Justification { get; init; } = string.Empty;
    public AssumptionCriticality Criticality { get; init; } = AssumptionCriticality.Medium;
    public bool IsValidated { get; init; }
    public string? ValidationReference { get; init; }
}

/// <summary>
/// Assumption criticality
/// </summary>
public enum AssumptionCriticality
{
    Low,
    Medium,
    High,
    Critical
}

/// <summary>
/// Unknown or calibration gap
/// </summary>
public sealed record UnknownGap
{
    public string Description { get; init; } = string.Empty;
    public UnknownType Type { get; init; } = UnknownType.Other;
    public string ImpactOnHypothesis { get; init; } = string.Empty;
    public string RecommendedResolution { get; init; } = string.Empty;
}

/// <summary>
/// Types of unknowns
/// </summary>
public enum UnknownType
{
    CoordinateUnit,
    DepthCalibration,
    MaterialProperties,
    DeviceParameters,
    SurveyGeometry,
    DataQuality,
    ProcessingParameter,
    Other
}

/// <summary>
/// Verification step recommendation
/// </summary>
public sealed record VerificationStep
{
    public string Description { get; init; } = string.Empty;
    public VerificationMethod Method { get; init; } = VerificationMethod.Other;
    public string ExpectedOutcome { get; init; } = string.Empty;
    public VerificationPriority Priority { get; init; } = VerificationPriority.Medium;
    public bool IsCompleted { get; init; }
    public string? CompletionNotes { get; init; }
}

/// <summary>
/// Verification methods
/// </summary>
public enum VerificationMethod
{
    AdditionalSurvey,
    GroundTruthing,
    CoreDrilling,
    GeophysicalSurvey,
    HistoricalResearch,
    ExpertConsultation,
    LaboratoryAnalysis,
    ComparativeAnalysis,
    Other
}

/// <summary>
/// Verification priority
/// </summary>
public enum VerificationPriority
{
    Low,
    Medium,
    High,
    Critical
}

/// <summary>
/// Confidence label with explicit meaning definition
/// </summary>
public sealed record ConfidenceLabel
{
    /// <summary>
    /// Label text (e.g., "Moderate", "Low", "High")
    /// </summary>
    public string Label { get; init; } = "Uncalibrated";

    /// <summary>
    /// Explicit definition of what this confidence measures
    /// </summary>
    public string Definition { get; init; } = "Confidence score is uncalibrated and does not represent probability of real-world existence.";

    /// <summary>
    /// Numeric score (0.0 to 1.0)
    /// </summary>
    public double Score { get; init; }

    /// <summary>
    /// Whether this confidence is calibrated against ground truth
    /// </summary>
    public bool IsCalibrated { get; init; }

    /// <summary>
    /// Calibration reference if calibrated
    /// </summary>
    public string? CalibrationReference { get; init; }

    /// <summary>
    /// Creates an uncalibrated confidence label
    /// </summary>
    public static ConfidenceLabel Uncalibrated(double score, string label = "Uncalibrated")
    {
        return new ConfidenceLabel
        {
            Label = label,
            Score = score,
            IsCalibrated = false,
            Definition = "Confidence score is uncalibrated and does not represent probability of real-world existence."
        };
    }

    /// <summary>
    /// Creates a calibrated confidence label
    /// </summary>
    public static ConfidenceLabel Calibrated(double score, string label, string definition, string calibrationReference)
    {
        return new ConfidenceLabel
        {
            Label = label,
            Score = score,
            IsCalibrated = true,
            Definition = definition,
            CalibrationReference = calibrationReference
        };
    }
}