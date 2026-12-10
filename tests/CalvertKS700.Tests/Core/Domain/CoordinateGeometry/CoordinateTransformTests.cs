using System;
using CalvertKS700.Core.Domain.CoordinateGeometry;
using FluentAssertions;
using Xunit;

namespace CalvertKS700.Tests.Core.Domain.CoordinateGeometry;

public sealed class Point3DTests
{
    [Fact]
    public void Zero_ReturnsOrigin()
    {
        // Act
        var zero = Point3D.Zero;

        // Assert
        zero.X.Should().Be(0);
        zero.Y.Should().Be(0);
        zero.Z.Should().Be(0);
    }

    [Fact]
    public void Add_ReturnsCorrectSum()
    {
        // Arrange
        var a = new Point3D(1, 2, 3);
        var b = new Point3D(4, 5, 6);

        // Act
        var result = a.Add(b);

        // Assert
        result.Should().Be(new Point3D(5, 7, 9));
    }

    [Fact]
    public void Subtract_ReturnsCorrectDifference()
    {
        // Arrange
        var a = new Point3D(5, 7, 9);
        var b = new Point3D(1, 2, 3);

        // Act
        var result = a.Subtract(b);

        // Assert
        result.Should().Be(new Point3D(4, 5, 6));
    }

    [Fact]
    public void Multiply_ScalesCoordinates()
    {
        // Arrange
        var p = new Point3D(2, 3, 4);

        // Act
        var result = p.Multiply(2.5);

        // Assert
        result.Should().Be(new Point3D(5, 7.5, 10));
    }

    [Fact]
    public void Divide_ScalesCoordinates()
    {
        // Arrange
        var p = new Point3D(10, 20, 30);

        // Act
        var result = p.Divide(2);

        // Assert
        result.Should().Be(new Point3D(5, 10, 15));
    }

    [Fact]
    public void DistanceTo_CalculatesEuclideanDistance()
    {
        // Arrange
        var a = new Point3D(0, 0, 0);
        var b = new Point3D(3, 4, 0); // 3-4-5 triangle

        // Act
        var dist = a.DistanceTo(b);

        // Assert
        dist.Should().Be(5.0);
    }

    [Fact]
    public void DistanceTo_3D_CalculatesCorrectly()
    {
        // Arrange
        var a = new Point3D(1, 2, 3);
        var b = new Point3D(4, 6, 8);

        // Act
        var dist = a.DistanceTo(b);

        // Assert
        // dx=3, dy=4, dz=5 => sqrt(9+16+25) = sqrt(50) ≈ 7.071
        dist.Should().BeApproximately(Math.Sqrt(50), 1e-10);
    }
}

public sealed class BoundingBox3DTests
{
    [Fact]
    public void Center_CalculatesMidpoint()
    {
        // Arrange
        var box = new BoundingBox3D(new Point3D(0, 0, 0), new Point3D(10, 20, 30));

        // Act
        var center = box.Center;

        // Assert
        center.Should().Be(new Point3D(5, 10, 15));
    }

    [Fact]
    public void Size_CalculatesDimensions()
    {
        // Arrange
        var box = new BoundingBox3D(new Point3D(0, 0, 0), new Point3D(10, 20, 30));

        // Act
        var size = box.Size;

        // Assert
        size.Should().Be(new Point3D(10, 20, 30));
    }

    [Fact]
    public void Volume_CalculatesCorrectly()
    {
        // Arrange
        var box = new BoundingBox3D(new Point3D(0, 0, 0), new Point3D(10, 20, 30));

        // Act
        var volume = box.Volume;

        // Assert
        volume.Should().Be(6000.0); // 10 * 20 * 30
    }

    [Fact]
    public void Contains_ReturnsTrueForInsidePoint()
    {
        // Arrange
        var box = new BoundingBox3D(new Point3D(0, 0, 0), new Point3D(10, 10, 10));

        // Act & Assert
        box.Contains(new Point3D(5, 5, 5)).Should().BeTrue();
        box.Contains(new Point3D(0, 0, 0)).Should().BeTrue(); // On boundary
        box.Contains(new Point3D(10, 10, 10)).Should().BeTrue(); // On boundary
    }

    [Fact]
    public void Contains_ReturnsFalseForOutsidePoint()
    {
        // Arrange
        var box = new BoundingBox3D(new Point3D(0, 0, 0), new Point3D(10, 10, 10));

        // Act & Assert
        box.Contains(new Point3D(-1, 5, 5)).Should().BeFalse();
        box.Contains(new Point3D(11, 5, 5)).Should().BeFalse();
    }

