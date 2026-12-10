using System.Collections.Generic;
using System.Linq;
using HelixToolkit.Wpf.SharpDX;
using SharpDX.Direct3D11;
using CalvertKS700.Visualization3D.SceneGraph;
using Serilog;

namespace CalvertKS700.Visualization3D.Renderers;

/// <summary>
/// Point cloud renderer using Helix Toolkit SharpDX
/// </summary>
public sealed class PointCloudRenderer : IDisposable
{
    private readonly ILogger _logger;
    private PointGeometryModel3D? _pointModel;
    private ViewModels.RenderMode _currentRenderMode = ViewModels.RenderMode.Points;
    private ViewModels.ColorMode _currentColorMode = ViewModels.ColorMode.Intensity;
    private readonly Dictionary<ViewModels.ColorMode, ColorGradient> _colorGradients = new();

    public float PointSize { get; set; } = 3.0f;
    public float Opacity { get; set; } = 1.0f;

    public PointCloudRenderer(ILogger logger)
    {
        _logger = logger;
        InitializeColorGradients();
    }

    private void InitializeColorGradients()
    {
        // Intensity gradient (blue -> cyan -> green -> yellow -> red)
        _colorGradients[ViewModels.ColorMode.Intensity] = new ColorGradient
        {
            Stops = new[]
            {
                new ColorStop(0.0f, new SharpDX.Color4(0.0f, 0.0f, 1.0f, 1.0f)),   // Blue
                new ColorStop(0.25f, new SharpDX.Color4(0.0f, 1.0f, 1.0f, 1.0f)),  // Cyan
                new ColorStop(0.5f, new SharpDX.Color4(0.0f, 1.0f, 0.0f, 1.0f)),   // Green
                new ColorStop(0.75f, new SharpDX.Color4(1.0f, 1.0f, 0.0f, 1.0f)),  // Yellow
                new ColorStop(1.0f, new SharpDX.Color4(1.0f, 0.0f, 0.0f, 1.0f))    // Red
            }
        };

        // Height gradient (blue -> white -> red)
        _colorGradients[ViewModels.ColorMode.Height] = new ColorGradient
        {
            Stops = new[]
            {
                new ColorStop(0.0f, new SharpDX.Color4(0.0f, 0.0f, 1.0f, 1.0f)),
                new ColorStop(0.5f, new SharpDX.Color4(1.0f, 1.0f, 1.0f, 1.0f)),
                new ColorStop(1.0f, new SharpDX.Color4(1.0f, 0.0f, 0.0f, 1.0f))
            }
        };

        // Category gradient (distinct colors for categories)
        _colorGradients[ViewModels.ColorMode.Category] = new ColorGradient
        {
            Stops = new[]
            {
                new ColorStop(0.0f, new SharpDX.Color4(1.0f, 0.0f, 0.0f, 1.0f)),   // Red
                new ColorStop(0.125f, new SharpDX.Color4(1.0f, 0.5f, 0.0f, 1.0f)), // Orange
                new ColorStop(0.25f, new SharpDX.Color4(1.0f, 1.0f, 0.0f, 1.0f)),  // Yellow
                new ColorStop(0.375f, new SharpDX.Color4(0.0f, 1.0f, 0.0f, 1.0f)), // Green
                new ColorStop(0.5f, new SharpDX.Color4(0.0f, 1.0f, 1.0f, 1.0f)),   // Cyan
                new ColorStop(0.625f, new SharpDX.Color4(0.0f, 0.0f, 1.0f, 1.0f)), // Blue
                new ColorStop(0.75f, new SharpDX.Color4(0.5f, 0.0f, 1.0f, 1.0f)),  // Purple
                new ColorStop(0.875f, new SharpDX.Color4(1.0f, 0.0f, 1.0f, 1.0f)), // Magenta
                new ColorStop(1.0f, new SharpDX.Color4(1.0f, 1.0f, 1.0f, 1.0f))    // White
            }
        };

        // Anomaly gradient (red for anomalies, gray for normal)
        _colorGradients[ViewModels.ColorMode.Anomaly] = new ColorGradient
        {
            Stops = new[]
            {
                new ColorStop(0.0f, new SharpDX.Color4(0.5f, 0.5f, 0.5f, 1.0f)),  // Gray (normal)
                new ColorStop(0.5f, new SharpDX.Color4(1.0f, 1.0f, 0.0f, 1.0f)),  // Yellow (warning)
                new ColorStop(1.0f, new SharpDX.Color4(1.0f, 0.0f, 0.0f, 1.0f))   // Red (anomaly)
            }
        };

        // Confidence gradient (red -> yellow -> green)
        _colorGradients[ViewModels.ColorMode.Confidence] = new ColorGradient
        {
            Stops = new[]
            {
                new ColorStop(0.0f, new SharpDX.Color4(1.0f, 0.0f, 0.0f, 1.0f)),  // Red (low confidence)
                new ColorStop(0.5f, new SharpDX.Color4(1.0f, 1.0f, 0.0f, 1.0f)),  // Yellow (medium)
                new ColorStop(1.0f, new SharpDX.Color4(0.0f, 1.0f, 0.0f, 1.0f))   // Green (high confidence)
            }
        };

        // Uniform color
        _colorGradients[ViewModels.ColorMode.Uniform] = new ColorGradient
        {
            Stops = new[]
            {
                new ColorStop(0.0f, new SharpDX.Color4(0.2f, 0.6f, 1.0f, 1.0f)),  // Blue
                new ColorStop(1.0f, new SharpDX.Color4(0.2f, 0.6f, 1.0f, 1.0f))
            }
        };
    }

