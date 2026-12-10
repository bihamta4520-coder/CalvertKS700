using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HelixToolkit.Wpf.SharpDX;
using SharpDX.Direct3D11;
using CalvertKS700.Core.Domain.CanonicalDataset;
using CalvertKS700.Core.Domain.Anomaly;
using CalvertKS700.Core.Domain.CoordinateGeometry;
using CalvertKS700.Core.Common.Interfaces;
using CalvertKS700.Visualization3D.Renderers;
using Serilog;

namespace CalvertKS700.Visualization3D.SceneGraph;

/// <summary>
/// Manages the 3D scene graph for KS700 data visualization
/// </summary>
public sealed class SceneGraphManager
{
    private readonly ILogger _logger;
    private readonly ISampleRepository _sampleRepository;
    private readonly PointCloudRenderer _pointCloudRenderer;
    private readonly AnomalyRenderer _anomalyRenderer;
    private readonly GridRenderer _gridRenderer;
    private readonly AxesRenderer _axesRenderer;
    private readonly BoundingBoxRenderer _boundingBoxRenderer;

    public SceneGraphManager(ILogger logger, ISampleRepository sampleRepository)
    {
        _logger = logger;
        _sampleRepository = sampleRepository;
        _pointCloudRenderer = new PointCloudRenderer(logger);
        _anomalyRenderer = new AnomalyRenderer(logger);
        _gridRenderer = new GridRenderer(logger);
        _axesRenderer = new AxesRenderer(logger);
        _boundingBoxRenderer = new BoundingBoxRenderer(logger);
    }

    public BoundingBox3D BoundingBox { get; private set; } = new();

    // Exposed geometry properties for View binding
    public PointGeometry3D? PointCloudGeometry => _pointCloudRenderer.GetModel()?.Geometry as PointGeometry3D;
    public LineGeometry3D? GridGeometry => CreateLineGeometry(_gridRenderer.GetModels());
    public LineGeometry3D? AxesGeometry => CreateLineGeometry(_axesRenderer.GetModels());
    public LineGeometry3D? BoundingBoxGeometry => _boundingBoxRenderer.GetModel()?.Geometry as LineGeometry3D;
    public LineGeometry3D? AnomaliesGeometry => CreateLineGeometry(_anomalyRenderer.GetModels());

    public bool ShowGrid
    {
        set => _gridRenderer.IsVisible = value;
    }

    public bool ShowAxes
    {
        set => _axesRenderer.IsVisible = value;
    }

    public bool ShowBoundingBox
    {
        set => _boundingBoxRenderer.IsVisible = value;
    }

    public bool ShowAnomalies
    {
        set => _anomalyRenderer.IsVisible = value;
    }

    public float PointSize
    {
        set => _pointCloudRenderer.PointSize = value;
    }

    public float Opacity
    {
        set
        {
            _pointCloudRenderer.Opacity = value;
            _anomalyRenderer.Opacity = value;
        }
    }

    /// <summary>
    /// Load dataset into scene graph
    /// </summary>
    public async Task LoadDatasetAsync(
        CanonicalDataset dataset,
        ViewModels.RenderMode renderMode,
        ViewModels.ColorMode colorMode,
        CancellationToken ct = default)
    {
        try
        {
            // Compute bounding box from dataset statistics
            var stats = dataset.Statistics;
            if (stats.TotalSamples > 0 && stats.XStats.Max > stats.XStats.Min)
            {
                BoundingBox = new BoundingBox3D(
                    new Point3D(stats.XStats.Min, stats.YStats.Min, stats.ZStats.Min),
                    new Point3D(stats.XStats.Max, stats.YStats.Max, stats.ZStats.Max));
            }

            // Load actual samples from repository
            var samples = await _sampleRepository.GetSamplesAsync(dataset.Id, ct);

            var pointData = samples.Select(s => new PointData
            {
                Position = new SharpDX.Vector3((float)s.DisplayX, (float)s.DisplayY, (float)s.DisplayZ),
                Intensity = (float)s.NormalizedIntensity,
                OriginalIntensity = (float)s.OriginalIntensity,
                QualityScore = (float)(s.QualityScore ?? 1.0),
                IsInterpolated = s.IsInterpolated,
                SampleId = s.Id
            }).ToList();

            await _pointCloudRenderer.LoadDataAsync(pointData, renderMode, colorMode);
            await _gridRenderer.LoadGridAsync(BoundingBox);
            await _axesRenderer.LoadAxesAsync(BoundingBox);
            await _boundingBoxRenderer.LoadBoundsAsync(BoundingBox);

            _logger.Information("Dataset loaded into 3D scene: {SampleCount} samples loaded from repository", pointData.Count);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to load dataset into 3D scene");
            throw;
        }
    }

