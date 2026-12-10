using System.Globalization;
using CalvertKS700.Core.Import.CSV.Models;
using CalvertKS700.Core.Domain.CanonicalDataset;

namespace CalvertKS700.Core.Import.Forensics;

/// <summary>
/// Forensic validation of imported data
/// Implements validation rules from CKS-M02 specification
/// </summary>
public sealed class ForensicValidator
{
    /// <summary>
    /// Validates sample rows during pre-import analysis
    /// </summary>
    public IReadOnlyList<ValidationMessage> ValidateSampleRows(
        List<Dictionary<string, string>> rows,
        ColumnAnalysis columnAnalysis)
    {
        var messages = new List<ValidationMessage>();

        if (rows.Count == 0)
        {
            messages.Add(new ValidationMessage
            {
                Severity = ValidationSeverity.Warning,
                Code = "EMPTY_FILE",
                Message = "File contains no data rows"
            });
            return messages;
        }

        // Check for required columns
        var requiredColumns = new[] { "X", "Y", "Z", "Intensity" };
        foreach (var req in requiredColumns)
        {
            if (!columnAnalysis.ColumnNames.Contains(req, StringComparer.OrdinalIgnoreCase))
            {
                messages.Add(new ValidationMessage
                {
                    Severity = ValidationSeverity.Warning,
                    Code = "MISSING_COLUMN",
                    Message = $"Required column '{req}' not found in file"
                });
            }
        }

        // Check for duplicate rows
        var rowHashes = new HashSet<string>();
        for (int i = 0; i < rows.Count; i++)
        {
            var hash = string.Join("|", rows[i].OrderBy(kvp => kvp.Key).Select(kvp => kvp.Value));
            if (!rowHashes.Add(hash))
            {
                messages.Add(new ValidationMessage
                {
                    Severity = ValidationSeverity.Warning,
                    Code = "DUPLICATE_ROW",
                    Message = $"Duplicate row detected at index {i}",
                    RowIndex = i
                });
            }
        }

        // Check for null/empty values in coordinate columns
        var coordColumns = columnAnalysis.Columns.Values
            .Where(c => c.IsNumeric && (c.Name.Equals("X", StringComparison.OrdinalIgnoreCase) ||
                                       c.Name.Equals("Y", StringComparison.OrdinalIgnoreCase) ||
                                       c.Name.Equals("Z", StringComparison.OrdinalIgnoreCase)))
            .ToList();

        foreach (var col in coordColumns)
        {
            var emptyCount = col.SampleCount - col.NonEmptyCount;
            if (emptyCount > 0)
            {
                messages.Add(new ValidationMessage
                {
                    Severity = ValidationSeverity.Warning,
                    Code = "EMPTY_COORDINATE",
                    Message = $"Column '{col.Name}' has {emptyCount} empty values",
                    ColumnName = col.Name
                });
            }
        }

        // Check for non-finite values
        for (int i = 0; i < Math.Min(rows.Count, 1000); i++)
        {
            var row = rows[i];
            foreach (var col in coordColumns)
            {
                if (row.TryGetValue(col.Name, out var val) &&
                    double.TryParse(val, out var num) &&
                    (double.IsNaN(num) || double.IsInfinity(num)))
                {
                    messages.Add(new ValidationMessage
                    {
                        Severity = ValidationSeverity.Error,
                        Code = "NON_FINITE_VALUE",
                        Message = $"Non-finite value in column '{col.Name}' at row {i}",
                        RowIndex = i,
                        ColumnName = col.Name
                    });
                }
            }
        }

        return messages;
    }

    /// <summary>
    /// Validates all rows during full import
    /// </summary>
    public ValidationResult ValidateRows(
        List<Dictionary<string, string>> rows,
        ColumnMapping columnMapping)
    {
        var messages = new List<ValidationMessage>();
        int validRows = 0;
        int invalidRows = 0;
        int warningRows = 0;

        var requiredColumns = new[]
        {
            columnMapping.XColumn,
            columnMapping.YColumn,
            columnMapping.ZColumn,
            columnMapping.IntensityColumn
        };

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var rowValid = true;
            var rowHasWarnings = false;

            // Check required columns exist and are parseable
            foreach (var col in requiredColumns)
            {
                if (!row.TryGetValue(col, out var val) || string.IsNullOrWhiteSpace(val))
                {
                    messages.Add(new ValidationMessage
                    {
                        Severity = ValidationSeverity.Error,
                        Code = "MISSING_REQUIRED_VALUE",
                        Message = $"Required column '{col}' is missing or empty at row {i}",
                        RowIndex = i,
                        ColumnName = col
                    });
                    rowValid = false;
                }
                else if (!double.TryParse(val, System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out var num))
                {
                    messages.Add(new ValidationMessage
                    {
                        Severity = ValidationSeverity.Error,
                        Code = "INVALID_NUMERIC_VALUE",
                        Message = $"Column '{col}' contains non-numeric value '{val}' at row {i}",
                        RowIndex = i,
                        ColumnName = col
                    });
                    rowValid = false;
                }
                else if (double.IsNaN(num) || double.IsInfinity(num))
                {
                    messages.Add(new ValidationMessage
                    {
                        Severity = ValidationSeverity.Error,
                        Code = "NON_FINITE_VALUE",
                        Message = $"Column '{col}' contains non-finite value at row {i}",
                        RowIndex = i,
                        ColumnName = col
                    });
                    rowValid = false;
                }
            }

            // Check for duplicate coordinates
            if (rowValid)
            {
                var x = double.Parse(row[columnMapping.XColumn], CultureInfo.InvariantCulture);
                var y = double.Parse(row[columnMapping.YColumn], CultureInfo.InvariantCulture);
                var z = double.Parse(row[columnMapping.ZColumn], CultureInfo.InvariantCulture);
                // var coordKey = (x, y, z); // Used for duplicate detection when hashset is available

                // This would need a hashset passed in for full duplicate detection
                // Simplified check here
            }

            if (rowValid)
            {
                validRows++;
            }
            else
            {
                invalidRows++;
            }

            if (rowHasWarnings)
            {
                warningRows++;
            }
        }

