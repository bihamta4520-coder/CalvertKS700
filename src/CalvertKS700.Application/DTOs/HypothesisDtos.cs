using System.ComponentModel.DataAnnotations;

namespace CalvertKS700.Application.DTOs;

/// <summary>
/// Hypothesis DTO
/// </summary>
public sealed record HypothesisDto
{
    public string Id { get; init; } = string.Empty;
    public string DatasetVersionId { get; init; } = string.Empty;
    public string HypothesisId { get; init; } = string.Empty;
    public HypothesisTypeDto Type { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Language { get; init; } = "fa-IR";
    public HypothesisSourceDto Source { get; init; }
    public HypothesisReviewStatusDto ReviewStatus { get; init; }
    public string ReviewNotes { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
    public DateTime? ModifiedAt { get; init; }
    public string? ModifiedBy { get; init; }
    public long Version { get; init; } = 1;

    // Provenance
    public string SourceReference { get; init; } = string.Empty;
    public string SourceHash { get; init; } = string.Empty;
    public string ParserVersion { get; init; } = string.Empty;

    public double EvidenceStrength { get; init; }

    // Evidence
    public IReadOnlyList<string> AnomalyIds { get; init; } = [];
    public IReadOnlyList<EvidenceReferenceDto> SupportingEvidence { get; init; } = [];
    public IReadOnlyList<EvidenceReferenceDto> ContradictingEvidence { get; init; } = [];
    public IReadOnlyList<string> AlternativeHypothesisIds { get; init; } = [];

    // Reasoning
    public IReadOnlyList<AssumptionDto> Assumptions { get; init; } = [];
    public IReadOnlyList<UnknownGapDto> Unknowns { get; init; } = [];
    public IReadOnlyList<VerificationStepDto> VerificationSteps { get; init; } = [];

    // Confidence
    public ConfidenceLabelDto Confidence { get; init; } = new();
    public AIModelInfoDto? AIModelInfo { get; init; }
}

/// <summary>
/// Hypothesis type DTO
/// </summary>
public enum HypothesisTypeDto
{
    Unknown = 0,
    Geological = 1,
    Instrumental = 2,
    Environmental = 3,
    Processing = 4,
    Human = 5,
    Theoretical = 6
}

/// <summary>
/// Hypothesis source DTO
/// </summary>
public enum HypothesisSourceDto
{
    Human = 0,
    AIAssisted = 1,
    AIGenerated = 2,
    Automated = 3
}

/// <summary>
/// Hypothesis review status DTO
/// </summary>
public enum HypothesisReviewStatusDto
{
    Draft = 0,
    Submitted = 1,
    UnderReview = 2,
    Accepted = 3,
    Rejected = 4,
    Superseded = 5
}

/// <summary>
/// Evidence reference DTO
/// </summary>
public sealed record EvidenceReferenceDto
{
    public string EvidenceId { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public EvidenceTypeDto Type { get; init; }
    public double RelevanceScore { get; init; }
    public string SourceReference { get; init; } = string.Empty;
}

/// <summary>
/// Evidence type DTO
/// </summary>
public enum EvidenceTypeDto
{
    Observation = 0,
    Measurement = 1,
    Calculation = 2,
    Reference = 3,
    ExpertOpinion = 4,
    Simulation = 5
}

/// <summary>
/// Assumption DTO
/// </summary>
public sealed record AssumptionDto
{
    public string Description { get; init; } = string.Empty;
    public bool IsValidated { get; init; }
    public string? ValidationReference { get; init; }
    public double Confidence { get; init; }
}

/// <summary>
/// Unknown gap DTO
/// </summary>
public sealed record UnknownGapDto
{
    public string Description { get; init; } = string.Empty;
    public UnknownGapSeverityDto Severity { get; init; }
    public string? SuggestedResolution { get; init; }
}

/// <summary>
/// Unknown gap severity DTO
/// </summary>
public enum UnknownGapSeverityDto
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}

/// <summary>
/// Verification step DTO
/// </summary>
public sealed record VerificationStepDto
{
    public string Description { get; init; } = string.Empty;
    public VerificationMethodDto Method { get; init; }
    public VerificationStatusDto Status { get; init; }
    public string? Result { get; init; }
    public DateTime? CompletedAt { get; init; }
    public string? CompletedBy { get; init; }
}

/// <summary>
/// Verification method DTO
/// </summary>
public enum VerificationMethodDto
{
    VisualInspection = 0,
    ReMeasurement = 1,
    CrossValidation = 2,
    Simulation = 3,
    ExpertReview = 4,
    LiteratureCheck = 5,
    IndependentAnalysis = 6
}

/// <summary>
/// Verification status DTO
/// </summary>
public enum VerificationStatusDto
{
    Pending = 0,
    InProgress = 1,
    Passed = 2,
    Failed = 3,
    Inconclusive = 4
}

/// <summary>
/// Confidence label DTO
/// </summary>
public sealed record ConfidenceLabelDto
{
    public ConfidenceLevelDto Level { get; init; }
    public double NumericValue { get; init; }
    public string Justification { get; init; } = string.Empty;
    public IReadOnlyList<string> SupportingFactors { get; init; } = [];
    public IReadOnlyList<string> LimitingFactors { get; init; } = [];
}

/// <summary>
/// Confidence level DTO
/// </summary>
public enum ConfidenceLevelDto
{
    VeryLow = 0,
    Low = 1,
    Moderate = 2,
    High = 3,
    VeryHigh = 4
}

/// <summary>
/// AI model info DTO
/// </summary>
public sealed record AIModelInfoDto
{
    public string ModelName { get; init; } = string.Empty;
    public string ModelVersion { get; init; } = string.Empty;
    public string Provider { get; init; } = string.Empty;
    public DateTime GenerationTimestamp { get; init; }
    public string PromptHash { get; init; } = string.Empty;
    public IReadOnlyDictionary<string, object> Parameters { get; init; } = new Dictionary<string, object>();
    public bool ConsentRecorded { get; init; }
    public string ConsentReference { get; init; } = string.Empty;
}

/// <summary>
/// Hypothesis list item
/// </summary>
public sealed record HypothesisListItem
{
    public string Id { get; init; } = string.Empty;
    public string HypothesisId { get; init; } = string.Empty;
    public HypothesisTypeDto Type { get; init; }
    public string Title { get; init; } = string.Empty;
    public HypothesisReviewStatusDto ReviewStatus { get; init; }
    public ConfidenceLevelDto ConfidenceLevel { get; init; }
    public DateTime CreatedAt { get; init; }
    public int SupportingEvidenceCount { get; init; }
    public int ContradictingEvidenceCount { get; init; }
}

/// <summary>
/// Create hypothesis request
/// </summary>
public sealed record CreateHypothesisRequest
{
    [Required]
    public string DatasetVersionId { get; init; } = string.Empty;

    [Required]
    public HypothesisTypeDto Type { get; init; }

    [Required]
    [MaxLength(256)]
    public string Title { get; init; } = string.Empty;

    [MaxLength(5000)]
    public string Description { get; init; } = string.Empty;

    [MaxLength(10)]
    public string Language { get; init; } = "fa-IR";

    public HypothesisSourceDto Source { get; init; } = HypothesisSourceDto.Human;

    public double EvidenceStrength { get; init; } = 0.0;

    public IReadOnlyList<string> AnomalyIds { get; init; } = [];
    public IReadOnlyList<EvidenceReferenceDto> SupportingEvidence { get; init; } = [];
    public IReadOnlyList<EvidenceReferenceDto> ContradictingEvidence { get; init; } = [];
    public IReadOnlyList<AssumptionDto> Assumptions { get; init; } = [];
    public IReadOnlyList<UnknownGapDto> Unknowns { get; init; } = [];
    public IReadOnlyList<VerificationStepDto> VerificationSteps { get; init; } = [];
    public ConfidenceLabelDto Confidence { get; init; } = new();
    public AIModelInfoDto? AIModelInfo { get; init; }

    // Provenance
    public string SourceReference { get; init; } = string.Empty;
    public string SourceHash { get; init; } = string.Empty;
    public string ParserVersion { get; init; } = string.Empty;
}

/// <summary>
/// Update hypothesis request
/// </summary>
public sealed record UpdateHypothesisRequest
{
    public string Id { get; init; } = string.Empty;

    public HypothesisTypeDto? Type { get; init; }
    public string? Title { get; init; }
    public string? Description { get; init; }
    public HypothesisReviewStatusDto? ReviewStatus { get; init; }
    public string? ReviewNotes { get; init; }
    public double? EvidenceStrength { get; init; }
    public ConfidenceLabelDto? Confidence { get; init; }
    public IReadOnlyList<VerificationStepDto>? VerificationSteps { get; init; }
}