    [Fact]
    public void FromPoints_CreatesBoundingBoxFromPoints()
    {
        // Arrange
        var points = new[]
        {
            new Point3D(1, 2, 3),
            new Point3D(4, 5, 6),
            new Point3D(-1, 0, 7)
        };

        // Act
        var box = BoundingBox3D.FromPoints(points);

        // Assert
        box.Min.Should().Be(new Point3D(-1, 0, 3));
        box.Max.Should().Be(new Point3D(4, 5, 7));
    }

    [Fact]
    public void FromPoints_Empty_ReturnsEmpty()
    {
        // Act
        var box = BoundingBox3D.FromPoints(Array.Empty<Point3D>());

        // Assert
        box.Should().Be(BoundingBox3D.Empty);
    }

    [Fact]
    public void Expand_AddsMargin()
    {
        // Arrange
        var box = new BoundingBox3D(new Point3D(0, 0, 0), new Point3D(10, 10, 10));

        // Act
        var expanded = box.Expand(2);

        // Assert
        expanded.Min.Should().Be(new Point3D(-2, -2, -2));
        expanded.Max.Should().Be(new Point3D(12, 12, 12));
    }

    [Fact]
    public void Union_CombinesBoxes()
    {
        // Arrange
        var box1 = new BoundingBox3D(new Point3D(0, 0, 0), new Point3D(5, 5, 5));
        var box2 = new BoundingBox3D(new Point3D(3, 3, 3), new Point3D(10, 10, 10));

        // Act
        var union = box1.Union(box2);

        // Assert
        union.Min.Should().Be(new Point3D(0, 0, 0));
        union.Max.Should().Be(new Point3D(10, 10, 10));
    }
}

public sealed class AffineTransformTests
{
    [Fact]
    public void Identity_TransformsPointToSelf()
    {
        // Act
        var result = AffineTransform.Identity.Transform(new Point3D(5, 10, 15));

        // Assert
        result.Should().Be(new Point3D(5, 10, 15));
    }

    [Fact]
    public void Translation_MovesPoint()
    {
        // Arrange
        var transform = AffineTransform.Translation(10, 20, 30);
        var point = new Point3D(1, 2, 3);

        // Act
        var result = transform.Transform(point);

        // Assert
        result.Should().Be(new Point3D(11, 22, 33));
    }

    [Fact]
    public void Scale_ScalesPoint()
    {
        // Arrange
        var transform = AffineTransform.Scale(2, 3, 4);
        var point = new Point3D(10, 10, 10);

        // Act
        var result = transform.Transform(point);

        // Assert
        result.Should().Be(new Point3D(20, 30, 40));
    }

    [Fact]
    public void UniformScale_ScalesUniformly()
    {
        // Arrange
        var transform = AffineTransform.UniformScale(0.5);
        var point = new Point3D(100, 200, 300);

        // Act
        var result = transform.Transform(point);

        // Assert
        result.Should().Be(new Point3D(50, 100, 150));
    }

    [Fact]
    public void RotateZ_RotatesAroundZAxis()
    {
        // Arrange
        var transform = AffineTransform.RotateZ(Math.PI / 2); // 90 degrees
        var point = new Point3D(1, 0, 0);

        // Act
        var result = transform.Transform(point);

        // Assert
        result.X.Should().BeApproximately(0, 1e-10);
        result.Y.Should().BeApproximately(1, 1e-10);
        result.Z.Should().Be(0);
    }

    [Fact]
    public void RotateY_RotatesAroundYAxis()
    {
        // Arrange
        var transform = AffineTransform.RotateY(Math.PI / 2); // 90 degrees
        var point = new Point3D(0, 0, 1);

        // Act
        var result = transform.Transform(point);

        // Assert
        result.X.Should().BeApproximately(1, 1e-10);
        result.Y.Should().Be(0);
        result.Z.Should().BeApproximately(0, 1e-10);
    }

    [Fact]
    public void RotateX_RotatesAroundXAxis()
    {
        // Arrange
        var transform = AffineTransform.RotateX(Math.PI / 2); // 90 degrees
        var point = new Point3D(0, 1, 0);

        // Act
        var result = transform.Transform(point);

        // Assert
        result.X.Should().Be(0);
        result.Y.Should().BeApproximately(0, 1e-10);
        result.Z.Should().BeApproximately(1, 1e-10);
    }

