using System.ComponentModel.DataAnnotations;

namespace CalvertKS700.Application.DTOs;

/// <summary>
/// Pre-import analysis request
/// </summary>
public sealed record PreImportAnalysisRequest
{
    [Required]
    [MaxLength(500)]
    public string FilePath { get; init; } = string.Empty;

    public string? Encoding { get; init; }
    public char? Delimiter { get; init; }
    public bool HasHeader { get; init; } = true;
    public int MaxSampleRows { get; init; } = 1000;
}

/// <summary>
/// Pre-import analysis response
/// </summary>
public sealed record PreImportAnalysisResponse
{
    public string FileName { get; init; } = string.Empty;
    public long FileSizeBytes { get; init; }
    public string FileHash { get; init; } = string.Empty;
    public string DetectedEncoding { get; init; } = string.Empty;
    public char DetectedDelimiter { get; init; }
    public int SampleRowCount { get; init; }
    public ColumnAnalysisDto ColumnAnalysis { get; init; } = new();
    public GridAnalysisDto GridAnalysis { get; init; } = new();
    public IReadOnlyList<ValidationMessageDto> QualityIssues { get; init; } = [];
    public bool IsValidForImport { get; init; }
    public string? RecommendedColumnMapping { get; init; }
}

/// <summary>
/// Column analysis DTO
/// </summary>
public sealed record ColumnAnalysisDto
{
    public string[] ColumnNames { get; init; } = [];
    public Dictionary<string, ColumnInfoDto> Columns { get; init; } = new();
}

/// <summary>
/// Column info DTO
/// </summary>
public sealed record ColumnInfoDto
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
/// Grid analysis DTO
/// </summary>
public sealed record GridAnalysisDto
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
/// Import request
/// </summary>
public sealed record ImportRequest
{
    [Required]
    [MaxLength(500)]
    public string FilePath { get; init; } = string.Empty;

    [Required]
    public string SurveyId { get; init; } = string.Empty;

    public string? Encoding { get; init; }
    public char? Delimiter { get; init; }
    public bool HasHeader { get; init; } = true;

    [Required]
    public ColumnMappingDto ColumnMapping { get; init; } = new();

    public CoordinateSystemDto CoordinateSystem { get; init; } = new();
    public string IntensityUnit { get; init; } = "UNKNOWN";
    public string CoordinateUnit { get; init; } = "mm";

    public IReadOnlyDictionary<string, string> Metadata { get; init; } = new Dictionary<string, string>();
}

/// <summary>
/// Column mapping DTO
/// </summary>
public sealed record ColumnMappingDto
{
    [Required]
    public string XColumn { get; init; } = string.Empty;

    [Required]
    public string YColumn { get; init; } = string.Empty;

    [Required]
    public string ZColumn { get; init; } = string.Empty;

    [Required]
    public string IntensityColumn { get; init; } = string.Empty;

    public string? QualityColumn { get; init; }
    public IReadOnlyDictionary<string, string> AdditionalColumns { get; init; } = new Dictionary<string, string>();
}

/// <summary>
/// Coordinate system DTO
/// </summary>
public sealed record CoordinateSystemDto
{
    public string Type { get; init; } = "Cartesian";
    public string Unit { get; init; } = "mm";
    public double OriginX { get; init; }
    public double OriginY { get; init; }
    public double OriginZ { get; init; }
    public double RotationX { get; init; }
    public double RotationY { get; init; }
    public double RotationZ { get; init; }
    public double ScaleFactor { get; init; } = 1.0;
}

/// <summary>
/// Import response
/// </summary>
public sealed record ImportResponse
{
    public string FileName { get; init; } = string.Empty;
    public string SurveyId { get; init; } = string.Empty;
    public string DatasetVersionId { get; init; } = string.Empty;
    public ImportStatusDto Status { get; init; }
    public DateTime StartedAt { get; init; }
    public DateTime CompletedAt { get; init; }
    public int TotalRowsRead { get; init; }
    public int MeasuredSampleCount { get; init; }
    public int MissingSampleCount { get; init; }
    public int DuplicateSampleCount { get; init; }
    public int InvalidSampleCount { get; init; }
    public MissingDataMaskDto MissingDataMask { get; init; } = new();
    public DatasetStatisticsDto Statistics { get; init; } = new();
    public CoordinateSystemInfoDto CoordinateSystem { get; init; } = new();
    public ValidationResultDto ValidationResult { get; init; } = new();
    public string? ErrorMessage { get; init; }
}

