using System;
using System.Collections.Generic;
using AnomalyEntity = CalvertKS700.Core.Domain.Anomaly.Anomaly;
using CalvertKS700.Core.Domain.Anomaly;
using CalvertKS700.Core.Domain.CanonicalDataset;
using CalvertKS700.Core.Domain.CoordinateGeometry;
using FluentAssertions;
using Xunit;

namespace CalvertKS700.Tests.Core.Domain.Anomaly;

public sealed class AnomalyIdGeneratorTests
{
    [Fact]
    public void GenerateNext_ReturnsFormattedId()
    {
        // Arrange
        var generator = new AnomalyIdGenerator();

        // Act
        var id = generator.GenerateNext();

        // Assert
        id.Should().Be("ANOMALY-0001");
    }

    [Fact]
    public void GenerateNext_IncrementsCounter()
    {
        // Arrange
        var generator = new AnomalyIdGenerator();

        // Act
        var id1 = generator.GenerateNext();
        var id2 = generator.GenerateNext();
        var id3 = generator.GenerateNext();

        // Assert
        id1.Should().Be("ANOMALY-0001");
        id2.Should().Be("ANOMALY-0002");
        id3.Should().Be("ANOMALY-0003");
    }

    [Fact]
    public void GenerateNext_Multiple_ReturnsSequentialIds()
    {
        // Arrange
        var generator = new AnomalyIdGenerator();

        // Act
        var ids = generator.GenerateNext(5);

        // Assert
        ids.Should().HaveCount(5);
        ids[0].Should().Be("ANOMALY-0001");
        ids[4].Should().Be("ANOMALY-0005");
    }

    [Fact]
    public void PeekNext_DoesNotIncrement()
    {
        // Arrange
        var generator = new AnomalyIdGenerator();

        // Act
        var peeked = generator.PeekNext();
        var generated = generator.GenerateNext();

        // Assert
        peeked.Should().Be("ANOMALY-0001");
        generated.Should().Be("ANOMALY-0001");
    }

    [Fact]
    public void Reset_SetsCounterToZero()
    {
        // Arrange
        var generator = new AnomalyIdGenerator();
        generator.GenerateNext();
        generator.GenerateNext();

        // Act
        generator.Reset();
        var next = generator.GenerateNext();

        // Assert
        next.Should().Be("ANOMALY-0001");
    }

    [Fact]
    public void Reset_WithValue_SetsSpecificCounter()
    {
        // Arrange
        var generator = new AnomalyIdGenerator();

        // Act
        generator.Reset(100);
        var next = generator.GenerateNext();

        // Assert
        next.Should().Be("ANOMALY-0101");
    }

    [Fact]
    public void InitializeFromExisting_FindsMaxAndContinues()
    {
        // Arrange
        var generator = new AnomalyIdGenerator();
        var existing = new[] { "ANOMALY-0005", "ANOMALY-0012", "ANOMALY-0003" };

        // Act
        generator.InitializeFromExisting(existing);
        var next = generator.GenerateNext();

        // Assert
        next.Should().Be("ANOMALY-0013");
    }

    [Fact]
    public void InitializeFromExisting_HandlesInvalidIds()
    {
        // Arrange
        var generator = new AnomalyIdGenerator();
        var existing = new[] { "ANOMALY-0010", "INVALID", "ANOMALY-ABC", "", null! };

        // Act
        generator.InitializeFromExisting(existing);
        var next = generator.GenerateNext();

        // Assert
        next.Should().Be("ANOMALY-0011");
    }

    [Fact]
    public void Count_ReturnsGeneratedCount()
    {
        // Arrange
        var generator = new AnomalyIdGenerator();

        // Act & Assert
        generator.Count.Should().Be(0);
        generator.GenerateNext();
        generator.Count.Should().Be(1);
        generator.GenerateNext(3);
        generator.Count.Should().Be(4);
    }

