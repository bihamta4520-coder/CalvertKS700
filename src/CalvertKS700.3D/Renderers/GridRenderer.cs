using System.Collections.Generic;
using HelixToolkit.Wpf.SharpDX;
using SharpDX.Direct3D11;
using CalvertKS700.Core.Domain.CoordinateGeometry;
using CalvertKS700.Visualization3D.SceneGraph;
using Serilog;
using WpfColor = System.Windows.Media.Color;

namespace CalvertKS700.Visualization3D.Renderers;

/// <summary>
/// Grid renderer for coordinate system visualization
/// </summary>
public sealed class GridRenderer : IDisposable
{
    private readonly ILogger _logger;
    private readonly List<MeshGeometryModel3D> _gridModels = new();
    private BoundingBox3D _bounds = new();

    public bool IsVisible { get; set; } = true;
    public float MajorGridOpacity { get; set; } = 0.4f;
    public float MinorGridOpacity { get; set; } = 0.15f;
    public int MajorGridSpacing { get; set; } = 10;
    public int MinorGridSpacing { get; set; } = 2;

    public GridRenderer(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Load grid for the given bounds
    /// </summary>
    public async Task LoadGridAsync(BoundingBox3D bounds)
    {
        _bounds = bounds;

        // Clear existing models
        foreach (var model in _gridModels)
        {
            model.Dispose();
        }
        _gridModels.Clear();

        // Check if bounds are empty (min == max == zero)
        var empty = BoundingBox3D.Empty;
        if (bounds.Min == empty.Min && bounds.Max == empty.Max)
        {
            _logger.Warning("Bounds are empty, skipping grid creation");
            return;
        }

        try
        {
            // Create XY plane grid (ground plane)
            var xyGrid = CreatePlaneGrid(bounds, GridPlane.XY);
            if (xyGrid != null) _gridModels.Add(xyGrid);

            // Create XZ plane grid (side plane)
            var xzGrid = CreatePlaneGrid(bounds, GridPlane.XZ);
            if (xzGrid != null) _gridModels.Add(xzGrid);

            // Create YZ plane grid (front plane)
            var yzGrid = CreatePlaneGrid(bounds, GridPlane.YZ);
            if (yzGrid != null) _gridModels.Add(yzGrid);

            _logger.Information("Grid loaded: {GridCount} planes", _gridModels.Count);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to load grid");
            throw;
        }
    }

    private MeshGeometryModel3D? CreatePlaneGrid(BoundingBox3D bounds, GridPlane plane)
    {
        try
        {
            var positions = new Vector3Collection();
            var indices = new IntCollection();

            // Determine plane parameters
            float minU, maxU, minV, maxV, fixedW;
            int uMajor, vMajor;

            switch (plane)
            {
                case GridPlane.XY:
                    minU = (float)bounds.Min.X;
                    maxU = (float)bounds.Max.X;
                    minV = (float)bounds.Min.Y;
                    maxV = (float)bounds.Max.Y;
                    fixedW = (float)bounds.Min.Z;
                    uMajor = MajorGridSpacing;
                    vMajor = MajorGridSpacing;
                    break;
                case GridPlane.XZ:
                    minU = (float)bounds.Min.X;
                    maxU = (float)bounds.Max.X;
                    minV = (float)bounds.Min.Z;
                    maxV = (float)bounds.Max.Z;
                    fixedW = (float)bounds.Min.Y;
                    uMajor = MajorGridSpacing;
                    vMajor = MajorGridSpacing;
                    break;
                case GridPlane.YZ:
                    minU = (float)bounds.Min.Y;
                    maxU = (float)bounds.Max.Y;
                    minV = (float)bounds.Min.Z;
                    maxV = (float)bounds.Max.Z;
                    fixedW = (float)bounds.Min.X;
                    uMajor = MajorGridSpacing;
                    vMajor = MajorGridSpacing;
                    break;
                default:
                    return null;
            }

            // Round to grid spacing
            float uStart = (float)Math.Floor(minU / MajorGridSpacing) * MajorGridSpacing;
            float uEnd = (float)Math.Ceiling(maxU / MajorGridSpacing) * MajorGridSpacing;
            float vStart = (float)Math.Floor(minV / MajorGridSpacing) * MajorGridSpacing;
            float vEnd = (float)Math.Ceiling(maxV / MajorGridSpacing) * MajorGridSpacing;

            int vertexIndex = 0;

            // Major grid lines (U direction)
            for (float v = vStart; v <= vEnd + 0.001f; v += MajorGridSpacing)
            {
                AddLine(positions, indices, ref vertexIndex, plane, uStart, v, uEnd, v, fixedW);
            }

            // Major grid lines (V direction)
            for (float u = uStart; u <= uEnd + 0.001f; u += MajorGridSpacing)
            {
                AddLine(positions, indices, ref vertexIndex, plane, u, vStart, u, vEnd, fixedW);
            }

            // Minor grid lines (U direction)
            var minorColor = new SharpDX.Color4(0.5f, 0.5f, 0.5f, MinorGridOpacity);
            for (float v = vStart; v <= vEnd + 0.001f; v += MinorGridSpacing)
            {
                if (Math.Abs(v % MajorGridSpacing) > 0.001f)
                {
                    AddLine(positions, indices, ref vertexIndex, plane, uStart, v, uEnd, v, fixedW);
                }
            }

            // Minor grid lines (V direction)
            for (float u = uStart; u <= uEnd + 0.001f; u += MinorGridSpacing)
            {
                if (Math.Abs(u % MajorGridSpacing) > 0.001f)
                {
                    AddLine(positions, indices, ref vertexIndex, plane, u, vStart, u, vEnd, fixedW);
                }
            }

            if (positions.Count == 0)
                return null;

            var geometry = new MeshGeometry3D
            {
                Positions = positions,
                Indices = indices
            };

            // Major grid lines in darker color
            var majorMaterial = new LineMaterial
            {
                Color = WpfColor.FromArgb((byte)(MajorGridOpacity * 255), 77, 77, 77), // 0.3, 0.3, 0.3
                Thickness = 1.0
            };

            var model = new MeshGeometryModel3D
            {
                Geometry = geometry,
                Material = majorMaterial,
                CullMode = CullMode.None
            };

            return model;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to create plane grid for {Plane}", plane);
            return null;
        }
    }

    private void AddLine(
        Vector3Collection positions,
        IntCollection indices,
        ref int vertexIndex,
        GridPlane plane,
        float u1, float v1,
        float u2, float v2,
        float w)
    {
        SharpDX.Vector3 p1, p2;

        switch (plane)
        {
            case GridPlane.XY:
                p1 = new SharpDX.Vector3(u1, v1, w);
                p2 = new SharpDX.Vector3(u2, v2, w);
                break;
            case GridPlane.XZ:
                p1 = new SharpDX.Vector3(u1, w, v1);
                p2 = new SharpDX.Vector3(u2, w, v2);
                break;
            case GridPlane.YZ:
                p1 = new SharpDX.Vector3(w, u1, v1);
                p2 = new SharpDX.Vector3(w, u2, v2);
                break;
            default:
                return;
        }

        positions.Add(p1);
        positions.Add(p2);
        indices.Add(vertexIndex);
        indices.Add(vertexIndex + 1);
        vertexIndex += 2;
    }

    /// <summary>
    /// Update grid visibility
    /// </summary>
    public void UpdateVisibility(bool visible)
    {
        IsVisible = visible;
    }

    /// <summary>
    /// Get all grid models
    /// </summary>
    public IEnumerable<MeshGeometryModel3D> GetModels()
    {
        return _gridModels.Where(m => IsVisible);
    }

    public void Dispose()
    {
        foreach (var model in _gridModels)
        {
            model.Dispose();
        }
        _gridModels.Clear();
    }

    private enum GridPlane
    {
        XY,
        XZ,
        YZ
    }
}