    [Fact]
    public void AxisMapping_SwapsAxes()
    {
        // Arrange: X<-Z, Y<-X, Z<-Y (cyclic permutation)
        var transform = AffineTransform.AxisMapping(
            xSource: 2, xInvert: false,  // Output X = Input Z
            ySource: 0, yInvert: false,  // Output Y = Input X
            zSource: 1, zInvert: false); // Output Z = Input Y

        var point = new Point3D(1, 2, 3);

        // Act
        var result = transform.Transform(point);

        // Assert
        result.Should().Be(new Point3D(3, 1, 2));
    }

    [Fact]
    public void AxisMapping_InvertsAxes()
    {
        // Arrange: Invert all axes
        var transform = AffineTransform.AxisMapping(
            xSource: 0, xInvert: true,
            ySource: 1, yInvert: true,
            zSource: 2, zInvert: true);

        var point = new Point3D(10, 20, 30);

        // Act
        var result = transform.Transform(point);

        // Assert
        result.Should().Be(new Point3D(-10, -20, -30));
    }

    [Fact]
    public void TransformVector_IgnoresTranslation()
    {
        // Arrange
        var transform = AffineTransform.Translation(100, 200, 300);
        var vector = new Point3D(1, 2, 3);

        // Act
        var result = transform.TransformVector(vector);

        // Assert - translation should not affect vector
        result.Should().Be(new Point3D(1, 2, 3));
    }

    [Fact]
    public void Compose_CombinesTransforms()
    {
        // Arrange
        var translate = AffineTransform.Translation(10, 0, 0);
        var scale = AffineTransform.Scale(2, 2, 2);

        // Act - first translate, then scale
        var composed = translate.Compose(scale);
        var result = composed.Transform(new Point3D(1, 1, 1));

        // Assert: (1+10)*2 = 22
        result.Should().Be(new Point3D(22, 2, 2));
    }

    [Fact]
    public void Inverse_Identity_ReturnsIdentity()
    {
        // Act
        var inverse = AffineTransform.Identity.Inverse();

        // Assert
        inverse.Matrix.Should().BeEquivalentTo(AffineTransform.Identity.Matrix);
    }

    [Fact]
    public void Inverse_Translation_ReturnsNegativeTranslation()
    {
        // Arrange
        var transform = AffineTransform.Translation(10, 20, 30);

        // Act
        var inverse = transform.Inverse();

        // Assert
        inverse.Transform(new Point3D(10, 20, 30)).Should().Be(new Point3D(0, 0, 0));
    }

    [Fact]
    public void Inverse_Scale_ReturnsReciprocalScale()
    {
        // Arrange
        var transform = AffineTransform.Scale(2, 4, 0.5);

        // Act
        var inverse = transform.Inverse();
        var original = new Point3D(10, 20, 30);
        var roundTrip = inverse.Transform(transform.Transform(original));

        // Assert
        roundTrip.X.Should().BeApproximately(original.X, 1e-10);
        roundTrip.Y.Should().BeApproximately(original.Y, 1e-10);
        roundTrip.Z.Should().BeApproximately(original.Z, 1e-10);
    }

    [Fact]
    public void Inverse_NonInvertible_Throws()
    {
        // Arrange - singular matrix (zero scale on Z)
        var transform = new AffineTransform
        {
            Matrix = new double[4, 4]
            {
                { 1, 0, 0, 0 },
                { 0, 1, 0, 0 },
                { 0, 0, 0, 0 }, // Zero scale = singular
                { 0, 0, 0, 1 }
            }
        };

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => transform.Inverse());
    }
}

public sealed class CoordinateTransformTests
{
    private static CoordinateTransform CreateTestTransform()
    {
        // Simple transform: source->analysis = scale 0.1, analysis->display = translate (100,100,0)
        var sourceToAnalysis = AffineTransform.Scale(0.1, 0.1, 0.1);
        var analysisToDisplay = AffineTransform.Translation(100, 100, 0);

        return CoordinateTransform.Create(sourceToAnalysis, analysisToDisplay);
    }

    [Fact]
    public void Create_SetsInverseTransforms()
    {
        // Act
        var transform = CreateTestTransform();

        // Assert
        transform.SourceToAnalysis.Should().NotBeNull();
        transform.AnalysisToDisplay.Should().NotBeNull();
        transform.DisplayToAnalysis.Should().NotBeNull();
        transform.AnalysisToSource.Should().NotBeNull();
    }

    [Fact]
    public void SourceToAnalysisCoords_TransformsCorrectly()
    {
        // Arrange
        var transform = CreateTestTransform();
        var sourcePoint = new Point3D(100, 200, 300);

        // Act
        var analysisPoint = transform.SourceToAnalysisCoords(sourcePoint);

        // Assert
        analysisPoint.Should().Be(new Point3D(10, 20, 30));
    }