    [Fact]
    public async Task ThreadSafety_ConcurrentAccessProducesUniqueIdsAsync()
    {
        // Arrange
        var generator = new AnomalyIdGenerator();
        var threads = 10;
        var iterations = 100;
        var results = new System.Collections.Concurrent.ConcurrentBag<string>();

        // Act
        var tasks = Enumerable.Range(0, threads).Select(_ => System.Threading.Tasks.Task.Run(() =>
        {
            for (int i = 0; i < iterations; i++)
            {
                results.Add(generator.GenerateNext());
            }
        })).ToArray();

        await System.Threading.Tasks.Task.WhenAll(tasks);

        // Assert
        results.Should().HaveCount(threads * iterations);
        results.Distinct().Should().HaveCount(threads * iterations, "All IDs must be unique");
    }
}

public sealed class AnomalyTests
{
    private static AnomalyEntity CreateValidAnomaly()
    {
        return AnomalyEntity.Create(
            datasetVersionId: "DATASET-V1",
            anomalyId: "ANOMALY-0001",
            category: AnomalyCategory.VoidCavity,
            boundingBox: new BoundingBox3D(
                new Point3D(0, 0, 0),
                new Point3D(10, 10, 10)),
            sampleIds: ["SAMPLE-001", "SAMPLE-002"],
            sourceRowIndices: [0, 1],
            intensityRange: new ValueRange(-50, 50),
            intensityStats: new ValueStatistics { Mean = 0, StdDev = 25 },
            shape: new ShapeDescriptors { Sphericity = 0.8 },
            continuity: new ContinuityMetrics { ConnectivityScore = 0.9 },
            qualityScore: 0.85,
            uncertaintyScore: 0.15,
            detectionAlgorithm: "ZScoreDetector",
            detectionAlgorithmVersion: "1.0",
            detectionParameters: new Dictionary<string, object> { ["threshold"] = 3.0 },
            createdBy: "System"
        );
    }

    [Fact]
    public void Create_ReturnsAnomalyWithAllProperties()
    {
        // Act
        var anomaly = CreateValidAnomaly();

        // Assert
        anomaly.DatasetVersionId.Should().Be("DATASET-V1");
        anomaly.AnomalyId.Should().Be("ANOMALY-0001");
        anomaly.Category.Should().Be(AnomalyCategory.VoidCavity);
        anomaly.MeasuredSampleCount.Should().Be(2);
        anomaly.SampleIds.Should().HaveCount(2);
        anomaly.QualityScore.Should().Be(0.85);
        anomaly.UncertaintyScore.Should().Be(0.15);
        anomaly.ReviewStatus.Should().Be(AnomalyReviewStatus.Pending);
        anomaly.Version.Should().Be(1);
        anomaly.CreatedBy.Should().Be("System");
    }

    [Fact]
    public void Create_SetsCenterFromBoundingBox()
    {
        // Arrange
        var bbox = new BoundingBox3D(new Point3D(0, 0, 0), new Point3D(10, 20, 30));

        // Act
        var anomaly = AnomalyEntity.Create(
            "DS", "ANOMALY-001", AnomalyCategory.Unclassified, bbox,
            [], [], new ValueRange(0, 1), new ValueStatistics(),
            new ShapeDescriptors(), new ContinuityMetrics(),
            0.5, 0.5, "Algo", "1.0", new Dictionary<string, object>(), "User");

        // Assert
        anomaly.Center.Should().Be(bbox.Center);
    }

    [Fact]
    public void WithCategory_ReturnsNewAnomalyWithUpdatedCategory()
    {
        // Arrange
        var anomaly = CreateValidAnomaly();
        var originalVersion = anomaly.Version;

        // Act
        var updated = anomaly.WithCategory(AnomalyCategory.MetalLike, "Reviewer");

        // Assert
        updated.Should().NotBeSameAs(anomaly);
        updated.Category.Should().Be(AnomalyCategory.MetalLike);
        updated.Version.Should().Be(originalVersion + 1);
        updated.ModifiedBy.Should().Be("Reviewer");
        updated.ModifiedAt.Should().NotBeNull();
    }

