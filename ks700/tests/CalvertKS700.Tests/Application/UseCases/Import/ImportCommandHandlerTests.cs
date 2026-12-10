using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CalvertKS700.Application.Common.Interfaces;
using CalvertKS700.Application.DTOs;
using CalvertKS700.Application.UseCases.Import;
using CalvertKS700.Core.Import.CSV;
using CalvertKS700.Core.Import.CSV.Models;
using Forensics = CalvertKS700.Core.Import.Forensics;
using CalvertKS700.Core.Domain.CanonicalDataset;
using CalvertKS700.Core.Domain.Survey;
using CalvertKS700.Core.Domain.CoordinateGeometry;
using CalvertKS700.Core.Domain.ProcessingLineage;
using FluentAssertions;
using Moq;
using Serilog;
using Xunit;

namespace CalvertKS700.Tests.Application.UseCases.Import;

/// <summary>
/// Tests for Import command handlers
/// </summary>
public sealed class ImportCommandHandlerTests
{
    private readonly Mock<CsvImportService> _mockCsvImportService;
    private readonly Mock<Forensics.ForensicValidator> _mockForensicValidator;
    private readonly Mock<ILogger> _mockLogger;
    private readonly PreImportAnalysisCommandHandler _preImportHandler;

    public ImportCommandHandlerTests()
    {
        _mockCsvImportService = new Mock<CsvImportService>(MockBehavior.Strict);
        _mockForensicValidator = new Mock<Forensics.ForensicValidator>(MockBehavior.Strict);
        _mockLogger = new Mock<ILogger>();
        _preImportHandler = new PreImportAnalysisCommandHandler(
            _mockCsvImportService.Object,
            _mockForensicValidator.Object,
            _mockLogger.Object);
    }

    [Fact]
    public async Task PreImportAnalysisCommandHandler_ValidRequest_ReturnsSuccess()
    {
        // Arrange
        var filePath = "/path/to/file.csv";
        var command = new PreImportAnalysisCommand
        {
            Request = new PreImportAnalysisRequest { FilePath = filePath },
            UserId = "test-user"
        };

        var columnAnalysis = new ColumnAnalysis
        {
            ColumnNames = ["X", "Y", "Z", "Intensity"],
            Columns = new Dictionary<string, ColumnInfo>
            {
                ["X"] = new() { Name = "X", SampleCount = 100, NonEmptyCount = 100, UniqueValues = 10, NumericCount = 100, IsNumeric = true, Min = 0, Max = 100, Mean = 50 },
                ["Y"] = new() { Name = "Y", SampleCount = 100, NonEmptyCount = 100, UniqueValues = 10, NumericCount = 100, IsNumeric = true, Min = 0, Max = 100, Mean = 50 },
                ["Z"] = new() { Name = "Z", SampleCount = 100, NonEmptyCount = 100, UniqueValues = 10, NumericCount = 100, IsNumeric = true, Min = 0, Max = 10, Mean = 5 },
                ["Intensity"] = new() { Name = "Intensity", SampleCount = 100, NonEmptyCount = 100, UniqueValues = 50, NumericCount = 100, IsNumeric = true, Min = 0, Max = 1000, Mean = 500 }
            }
        };

        var gridAnalysis = new GridAnalysis
        {
            UniqueXValues = [0, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100],
            UniqueYValues = [0, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100],
            UniqueZValues = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10],
            UniqueXCount = 11,
            UniqueYCount = 11,
            UniqueZCount = 11,
            ExpectedGridPoints = 1331,
            ActualPoints = 100,
            XSpacing = 10,
            YSpacing = 10,
            XSpacingVariance = 0,
            YSpacingVariance = 0,
            IsRegularGrid = true
        };

        var report = new PreImportReport
        {
            FileName = "file.csv",
            FileSizeBytes = 1024,
            FileHash = "abc123",
            DetectedEncoding = "UTF-8",
            DetectedDelimiter = ',',
            SampleRowCount = 100,
            ColumnAnalysis = columnAnalysis,
            GridAnalysis = gridAnalysis
        };

        _mockCsvImportService
            .Setup(s => s.AnalyzeAsync(filePath, It.IsAny<CancellationToken>()))
            .ReturnsAsync(report);

        var validationMessages = new List<Forensics.ValidationMessage>
        {
            new() { Severity = Forensics.ValidationSeverity.Info, Code = "INFO", Message = "File looks good", RowIndex = null, ColumnName = null }
        };

        _mockForensicValidator
            .Setup(v => v.ValidateSampleRows(It.IsAny<List<Dictionary<string, string>>>(), It.IsAny<ColumnAnalysis>()))
            .Returns(validationMessages);

