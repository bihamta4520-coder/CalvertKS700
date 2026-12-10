namespace CalvertKS700.Core.Domain.CoordinateGeometry;

/// <summary>
/// Coordinate transformation between source, analysis, and display coordinate systems
/// Maintains strict separation as required by architecture
/// </summary>
public sealed record CoordinateTransform
{
    /// <summary>
    /// Transform from source coordinates to analysis (normalized) coordinates
    /// </summary>
    public required AffineTransform SourceToAnalysis { get; init; }

    /// <summary>
    /// Transform from analysis coordinates to display coordinates
    /// </summary>
    public required AffineTransform AnalysisToDisplay { get; init; }

    /// <summary>
    /// Transform from display coordinates to analysis coordinates (inverse)
    /// </summary>
    public required AffineTransform DisplayToAnalysis { get; init; }

    /// <summary>
    /// Transform from analysis coordinates to source coordinates (inverse)
    /// </summary>
    public required AffineTransform AnalysisToSource { get; init; }

    /// <summary>
    /// Creates a coordinate transform from individual transforms
    /// </summary>
    public static CoordinateTransform Create(
        AffineTransform sourceToAnalysis,
        AffineTransform analysisToDisplay)
    {
        return new CoordinateTransform
        {
            SourceToAnalysis = sourceToAnalysis,
            AnalysisToDisplay = analysisToDisplay,
            DisplayToAnalysis = analysisToDisplay.Inverse(),
            AnalysisToSource = sourceToAnalysis.Inverse()
        };
    }

    /// <summary>
    /// Transforms a point from source to analysis coordinates
    /// </summary>
    public Point3D SourceToAnalysisCoords(Point3D sourcePoint)
        => SourceToAnalysis.Transform(sourcePoint);

    /// <summary>
    /// Transforms a point from analysis to display coordinates
    /// </summary>
    public Point3D AnalysisToDisplayCoords(Point3D analysisPoint)
        => AnalysisToDisplay.Transform(analysisPoint);

    /// <summary>
    /// Transforms a point from display to analysis coordinates
    /// </summary>
    public Point3D DisplayToAnalysisCoords(Point3D displayPoint)
        => DisplayToAnalysis.Transform(displayPoint);

    /// <summary>
    /// Transforms a point from analysis to source coordinates
    /// </summary>
    public Point3D AnalysisToSourceCoords(Point3D analysisPoint)
        => AnalysisToSource.Transform(analysisPoint);

    /// <summary>
    /// Full transform from source to display
    /// </summary>
    public Point3D SourceToDisplay(Point3D sourcePoint)
        => AnalysisToDisplayCoords(SourceToAnalysisCoords(sourcePoint));

    /// <summary>
    /// Full transform from display to source
    /// </summary>
    public Point3D DisplayToSource(Point3D displayPoint)
        => AnalysisToSourceCoords(DisplayToAnalysisCoords(displayPoint));
}

/// <summary>
/// 3D point with double precision
/// </summary>
public readonly record struct Point3D(double X, double Y, double Z)
{
    public static Point3D Zero => new(0, 0, 0);
    public static Point3D One => new(1, 1, 1);

    public double X { get; } = X;
    public double Y { get; } = Y;
    public double Z { get; } = Z;

    public Point3D Add(Point3D other) => new(X + other.X, Y + other.Y, Z + other.Z);
    public Point3D Subtract(Point3D other) => new(X - other.X, Y - other.Y, Z - other.Z);
    public Point3D Multiply(double scalar) => new(X * scalar, Y * scalar, Z * scalar);
    public Point3D Divide(double scalar) => new(X / scalar, Y / scalar, Z / scalar);

    public double DistanceTo(Point3D other)
    {
        var dx = X - other.X;
        var dy = Y - other.Y;
        var dz = Z - other.Z;
        return Math.Sqrt(dx * dx + dy * dy + dz * dz);
    }

    public override string ToString() => $"({X:F3}, {Y:F3}, {Z:F3})";
}

