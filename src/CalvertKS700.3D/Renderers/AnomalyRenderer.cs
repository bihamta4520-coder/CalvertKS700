using System.Collections.Generic;
using HelixToolkit.Wpf.SharpDX;
using SharpDX.Direct3D11;
using CalvertKS700.Core.Domain.Anomaly;
using CalvertKS700.Core.Domain.CoordinateGeometry;
using CalvertKS700.Visualization3D.SceneGraph;
using Serilog;
using WpfColor = System.Windows.Media.Color;

namespace CalvertKS700.Visualization3D.Renderers;

/// <summary>
/// Anomaly renderer for visualizing detected anomalies
/// </summary>
public sealed class AnomalyRenderer : IDisposable
{
    private readonly ILogger _logger;
    private readonly List<MeshGeometryModel3D> _anomalyModels = new();
    private ViewModels.RenderMode _currentRenderMode = ViewModels.RenderMode.Points;
    private readonly Dictionary<AnomalyCategory, WpfColor> _categoryColors = new();

    public float Opacity { get; set; } = 0.7f;
    public bool IsVisible { get; set; } = true;

    public AnomalyRenderer(ILogger logger)
    {
        _logger = logger;
        InitializeCategoryColors();
    }

    private void InitializeCategoryColors()
    {
        _categoryColors[AnomalyCategory.Unclassified] = WpfColor.FromArgb(255, 128, 128, 128);       // Gray
        _categoryColors[AnomalyCategory.VoidCavity] = WpfColor.FromArgb(255, 255, 0, 255);           // Magenta
        _categoryColors[AnomalyCategory.RoomChamber] = WpfColor.FromArgb(255, 255, 0, 0);            // Red
        _categoryColors[AnomalyCategory.CorridorTunnel] = WpfColor.FromArgb(255, 0, 0, 255);         // Blue
        _categoryColors[AnomalyCategory.WellShaft] = WpfColor.FromArgb(255, 255, 255, 0);            // Yellow
        _categoryColors[AnomalyCategory.BuriedObject] = WpfColor.FromArgb(255, 0, 255, 255);         // Cyan
        _categoryColors[AnomalyCategory.MetalLike] = WpfColor.FromArgb(255, 255, 128, 0);            // Orange
        _categoryColors[AnomalyCategory.GeologicalLayer] = WpfColor.FromArgb(255, 128, 0, 255);      // Purple
        _categoryColors[AnomalyCategory.GeologicalFracture] = WpfColor.FromArgb(255, 255, 51, 51);   // Light Red
        _categoryColors[AnomalyCategory.HeterogeneousZone] = WpfColor.FromArgb(255, 204, 102, 0);    // Dark Orange
        _categoryColors[AnomalyCategory.LinearPattern] = WpfColor.FromArgb(255, 51, 204, 51);        // Light Green
        _categoryColors[AnomalyCategory.PlanarPattern] = WpfColor.FromArgb(255, 51, 51, 204);        // Light Blue
        _categoryColors[AnomalyCategory.VolumetricPattern] = WpfColor.FromArgb(255, 204, 0, 204);    // Violet
        _categoryColors[AnomalyCategory.HistoricalStructure] = WpfColor.FromArgb(255, 0, 204, 204);  // Teal
    }

    /// <summary>
    /// Load anomaly data into renderer
    /// </summary>
    public async Task LoadDataAsync(
        List<AnomalyData> anomalies,
        ViewModels.RenderMode renderMode)
    {
        _currentRenderMode = renderMode;

        // Clear existing models
        foreach (var model in _anomalyModels)
        {
            model.Dispose();
        }
        _anomalyModels.Clear();

        if (anomalies.Count == 0)
        {
            _logger.Information("No anomalies to render");
            return;
        }

        try
        {
            foreach (var anomaly in anomalies)
            {
                var model = CreateAnomalyModel(anomaly);
                if (model != null)
                {
                    _anomalyModels.Add(model);
                }
            }

            _logger.Information("Anomalies loaded: {AnomalyCount} models", _anomalyModels.Count);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to load anomaly data");
            throw;
        }
    }

    private MeshGeometryModel3D? CreateAnomalyModel(AnomalyData anomaly)
    {
        try
        {
            var wpfColor = _categoryColors.GetValueOrDefault(anomaly.Category, WpfColor.FromArgb(255, 255, 255, 255));
            var color = new SharpDX.Color4(wpfColor.R / 255.0f, wpfColor.G / 255.0f, wpfColor.B / 255.0f, Opacity);

            // Convert WPF color to SharpDX Color4 for material
            var materialColor = color;

            // Create bounding box wireframe
            var bbox = anomaly.BoundingBox;
            var positions = new Vector3Collection();
            var indices = new IntCollection();

            // Box corners
            var corners = new[]
            {
                new SharpDX.Vector3((float)bbox.Min.X, (float)bbox.Min.Y, (float)bbox.Min.Z), // 0
                new SharpDX.Vector3((float)bbox.Max.X, (float)bbox.Min.Y, (float)bbox.Min.Z), // 1
                new SharpDX.Vector3((float)bbox.Max.X, (float)bbox.Max.Y, (float)bbox.Min.Z), // 2
                new SharpDX.Vector3((float)bbox.Min.X, (float)bbox.Max.Y, (float)bbox.Min.Z), // 3
                new SharpDX.Vector3((float)bbox.Min.X, (float)bbox.Min.Y, (float)bbox.Max.Z), // 4
                new SharpDX.Vector3((float)bbox.Max.X, (float)bbox.Min.Y, (float)bbox.Max.Z), // 5
                new SharpDX.Vector3((float)bbox.Max.X, (float)bbox.Max.Y, (float)bbox.Max.Z), // 6
                new SharpDX.Vector3((float)bbox.Min.X, (float)bbox.Max.Y, (float)bbox.Max.Z)  // 7
            };

            // Add positions
            foreach (var corner in corners)
            {
                positions.Add(corner);
            }

            // Box edges (12 edges)
            var edges = new[]
            {
                (0, 1), (1, 2), (2, 3), (3, 0), // Bottom
                (4, 5), (5, 6), (6, 7), (7, 4), // Top
                (0, 4), (1, 5), (2, 6), (3, 7)  // Vertical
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
                Color = wpfColor,
                Thickness = 2.0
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
            _logger.Error(ex, "Failed to create anomaly model for {AnomalyId}", anomaly.AnomalyId);
            return null;
        }
    }

    /// <summary>
    /// Update render mode
    /// </summary>
    public void UpdateRenderMode(ViewModels.RenderMode renderMode)
    {
        _currentRenderMode = renderMode;
        // Models would need to be recreated for different render modes
    }

    /// <summary>
    /// Get all anomaly models
    /// </summary>
    public IEnumerable<MeshGeometryModel3D> GetModels()
    {
        return _anomalyModels.Where(m => IsVisible);
    }

    public void Dispose()
    {
        foreach (var model in _anomalyModels)
        {
            model.Dispose();
        }
        _anomalyModels.Clear();
    }
}