    /// <summary>
    /// Load anomalies into scene graph
    /// </summary>
    public async Task LoadAnomaliesAsync(
        IReadOnlyList<Anomaly> anomalies,
        ViewModels.RenderMode renderMode)
    {
        try
        {
            var anomalyData = anomalies.Select(a => new AnomalyData
            {
                BoundingBox = a.BoundingBox,
                Center = a.Center,
                Category = a.Category,
                QualityScore = a.QualityScore,
                UncertaintyScore = a.UncertaintyScore,
                IntensityRange = a.IntensityRange,
                SampleIds = a.SampleIds.ToList(),
                AnomalyId = a.AnomalyId
            }).ToList();

            await _anomalyRenderer.LoadDataAsync(anomalyData, renderMode);

            _logger.Information("Anomalies loaded into 3D scene: {AnomalyCount} anomalies", anomalies.Count);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to load anomalies into 3D scene");
            throw;
        }
    }

    /// <summary>
    /// Update render mode for all renderers
    /// </summary>
    public void UpdateRenderMode(ViewModels.RenderMode renderMode)
    {
        _pointCloudRenderer.UpdateRenderMode(renderMode);
        _anomalyRenderer.UpdateRenderMode(renderMode);
    }

    /// <summary>
    /// Update color mode for all renderers
    /// </summary>
    public void UpdateColorMode(ViewModels.ColorMode colorMode)
    {
        _pointCloudRenderer.UpdateColorMode(colorMode);
    }

    /// <summary>
    /// Get all scene elements for rendering
    /// </summary>
    public IEnumerable<Element3D> GetSceneNodes()
    {
        var elements = new List<Element3D>();
        if (_pointCloudRenderer.GetModel() is Element3D pointModel) elements.Add(pointModel);
        elements.AddRange(_gridRenderer.GetModels());
        elements.AddRange(_axesRenderer.GetModels());
        if (_boundingBoxRenderer.GetModel() is Element3D bboxModel) elements.Add(bboxModel);
        elements.AddRange(_anomalyRenderer.GetModels());
        return elements;
    }

    /// <summary>
    /// Create line geometry from multiple line models
    /// </summary>
    private LineGeometry3D? CreateLineGeometry(IEnumerable<MeshGeometryModel3D> models)
    {
        var positions = new Vector3Collection();
        var indices = new IntCollection();
        int vertexOffset = 0;

        foreach (var model in models)
        {
            if (model.Geometry is MeshGeometry3D meshGeo)
            {
                foreach (var pos in meshGeo.Positions)
                {
                    positions.Add(pos);
                }

                foreach (var idx in meshGeo.Indices)
                {
                    indices.Add(vertexOffset + idx);
                }

                vertexOffset += meshGeo.Positions.Count;
            }
        }

        if (positions.Count == 0) return null;

        return new LineGeometry3D
        {
            Positions = positions,
            Indices = indices
        };
    }

    /// <summary>
    /// Dispose resources
    /// </summary>
    public void Dispose()
    {
        _pointCloudRenderer.Dispose();
        _anomalyRenderer.Dispose();
        _gridRenderer.Dispose();
        _axesRenderer.Dispose();
        _boundingBoxRenderer.Dispose();
    }
}

/// <summary>
/// Point data for rendering
/// </summary>
public sealed class PointData
{
    public SharpDX.Vector3 Position { get; set; }
    public float Intensity { get; set; }
    public float OriginalIntensity { get; set; }
    public float QualityScore { get; set; }
    public bool IsInterpolated { get; set; }
    public string SampleId { get; set; } = string.Empty;
}

/// <summary>
/// Anomaly data for rendering
/// </summary>
public sealed class AnomalyData
{
    public BoundingBox3D BoundingBox { get; set; } = new();
    public Point3D Center { get; set; } = new();
    public AnomalyCategory Category { get; set; }
    public double QualityScore { get; set; }
    public double UncertaintyScore { get; set; }
    public ValueRange IntensityRange { get; set; } = new();
    public List<string> SampleIds { get; set; } = new();
    public string AnomalyId { get; set; } = string.Empty;
}