using System.Text.Json.Serialization;
using CalvertKS700.Core.Domain.Project;
using CalvertKS700.Core.Domain.Survey;
using CalvertKS700.Core.Domain.CanonicalDataset;
using CalvertKS700.Core.Domain.Anomaly;
using CalvertKS700.Core.Domain.Hypothesis;
using CalvertKS700.Core.Domain.ProcessingLineage;
using CalvertKS700.Core.Domain.CoordinateGeometry;

namespace CalvertKS700.Core.Persistence.SQLite;

/// <summary>
/// Project entity for database persistence
/// </summary>
public sealed class ProjectEntity
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ProjectPath { get; set; } = string.Empty;
    public string DatabaseFileName { get; set; } = "project.db";
    public string ArchiveDirectoryName { get; set; } = "archive";
    public string ExportDirectoryName { get; set; } = "exports";
    public string DefaultCulture { get; set; } = "fa-IR";
    public ProjectStatus Status { get; set; } = ProjectStatus.Active;
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? ModifiedAt { get; set; }
    public string? ModifiedBy { get; set; }
    public bool IsDeleted { get; set; }
    public long Version { get; set; } = 1;

    // JSON serialized fields
    public string TagsJson { get; set; } = "[]";
    public string MetadataJson { get; set; } = "{}";

    // Navigation
    public List<SurveyEntity> Surveys { get; set; } = new();

    // Helper properties for JSON serialization
    [JsonIgnore]
    public IReadOnlyList<string> Tags
    {
        get => System.Text.Json.JsonSerializer.Deserialize<List<string>>(TagsJson) ?? [];
        set => TagsJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public IReadOnlyDictionary<string, string> Metadata
    {
        get => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(MetadataJson) ?? new();
        set => MetadataJson = System.Text.Json.JsonSerializer.Serialize(value);
    }
}

/// <summary>
/// Survey entity for database persistence
/// </summary>
public sealed class SurveyEntity
{
    public string Id { get; set; } = string.Empty;
    public string ProjectId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime? AcquisitionDate { get; set; }
    public string OperatorNotes { get; set; } = string.Empty;
    public SurveyStatus Status { get; set; } = SurveyStatus.Imported;
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? ModifiedAt { get; set; }
    public string? ModifiedBy { get; set; }
    public bool IsDeleted { get; set; }
    public long Version { get; set; } = 1;

    // Provenance
    public string SourceReference { get; set; } = string.Empty;
    public string SourceHash { get; set; } = string.Empty;
    public string ParserVersion { get; set; } = string.Empty;

    // JSON serialized fields
    public string DeviceJson { get; set; } = "{}";
    public string GeometryJson { get; set; } = "{}";
    public string TagsJson { get; set; } = "[]";

    // Navigation
    public ProjectEntity Project { get; set; } = null!;
    public List<CanonicalDatasetEntity> Datasets { get; set; } = new();

