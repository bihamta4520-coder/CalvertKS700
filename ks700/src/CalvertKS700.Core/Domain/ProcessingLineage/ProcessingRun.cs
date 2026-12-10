using CalvertKS700.Core.Common;
using CalvertKS700.Core.Common.Interfaces;

namespace CalvertKS700.Core.Domain.ProcessingLineage;

/// <summary>
/// Represents a single processing run in the reversible processing pipeline
/// Every transformation creates a new dataset version with full traceability
/// </summary>
public sealed record ProcessingRun : EntityBase<ProcessingRun>, IProvenanceTracked
{
    /// <summary>
    /// Parent dataset version ID (input)
    /// </summary>
    public string InputDatasetVersionId { get; init; } = string.Empty;

    /// <summary>
    /// Output dataset version ID
    /// </summary>
    public string OutputDatasetVersionId { get; init; } = string.Empty;

    /// <summary>
    /// Algorithm name
    /// </summary>
    public string AlgorithmName { get; init; } = string.Empty;

    /// <summary>
    /// Algorithm version
    /// </summary>
    public string AlgorithmVersion { get; init; } = string.Empty;

    /// <summary>
    /// Algorithm category
    /// </summary>
    public ProcessingAlgorithmCategory Category { get; init; } = ProcessingAlgorithmCategory.Other;

    /// <summary>
    /// Human-readable description
    /// </summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>
    /// Parameters used for this run
    /// </summary>
    public IReadOnlyDictionary<string, object> Parameters { get; init; } = new Dictionary<string, object>();

    /// <summary>
    /// Input validation results
    /// </summary>
    public ProcessingValidationResult InputValidation { get; init; } = new();

    /// <summary>
    /// Output validation results
    /// </summary>
    public ProcessingValidationResult OutputValidation { get; init; } = new();

    /// <summary>
    /// Warnings generated during processing
    /// </summary>
    public IReadOnlyList<ProcessingWarning> Warnings { get; init; } = [];

    /// <summary>
    /// Errors (if any) - failed runs still recorded
    /// </summary>
    public IReadOnlyList<ProcessingError> Errors { get; init; } = [];

    /// <summary>
    /// Execution duration in milliseconds
    /// </summary>
    public long DurationMs { get; init; }

    /// <summary>
    /// Memory peak usage in bytes
    /// </summary>
    public long PeakMemoryBytes { get; init; }

    /// <summary>
    /// Processing status
    /// </summary>
    public ProcessingStatus Status { get; init; } = ProcessingStatus.Completed;

    /// <summary>
    /// Whether this run can be reversed (always true for valid runs)
    /// </summary>
    public bool IsReversible { get; init; } = true;

    // IProvenanceTracked implementation
    public string SourceReference { get; init; } = string.Empty;
    public string SourceHash { get; init; } = string.Empty;
    public string ParserVersion { get; init; } = string.Empty;

    /// <summary>
    /// Creates a new processing run record
    /// </summary>
    public static ProcessingRun Create(
        string inputDatasetVersionId,
        string outputDatasetVersionId,
        string algorithmName,
        string algorithmVersion,
        ProcessingAlgorithmCategory category,
        string description,
        IReadOnlyDictionary<string, object> parameters,
        ProcessingValidationResult inputValidation,
        long durationMs,
        long peakMemoryBytes,
        string createdBy)
    {
        return new ProcessingRun
        {
            InputDatasetVersionId = inputDatasetVersionId,
            OutputDatasetVersionId = outputDatasetVersionId,
            AlgorithmName = algorithmName,
            AlgorithmVersion = algorithmVersion,
            Category = category,
            Description = description,
            Parameters = parameters,
            InputValidation = inputValidation,
            DurationMs = durationMs,
            PeakMemoryBytes = peakMemoryBytes,
            CreatedBy = createdBy,
            Status = ProcessingStatus.Completed,
            IsReversible = true
        };
    }

    /// <summary>
    /// Creates a failed processing run record
    /// </summary>
    public static ProcessingRun CreateFailed(
        string inputDatasetVersionId,
        string algorithmName,
        string algorithmVersion,
        ProcessingAlgorithmCategory category,
        IReadOnlyDictionary<string, object> parameters,
        IReadOnlyList<ProcessingError> errors,
        long durationMs,
        string createdBy)
    {
        return new ProcessingRun
        {
            InputDatasetVersionId = inputDatasetVersionId,
            AlgorithmName = algorithmName,
            AlgorithmVersion = algorithmVersion,
            Category = category,
            Parameters = parameters,
            Errors = errors,
            DurationMs = durationMs,
            CreatedBy = createdBy,
            Status = ProcessingStatus.Failed,
            IsReversible = false
        };
    }