    [Fact]
    public void WithReviewStatus_ReturnsNewAnomalyWithUpdatedStatus()
    {
        // Arrange
        var anomaly = CreateValidAnomaly();

        // Act
        var updated = anomaly.WithReviewStatus(AnomalyReviewStatus.Accepted, "Confirmed void", "Expert");

        // Assert
        updated.ReviewStatus.Should().Be(AnomalyReviewStatus.Accepted);
        updated.ReviewNotes.Should().Be("Confirmed void");
        updated.Version.Should().Be(anomaly.Version + 1);
        updated.ModifiedBy.Should().Be("Expert");
    }

    [Fact]
    public void WithAlternativeExplanation_AddsExplanation()
    {
        // Arrange
        var anomaly = CreateValidAnomaly();
        var explanation = new AlternativeExplanation
        {
            Category = AnomalyCategory.GeologicalLayer,
            Description = "Could be layer boundary",
            Confidence = 0.3,
            ProposedBy = "Geologist"
        };

        // Act
        var updated = anomaly.WithAlternativeExplanation(explanation, "Geologist");

        // Assert
        updated.AlternativeExplanations.Should().HaveCount(1);
        updated.AlternativeExplanations[0].Should().Be(explanation);
        updated.Version.Should().Be(anomaly.Version + 1);
    }

    [Fact]
    public void WithTagAdded_AddsNewTag()
    {
        // Arrange
        var anomaly = CreateValidAnomaly();

        // Act
        var updated = anomaly.WithTagAdded("priority-high", "Manager");

        // Assert
        updated.Tags.Should().Contain("priority-high");
        updated.Version.Should().Be(anomaly.Version + 1);
    }

    [Fact]
    public void WithTagAdded_DoesNotDuplicateExistingTag()
    {
        // Arrange
        var anomaly = CreateValidAnomaly().WithTagAdded("existing", "User");
        var originalVersion = anomaly.Version;

        // Act
        var updated = anomaly.WithTagAdded("existing", "User");

        // Assert
        updated.Should().BeSameAs(anomaly); // No change, returns same instance
        updated.Version.Should().Be(originalVersion);
    }

    [Fact]
    public void GetDimensions_ReturnsBoundingBoxSize()
    {
        // Arrange
        var anomaly = CreateValidAnomaly();

        // Act
        var dims = anomaly.GetDimensions();

        // Assert
        dims.X.Should().Be(10);
        dims.Y.Should().Be(10);
        dims.Z.Should().Be(10);
    }

    [Fact]
    public void GetVolume_ReturnsBoundingBoxVolume()
    {
        // Arrange
        var anomaly = CreateValidAnomaly();

        // Act
        var volume = anomaly.GetVolume();

        // Assert
        volume.Should().Be(1000); // 10 * 10 * 10
    }
}

public sealed class ValueRangeTests
{
    [Fact]
    public void FromValues_ReturnsCorrectRange()
    {
        // Act
        var range = ValueRange.FromValues(new[] { 1.0, 5.0, 3.0, -2.0, 10.0 });

        // Assert
        range.Min.Should().Be(-2.0);
        range.Max.Should().Be(10.0);
        range.Range.Should().Be(12.0);
        range.Mid.Should().Be(4.0);
    }

    [Fact]
    public void FromValues_HandlesNaNAndInfinity()
    {
        // Act
        var range = ValueRange.FromValues(new[] { 1.0, double.NaN, 5.0, double.PositiveInfinity, 3.0 });

        // Assert
        range.Min.Should().Be(1.0);
        range.Max.Should().Be(5.0);
    }

    [Fact]
    public void FromValues_Empty_ReturnsEmpty()
    {
        // Act
        var range = ValueRange.FromValues(Array.Empty<double>());

        // Assert
        range.Should().Be(ValueRange.Empty);
    }

    [Fact]
    public void Contains_ReturnsTrueForInRange()
    {
        // Arrange
        var range = new ValueRange(0, 10);

        // Assert
        range.Contains(5).Should().BeTrue();
        range.Contains(0).Should().BeTrue();
        range.Contains(10).Should().BeTrue();
    }

    [Fact]
    public void Contains_ReturnsFalseForOutOfRange()
    {
        // Arrange
        var range = new ValueRange(0, 10);

        // Assert
        range.Contains(-1).Should().BeFalse();
        range.Contains(11).Should().BeFalse();
    }
}