/// <summary>
/// 3D bounding box
/// </summary>
public readonly record struct BoundingBox3D(Point3D Min, Point3D Max)
{
    public Point3D Min { get; } = Min;
    public Point3D Max { get; } = Max;

    public Point3D Center => new(
        (Min.X + Max.X) / 2,
        (Min.Y + Max.Y) / 2,
        (Min.Z + Max.Z) / 2);

    public Point3D Size => new(
        Max.X - Min.X,
        Max.Y - Min.Y,
        Max.Z - Min.Z);

    public double Volume => Size.X * Size.Y * Size.Z;

    public bool Contains(Point3D point)
        => point.X >= Min.X && point.X <= Max.X &&
           point.Y >= Min.Y && point.Y <= Max.Y &&
           point.Z >= Min.Z && point.Z <= Max.Z;

    public static BoundingBox3D Empty => new(Point3D.Zero, Point3D.Zero);

    public static BoundingBox3D FromPoints(IEnumerable<Point3D> points)
    {
        var pts = points.ToArray();
        if (pts.Length == 0) return Empty;

        var minX = pts.Min(p => p.X);
        var maxX = pts.Max(p => p.X);
        var minY = pts.Min(p => p.Y);
        var maxY = pts.Max(p => p.Y);
        var minZ = pts.Min(p => p.Z);
        var maxZ = pts.Max(p => p.Z);

        return new BoundingBox3D(new Point3D(minX, minY, minZ), new Point3D(maxX, maxY, maxZ));
    }

    public BoundingBox3D Expand(double margin)
        => new(
            new Point3D(Min.X - margin, Min.Y - margin, Min.Z - margin),
            new Point3D(Max.X + margin, Max.Y + margin, Max.Z + margin));

    public BoundingBox3D Union(BoundingBox3D other)
        => new(
            new Point3D(Math.Min(Min.X, other.Min.X), Math.Min(Min.Y, other.Min.Y), Math.Min(Min.Z, other.Min.Z)),
            new Point3D(Math.Max(Max.X, other.Max.X), Math.Max(Max.Y, other.Max.Y), Math.Max(Max.Z, other.Max.Z)));
}

/// <summary>
/// Affine transformation in 3D (scale, rotate, translate)
/// Represented as 4x4 matrix for homogeneous coordinates
/// </summary>
public sealed record AffineTransform
{
    /// <summary>
    /// 4x4 transformation matrix (row-major)
    /// </summary>
    public required double[,] Matrix { get; init; }

    /// <summary>
    /// Creates an identity transform
    /// </summary>
    public static AffineTransform Identity => new()
    {
        Matrix = new double[4, 4]
        {
            { 1, 0, 0, 0 },
            { 0, 1, 0, 0 },
            { 0, 0, 1, 0 },
            { 0, 0, 0, 1 }
        }
    };

    /// <summary>
    /// Creates a translation transform
    /// </summary>
    public static AffineTransform Translation(double tx, double ty, double tz) => new()
    {
        Matrix = new double[4, 4]
        {
            { 1, 0, 0, tx },
            { 0, 1, 0, ty },
            { 0, 0, 1, tz },
            { 0, 0, 0, 1 }
        }
    };

    /// <summary>
    /// Creates a scaling transform
    /// </summary>
    public static AffineTransform Scale(double sx, double sy, double sz) => new()
    {
        Matrix = new double[4, 4]
        {
            { sx, 0,  0,  0 },
            { 0,  sy, 0,  0 },
            { 0,  0,  sz, 0 },
            { 0,  0,  0,  1 }
        }
    };

    /// <summary>
    /// Creates a uniform scaling transform
    /// </summary>
    public static AffineTransform UniformScale(double s) => Scale(s, s, s);

    /// <summary>
    /// Creates a rotation around X axis (radians)
    /// </summary>
    public static AffineTransform RotateX(double angle) => new()
    {
        Matrix = new double[4, 4]
        {
            { 1, 0,           0,            0 },
            { 0, Math.Cos(angle), -Math.Sin(angle), 0 },
            { 0, Math.Sin(angle),  Math.Cos(angle), 0 },
            { 0, 0,           0,            1 }
        }
    };

    /// <summary>
    /// Creates a rotation around Y axis (radians)
    /// </summary>
    public static AffineTransform RotateY(double angle) => new()
    {
        Matrix = new double[4, 4]
        {
            { Math.Cos(angle), 0, Math.Sin(angle), 0 },
            { 0, 1, 0, 0 },
            { -Math.Sin(angle), 0, Math.Cos(angle), 0 },
            { 0, 0, 0, 1 }
        }
    };

    /// <summary>
    /// Creates a rotation around Z axis (radians)
    /// </summary>
    public static AffineTransform RotateZ(double angle) => new()
    {
        Matrix = new double[4, 4]
        {
            { Math.Cos(angle), -Math.Sin(angle), 0, 0 },
            { Math.Sin(angle),  Math.Cos(angle), 0, 0 },
            { 0, 0, 1, 0 },
            { 0, 0, 0, 1 }
        }
    };

    /// <summary>
    /// Creates axis swap/inversion transform
    /// </summary>
    public static AffineTransform AxisMapping(
        int xSource, bool xInvert,
        int ySource, bool yInvert,
        int zSource, bool zInvert)
    {
        var matrix = new double[4, 4];
        var sources = new[] { xSource, ySource, zSource };
        var inverts = new[] { xInvert, yInvert, zInvert };

        for (int i = 0; i < 3; i++)
        {
            matrix[i, sources[i]] = inverts[i] ? -1 : 1;
        }
        matrix[3, 3] = 1;

        return new AffineTransform { Matrix = matrix };
    }

