using CalvertKS700.Core.Domain.CanonicalDataset;

namespace CalvertKS700.Core.Import.CSV.Models;

/// <summary>
/// Pre-import analysis report
/// </summary>
public sealed class PreImportReport
{
    public string FileName { get; init; } = string.Empty;
    public long FileSizeBytes { get; init; }
    public string FileHash { get; init; } = string.Empty;
    public DateTime AnalyzedAt { get; init; }
    public string DetectedEncoding { get; init; } = string.Empty;
    public char DetectedDelimiter { get; init; }
    public int SampleRowCount { get; init; }
    public ColumnAnalysis ColumnAnalysis { get; init; } = new();
    public GridAnalysis GridAnalysis { get; init; } = new();
    public IReadOnlyList<ValidationMessage> QualityIssues { get; init; } = [];
}

/// <summary>
/// Column analysis results
/// </summary>
public sealed class ColumnAnalysis
{
    public string[] ColumnNames { get; init; } = [];
    public Dictionary<string, ColumnInfo> Columns { get; init; } = new();
}

/// <summary>
/// Individual column information
/// </summary>
public sealed class ColumnInfo
{
    public string Name { get; init; } = string.Empty;
    public int SampleCount { get; init; }
    public int NonEmptyCount { get; init; }
    public int UniqueValues { get; init; }
    public int NumericCount { get; init; }
    public bool IsNumeric { get; init; }
    public double Min { get; init; }
    public double Max { get; init; }
    public double Mean { get; init; }
}

/// <summary>
/// Grid structure analysis
/// </summary>
public sealed class GridAnalysis
{
    public double[] UniqueXValues { get; init; } = [];
    public double[] UniqueYValues { get; init; } = [];
    public double[] UniqueZValues { get; init; } = [];
    public int UniqueXCount { get; init; }
    public int UniqueYCount { get; init; }
    public int UniqueZCount { get; init; }
    public int ExpectedGridPoints { get; init; }
    public int ActualPoints { get; init; }
    public double? XSpacing { get; init; }
    public double? YSpacing { get; init; }
    public double XSpacingVariance { get; init; }
    public double YSpacingVariance { get; init; }
    public bool IsRegularGrid { get; init; }
}

/// <summary>
/// Import result
/// </summary>
public sealed class ImportResult
{
    public string FileName { get; init; } = string.Empty;
    public string SurveyId { get; init; } = string.Empty;
    public DateTime StartedAt { get; init; }
    public DateTime CompletedAt { get; init; }
    public ImportStatus Status { get; init; }
    public int TotalRowsRead { get; init; }
    public int MeasuredSampleCount { get; init; }
    public int MissingSampleCount { get; init; }
    public int DuplicateSampleCount { get; init; }
    public int InvalidSampleCount { get; init; }
    public List<CanonicalSample> Samples { get; init; } = new();
    public MissingDataMask MissingDataMask { get; init; } = new();
    public DatasetStatistics Statistics { get; init; } = new();
    public CoordinateSystemInfo CoordinateSystem { get; init; } = new();
    public ValidationResult ValidationResult { get; init; } = new();
    public string? ErrorMessage { get; init; }
    public Exception? Exception { get; init; }
}

/// <summary>
/// Import status
/// </summary>
public enum ImportStatus
{
    Pending,
    Success,
    Failed,
    Cancelled,
    PartialSuccess
}

/// <summary>
/// Validation result
/// </summary>
public sealed class ValidationResult
{
    public bool IsValid { get; init; }
    public IReadOnlyList<ValidationMessage> Messages { get; init; } = [];
    public int ValidRows { get; init; }
    public int InvalidRows { get; init; }
    public int WarningRows { get; init; }
}

/// <summary>
/// Validation message
/// </summary>
public sealed class ValidationMessage
{
    public ValidationSeverity Severity { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public int? RowIndex { get; init; }
    public string? ColumnName { get; init; }
}

/// <summary>
/// Validation severity
/// </summary>
public enum ValidationSeverity
{
    Info,
    Warning,
    Error
}