    [Fact]
    public void AnalysisToDisplayCoords_TransformsCorrectly()
    {
        // Arrange
        var transform = CreateTestTransform();
        var analysisPoint = new Point3D(10, 20, 30);

        // Act
        var displayPoint = transform.AnalysisToDisplayCoords(analysisPoint);

        // Assert
        displayPoint.Should().Be(new Point3D(110, 120, 30));
    }

    [Fact]
    public void DisplayToAnalysisCoords_InverseOfAnalysisToDisplay()
    {
        // Arrange
        var transform = CreateTestTransform();
        var analysisPoint = new Point3D(10, 20, 30);
        var displayPoint = transform.AnalysisToDisplayCoords(analysisPoint);

        // Act
        var backToAnalysis = transform.DisplayToAnalysisCoords(displayPoint);

        // Assert
        backToAnalysis.X.Should().BeApproximately(analysisPoint.X, 1e-10);
        backToAnalysis.Y.Should().BeApproximately(analysisPoint.Y, 1e-10);
        backToAnalysis.Z.Should().BeApproximately(analysisPoint.Z, 1e-10);
    }

    [Fact]
    public void AnalysisToSourceCoords_InverseOfSourceToAnalysis()
    {
        // Arrange
        var transform = CreateTestTransform();
        var sourcePoint = new Point3D(100, 200, 300);
        var analysisPoint = transform.SourceToAnalysisCoords(sourcePoint);

        // Act
        var backToSource = transform.AnalysisToSourceCoords(analysisPoint);

        // Assert
        backToSource.X.Should().BeApproximately(sourcePoint.X, 1e-10);
        backToSource.Y.Should().BeApproximately(sourcePoint.Y, 1e-10);
        backToSource.Z.Should().BeApproximately(sourcePoint.Z, 1e-10);
    }

    [Fact]
    public void SourceToDisplay_FullPipeline()
    {
        // Arrange
        var transform = CreateTestTransform();
        var sourcePoint = new Point3D(100, 200, 300);

        // Act
        var displayPoint = transform.SourceToDisplay(sourcePoint);

        // Assert: source(100,200,300) -> analysis(10,20,30) -> display(110,120,30)
        displayPoint.Should().Be(new Point3D(110, 120, 30));
    }

    [Fact]
    public void DisplayToSource_FullInversePipeline()
    {
        // Arrange
        var transform = CreateTestTransform();
        var sourcePoint = new Point3D(100, 200, 300);
        var displayPoint = transform.SourceToDisplay(sourcePoint);

        // Act
        var backToSource = transform.DisplayToSource(displayPoint);

        // Assert
        backToSource.X.Should().BeApproximately(sourcePoint.X, 1e-10);
        backToSource.Y.Should().BeApproximately(sourcePoint.Y, 1e-10);
        backToSource.Z.Should().BeApproximately(sourcePoint.Z, 1e-10);
    }

    [Fact]
    public void RoundTrip_SourceToDisplayToSource_PreservesCoordinates()
    {
        // Arrange
        var transform = CreateTestTransform();
        var testPoints = new[]
        {
            new Point3D(0, 0, 0),
            new Point3D(100, 200, 300),
            new Point3D(-50, 75, -25),
            new Point3D(1000, 2000, 3000)
        };

        // Act & Assert
        foreach (var point in testPoints)
        {
            var display = transform.SourceToDisplay(point);
            var back = transform.DisplayToSource(display);

            back.X.Should().BeApproximately(point.X, 1e-8);
            back.Y.Should().BeApproximately(point.Y, 1e-8);
            back.Z.Should().BeApproximately(point.Z, 1e-8);
        }
    }

    [Fact]
    public void RoundTrip_AnalysisToDisplayToAnalysis_PreservesCoordinates()
    {
        // Arrange
        var transform = CreateTestTransform();
        var testPoints = new[]
        {
            new Point3D(0, 0, 0),
            new Point3D(10, 20, 30),
            new Point3D(-5, 7.5, -2.5)
        };

        // Act & Assert
        foreach (var point in testPoints)
        {
            var display = transform.AnalysisToDisplayCoords(point);
            var back = transform.DisplayToAnalysisCoords(display);

            back.X.Should().BeApproximately(point.X, 1e-10);
            back.Y.Should().BeApproximately(point.Y, 1e-10);
            back.Z.Should().BeApproximately(point.Z, 1e-10);
        }
    }
}