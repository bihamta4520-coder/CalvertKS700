using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using CalvertKS700.Core.Common;
using CalvertKS700.Core.Domain.CanonicalDataset;
using CalvertKS700.Core.Domain.Survey;
using CalvertKS700.Core.Import.CSV.Models;
using CalvertKS700.Core.Import.Forensics;
using CsvHelper;
using CsvHelper.Configuration;

// Type aliases to resolve ambiguity
using CSVValidationResult = CalvertKS700.Core.Import.CSV.Models.ValidationResult;
using CSVValidationMessage = CalvertKS700.Core.Import.CSV.Models.ValidationMessage;
using CSVValidationSeverity = CalvertKS700.Core.Import.CSV.Models.ValidationSeverity;
using ForensicValidationResult = CalvertKS700.Core.Import.Forensics.ValidationResult;
using ForensicValidationMessage = CalvertKS700.Core.Import.Forensics.ValidationMessage;
using ForensicValidationSeverity = CalvertKS700.Core.Import.Forensics.ValidationSeverity;
using CanonicalMissingReason = CalvertKS700.Core.Domain.CanonicalDataset.MissingReason;
using CanonicalMissingCoordinate = CalvertKS700.Core.Domain.CanonicalDataset.MissingCoordinate;
using CanonicalMissingDataMask = CalvertKS700.Core.Domain.CanonicalDataset.MissingDataMask;

namespace CalvertKS700.Core.Import.CSV;

/// <summary>
/// CSV import service with forensic validation
/// Implements the import workflow from CKS-M02 specification
/// </summary>
public sealed class CsvImportService
{
    private readonly ForensicValidator _validator;
    private readonly string _parserVersion = "1.0.0";

    public CsvImportService()
    {
        _validator = new ForensicValidator();
    }

    /// <summary>
    /// Performs pre-import analysis without committing
    /// </summary>
    public async Task<PreImportReport> AnalyzeAsync(string filePath, CancellationToken cancellationToken = default)
    {
        using var stream = File.OpenRead(filePath);
        return await AnalyzeAsync(stream, Path.GetFileName(filePath), cancellationToken);
    }

    /// <summary>
    /// Performs pre-import analysis on a stream
    /// </summary>
    public async Task<PreImportReport> AnalyzeAsync(Stream stream, string fileName, CancellationToken cancellationToken = default)
    {
        // Detect encoding
        var detectedEncoding = DetectEncoding(stream);
        stream.Position = 0;

        // Detect delimiter
        var detectedDelimiter = DetectDelimiter(stream, detectedEncoding);
        stream.Position = 0;

        // Read sample rows for column analysis
        var sampleRows = await ReadSampleRowsAsync(stream, detectedEncoding, detectedDelimiter, 1000, cancellationToken);
        var sampleRowCount = sampleRows.Count;

        var columnAnalysis = AnalyzeColumns(sampleRows);
        var gridAnalysis = AnalyzeGridStructure(sampleRows, columnAnalysis);
        var forensicQualityIssues = _validator.ValidateSampleRows(sampleRows, columnAnalysis);

        // Compute file hash
        stream.Position = 0;
        var fileHash = await ComputeHashAsync(stream, cancellationToken);

        return new PreImportReport
        {
            FileName = fileName,
            FileSizeBytes = stream.Length,
            AnalyzedAt = DateTime.UtcNow,
            DetectedEncoding = detectedEncoding,
            DetectedDelimiter = detectedDelimiter,
            SampleRowCount = sampleRowCount,
            ColumnAnalysis = columnAnalysis,
            GridAnalysis = gridAnalysis,
            QualityIssues = forensicQualityIssues.Select(m => new CSVValidationMessage
            {
                Severity = (CSVValidationSeverity)m.Severity,
                Code = m.Code,
                Message = m.Message,
                RowIndex = m.RowIndex,
                ColumnName = m.ColumnName
            }).ToArray(),
            FileHash = fileHash
        };
    }