/// <summary>
/// Import status DTO
/// </summary>
public enum ImportStatusDto
{
    Pending = 0,
    Success = 1,
    Failed = 2,
    Cancelled = 3,
    PartialSuccess = 4
}

/// <summary>
/// Missing data mask DTO
/// </summary>
public sealed record MissingDataMaskDto
{
    public int TotalPositions { get; init; }
    public int MeasuredPositions { get; init; }
    public int MissingPositionsCount { get; init; }
    public double CoverageRatio { get; init; }
    public IReadOnlyList<MissingGridPositionDto> MissingPositions { get; init; } = [];
}

/// <summary>
/// Missing grid position DTO
/// </summary>
public sealed record MissingGridPositionDto
{
    public double X { get; init; }
    public double Y { get; init; }
    public double Z { get; init; }
    public MissingReasonDto Reason { get; init; }
}

/// <summary>
/// Missing reason DTO
/// </summary>
public enum MissingReasonDto
{
    Unknown = 0,
    NotAcquired = 1,
    AcquisitionError = 2,
    FilteredOut = 3,
    OutlierRemoved = 4,
    UserExcluded = 5
}

/// <summary>
/// Dataset statistics DTO
/// </summary>
public sealed record DatasetStatisticsDto
{
    public int SampleCount { get; init; }
    public double IntensityMin { get; init; }
    public double IntensityMax { get; init; }
    public double IntensityMean { get; init; }
    public double IntensityStdDev { get; init; }
    public double XMin { get; init; }
    public double XMax { get; init; }
    public double YMin { get; init; }
    public double YMax { get; init; }
    public double ZMin { get; init; }
    public double ZMax { get; init; }
    public BoundingBoxDto BoundingBox { get; init; } = new();
}

/// <summary>
/// Bounding box DTO
/// </summary>
public sealed record BoundingBoxDto
{
    public Point3DDto Min { get; init; } = new();
    public Point3DDto Max { get; init; } = new();
    public Point3DDto Center { get; init; } = new();
    public double SizeX { get; init; }
    public double SizeY { get; init; }
    public double SizeZ { get; init; }
}

/// <summary>
/// 3D point DTO
/// </summary>
public sealed record Point3DDto
{
    public double X { get; init; }
    public double Y { get; init; }
    public double Z { get; init; }
}

/// <summary>
/// Coordinate system info DTO
/// </summary>
public sealed record CoordinateSystemInfoDto
{
    public string Type { get; init; } = "Cartesian";
    public string Unit { get; init; } = "mm";
    public Point3DDto Origin { get; init; } = new();
    public AffineTransformDto Transform { get; init; } = new();
}

/// <summary>
/// Affine transform DTO
/// </summary>
public sealed record AffineTransformDto
{
    public double[,] Matrix { get; init; } = new double[4, 4];
    public double[] Translation { get; init; } = new double[3];
    public double[] Scale { get; init; } = new double[3];
    public double[] Rotation { get; init; } = new double[3];
}

/// <summary>
/// Validation result DTO
/// </summary>
public sealed record ValidationResultDto
{
    public bool IsValid { get; init; }
    public IReadOnlyList<ValidationMessageDto> Messages { get; init; } = [];
    public int ValidRows { get; init; }
    public int InvalidRows { get; init; }
    public int WarningRows { get; init; }
}

/// <summary>
/// Validation message DTO
/// </summary>
public sealed record ValidationMessageDto
{
    public ValidationSeverityDto Severity { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public int? RowIndex { get; init; }
    public string? ColumnName { get; init; }
}

/// <summary>
/// Validation severity DTO
/// </summary>
public enum ValidationSeverityDto
{
    Info = 0,
    Warning = 1,
    Error = 2
}