using System;
using System.Collections.Generic;
using CanonicalDatasetEntity = CalvertKS700.Core.Domain.CanonicalDataset.CanonicalDataset;
using CalvertKS700.Core.Domain.CanonicalDataset;
using CalvertKS700.Core.Domain.CoordinateGeometry;
using FluentAssertions;
using Xunit;

namespace CalvertKS700.Tests.Core.Domain.CanonicalDataset;

public sealed class CanonicalDatasetTests
{
    private static CanonicalDatasetEntity CreateValidDataset()
    {
        return CanonicalDatasetEntity.CreateFromImport(
            surveyId: "SURVEY-001",
            importConfig: new ImportConfiguration
            {
                ColumnMapping = new ColumnMapping
                {
                    XColumn = "X",
                    YColumn = "Y",
                    ZColumn = "Z",
                    IntensityColumn = "Intensity",
                    UserConfirmed = true
                },
                CsvOptions = new CsvParsingOptions
                {
                    Encoding = "UTF-8",
                    Delimiter = ',',
                    HasHeader = true
                },
                Normalization = new NormalizationOptions
                {
                    CenterAtOrigin = false,
                    ScaleCoordinates = false
                },
                Validation = new ValidationOptions
                {
                    CheckDuplicates = true,
                    CheckNonFinite = true,
                    CheckGridCompleteness = true
                }
            },
            coordinateSystem: new CoordinateSystemInfo
            {
                Unit = "m",
                XAxisMeaning = "Easting",
                YAxisMeaning = "Northing",
                ZAxisMeaning = "Depth",
                ZIsValidatedDepth = false
            },
            statistics: new DatasetStatistics
            {
                TotalSamples = 1000,
                MeasuredSamples = 950,
                MissingSamples = 50,
                UniqueXCount = 50,
                UniqueYCount = 20,
                UniqueZCount = 1,
                GridRegularityScore = 0.95
            },
            missingDataMask: new MissingDataMask
            {
                ExpectedGridPositions = 1000,
                MeasuredPositions = 950,
                CoverageRatio = 0.95,
                SupportsStructuredGrid = true
            },
            sourceReference: "survey_001.csv",
            sourceHash: "SHA256:abc123...",
            parserVersion: "1.0.0",
            createdBy: "System"
        );
    }

    [Fact]
    public void CreateFromImport_ReturnsDatasetWithAllProperties()
    {
        // Act
        var dataset = CreateValidDataset();

        // Assert
        dataset.SurveyId.Should().Be("SURVEY-001");
        dataset.VersionLabel.Should().Be("v1.0");
        dataset.Status.Should().Be(DatasetStatus.Ready);
        dataset.Version.Should().Be(1);
        dataset.CreatedBy.Should().Be("System");
        dataset.ParentDatasetVersionId.Should().BeNull();
    }

    [Fact]
    public void CreateFromImport_SetsProvenanceCorrectly()
    {
        // Act
        var dataset = CreateValidDataset();

        // Assert
        dataset.SourceReference.Should().Be("survey_001.csv");
        dataset.SourceHash.Should().Be("SHA256:abc123...");
        dataset.ParserVersion.Should().Be("1.0.0");
    }

    [Fact]
    public void CreateDerived_CreatesNewVersionWithParentLineage()
    {
        // Arrange
        var parent = CreateValidDataset();

        // Act
        var derived = CanonicalDatasetEntity.CreateDerived(
            surveyId: "SURVEY-001",
            parentDatasetVersionId: parent.Id,
            parentDataset: parent,
            importConfig: parent.ImportConfig,
            coordinateSystem: parent.CoordinateSystem,
            statistics: parent.Statistics with { TotalSamples = 1000 },
            missingDataMask: parent.MissingDataMask,
            processingRunId: "RUN-001",
            description: "Filtered outliers",
            createdBy: "Processor"
        );

        // Assert
        derived.SurveyId.Should().Be("SURVEY-001");
        derived.ParentDatasetVersionId.Should().Be(parent.Id);
        derived.VersionLabel.Should().Be("v1.1"); // Incremented minor version
        derived.Description.Should().Be("Filtered outliers");
        derived.ProcessingRunIds.Should().Contain("RUN-001");
        derived.CreatedBy.Should().Be("Processor");
        derived.SourceReference.Should().Be(parent.SourceReference); // Preserved
        derived.SourceHash.Should().Be(parent.SourceHash); // Preserved
    }

    [Fact]
    public void IncrementVersion_HandlesStandardSemanticVersions()
    {
        // Test private method via CreateDerived
        var parent = CreateValidDataset();
        parent.GetType().GetProperty("VersionLabel")!.SetValue(parent, "v1.0");

        var derived = CanonicalDatasetEntity.CreateDerived(
            "SURVEY", parent.Id, parent, parent.ImportConfig,
            parent.CoordinateSystem, parent.Statistics, parent.MissingDataMask,
            "RUN-1", "Test", "User");

        derived.VersionLabel.Should().Be("v1.1");

        // Test v2.3 -> v2.4
        derived.GetType().GetProperty("VersionLabel")!.SetValue(derived, "v2.3");
        var derived2 = CanonicalDatasetEntity.CreateDerived(
            "SURVEY", derived.Id, derived, derived.ImportConfig,
            derived.CoordinateSystem, derived.Statistics, derived.MissingDataMask,
            "RUN-2", "Test", "User");

        derived2.VersionLabel.Should().Be("v2.4");
    }