    /// <summary>
    /// Imports CSV data into a canonical dataset
    /// </summary>
    public async Task<ImportResult> ImportAsync(
        string filePath,
        ImportConfiguration config,
        string surveyId,
        string createdBy,
        CancellationToken cancellationToken = default)
    {
        using var stream = File.OpenRead(filePath);
        return await ImportAsync(stream, Path.GetFileName(filePath), config, surveyId, createdBy, cancellationToken);
    }

    /// <summary>
    /// Imports CSV data from a stream
    /// </summary>
    public async Task<ImportResult> ImportAsync(
        Stream stream,
        string fileName,
        ImportConfiguration config,
        string surveyId,
        string createdBy,
        CancellationToken cancellationToken = default)
    {
        var startedAt = DateTime.UtcNow;

        try
        {
            // Read all rows
            var rows = await ReadAllRowsAsync(stream, config, cancellationToken);
            var totalRowsRead = rows.Count;

            // Validate rows
            var validation = _validator.ValidateRows(rows, config.ColumnMapping);

            if (!validation.IsValid && config.Validation.CheckNonFinite)
            {
                var completedAtFail = DateTime.UtcNow;
                return new ImportResult
                {
                    FileName = fileName,
                    SurveyId = surveyId,
                    StartedAt = startedAt,
                    CompletedAt = completedAtFail,
                    Status = ImportStatus.Failed,
                    TotalRowsRead = totalRowsRead,
                    ValidationResult = ToCsvValidationResult(validation),
                    Samples = [],
                    MissingDataMask = new MissingDataMask(),
                    Statistics = new DatasetStatistics(),
                    CoordinateSystem = new CoordinateSystemInfo(),
                    ErrorMessage = "Validation failed: invalid rows found"
                };
            }

            // Build canonical samples
            var samples = BuildCanonicalSamples(rows, config, surveyId, createdBy);
            var measuredSampleCount = samples.Count(s => !s.IsInterpolated && s.Validity == SampleValidity.Valid);
            var missingSampleCount = samples.Count(s => s.Validity == SampleValidity.Missing);
            var duplicateSampleCount = samples.Count(s => s.Validity == SampleValidity.Duplicate);
            var invalidSampleCount = samples.Count(s => s.Validity == SampleValidity.Invalid);

            // Build missing data mask
            var missingDataMask = BuildMissingDataMask(samples, config);

            // Compute statistics
            var statistics = ComputeStatistics(samples);

            // Build coordinate system info
            var coordinateSystem = BuildCoordinateSystemInfo(config, samples);

            var completedAt = DateTime.UtcNow;
            return new ImportResult
            {
                FileName = fileName,
                SurveyId = surveyId,
                StartedAt = startedAt,
                CompletedAt = completedAt,
                Status = ImportStatus.Success,
                TotalRowsRead = totalRowsRead,
                ValidationResult = ToCsvValidationResult(validation),
                Samples = samples,
                MeasuredSampleCount = measuredSampleCount,
                MissingSampleCount = missingSampleCount,
                DuplicateSampleCount = duplicateSampleCount,
                InvalidSampleCount = invalidSampleCount,
                MissingDataMask = missingDataMask,
                Statistics = statistics,
                CoordinateSystem = coordinateSystem
            };
        }
        catch (Exception ex)
        {
            var completedAt = DateTime.UtcNow;
            return new ImportResult
            {
                FileName = fileName,
                SurveyId = surveyId,
                StartedAt = startedAt,
                CompletedAt = completedAt,
                Status = ImportStatus.Failed,
                TotalRowsRead = 0,
                ValidationResult = new CSVValidationResult { IsValid = false, Messages = [], ValidRows = 0, InvalidRows = 0, WarningRows = 0 },
                Samples = [],
                MissingDataMask = new MissingDataMask(),
                Statistics = new DatasetStatistics(),
                CoordinateSystem = new CoordinateSystemInfo(),
                ErrorMessage = ex.Message,
                Exception = ex
            };
        }
    }

