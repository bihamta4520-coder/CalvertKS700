using System.Collections.Generic;
using HelixToolkit.Wpf.SharpDX;
using SharpDX.Direct3D11;
using CalvertKS700.Core.Domain.CoordinateGeometry;
using CalvertKS700.Visualization3D.SceneGraph;
using Serilog;
using WpfColor = System.Windows.Media.Color;

namespace CalvertKS700.Visualization3D.Renderers;

/// <summary>
/// Bounding box renderer for dataset bounds visualization
/// </summary>
public sealed class BoundingBoxRenderer : IDisposable
{
    private readonly ILogger _logger;
    private MeshGeometryModel3D? _boundingBoxModel;
    private BoundingBox3D _bounds = new();

    public bool IsVisible { get; set; } = true;
    public float LineThickness { get; set; } = 2.0f;
    public WpfColor BoxColor { get; set; } = WpfColor.FromArgb(153, 255, 255, 255); // 0.6 alpha, white
    public bool ShowCornerMarkers { get; set; } = true;
    public float CornerMarkerSize { get; set; } = 5.0f;

    public BoundingBoxRenderer(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Load bounding box for the given bounds
    /// </summary>
    public async Task LoadBoundsAsync(BoundingBox3D bounds)
    {
        _bounds = bounds;

        // Dispose existing model
        _boundingBoxModel?.Dispose();
        _boundingBoxModel = null;

        // Check if bounds are empty (min == max == zero)
        var empty = BoundingBox3D.Empty;
        if (bounds.Min == empty.Min && bounds.Max == empty.Max)
        {
            _logger.Warning("Bounds are empty, skipping bounding box creation");
            return;
        }

        try
        {
            _boundingBoxModel = CreateBoundingBoxModel(bounds);
            _logger.Information("Bounding box loaded: Min={Min}, Max={Max}", bounds.Min, bounds.Max);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to load bounding box");
            throw;
        }
    }

    private MeshGeometryModel3D CreateBoundingBoxModel(BoundingBox3D bounds)
    {
        var positions = new Vector3Collection();
        var indices = new IntCollection();

        // 8 corners of the bounding box
        var corners = new[]
        {
            new SharpDX.Vector3((float)bounds.Min.X, (float)bounds.Min.Y, (float)bounds.Min.Z), // 0
            new SharpDX.Vector3((float)bounds.Max.X, (float)bounds.Min.Y, (float)bounds.Min.Z), // 1
            new SharpDX.Vector3((float)bounds.Max.X, (float)bounds.Max.Y, (float)bounds.Min.Z), // 2
            new SharpDX.Vector3((float)bounds.Min.X, (float)bounds.Max.Y, (float)bounds.Min.Z), // 3
            new SharpDX.Vector3((float)bounds.Min.X, (float)bounds.Min.Y, (float)bounds.Max.Z), // 4
            new SharpDX.Vector3((float)bounds.Max.X, (float)bounds.Min.Y, (float)bounds.Max.Z), // 5
            new SharpDX.Vector3((float)bounds.Max.X, (float)bounds.Max.Y, (float)bounds.Max.Z), // 6
            new SharpDX.Vector3((float)bounds.Min.X, (float)bounds.Max.Y, (float)bounds.Max.Z)  // 7
        };

        // Add all corner positions
        foreach (var corner in corners)
        {
            positions.Add(corner);
        }

        // 12 edges of the box
        var edges = new[]
        {
            (0, 1), (1, 2), (2, 3), (3, 0), // Bottom face
            (4, 5), (5, 6), (6, 7), (7, 4), // Top face
            (0, 4), (1, 5), (2, 6), (3, 7)  // Vertical edges
        };

        foreach (var (a, b) in edges)
        {
            indices.Add(a);
            indices.Add(b);
        }

        var geometry = new MeshGeometry3D
        {
            Positions = positions,
            Indices = indices
        };

        var material = new LineMaterial
        {
            Color = BoxColor,
            Thickness = LineThickness
        };

        var model = new MeshGeometryModel3D
        {
            Geometry = geometry,
            Material = material,
            CullMode = CullMode.None
        };

        return model;
    }

    /// <summary>
    /// Update bounding box color
    /// </summary>
    public void UpdateColor(WpfColor color)
    {
        BoxColor = color;
        if (_boundingBoxModel != null && _boundingBoxModel.Material is LineMaterial lineMaterial)
        {
            lineMaterial.Color = color;
        }
    }

    /// <summary>
    /// Update bounding box visibility
    /// </summary>
    public void UpdateVisibility(bool visible)
    {
        IsVisible = visible;
    }

    /// <summary>
    /// Get the bounding box model
    /// </summary>
    public MeshGeometryModel3D? GetModel()
    {
        return IsVisible ? _boundingBoxModel : null;
    }

    /// <summary>
    /// Get current bounds
    /// </summary>
    public BoundingBox3D GetBounds()
    {
        return _bounds;
    }

    public void Dispose()
    {
        _boundingBoxModel?.Dispose();
        _boundingBoxModel = null;
    }
}