    /// <summary>
    /// Load point data into renderer
    /// </summary>
    public async Task LoadDataAsync(
        List<PointData> points,
        ViewModels.RenderMode renderMode,
        ViewModels.ColorMode colorMode)
    {
        _currentRenderMode = renderMode;
        _currentColorMode = colorMode;

        if (points.Count == 0)
        {
            _logger.Warning("No points to render");
            return;
        }

        try
        {
            // Create point geometry
            var positions = new Vector3Collection(points.Count);
            var colors = new Color4Collection(points.Count);

            // Compute value range for normalization
            float minValue = float.MaxValue;
            float maxValue = float.MinValue;

            foreach (var point in points)
            {
                float value = _currentColorMode switch
                {
                    ViewModels.ColorMode.Intensity => point.Intensity,
                    ViewModels.ColorMode.Height => point.Position.Z,
                    ViewModels.ColorMode.Category => 0.5f, // Will be set per point
                    ViewModels.ColorMode.Anomaly => point.QualityScore,
                    ViewModels.ColorMode.Confidence => point.QualityScore,
                    _ => 0.5f
                };

                minValue = Math.Min(minValue, value);
                maxValue = Math.Max(maxValue, value);
            }

            float range = maxValue - minValue;
            if (range < 1e-6f) range = 1.0f;

            foreach (var point in points)
            {
                positions.Add(point.Position);

                float value = _currentColorMode switch
                {
                    ViewModels.ColorMode.Intensity => point.Intensity,
                    ViewModels.ColorMode.Height => point.Position.Z,
                    ViewModels.ColorMode.Category => 0.5f,
                    ViewModels.ColorMode.Anomaly => point.QualityScore,
                    ViewModels.ColorMode.Confidence => point.QualityScore,
                    _ => 0.5f
                };

                float normalized = (value - minValue) / range;
                var color = GetColorFromGradient(normalized);
                color.Alpha = Opacity;
                colors.Add(color);
            }

            // Create geometry - PointGeometry3D in 2.27.3 doesn't have Sizes property
            var geometry = new PointGeometry3D
            {
                Positions = positions,
                Colors = colors
            };

            // Create model
            _pointModel = new PointGeometryModel3D
            {
                Geometry = geometry
            };

            _logger.Information("Point cloud loaded: {PointCount} points", points.Count);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to load point cloud data");
            throw;
        }
    }

    /// <summary>
    /// Update render mode
    /// </summary>
    public void UpdateRenderMode(ViewModels.RenderMode renderMode)
    {
        _currentRenderMode = renderMode;
        // PointGeometryModel3D in HelixToolkit 2.27.3 doesn't have RenderMode property
        // Render mode is handled by the model type itself
    }

    /// <summary>
    /// Update color mode
    /// </summary>
    public void UpdateColorMode(ViewModels.ColorMode colorMode)
    {
        _currentColorMode = colorMode;
        // Would need to reload colors - simplified for now
    }

    /// <summary>
    /// Get the renderable model
    /// </summary>
    public PointGeometryModel3D? GetModel()
    {
        return _pointModel;
    }

    private SharpDX.Color4 GetColorFromGradient(float normalized)
    {
        if (!_colorGradients.TryGetValue(_currentColorMode, out var gradient))
        {
            gradient = _colorGradients[ViewModels.ColorMode.Uniform];
        }

        normalized = Math.Clamp(normalized, 0.0f, 1.0f);

        for (int i = 0; i < gradient.Stops.Length - 1; i++)
        {
            var stop1 = gradient.Stops[i];
            var stop2 = gradient.Stops[i + 1];

            if (normalized >= stop1.Offset && normalized <= stop2.Offset)
            {
                float t = (normalized - stop1.Offset) / (stop2.Offset - stop1.Offset);
                return SharpDX.Color4.Lerp(stop1.Color, stop2.Color, t);
            }
        }

        return gradient.Stops[^1].Color;
    }

    public void Dispose()
    {
        _pointModel?.Dispose();
    }
}

/// <summary>
/// Color gradient for mapping values to colors
/// </summary>
public sealed class ColorGradient
{
    public ColorStop[] Stops { get; set; } = [];
}

/// <summary>
/// Color stop in a gradient
/// </summary>
public sealed class ColorStop
{
    public float Offset { get; set; }
    public SharpDX.Color4 Color { get; set; }

    public ColorStop(float offset, SharpDX.Color4 color)
    {
        Offset = offset;
        Color = color;
    }
}