    private string DetectEncoding(Stream stream)
    {
        // Simple BOM detection
        var bom = new byte[4];
        stream.Read(bom, 0, 4);
        stream.Position = 0;

        if (bom[0] == 0xEF && bom[1] == 0xBB && bom[2] == 0xBF) return "UTF-8";
        if (bom[0] == 0xFF && bom[1] == 0xFE) return "UTF-16LE";
        if (bom[0] == 0xFE && bom[1] == 0xFF) return "UTF-16BE";
        if (bom[0] == 0x00 && bom[1] == 0x00 && bom[2] == 0xFE && bom[3] == 0xFF) return "UTF-32BE";
        if (bom[0] == 0xFF && bom[1] == 0xFE && bom[2] == 0x00 && bom[3] == 0x00) return "UTF-32LE";

        return "UTF-8"; // Default
    }

    private char DetectDelimiter(Stream stream, string encoding)
    {
        using var reader = new StreamReader(stream, Encoding.GetEncoding(encoding), true, 1024, true);
        var firstLine = reader.ReadLine() ?? "";

        var delimiters = new[] { ',', ';', '\t', '|', ':' };
        var maxCount = 0;
        char bestDelimiter = ',';

        foreach (var delim in delimiters)
        {
            var count = firstLine.Count(c => c == delim);
            if (count > maxCount)
            {
                maxCount = count;
                bestDelimiter = delim;
            }
        }

        return bestDelimiter;
    }