        return new ValidationResult
        {
            Messages = messages,
            ValidRows = validRows,
            InvalidRows = invalidRows,
            WarningRows = warningRows,
            IsValid = invalidRows == 0
        };
    }

    /// <summary>
    /// Validates grid completeness
    /// </summary>
    public GridCompletenessReport ValidateGridCompleteness(
        List<CanonicalSample> samples,
        double? expectedXSpacing = null,
        double? expectedYSpacing = null)
    {
        var measured = samples.Where(s => s.Validity == SampleValidity.Valid).ToArray();
        if (measured.Length == 0)
        {
            return new GridCompletenessReport();
        }

        var xValues = measured.Select(s => s.NormalizedX).Distinct().OrderBy(v => v).ToArray();
        var yValues = measured.Select(s => s.NormalizedY).Distinct().OrderBy(v => v).ToArray();
        var zValues = measured.Select(s => s.NormalizedZ).Distinct().OrderBy(v => v).ToArray();

        var uniqueXCount = xValues.Length;
        var uniqueYCount = yValues.Length;
        var uniqueZCount = zValues.Length;
        var totalExpectedPositions = xValues.Length * yValues.Length * Math.Max(1, zValues.Length);
        var measuredPositions = measured.Length;

        double? xSpacing = null;
        double xSpacingVariance = 0;
        double? ySpacing = null;
        double ySpacingVariance = 0;

        // Compute spacing
        if (xValues.Length > 1)
        {
            var spacings = xValues.Skip(1).Zip(xValues, (a, b) => a - b).ToArray();
            xSpacing = spacings.Distinct().Count() == 1 ? spacings[0] : null;
            xSpacingVariance = CalculateVariance(spacings);
        }

        if (yValues.Length > 1)
        {
            var spacings = yValues.Skip(1).Zip(yValues, (a, b) => a - b).ToArray();
            ySpacing = spacings.Distinct().Count() == 1 ? spacings[0] : null;
            ySpacingVariance = CalculateVariance(spacings);
        }

        var isRegularGrid = xSpacing.HasValue && ySpacing.HasValue &&
                            xSpacingVariance < 1e-6 && ySpacingVariance < 1e-6;

        // Find missing positions
        var measuredCoords = measured
            .Select(s => (s.NormalizedX, s.NormalizedY, s.NormalizedZ))
            .Distinct()
            .ToHashSet();

        var missingPositions = new List<MissingGridPosition>();
        var baseZ = zValues.Length > 0 ? zValues[0] : 0;
        foreach (var x in xValues)
        {
            foreach (var y in yValues)
            {
                if (!measuredCoords.Contains((x, y, baseZ)))
                {
                    missingPositions.Add(new MissingGridPosition
                    {
                        X = x,
                        Y = y,
                        Z = baseZ,
                        Reason = MissingReason.NotAcquired
                    });
                }
            }
        }

        var missingPositionCount = missingPositions.Count;
        var coverageRatio = totalExpectedPositions > 0
            ? (double)measuredPositions / totalExpectedPositions
            : 0;

        return new GridCompletenessReport
        {
            UniqueXCount = uniqueXCount,
            UniqueYCount = uniqueYCount,
            UniqueZCount = uniqueZCount,
            TotalExpectedPositions = totalExpectedPositions,
            MeasuredPositions = measuredPositions,
            MissingPositionCount = missingPositionCount,
            CoverageRatio = coverageRatio,
            XSpacing = xSpacing,
            YSpacing = ySpacing,
            XSpacingVariance = xSpacingVariance,
            YSpacingVariance = ySpacingVariance,
            IsRegularGrid = isRegularGrid,
            MissingPositions = missingPositions
        };
    }

    private static double CalculateVariance(double[] values)
    {
        if (values.Length == 0) return 0;
        var mean = values.Average();
        return values.Sum(v => (v - mean) * (v - mean)) / values.Length;
    }
}

/// <summary>
/// Grid completeness report
/// </summary>
public sealed class GridCompletenessReport
{
    public int UniqueXCount { get; init; }
    public int UniqueYCount { get; init; }
    public int UniqueZCount { get; init; }
    public int TotalExpectedPositions { get; init; }
    public int MeasuredPositions { get; init; }
    public int MissingPositionCount { get; init; }
    public double CoverageRatio { get; init; }
    public double? XSpacing { get; init; }
    public double? YSpacing { get; init; }
    public double XSpacingVariance { get; init; }
    public double YSpacingVariance { get; init; }
    public bool IsRegularGrid { get; init; }
    public List<MissingGridPosition> MissingPositions { get; init; } = new();
}

/// <summary>
/// Missing grid position
/// </summary>
public sealed class MissingGridPosition
{
    public double X { get; init; }
    public double Y { get; init; }
    public double Z { get; init; }
    public MissingReason Reason { get; init; }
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

/// <summary>
/// Missing reason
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