        // Act
        var result = await _preImportHandler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.FileName.Should().Be("file.csv");
        result.Value.FileSizeBytes.Should().Be(1024);
        result.Value.FileHash.Should().Be("abc123");
        result.Value.DetectedEncoding.Should().Be("UTF-8");
        result.Value.DetectedDelimiter.Should().Be(',');
        result.Value.SampleRowCount.Should().Be(100);
        result.Value.ColumnAnalysis.ColumnNames.Should().BeEquivalentTo(["X", "Y", "Z", "Intensity"]);
        result.Value.GridAnalysis.UniqueXCount.Should().Be(11);
        result.Value.GridAnalysis.IsRegularGrid.Should().BeTrue();
        result.Value.QualityIssues.Should().HaveCount(1);
        result.Value.IsValidForImport.Should().BeTrue();
        result.Value.RecommendedColumnMapping.Should().Be("X,Y,Z,Intensity");

        _mockCsvImportService.Verify(s => s.AnalyzeAsync(filePath, It.IsAny<CancellationToken>()), Times.Once);
        _mockForensicValidator.Verify(v => v.ValidateSampleRows(It.IsAny<List<Dictionary<string, string>>>(), It.IsAny<ColumnAnalysis>()), Times.Once);
    }

    [Fact]
    public async Task PreImportAnalysisCommandHandler_AnalysisFails_ReturnsFailure()
    {
        // Arrange
        var filePath = "/path/to/file.csv";
        var command = new PreImportAnalysisCommand
        {
            Request = new PreImportAnalysisRequest { FilePath = filePath },
            UserId = "test-user"
        };

        _mockCsvImportService
            .Setup(s => s.AnalyzeAsync(filePath, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new FileNotFoundException("File not found"));

        // Act
        var result = await _preImportHandler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Pre-import analysis failed");
    }

    [Fact]
    public async Task PreImportAnalysisCommandHandler_ValidationErrors_ReturnsNotValidForImport()
    {
        // Arrange
        var filePath = "/path/to/file.csv";
        var command = new PreImportAnalysisCommand
        {
            Request = new PreImportAnalysisRequest { FilePath = filePath },
            UserId = "test-user"
        };

        var columnAnalysis = new ColumnAnalysis
        {
            ColumnNames = ["X", "Y"],
            Columns = new Dictionary<string, ColumnInfo>
            {
                ["X"] = new() { Name = "X", SampleCount = 100, NonEmptyCount = 100, UniqueValues = 10, NumericCount = 100, IsNumeric = true, Min = 0, Max = 100, Mean = 50 },
                ["Y"] = new() { Name = "Y", SampleCount = 100, NonEmptyCount = 100, UniqueValues = 10, NumericCount = 100, IsNumeric = true, Min = 0, Max = 100, Mean = 50 }
            }
        };

        var gridAnalysis = new GridAnalysis
        {
            UniqueXValues = [0, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100],
            UniqueYValues = [0, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100],
            UniqueZValues = [],
            UniqueXCount = 11,
            UniqueYCount = 11,
            UniqueZCount = 0,
            ExpectedGridPoints = 121,
            ActualPoints = 100,
            XSpacing = 10,
            YSpacing = 10,
            XSpacingVariance = 0,
            YSpacingVariance = 0,
            IsRegularGrid = true
        };

        var report = new PreImportReport
        {
            FileName = "file.csv",
            FileSizeBytes = 1024,
            FileHash = "abc123",
            DetectedEncoding = "UTF-8",
            DetectedDelimiter = ',',
            SampleRowCount = 100,
            ColumnAnalysis = columnAnalysis,
            GridAnalysis = gridAnalysis
        };

        _mockCsvImportService
            .Setup(s => s.AnalyzeAsync(filePath, It.IsAny<CancellationToken>()))
            .ReturnsAsync(report);

        var validationMessages = new List<Forensics.ValidationMessage>
        {
            new() { Severity = Forensics.ValidationSeverity.Error, Code = "MISSING_COLUMN", Message = "Required column 'Z' not found", RowIndex = null, ColumnName = "Z" }
        };

        _mockForensicValidator
            .Setup(v => v.ValidateSampleRows(It.IsAny<List<Dictionary<string, string>>>(), It.IsAny<ColumnAnalysis>()))
            .Returns(validationMessages);

        // Act
        var result = await _preImportHandler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.IsValidForImport.Should().BeFalse();
        result.Value.QualityIssues.Should().ContainSingle(q => q.Severity == ValidationSeverityDto.Error && q.Code == "MISSING_COLUMN");
    }
}