    private async Task<List<Dictionary<string, string>>> ReadSampleRowsAsync(
        Stream stream, string encoding, char delimiter, int maxRows, CancellationToken ct)
    {
        var rows = new List<Dictionary<string, string>>();

        using var reader = new StreamReader(stream, Encoding.GetEncoding(encoding), true, 1024, true);
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = delimiter.ToString(),
            HasHeaderRecord = true,
            MissingFieldFound = null,
            BadDataFound = null
        });

        await csv.ReadAsync();
        csv.ReadHeader();

        int count = 0;
        while (await csv.ReadAsync() && count < maxRows)
        {
            var row = new Dictionary<string, string>();
            foreach (var header in csv.HeaderRecord ?? [])
            {
                row[header] = csv.GetField(header) ?? "";
            }
            rows.Add(row);
            count++;
        }

        return rows;
    }

    private async Task<List<Dictionary<string, string>>> ReadAllRowsAsync(
        Stream stream, ImportConfiguration config, CancellationToken ct)
    {
        var rows = new List<Dictionary<string, string>>();

        using var reader = new StreamReader(stream, Encoding.GetEncoding(config.CsvOptions.Encoding), true, 1024, true);
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = config.CsvOptions.Delimiter.ToString(),
            HasHeaderRecord = config.CsvOptions.HasHeader,
            MissingFieldFound = null,
            BadDataFound = null
        });

        if (config.CsvOptions.HasHeader)
        {
            await csv.ReadAsync();
            csv.ReadHeader();
        }

        while (await csv.ReadAsync())
        {
            ct.ThrowIfCancellationRequested();

            var row = new Dictionary<string, string>();
            foreach (var header in csv.HeaderRecord ?? [])
            {
                row[header] = csv.GetField(header) ?? "";
            }
            rows.Add(row);
        }

        return rows;
    }

    private ColumnAnalysis AnalyzeColumns(List<Dictionary<string, string>> rows)
    {
        if (rows.Count == 0)
        {
            return new ColumnAnalysis
            {
                ColumnNames = [],
                Columns = new Dictionary<string, ColumnInfo>()
            };
        }

        var headers = rows[0].Keys.ToArray();
        var columns = new Dictionary<string, ColumnInfo>();

        foreach (var header in headers)
        {
            var values = rows.Select(r => r.GetValueOrDefault(header, "")).ToArray();
            var nonEmptyCount = values.Count(v => !string.IsNullOrWhiteSpace(v));
            var uniqueValues = values.Distinct().Count();

            // Try to parse as numeric
            var numericValues = new List<double>();
            foreach (var v in values)
            {
                if (double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var num))
                {
                    numericValues.Add(num);
                }
            }

            var numericCount = numericValues.Count;
            var isNumeric = numericCount > 0;
            double min = 0, max = 0, mean = 0;

            if (isNumeric)
            {
                min = numericValues.Min();
                max = numericValues.Max();
                mean = numericValues.Average();
            }

            columns[header] = new ColumnInfo
            {
                Name = header,
                SampleCount = values.Length,
                NonEmptyCount = nonEmptyCount,
                UniqueValues = uniqueValues,
                NumericCount = numericCount,
                IsNumeric = isNumeric,
                Min = min,
                Max = max,
                Mean = mean
            };
        }

        return new ColumnAnalysis
        {
            ColumnNames = headers,
            Columns = columns
        };
    }

    private GridAnalysis AnalyzeGridStructure(List<Dictionary<string, string>> rows, ColumnAnalysis columnAnalysis)
    {
        // Find coordinate columns
        var coordColumns = columnAnalysis.Columns.Values
            .Where(c => c.IsNumeric && (c.Name.Equals("X", StringComparison.OrdinalIgnoreCase) ||
                                       c.Name.Equals("Y", StringComparison.OrdinalIgnoreCase) ||
                                       c.Name.Equals("Z", StringComparison.OrdinalIgnoreCase)))
            .ToList();

        if (coordColumns.Count < 2)
        {
            return new GridAnalysis
            {
                UniqueXValues = [],
                UniqueYValues = [],
                UniqueZValues = [],
                UniqueXCount = 0,
                UniqueYCount = 0,
                UniqueZCount = 0,
                ExpectedGridPoints = 0,
                ActualPoints = rows.Count,
                XSpacing = null,
                YSpacing = null,
                XSpacingVariance = 0,
                YSpacingVariance = 0,
                IsRegularGrid = false
            };
        }

        // Extract coordinate values
        var xCol = coordColumns.FirstOrDefault(c => c.Name.Equals("X", StringComparison.OrdinalIgnoreCase));
        var yCol = coordColumns.FirstOrDefault(c => c.Name.Equals("Y", StringComparison.OrdinalIgnoreCase));
        var zCol = coordColumns.FirstOrDefault(c => c.Name.Equals("Z", StringComparison.OrdinalIgnoreCase));

        if (xCol != null && yCol != null)
        {
            var xValues = rows.Select(r => double.Parse(r.GetValueOrDefault(xCol.Name, "0"), CultureInfo.InvariantCulture)).Distinct().OrderBy(v => v).ToArray();
            var yValues = rows.Select(r => double.Parse(r.GetValueOrDefault(yCol.Name, "0"), CultureInfo.InvariantCulture)).Distinct().OrderBy(v => v).ToArray();

            double? xSpacing = null;
            double xSpacingVariance = 0;
            double? ySpacing = null;
            double ySpacingVariance = 0;

            if (xValues.Length > 1)
            {
                var xSpacings = xValues.Skip(1).Zip(xValues, (a, b) => a - b).ToArray();
                xSpacing = xSpacings.Distinct().Count() == 1 ? xSpacings[0] : null;
                xSpacingVariance = xSpacings.Variance();
            }

            if (yValues.Length > 1)
            {
                var ySpacings = yValues.Skip(1).Zip(yValues, (a, b) => a - b).ToArray();
                ySpacing = ySpacings.Distinct().Count() == 1 ? ySpacings[0] : null;
                ySpacingVariance = ySpacings.Variance();
            }

            var isRegularGrid = xSpacing.HasValue && ySpacing.HasValue &&
                                xSpacingVariance < 1e-6 && ySpacingVariance < 1e-6;

            double[] zValues = [];
            int uniqueZCount = 0;

            if (zCol != null)
            {
                zValues = rows.Select(r => double.Parse(r.GetValueOrDefault(zCol.Name, "0"), CultureInfo.InvariantCulture)).Distinct().OrderBy(v => v).ToArray();
                uniqueZCount = zValues.Length;
            }

            return new GridAnalysis
            {
                UniqueXValues = xValues,
                UniqueYValues = yValues,
                UniqueZValues = zValues,
                UniqueXCount = xValues.Length,
                UniqueYCount = yValues.Length,
                UniqueZCount = uniqueZCount,
                ExpectedGridPoints = xValues.Length * yValues.Length,
                ActualPoints = rows.Count,
                XSpacing = xSpacing,
                YSpacing = ySpacing,
                XSpacingVariance = xSpacingVariance,
                YSpacingVariance = ySpacingVariance,
                IsRegularGrid = isRegularGrid
            };
        }

        return new GridAnalysis
        {
            UniqueXValues = [],
            UniqueYValues = [],
            UniqueZValues = [],
            UniqueXCount = 0,
            UniqueYCount = 0,
            UniqueZCount = 0,
            ExpectedGridPoints = 0,
            ActualPoints = rows.Count,
            XSpacing = null,
            YSpacing = null,
            XSpacingVariance = 0,
            YSpacingVariance = 0,
            IsRegularGrid = false
        };
    }

    private List<CanonicalSample> BuildCanonicalSamples(
        List<Dictionary<string, string>> rows,
        ImportConfiguration config,
        string surveyId,
        string createdBy)
    {
        var samples = new List<CanonicalSample>();
        var datasetVersionId = $"dataset-{System.Ulid.NewUlid()}";
        var seenCoordinates = new HashSet<(double, double, double)>();

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];

            // Parse coordinates
            var x = ParseCoordinate(row, config.ColumnMapping.XColumn);
            var y = ParseCoordinate(row, config.ColumnMapping.YColumn);
            var z = ParseCoordinate(row, config.ColumnMapping.ZColumn);
            var intensity = ParseCoordinate(row, config.ColumnMapping.IntensityColumn);

            var coordKey = (x, y, z);
            bool isDuplicate = !seenCoordinates.Add(coordKey);

            SampleValidity validity;
            if (isDuplicate)
                validity = SampleValidity.Duplicate;
            else if (double.IsNaN(x) || double.IsNaN(y) || double.IsNaN(z) || double.IsNaN(intensity))
                validity = SampleValidity.Invalid;
            else
                validity = SampleValidity.Valid;

            // Apply normalization
            var (normX, normY, normZ, normIntensity) = ApplyNormalization(x, y, z, intensity, config.Normalization);
            var (dispX, dispY, dispZ) = ApplyAxisMapping(normX, normY, normZ, config.Normalization.AxisMapping);

            var additionalMetadata = new Dictionary<string, string>();
            foreach (var kvp in config.ColumnMapping.MetadataColumns)
            {
                if (row.TryGetValue(kvp.Value, out var val))
                    additionalMetadata[kvp.Key] = val;
            }

            var sample = CanonicalSample.CreateMeasured(
                datasetVersionId,
                surveyId,
                config.ColumnMapping.XColumn, // sourceFileId placeholder
                i,
                x, y, z, intensity,
                normX, normY, normZ, normIntensity,
                dispX, dispY, dispZ,
                "UNKNOWN", // intensity unit
                "UNKNOWN", // coordinate unit
                config.ColumnMapping.XColumn, // sourceReference placeholder
                "", // sourceHash placeholder
                _parserVersion,
                createdBy,
                additionalMetadata,
                validity);

            samples.Add(sample);
        }

        return samples;
    }

    private (double X, double Y, double Z, double Intensity) ApplyNormalization(
        double x, double y, double z, double intensity, NormalizationOptions norm)
    {
        var normX = x;
        var normY = y;
        var normZ = z;
        var normIntensity = intensity;

        if (norm.CenterAtOrigin)
        {
            // Centering would require knowing global min/max - simplified here
        }

        if (norm.ScaleCoordinates)
        {
            normX *= norm.ScaleFactor;
            normY *= norm.ScaleFactor;
            normZ *= norm.ScaleFactor;
        }

        return (normX, normY, normZ, normIntensity);
    }

    private (double X, double Y, double Z) ApplyAxisMapping(
        double x, double y, double z, AxisMapping mapping)
    {
        var coords = new[] { x, y, z };
        var result = new double[3];

        var sources = new[] { (int)mapping.OutputX, (int)mapping.OutputY, (int)mapping.OutputZ };
        var inverts = new[] { mapping.InvertX, mapping.InvertY, mapping.InvertZ };

        for (int i = 0; i < 3; i++)
        {
            result[i] = inverts[i] ? -coords[sources[i]] : coords[sources[i]];
        }

        return (result[0], result[1], result[2]);
    }

    private double ParseCoordinate(Dictionary<string, string> row, string columnName)
    {
        if (row.TryGetValue(columnName, out var value) &&
            double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
        {
            return result;
        }
        return double.NaN;
    }

    private MissingDataMask BuildMissingDataMask(List<CanonicalSample> samples, ImportConfiguration config)
    {
        var measuredCoords = samples
            .Where(s => s.Validity == SampleValidity.Valid)
            .Select(s => (s.NormalizedX, s.NormalizedY, s.NormalizedZ))
            .Distinct()
            .ToHashSet();

        // For regular grids, compute expected vs actual
        var xValues = samples.Where(s => s.Validity == SampleValidity.Valid).Select(s => s.NormalizedX).Distinct().OrderBy(v => v).ToArray();
        var yValues = samples.Where(s => s.Validity == SampleValidity.Valid).Select(s => s.NormalizedY).Distinct().OrderBy(v => v).ToArray();
        var zValues = samples.Where(s => s.Validity == SampleValidity.Valid).Select(s => s.NormalizedZ).Distinct().OrderBy(v => v).ToArray();

        var missingCoordinates = new List<MissingCoordinate>();

        if (xValues.Length > 0 && yValues.Length > 0)
        {
            var expectedGridPositions = xValues.Length * yValues.Length * Math.Max(1, zValues.Length);
            var measuredPositions = measuredCoords.Count;
            var coverageRatio = expectedGridPositions > 0
                ? (double)measuredPositions / expectedGridPositions
                : 0;
            var supportsStructuredGrid = xValues.Length > 1 && yValues.Length > 1;

            // Find missing coordinates (simplified for first Z level)
            var baseZ = zValues.Length > 0 ? zValues[0] : 0;
            foreach (var x in xValues)
            {
                foreach (var y in yValues)
                {
                    if (!measuredCoords.Contains((x, y, baseZ)))
                    {
                        missingCoordinates.Add(
                            new MissingCoordinate { X = x, Y = y, Z = baseZ, Reason = CanonicalMissingReason.NotAcquired }
                        );
                    }
                }
            }

            return new MissingDataMask
            {
                MissingCoordinates = missingCoordinates,
                ExpectedGridPositions = expectedGridPositions,
                MeasuredPositions = measuredPositions,
                CoverageRatio = coverageRatio,
                SupportsStructuredGrid = supportsStructuredGrid
            };
        }

        return new MissingDataMask
        {
            MissingCoordinates = [],
            ExpectedGridPositions = 0,
            MeasuredPositions = 0,
            CoverageRatio = 0,
            SupportsStructuredGrid = false
        };
    }

    private DatasetStatistics ComputeStatistics(List<CanonicalSample> samples)
    {
        var measured = samples.Where(s => s.Validity == SampleValidity.Valid).ToArray();

        return new DatasetStatistics
        {
            TotalSamples = samples.Count,
            MeasuredSamples = measured.Length,
            MissingSamples = samples.Count(s => s.Validity == SampleValidity.Missing),
            InterpolatedSamples = samples.Count(s => s.Validity == SampleValidity.Interpolated),
            DuplicateSamples = samples.Count(s => s.Validity == SampleValidity.Duplicate),
            InvalidSamples = samples.Count(s => s.Validity == SampleValidity.Invalid),
            IntensityStats = ComputeValueStats(measured.Select(s => s.NormalizedIntensity)),
            XStats = ComputeValueStats(measured.Select(s => s.NormalizedX)),
            YStats = ComputeValueStats(measured.Select(s => s.NormalizedY)),
            ZStats = ComputeValueStats(measured.Select(s => s.NormalizedZ)),
            UniqueXCount = measured.Select(s => s.NormalizedX).Distinct().Count(),
            UniqueYCount = measured.Select(s => s.NormalizedY).Distinct().Count(),
            UniqueZCount = measured.Select(s => s.NormalizedZ).Distinct().Count(),
            GridRegularityScore = ComputeGridRegularity(measured)
        };
    }

    private ValueStatistics ComputeValueStats(IEnumerable<double> values)
    {
        var vals = values.Where(v => !double.IsNaN(v) && !double.IsInfinity(v)).OrderBy(v => v).ToArray();
        if (vals.Length == 0) return new ValueStatistics();

        var mean = vals.Average();
        var variance = vals.Select(v => (v - mean) * (v - mean)).Average();

        return new ValueStatistics
        {
            Min = vals.First(),
            Max = vals.Last(),
            Mean = mean,
            Median = vals.Length % 2 == 0
                ? (vals[vals.Length / 2 - 1] + vals[vals.Length / 2]) / 2.0
                : vals[vals.Length / 2],
            StdDev = Math.Sqrt(variance),
            Variance = variance,
            Q1 = vals[vals.Length / 4],
            Q3 = vals[3 * vals.Length / 4],
            IQR = vals[3 * vals.Length / 4] - vals[vals.Length / 4]
        };
    }

    private double ComputeGridRegularity(CanonicalSample[] samples)
    {
        // Simplified grid regularity computation
        var xCoords = samples.Select(s => s.NormalizedX).Distinct().OrderBy(v => v).ToArray();
        var yCoords = samples.Select(s => s.NormalizedY).Distinct().OrderBy(v => v).ToArray();

        if (xCoords.Length < 2 || yCoords.Length < 2) return 0;

        var xSpacings = xCoords.Skip(1).Zip(xCoords, (a, b) => a - b).ToArray();
        var ySpacings = yCoords.Skip(1).Zip(yCoords, (a, b) => a - b).ToArray();

        var xRegular = xSpacings.Distinct().Count() == 1 ? 1.0 : 0.5;
        var yRegular = ySpacings.Distinct().Count() == 1 ? 1.0 : 0.5;

        return (xRegular + yRegular) / 2.0;
    }

    private CoordinateSystemInfo BuildCoordinateSystemInfo(ImportConfiguration config, List<CanonicalSample> samples)
    {
        return new CoordinateSystemInfo
        {
            Unit = config.Normalization.ScaleCoordinates ? "normalized" : "UNKNOWN",
            XAxisMeaning = "UNKNOWN",
            YAxisMeaning = "UNKNOWN",
            ZAxisMeaning = "UNKNOWN",
            ZIsValidatedDepth = false
        };
    }

    private async Task<string> ComputeHashAsync(Stream stream, CancellationToken ct)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var hash = await sha256.ComputeHashAsync(stream, ct);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    // Helper to convert ForensicValidator result to CSV Models result
    private CSVValidationResult ToCsvValidationResult(ForensicValidationResult forensic)
    {
        return new CSVValidationResult
        {
            IsValid = forensic.IsValid,
            Messages = forensic.Messages.Select(m => new CSVValidationMessage
            {
                Severity = (CSVValidationSeverity)m.Severity,
                Code = m.Code,
                Message = m.Message,
                RowIndex = m.RowIndex,
                ColumnName = m.ColumnName
            }).ToArray(),
            ValidRows = forensic.ValidRows,
            InvalidRows = forensic.InvalidRows,
            WarningRows = forensic.WarningRows
        };
    }
}

/// <summary>
/// Extension for variance calculation
/// </summary>
file static class Extensions
{
    public static double Variance(this double[] values)
    {
        if (values.Length == 0) return 0;
        var mean = values.Average();
        return values.Select(v => (v - mean) * (v - mean)).Average();
    }
}