    /// <summary>
    /// Transforms a point
    /// </summary>
    public Point3D Transform(Point3D point)
    {
        var x = Matrix[0, 0] * point.X + Matrix[0, 1] * point.Y + Matrix[0, 2] * point.Z + Matrix[0, 3];
        var y = Matrix[1, 0] * point.X + Matrix[1, 1] * point.Y + Matrix[1, 2] * point.Z + Matrix[1, 3];
        var z = Matrix[2, 0] * point.X + Matrix[2, 1] * point.Y + Matrix[2, 2] * point.Z + Matrix[2, 3];
        var w = Matrix[3, 0] * point.X + Matrix[3, 1] * point.Y + Matrix[3, 2] * point.Z + Matrix[3, 3];

        if (Math.Abs(w - 1.0) > 1e-10)
        {
            x /= w;
            y /= w;
            z /= w;
        }

        return new Point3D(x, y, z);
    }

    /// <summary>
    /// Transforms a vector (no translation)
    /// </summary>
    public Point3D TransformVector(Point3D vector)
    {
        var x = Matrix[0, 0] * vector.X + Matrix[0, 1] * vector.Y + Matrix[0, 2] * vector.Z;
        var y = Matrix[1, 0] * vector.X + Matrix[1, 1] * vector.Y + Matrix[1, 2] * vector.Z;
        var z = Matrix[2, 0] * vector.X + Matrix[2, 1] * vector.Y + Matrix[2, 2] * vector.Z;
        return new Point3D(x, y, z);
    }

    /// <summary>
    /// Composes this transform with another (this * other)
    /// </summary>
    public AffineTransform Compose(AffineTransform other)
    {
        var result = new double[4, 4];
        for (int i = 0; i < 4; i++)
        {
            for (int j = 0; j < 4; j++)
            {
                result[i, j] = 0;
                for (int k = 0; k < 4; k++)
                {
                    result[i, j] += Matrix[i, k] * other.Matrix[k, j];
                }
            }
        }
        return new AffineTransform { Matrix = result };
    }

    /// <summary>
    /// Returns the inverse transform
    /// </summary>
    public AffineTransform Inverse()
    {
        // Simple inverse for affine transforms (no perspective)
        var m = Matrix;
        var inv = new double[4, 4];

        // Invert 3x3 rotation/scale part
        var det = m[0, 0] * (m[1, 1] * m[2, 2] - m[1, 2] * m[2, 1])
                - m[0, 1] * (m[1, 0] * m[2, 2] - m[1, 2] * m[2, 0])
                + m[0, 2] * (m[1, 0] * m[2, 1] - m[1, 1] * m[2, 0]);

        if (Math.Abs(det) < 1e-10)
            throw new InvalidOperationException("Transform is not invertible");

        var invDet = 1.0 / det;

        inv[0, 0] = (m[1, 1] * m[2, 2] - m[1, 2] * m[2, 1]) * invDet;
        inv[0, 1] = (m[0, 2] * m[2, 1] - m[0, 1] * m[2, 2]) * invDet;
        inv[0, 2] = (m[0, 1] * m[1, 2] - m[0, 2] * m[1, 1]) * invDet;

        inv[1, 0] = (m[1, 2] * m[2, 0] - m[1, 0] * m[2, 2]) * invDet;
        inv[1, 1] = (m[0, 0] * m[2, 2] - m[0, 2] * m[2, 0]) * invDet;
        inv[1, 2] = (m[0, 2] * m[1, 0] - m[0, 0] * m[1, 2]) * invDet;

        inv[2, 0] = (m[1, 0] * m[2, 1] - m[1, 1] * m[2, 0]) * invDet;
        inv[2, 1] = (m[0, 1] * m[2, 0] - m[0, 0] * m[2, 1]) * invDet;
        inv[2, 2] = (m[0, 0] * m[1, 1] - m[0, 1] * m[1, 0]) * invDet;

        // Invert translation
        inv[0, 3] = -(inv[0, 0] * m[0, 3] + inv[0, 1] * m[1, 3] + inv[0, 2] * m[2, 3]);
        inv[1, 3] = -(inv[1, 0] * m[0, 3] + inv[1, 1] * m[1, 3] + inv[1, 2] * m[2, 3]);
        inv[2, 3] = -(inv[2, 0] * m[0, 3] + inv[2, 1] * m[1, 3] + inv[2, 2] * m[2, 3]);

        inv[3, 0] = 0;
        inv[3, 1] = 0;
        inv[3, 2] = 0;
        inv[3, 3] = 1;

        return new AffineTransform { Matrix = inv };
    }
}