    [Fact]
    public void IncrementVersion_HandlesNonStandardVersion()
    {
        var parent = CreateValidDataset();
        parent.GetType().GetProperty("VersionLabel")!.SetValue(parent, "custom-version");

        var derived = CanonicalDatasetEntity.CreateDerived(
            "SURVEY", parent.Id, parent, parent.ImportConfig,
            parent.CoordinateSystem, parent.Statistics, parent.MissingDataMask,
            "RUN-1", "Test", "User");

        derived.VersionLabel.Should().Be("custom-version.1");
    }

    [Fact]
    public void WithStatistics_ReturnsNewDatasetWithUpdatedStats()
    {
        // Arrange
        var dataset = CreateValidDataset();
        var originalVersion = dataset.Version;
        var newStats = new DatasetStatistics { TotalSamples = 2000 };

        // Act
        var updated = dataset.WithStatistics(newStats, "Analyst");

        // Assert
        updated.Should().NotBeSameAs(dataset);
        updated.Statistics.TotalSamples.Should().Be(2000);
        updated.Version.Should().Be(originalVersion + 1);
        updated.ModifiedBy.Should().Be("Analyst");
    }

    [Fact]
    public void WithProcessingRun_AddsRunId()
    {
        // Arrange
        var dataset = CreateValidDataset();
        var originalCount = dataset.ProcessingRunIds.Count;

        // Act
        var updated = dataset.WithProcessingRun("RUN-NEW", "Operator");

        // Assert
        updated.ProcessingRunIds.Should().HaveCount(originalCount + 1);
        updated.ProcessingRunIds.Should().Contain("RUN-NEW");
    }

    [Fact]
    public void WithProcessingRun_DoesNotDuplicateExistingRun()
    {
        // Arrange
        var dataset = CreateValidDataset();
        dataset.GetType().GetProperty("ProcessingRunIds")!.SetValue(dataset, new[] { "RUN-001", "RUN-002" });
        var originalCount = dataset.ProcessingRunIds.Count;

        // Act
        var updated = dataset.WithProcessingRun("RUN-001", "Operator");

        // Assert
        updated.ProcessingRunIds.Should().HaveCount(originalCount); // No duplicate
    }

    [Fact]
    public void WithStatus_ReturnsNewDatasetWithUpdatedStatus()
    {
        // Arrange
        var dataset = CreateValidDataset();
        var originalVersion = dataset.Version;

        // Act
        var updated = dataset.WithStatus(DatasetStatus.Processing, "Processor");

        // Assert
        updated.Status.Should().Be(DatasetStatus.Processing);
        updated.Version.Should().Be(originalVersion + 1);
        updated.ModifiedBy.Should().Be("Processor");
    }
}

public sealed class DatasetStatisticsTests
{
    [Fact]
    public void Default_InitializesWithZeros()
    {
        // Act
        var stats = new DatasetStatistics();

        // Assert
        stats.TotalSamples.Should().Be(0);
        stats.MeasuredSamples.Should().Be(0);
        stats.IntensityStats.Should().NotBeNull();
        stats.XStats.Should().NotBeNull();
    }
}

public sealed class CoordinateSystemInfoTests
{
    [Fact]
    public void Default_UnitIsUnknown()
    {
        // Act
        var cs = new CoordinateSystemInfo();

        // Assert
        cs.Unit.Should().Be("UNKNOWN");
        cs.XAxisMeaning.Should().Be("UNKNOWN");
        cs.YAxisMeaning.Should().Be("UNKNOWN");
        cs.ZAxisMeaning.Should().Be("UNKNOWN");
        cs.ZIsValidatedDepth.Should().BeFalse();
    }

    [Fact]
    public void ZIsValidatedDepth_RequiresDepthCalibration()
    {
        // Arrange
        var cs = new CoordinateSystemInfo
        {
            ZIsValidatedDepth = true,
            DepthCalibration = new DepthCalibration
            {
                Method = "KnownTarget",
                PropagationVelocity = 0.1,
                Reference = "Metal plate at 2m"
            }
        };

        // Assert
        cs.ZIsValidatedDepth.Should().BeTrue();
        cs.DepthCalibration.Should().NotBeNull();
        cs.DepthCalibration!.PropagationVelocity.Should().Be(0.1);
    }
}

public sealed class MissingDataMaskTests
{
    [Fact]
    public void CoverageRatio_CalculatedCorrectly()
    {
        // Act
        var mask = new MissingDataMask
        {
            ExpectedGridPositions = 1000,
            MeasuredPositions = 950
        };

        // Assert
        mask.CoverageRatio.Should().Be(0.95);
    }

    [Fact]
    public void SupportsStructuredGrid_FalseWhenIrregular()
    {
        // Act
        var mask = new MissingDataMask
        {
            SupportsStructuredGrid = false
        };

        // Assert
        mask.SupportsStructuredGrid.Should().BeFalse();
    }
}

public sealed class ValueStatisticsTests
{
    [Fact]
    public void Default_InitializesWithDefaults()
    {
        // Act
        var stats = new ValueStatistics();

        // Assert
        stats.Min.Should().Be(0);
        stats.Max.Should().Be(0);
        stats.Mean.Should().Be(0);
    }
}

public sealed class DepthCalibrationTests
{
    [Fact]
    public void Default_HasNullValues()
    {
        // Act
        var cal = new DepthCalibration();

        // Assert
        cal.Method.Should().Be(string.Empty);
        cal.PropagationVelocity.Should().BeNull();
        cal.TimeZeroOffset.Should().BeNull();
        cal.CalibrationDate.Should().BeNull();
    }
}