    /// <summary>
    /// Returns a new processing run with output validation
    /// </summary>
    public ProcessingRun WithOutputValidation(ProcessingValidationResult outputValidation, string modifiedBy)
    {
        return this with
        {
            OutputValidation = outputValidation,
            Status = outputValidation.IsValid ? ProcessingStatus.Completed : ProcessingStatus.CompletedWithWarnings,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }

    /// <summary>
    /// Returns a new processing run with warnings added
    /// </summary>
    public ProcessingRun WithWarnings(IReadOnlyList<ProcessingWarning> warnings, string modifiedBy)
    {
        return this with
        {
            Warnings = Warnings.Concat(warnings).ToArray(),
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }
}

/// <summary>
/// Processing algorithm categories
/// </summary>
public enum ProcessingAlgorithmCategory
{
    Import,
    Normalization,
    Detrending,
    NoiseCharacterization,
    BackgroundEstimation,
    Filtering,
    Interpolation,
    CoordinateTransformation,
    FeatureExtraction,
    AnomalyDetection,
    GeologicalAnalysis,
    VoidAnalysis,
    ObjectAnalysis,
    StatisticalAnalysis,
    QualityAssessment,
    Other
}

/// <summary>
/// Processing run status
/// </summary>
public enum ProcessingStatus
{
    Pending,
    Running,
    Completed,
    CompletedWithWarnings,
    Failed,
    Cancelled,
    Reversed
}

/// <summary>
/// Validation result for processing input/output
/// </summary>
public sealed record ProcessingValidationResult
{
    /// <summary>
    /// Whether validation passed
    /// </summary>
    public bool IsValid { get; init; }

    /// <summary>
    /// Validation messages
    /// </summary>
    public IReadOnlyList<ValidationMessage> Messages { get; init; } = [];

    /// <summary>
    /// Sample counts validated
    /// </summary>
    public int SampleCount { get; init; }

    /// <summary>
    /// Data integrity checks passed
    /// </summary>
    public bool IntegrityChecksPassed { get; init; }

    /// <summary>
    /// Creates a passed validation result
    /// </summary>
    public static ProcessingValidationResult Pass(int sampleCount, bool integrityPassed = true)
    {
        return new ProcessingValidationResult
        {
            IsValid = true,
            SampleCount = sampleCount,
            IntegrityChecksPassed = integrityPassed
        };
    }

    /// <summary>
    /// Creates a failed validation result
    /// </summary>
    public static ProcessingValidationResult Fail(IReadOnlyList<ValidationMessage> messages)
    {
        return new ProcessingValidationResult
        {
            IsValid = false,
            Messages = messages
        };
    }
}

/// <summary>
/// Validation message
/// </summary>
public sealed record ValidationMessage
{
    public ValidationSeverity Severity { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string? Details { get; init; }
    public IReadOnlyList<string> AffectedSampleIds { get; init; } = [];
}

/// <summary>
/// Validation severity
/// </summary>
public enum ValidationSeverity
{
    Info,
    Warning,
    Error,
    Critical
}

/// <summary>
/// Processing warning
/// </summary>
public sealed record ProcessingWarning
{
    public string Code { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string? Details { get; init; }
    public IReadOnlyList<string> AffectedSampleIds { get; init; } = [];
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Processing error
/// </summary>
public sealed record ProcessingError
{
    public string Code { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string? ExceptionType { get; init; }
    public string? StackTrace { get; init; }
    public IReadOnlyList<string> AffectedSampleIds { get; init; } = [];
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Processing lineage for a dataset version
/// Tracks the full chain of transformations
/// </summary>
public sealed record ProcessingLineage
{
    /// <summary>
    /// Dataset version ID this lineage belongs to
    /// </summary>
    public string DatasetVersionId { get; init; } = string.Empty;

    /// <summary>
    /// Ordered list of processing run IDs from original import to current
    /// </summary>
    public IReadOnlyList<string> ProcessingRunIds { get; init; } = [];

    /// <summary>
    /// Original import run ID
    /// </summary>
    public string ImportRunId { get; init; } = string.Empty;

    /// <summary>
    /// Whether the lineage is complete (no gaps)
    /// </summary>
    public bool IsComplete { get; init; } = true;

    /// <summary>
    /// Creates a new lineage starting from import
    /// </summary>
    public static ProcessingLineage FromImport(string importRunId)
    {
        return new ProcessingLineage
        {
            ImportRunId = importRunId,
            ProcessingRunIds = [importRunId],
            IsComplete = true
        };
    }

    /// <summary>
    /// Creates a derived lineage by adding a processing run
    /// </summary>
    public ProcessingLineage WithProcessingRun(string processingRunId)
    {
        return this with
        {
            ProcessingRunIds = ProcessingRunIds.Append(processingRunId).ToArray()
        };
    }

    /// <summary>
    /// Gets the number of processing steps (excluding import)
    /// </summary>
    public int StepCount => Math.Max(0, ProcessingRunIds.Count - 1);

    /// <summary>
    /// Checks if a specific run is in the lineage
    /// </summary>
    public bool ContainsRun(string runId) => ProcessingRunIds.Contains(runId);
}