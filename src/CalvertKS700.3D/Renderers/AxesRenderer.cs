using System.Collections.Generic;
using HelixToolkit.Wpf.SharpDX;
using SharpDX.Direct3D11;
using CalvertKS700.Core.Domain.CoordinateGeometry;
using CalvertKS700.Visualization3D.SceneGraph;
using Serilog;
using WpfColor = System.Windows.Media.Color;

namespace CalvertKS700.Visualization3D.Renderers;

/// <summary>
/// Axes renderer for 3D coordinate system visualization
/// </summary>
public sealed class AxesRenderer : IDisposable
{
    private readonly ILogger _logger;
    private readonly List<MeshGeometryModel3D> _axesModels = new();
    private BoundingBox3D _bounds = new();
    private Vector3Collection _axisLabels = new();

    public bool IsVisible { get; set; } = true;
    public float AxisLength { get; set; } = 1.0f;
    public float AxisThickness { get; set; } = 2.0f;
    public bool ShowLabels { get; set; } = true;
    public bool ShowTickMarks { get; set; } = true;
    public int TickCount { get; set; } = 5;

    public AxesRenderer(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Load axes for the given bounds
    /// </summary>
    public async Task LoadAxesAsync(BoundingBox3D bounds)
    {
        _bounds = bounds;

        // Clear existing models
        foreach (var model in _axesModels)
        {
            model.Dispose();
        }
        _axesModels.Clear();

        // Check if bounds are empty (min == max == zero)
        var empty = BoundingBox3D.Empty;
        if (bounds.Min == empty.Min && bounds.Max == empty.Max)
        {
            _logger.Warning("Bounds are empty, skipping axes creation");
            return;
        }

        try
        {
            // Create 3D axes with origin at bounds center
            var origin = new Point3D(
                (bounds.Min.X + bounds.Max.X) / 2,
                (bounds.Min.Y + bounds.Max.Y) / 2,
                (bounds.Min.Z + bounds.Max.Z) / 2);

            var xAxis = CreateAxis(origin, AxisDirection.X, AxisLength, "X");
            if (xAxis != null) _axesModels.Add(xAxis);

            var yAxis = CreateAxis(origin, AxisDirection.Y, AxisLength, "Y");
            if (yAxis != null) _axesModels.Add(yAxis);

            var zAxis = CreateAxis(origin, AxisDirection.Z, AxisLength, "Z");
            if (zAxis != null) _axesModels.Add(zAxis);

            // Create tick marks and labels
            if (ShowTickMarks)
            {
                CreateTickMarks(origin);
            }

            _logger.Information("Axes loaded: {AxesCount} axes with tick marks", _axesModels.Count);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to load axes");
            throw;
        }
    }

    private MeshGeometryModel3D? CreateAxis(Point3D origin, AxisDirection direction, float length, string label)
    {
        try
        {
            var positions = new Vector3Collection();
            var indices = new IntCollection();

            SharpDX.Vector3 start, end;
            WpfColor axisColor;

            switch (direction)
            {
                case AxisDirection.X:
                    start = new SharpDX.Vector3((float)origin.X, (float)origin.Y, (float)origin.Z);
                    end = new SharpDX.Vector3((float)origin.X + length, (float)origin.Y, (float)origin.Z);
                    axisColor = WpfColor.FromRgb(255, 0, 0); // Red
                    break;
                case AxisDirection.Y:
                    start = new SharpDX.Vector3((float)origin.X, (float)origin.Y, (float)origin.Z);
                    end = new SharpDX.Vector3((float)origin.X, (float)origin.Y + length, (float)origin.Z);
                    axisColor = WpfColor.FromRgb(0, 255, 0); // Green
                    break;
                case AxisDirection.Z:
                    start = new SharpDX.Vector3((float)origin.X, (float)origin.Y, (float)origin.Z);
                    end = new SharpDX.Vector3((float)origin.X, (float)origin.Y, (float)origin.Z + length);
                    axisColor = WpfColor.FromRgb(0, 0, 255); // Blue
                    break;
                default:
                    return null;
            }

            // Create cylinder for axis shaft
            var cylinderPositions = CreateCylinder(start, end, AxisThickness * 0.5f);
            foreach (var pos in cylinderPositions)
            {
                positions.Add(pos);
            }

            // Create cone for axis arrow
            var conePositions = CreateCone(end, AxisThickness * 1.5f, length * 0.1f, direction);
            foreach (var pos in conePositions)
            {
                positions.Add(pos);
            }

            // Generate indices for cylinder (simplified as line for now)
            // In production, this would be proper triangle indices
            for (int i = 0; i < cylinderPositions.Count - 1; i++)
            {
                indices.Add(i);
                indices.Add(i + 1);
            }

            var geometry = new MeshGeometry3D
            {
                Positions = positions,
                Indices = indices
            };

            var material = new LineMaterial
            {
                Color = axisColor,
                Thickness = AxisThickness
            };

            var model = new MeshGeometryModel3D
            {
                Geometry = geometry,
                Material = material,
                CullMode = CullMode.None
            };

            return model;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to create axis for {Direction}", direction);
            return null;
        }
    }

    private List<SharpDX.Vector3> CreateCylinder(SharpDX.Vector3 start, SharpDX.Vector3 end, float radius)
    {
        var positions = new List<SharpDX.Vector3>();
        int segments = 8;

        var direction = end - start;
        var length = direction.Length();
        if (length < 0.001f) return positions;

        direction /= length;

        // Find perpendicular vectors
        var up = Math.Abs(direction.Y) < 0.9f ? new SharpDX.Vector3(0, 1, 0) : new SharpDX.Vector3(1, 0, 0);
        var right = SharpDX.Vector3.Cross(up, direction);
        right.Normalize();
        up = SharpDX.Vector3.Cross(direction, right);
        up.Normalize();

        // Create cylinder rings
        for (int i = 0; i <= 1; i++)
        {
            float t = i * length;
            var center = start + direction * t;

            for (int j = 0; j < segments; j++)
            {
                float angle = j * 2 * MathF.PI / segments;
                var offset = right * radius * MathF.Cos(angle) + up * radius * MathF.Sin(angle);
                positions.Add(center + offset);
            }
        }

        return positions;
    }

    private List<SharpDX.Vector3> CreateCone(SharpDX.Vector3 tip, float baseRadius, float height, AxisDirection direction)
    {
        var positions = new List<SharpDX.Vector3>();
        int segments = 8;

        var dir = direction switch
        {
            AxisDirection.X => new SharpDX.Vector3(1, 0, 0),
            AxisDirection.Y => new SharpDX.Vector3(0, 1, 0),
            AxisDirection.Z => new SharpDX.Vector3(0, 0, 1),
            _ => new SharpDX.Vector3(0, 0, 1)
        };

        var baseCenter = tip - dir * height;

        // Find perpendicular vectors
        var up = Math.Abs(dir.Y) < 0.9f ? new SharpDX.Vector3(0, 1, 0) : new SharpDX.Vector3(1, 0, 0);
        var right = SharpDX.Vector3.Cross(up, dir);
        right.Normalize();
        up = SharpDX.Vector3.Cross(dir, right);
        up.Normalize();

        // Base ring
        for (int j = 0; j < segments; j++)
        {
            float angle = j * 2 * MathF.PI / segments;
            var offset = right * baseRadius * MathF.Cos(angle) + up * baseRadius * MathF.Sin(angle);
            positions.Add(baseCenter + offset);
        }

        // Tip
        positions.Add(tip);

        return positions;
    }

    private void CreateTickMarks(Point3D origin)
    {
        try
        {
            var positions = new Vector3Collection();
            var indices = new IntCollection();

            // X-axis ticks
            for (int i = 1; i <= TickCount; i++)
            {
                float t = i * AxisLength / (TickCount + 1);
                var tickPos = new SharpDX.Vector3((float)origin.X + t, (float)origin.Y, (float)origin.Z);
                CreateTickMark(positions, indices, ref tickPos, AxisDirection.X);
            }

            // Y-axis ticks
            for (int i = 1; i <= TickCount; i++)
            {
                float t = i * AxisLength / (TickCount + 1);
                var tickPos = new SharpDX.Vector3((float)origin.X, (float)origin.Y + t, (float)origin.Z);
                CreateTickMark(positions, indices, ref tickPos, AxisDirection.Y);
            }

            // Z-axis ticks
            for (int i = 1; i <= TickCount; i++)
            {
                float t = i * AxisLength / (TickCount + 1);
                var tickPos = new SharpDX.Vector3((float)origin.X, (float)origin.Y, (float)origin.Z + t);
                CreateTickMark(positions, indices, ref tickPos, AxisDirection.Z);
            }

            if (positions.Count > 0)
            {
                var geometry = new MeshGeometry3D
                {
                    Positions = positions,
                    Indices = indices
                };

                var material = new LineMaterial
                {
                    Color = WpfColor.FromArgb(204, 128, 128, 128), // 0.8 alpha, gray
                    Thickness = 1.0
                };

                var model = new MeshGeometryModel3D
                {
                    Geometry = geometry,
                    Material = material,
                    CullMode = CullMode.None
                };

                _axesModels.Add(model);
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to create tick marks");
        }
    }

    private void CreateTickMark(Vector3Collection positions, IntCollection indices, ref SharpDX.Vector3 pos, AxisDirection axis)
    {
        int startIndex = positions.Count;
        float tickSize = AxisLength * 0.02f;

        SharpDX.Vector3 p1, p2;

        switch (axis)
        {
            case AxisDirection.X:
                p1 = new SharpDX.Vector3(pos.X, pos.Y - tickSize, pos.Z);
                p2 = new SharpDX.Vector3(pos.X, pos.Y + tickSize, pos.Z);
                break;
            case AxisDirection.Y:
                p1 = new SharpDX.Vector3(pos.X - tickSize, pos.Y, pos.Z);
                p2 = new SharpDX.Vector3(pos.X + tickSize, pos.Y, pos.Z);
                break;
            case AxisDirection.Z:
                p1 = new SharpDX.Vector3(pos.X, pos.Y, pos.Z - tickSize);
                p2 = new SharpDX.Vector3(pos.X, pos.Y, pos.Z + tickSize);
                break;
            default:
                return;
        }

        positions.Add(p1);
        positions.Add(p2);
        indices.Add(startIndex);
        indices.Add(startIndex + 1);
    }

    /// <summary>
    /// Update axes visibility
    /// </summary>
    public void UpdateVisibility(bool visible)
    {
        IsVisible = visible;
    }

    /// <summary>
    /// Get all axes models
    /// </summary>
    public IEnumerable<MeshGeometryModel3D> GetModels()
    {
        return _axesModels.Where(m => IsVisible);
    }

    public void Dispose()
    {
        foreach (var model in _axesModels)
        {
            model.Dispose();
        }
        _axesModels.Clear();
    }

    private enum AxisDirection
    {
        X,
        Y,
        Z
    }
}