    [JsonIgnore]
    public DeviceMetadata Device
    {
        get => System.Text.Json.JsonSerializer.Deserialize<DeviceMetadata>(DeviceJson) ?? new();
        set => DeviceJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public SurveyGeometry Geometry
    {
        get => System.Text.Json.JsonSerializer.Deserialize<SurveyGeometry>(GeometryJson) ?? new();
        set => GeometryJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public IReadOnlyList<string> Tags
    {
        get => System.Text.Json.JsonSerializer.Deserialize<List<string>>(TagsJson) ?? [];
        set => TagsJson = System.Text.Json.JsonSerializer.Serialize(value);
    }
}

/// <summary>
/// CanonicalDataset entity for database persistence
/// </summary>
public sealed class CanonicalDatasetEntity
{
    public string Id { get; set; } = string.Empty;
    public string SurveyId { get; set; } = string.Empty;
    public string VersionLabel { get; set; } = "v1.0";
    public string Description { get; set; } = string.Empty;
    public string? ParentDatasetVersionId { get; set; }
    public DatasetStatus Status { get; set; } = DatasetStatus.Ready;
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? ModifiedAt { get; set; }
    public string? ModifiedBy { get; set; }
    public bool IsDeleted { get; set; }
    public long Version { get; set; } = 1;

    // Provenance
    public string SourceReference { get; set; } = string.Empty;
    public string SourceHash { get; set; } = string.Empty;
    public string ParserVersion { get; set; } = string.Empty;

    // JSON serialized fields
    public string ImportConfigJson { get; set; } = "{}";
    public string CoordinateSystemJson { get; set; } = "{}";
    public string StatisticsJson { get; set; } = "{}";
    public string MissingDataMaskJson { get; set; } = "{}";
    public string ProcessingRunIdsJson { get; set; } = "[]";

    // Navigation
    public SurveyEntity Survey { get; set; } = null!;
    public List<CanonicalSampleEntity> Samples { get; set; } = new();
    public List<AnomalyEntity> Anomalies { get; set; } = new();
    public List<HypothesisEntity> Hypotheses { get; set; } = new();
    public ProcessingLineageEntity? Lineage { get; set; }

    [JsonIgnore]
    public ImportConfiguration ImportConfig
    {
        get => System.Text.Json.JsonSerializer.Deserialize<ImportConfiguration>(ImportConfigJson) ?? new();
        set => ImportConfigJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public CoordinateSystemInfo CoordinateSystem
    {
        get => System.Text.Json.JsonSerializer.Deserialize<CoordinateSystemInfo>(CoordinateSystemJson) ?? new();
        set => CoordinateSystemJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public DatasetStatistics Statistics
    {
        get => System.Text.Json.JsonSerializer.Deserialize<DatasetStatistics>(StatisticsJson) ?? new();
        set => StatisticsJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public MissingDataMask MissingDataMask
    {
        get => System.Text.Json.JsonSerializer.Deserialize<MissingDataMask>(MissingDataMaskJson) ?? new();
        set => MissingDataMaskJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public IReadOnlyList<string> ProcessingRunIds
    {
        get => System.Text.Json.JsonSerializer.Deserialize<List<string>>(ProcessingRunIdsJson) ?? [];
        set => ProcessingRunIdsJson = System.Text.Json.JsonSerializer.Serialize(value);
    }
}

/// <summary>
/// CanonicalSample entity for database persistence
/// </summary>
public sealed class CanonicalSampleEntity
{
    public string Id { get; set; } = string.Empty;
    public string DatasetVersionId { get; set; } = string.Empty;
    public string SurveyId { get; set; } = string.Empty;
    public string SourceFileId { get; set; } = string.Empty;
    public SampleValidity Validity { get; set; } = SampleValidity.Valid;
    public string IntensityUnit { get; set; } = "UNKNOWN";
    public string CoordinateUnit { get; set; } = "UNKNOWN";
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? ModifiedAt { get; set; }
    public string? ModifiedBy { get; set; }
    public bool IsDeleted { get; set; }

    // Provenance
    public string SourceReference { get; set; } = string.Empty;
    public string SourceHash { get; set; } = string.Empty;
    public string ParserVersion { get; set; } = string.Empty;

    // Coordinates
    public double OriginalX { get; set; }
    public double OriginalY { get; set; }
    public double OriginalZ { get; set; }
    public double OriginalIntensity { get; set; }
    public double NormalizedX { get; set; }
    public double NormalizedY { get; set; }
    public double NormalizedZ { get; set; }
    public double NormalizedIntensity { get; set; }
    public double DisplayX { get; set; }
    public double DisplayY { get; set; }
    public double DisplayZ { get; set; }

    public double? QualityScore { get; set; }
    public bool IsInterpolated { get; set; }
    public string? InterpolationMethod { get; set; }
    public double? InterpolationConfidence { get; set; }
    public int OriginalRowIndex { get; set; }

    // JSON serialized fields
    public string AdditionalMetadataJson { get; set; } = "{}";
    public string ProcessingRunIdsJson { get; set; } = "[]";

    // Navigation
    public CanonicalDatasetEntity Dataset { get; set; } = null!;

    [JsonIgnore]
    public IReadOnlyDictionary<string, string> AdditionalMetadata
    {
        get => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(AdditionalMetadataJson) ?? new();
        set => AdditionalMetadataJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public IReadOnlyList<string> ProcessingRunIds
    {
        get => System.Text.Json.JsonSerializer.Deserialize<List<string>>(ProcessingRunIdsJson) ?? [];
        set => ProcessingRunIdsJson = System.Text.Json.JsonSerializer.Serialize(value);
    }
}

/// <summary>
/// Anomaly entity for database persistence
/// </summary>
public sealed class AnomalyEntity
{
    public string Id { get; set; } = string.Empty;
    public string DatasetVersionId { get; set; } = string.Empty;
    public string AnomalyId { get; set; } = string.Empty;
    public AnomalyCategory Category { get; set; } = AnomalyCategory.Unclassified;
    public AnomalyReviewStatus ReviewStatus { get; set; } = AnomalyReviewStatus.Pending;
    public string ReviewNotes { get; set; } = string.Empty;
    public string DetectionAlgorithm { get; set; } = string.Empty;
    public string DetectionAlgorithmVersion { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? ModifiedAt { get; set; }
    public string? ModifiedBy { get; set; }
    public bool IsDeleted { get; set; }
    public long Version { get; set; } = 1;

    // Provenance
    public string SourceReference { get; set; } = string.Empty;
    public string SourceHash { get; set; } = string.Empty;
    public string ParserVersion { get; set; } = string.Empty;

    // Geometry
    public double BoundingBoxMinX { get; set; }
    public double BoundingBoxMinY { get; set; }
    public double BoundingBoxMinZ { get; set; }
    public double BoundingBoxMaxX { get; set; }
    public double BoundingBoxMaxY { get; set; }
    public double BoundingBoxMaxZ { get; set; }
    public double CenterX { get; set; }
    public double CenterY { get; set; }
    public double CenterZ { get; set; }

    public int MeasuredSampleCount { get; set; }
    public double QualityScore { get; set; }
    public double UncertaintyScore { get; set; }

    // JSON serialized fields
    public string IntensityRangeJson { get; set; } = "{}";
    public string IntensityStatsJson { get; set; } = "{}";
    public string ShapeJson { get; set; } = "{}";
    public string ContinuityJson { get; set; } = "{}";
    public string SourceRowIndicesJson { get; set; } = "[]";
    public string SampleIdsJson { get; set; } = "[]";
    public string DetectionParametersJson { get; set; } = "{}";
    public string AlternativeExplanationsJson { get; set; } = "[]";
    public string TagsJson { get; set; } = "[]";

    // Navigation
    public CanonicalDatasetEntity Dataset { get; set; } = null!;

    [JsonIgnore]
    public ValueRange IntensityRange
    {
        get
        {
            var deserialized = System.Text.Json.JsonSerializer.Deserialize<ValueRange?>(IntensityRangeJson);
            return deserialized ?? ValueRange.Empty;
        }
        set => IntensityRangeJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public ValueStatistics IntensityStats
    {
        get => System.Text.Json.JsonSerializer.Deserialize<ValueStatistics>(IntensityStatsJson) ?? new();
        set => IntensityStatsJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public ShapeDescriptors Shape
    {
        get => System.Text.Json.JsonSerializer.Deserialize<ShapeDescriptors>(ShapeJson) ?? new();
        set => ShapeJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public ContinuityMetrics Continuity
    {
        get => System.Text.Json.JsonSerializer.Deserialize<ContinuityMetrics>(ContinuityJson) ?? new();
        set => ContinuityJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public IReadOnlyList<int> SourceRowIndices
    {
        get => System.Text.Json.JsonSerializer.Deserialize<List<int>>(SourceRowIndicesJson) ?? [];
        set => SourceRowIndicesJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public IReadOnlyList<string> SampleIds
    {
        get => System.Text.Json.JsonSerializer.Deserialize<List<string>>(SampleIdsJson) ?? [];
        set => SampleIdsJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public IReadOnlyDictionary<string, object> DetectionParameters
    {
        get => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(DetectionParametersJson) ?? new();
        set => DetectionParametersJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public IReadOnlyList<AlternativeExplanation> AlternativeExplanations
    {
        get => System.Text.Json.JsonSerializer.Deserialize<List<AlternativeExplanation>>(AlternativeExplanationsJson) ?? [];
        set => AlternativeExplanationsJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public IReadOnlyList<string> Tags
    {
        get => System.Text.Json.JsonSerializer.Deserialize<List<string>>(TagsJson) ?? [];
        set => TagsJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public BoundingBox3D BoundingBox
    {
        get => new BoundingBox3D(
            new Point3D(BoundingBoxMinX, BoundingBoxMinY, BoundingBoxMinZ),
            new Point3D(BoundingBoxMaxX, BoundingBoxMaxY, BoundingBoxMaxZ));
        set
        {
            BoundingBoxMinX = value.Min.X;
            BoundingBoxMinY = value.Min.Y;
            BoundingBoxMinZ = value.Min.Z;
            BoundingBoxMaxX = value.Max.X;
            BoundingBoxMaxY = value.Max.Y;
            BoundingBoxMaxZ = value.Max.Z;
            CenterX = value.Center.X;
            CenterY = value.Center.Y;
            CenterZ = value.Center.Z;
        }
    }
}

/// <summary>
/// Hypothesis entity for database persistence
/// </summary>
public sealed class HypothesisEntity
{
    public string Id { get; set; } = string.Empty;
    public string DatasetVersionId { get; set; } = string.Empty;
    public string HypothesisId { get; set; } = string.Empty;
    public HypothesisType Type { get; set; } = HypothesisType.Unknown;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Language { get; set; } = "fa-IR";
    public HypothesisSource Source { get; set; } = HypothesisSource.Human;
    public HypothesisReviewStatus ReviewStatus { get; set; } = HypothesisReviewStatus.Draft;
    public string ReviewNotes { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? ModifiedAt { get; set; }
    public string? ModifiedBy { get; set; }
    public bool IsDeleted { get; set; }
    public long Version { get; set; } = 1;

    // Provenance
    public string SourceReference { get; set; } = string.Empty;
    public string SourceHash { get; set; } = string.Empty;
    public string ParserVersion { get; set; } = string.Empty;

    public double EvidenceStrength { get; set; }

    // JSON serialized fields
    public string AnomalyIdsJson { get; set; } = "[]";
    public string SupportingEvidenceJson { get; set; } = "[]";
    public string ContradictingEvidenceJson { get; set; } = "[]";
    public string AlternativeHypothesisIdsJson { get; set; } = "[]";
    public string AssumptionsJson { get; set; } = "[]";
    public string UnknownsJson { get; set; } = "[]";
    public string VerificationStepsJson { get; set; } = "[]";
    public string ConfidenceJson { get; set; } = "{}";
    public string AIModelInfoJson { get; set; } = "{}";

    // Navigation
    public CanonicalDatasetEntity Dataset { get; set; } = null!;

    [JsonIgnore]
    public IReadOnlyList<string> AnomalyIds
    {
        get => System.Text.Json.JsonSerializer.Deserialize<List<string>>(AnomalyIdsJson) ?? [];
        set => AnomalyIdsJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public IReadOnlyList<EvidenceReference> SupportingEvidence
    {
        get => System.Text.Json.JsonSerializer.Deserialize<List<EvidenceReference>>(SupportingEvidenceJson) ?? [];
        set => SupportingEvidenceJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public IReadOnlyList<EvidenceReference> ContradictingEvidence
    {
        get => System.Text.Json.JsonSerializer.Deserialize<List<EvidenceReference>>(ContradictingEvidenceJson) ?? [];
        set => ContradictingEvidenceJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public IReadOnlyList<string> AlternativeHypothesisIds
    {
        get => System.Text.Json.JsonSerializer.Deserialize<List<string>>(AlternativeHypothesisIdsJson) ?? [];
        set => AlternativeHypothesisIdsJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public IReadOnlyList<Assumption> Assumptions
    {
        get => System.Text.Json.JsonSerializer.Deserialize<List<Assumption>>(AssumptionsJson) ?? [];
        set => AssumptionsJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public IReadOnlyList<UnknownGap> Unknowns
    {
        get => System.Text.Json.JsonSerializer.Deserialize<List<UnknownGap>>(UnknownsJson) ?? [];
        set => UnknownsJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public IReadOnlyList<VerificationStep> VerificationSteps
    {
        get => System.Text.Json.JsonSerializer.Deserialize<List<VerificationStep>>(VerificationStepsJson) ?? [];
        set => VerificationStepsJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public ConfidenceLabel Confidence
    {
        get => System.Text.Json.JsonSerializer.Deserialize<ConfidenceLabel>(ConfidenceJson) ?? new();
        set => ConfidenceJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public AIModelInfo? AIModelInfo
    {
        get => System.Text.Json.JsonSerializer.Deserialize<AIModelInfo>(AIModelInfoJson);
        set => AIModelInfoJson = value != null ? System.Text.Json.JsonSerializer.Serialize(value) : "{}";
    }
}

/// <summary>
/// ProcessingRun entity for database persistence
/// </summary>
public sealed class ProcessingRunEntity
{
    public string Id { get; set; } = string.Empty;
    public string InputDatasetVersionId { get; set; } = string.Empty;
    public string? OutputDatasetVersionId { get; set; }
    public string AlgorithmName { get; set; } = string.Empty;
    public string AlgorithmVersion { get; set; } = string.Empty;
    public ProcessingAlgorithmCategory Category { get; set; } = ProcessingAlgorithmCategory.Other;
    public string Description { get; set; } = string.Empty;
    public ProcessingStatus Status { get; set; } = ProcessingStatus.Completed;
    public bool IsReversible { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? ModifiedAt { get; set; }
    public string? ModifiedBy { get; set; }
    public bool IsDeleted { get; set; }

    // Provenance
    public string SourceReference { get; set; } = string.Empty;
    public string SourceHash { get; set; } = string.Empty;
    public string ParserVersion { get; set; } = string.Empty;

    public long DurationMs { get; set; }
    public long PeakMemoryBytes { get; set; }

    // JSON serialized fields
    public string ParametersJson { get; set; } = "{}";
    public string InputValidationJson { get; set; } = "{}";
    public string OutputValidationJson { get; set; } = "{}";
    public string WarningsJson { get; set; } = "[]";
    public string ErrorsJson { get; set; } = "[]";

    [JsonIgnore]
    public IReadOnlyDictionary<string, object> Parameters
    {
        get => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(ParametersJson) ?? new();
        set => ParametersJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public ProcessingValidationResult InputValidation
    {
        get => System.Text.Json.JsonSerializer.Deserialize<ProcessingValidationResult>(InputValidationJson) ?? new();
        set => InputValidationJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public ProcessingValidationResult OutputValidation
    {
        get => System.Text.Json.JsonSerializer.Deserialize<ProcessingValidationResult>(OutputValidationJson) ?? new();
        set => OutputValidationJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public IReadOnlyList<ProcessingWarning> Warnings
    {
        get => System.Text.Json.JsonSerializer.Deserialize<List<ProcessingWarning>>(WarningsJson) ?? [];
        set => WarningsJson = System.Text.Json.JsonSerializer.Serialize(value);
    }

    [JsonIgnore]
    public IReadOnlyList<ProcessingError> Errors
    {
        get => System.Text.Json.JsonSerializer.Deserialize<List<ProcessingError>>(ErrorsJson) ?? [];
        set => ErrorsJson = System.Text.Json.JsonSerializer.Serialize(value);
    }
}

/// <summary>
/// ProcessingLineage entity for database persistence
/// </summary>
public sealed class ProcessingLineageEntity
{
    public string Id { get; set; } = string.Empty;
    public string DatasetVersionId { get; set; } = string.Empty;
    public string ImportRunId { get; set; } = string.Empty;
    public bool IsComplete { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;

    // JSON serialized fields
    public string ProcessingRunIdsJson { get; set; } = "[]";

    // Navigation
    public CanonicalDatasetEntity Dataset { get; set; } = null!;

    [JsonIgnore]
    public IReadOnlyList<string> ProcessingRunIds
    {
        get => System.Text.Json.JsonSerializer.Deserialize<List<string>>(ProcessingRunIdsJson) ?? [];
        set => ProcessingRunIdsJson = System.Text.Json.JsonSerializer.Serialize(value);
    }
}