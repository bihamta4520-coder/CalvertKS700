using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HelixToolkit.Wpf.SharpDX;
using CalvertKS700.Core.Domain.CanonicalDataset;
using CalvertKS700.Core.Domain.Anomaly;
using CalvertKS700.Core.Domain.CoordinateGeometry;
using CalvertKS700.Core.Common.Interfaces;
using CalvertKS700.Visualization3D.Renderers;
using CalvertKS700.Visualization3D.SceneGraph;
using Serilog;

namespace CalvertKS700.Visualization3D.ViewModels;

/// <summary>
/// Render mode for 3D view
/// </summary>
public enum RenderMode
{
    Points,
    Wireframe,
    Surface,
    Volume,
    Heatmap
}

/// <summary>
/// Color mapping mode
/// </summary>
public enum ColorMode
{
    Intensity,
    Height,
    Category,
    Anomaly,
    Confidence,
    Uniform
}

/// <summary>
/// 3D view model
/// </summary>
public partial class View3DViewModel : ObservableObject
{
    private readonly ILogger _logger;
    private readonly SceneGraphManager _sceneGraph;
    private readonly CameraController _cameraController;

    [ObservableProperty]
    private RenderMode _currentRenderMode = RenderMode.Points;

    [ObservableProperty]
    private ColorMode _currentColorMode = ColorMode.Intensity;

    [ObservableProperty]
    private bool _showGrid = true;

    [ObservableProperty]
    private bool _showAxes = true;

    [ObservableProperty]
    private bool _showBoundingBox = true;

    [ObservableProperty]
    private bool _showAnomalies = true;

    [ObservableProperty]
    private double _pointSize = 3.0;

    [ObservableProperty]
    private double _opacity = 1.0;

    [ObservableProperty]
    private int _sampleCount = 0;

    [ObservableProperty]
    private int _anomalyCount = 0;

    [ObservableProperty]
    private string _cameraPosition = "0, 0, 0";

    [ObservableProperty]
    private string _cameraTarget = "0, 0, 0";

    [ObservableProperty]
    private ObservableCollection<RenderMode> _availableRenderModes = new();

    [ObservableProperty]
    private ObservableCollection<ColorMode> _availableColorModes = new();

    // Helix Toolkit properties for binding
    public HelixToolkit.Wpf.SharpDX.PerspectiveCamera Camera => _cameraController.Camera;
    public EffectsManager EffectsManager { get; } = new EffectsManager();

    // Expose SceneGraphManager for direct binding to renderers
    public SceneGraphManager SceneGraph => _sceneGraph;

    public View3DViewModel(ILogger logger, ISampleRepository sampleRepository)
    {
        _logger = logger;
        _sceneGraph = new SceneGraphManager(logger, sampleRepository);
        _cameraController = new CameraController(logger);

        InitializeEnums();
    }

    private void InitializeEnums()
    {
        AvailableRenderModes = new ObservableCollection<RenderMode>(Enum.GetValues<RenderMode>());
        AvailableColorModes = new ObservableCollection<ColorMode>(Enum.GetValues<ColorMode>());
    }

    /// <summary>
    /// Load dataset into 3D view
    /// </summary>
    public async Task LoadDatasetAsync(CanonicalDataset dataset, CancellationToken ct = default)
    {
        await _sceneGraph.LoadDatasetAsync(dataset, CurrentRenderMode, CurrentColorMode, ct);

        // Get sample count from scene graph
        SampleCount = _sceneGraph.PointCloudGeometry?.Positions?.Count ?? 0;
        AnomalyCount = 0; // Will be updated via LoadAnomaliesAsync

        // Update camera to fit dataset
        _cameraController.FitToBounds(_sceneGraph.BoundingBox);
        UpdateCameraInfo();
    }

    /// <summary>
    /// Load anomalies into 3D view
    /// </summary>
    public async Task LoadAnomaliesAsync(IReadOnlyList<Anomaly> anomalies)
    {
        await _sceneGraph.LoadAnomaliesAsync(anomalies, CurrentRenderMode);
        AnomalyCount = anomalies.Count;
    }

    /// <summary>
    /// Update render mode
    /// </summary>
    partial void OnCurrentRenderModeChanged(RenderMode value)
    {
        _sceneGraph.UpdateRenderMode(value);
    }

    /// <summary>
    /// Update color mode
    /// </summary>
    partial void OnCurrentColorModeChanged(ColorMode value)
    {
        _sceneGraph.UpdateColorMode(value);
    }

    /// <summary>
    /// Toggle grid visibility
    /// </summary>
    partial void OnShowGridChanged(bool value)
    {
        _sceneGraph.ShowGrid = value;
    }

    /// <summary>
    /// Toggle axes visibility
    /// </summary>
    partial void OnShowAxesChanged(bool value)
    {
        _sceneGraph.ShowAxes = value;
    }

    /// <summary>
    /// Toggle bounding box visibility
    /// </summary>
    partial void OnShowBoundingBoxChanged(bool value)
    {
        _sceneGraph.ShowBoundingBox = value;
    }

    /// <summary>
    /// Toggle anomalies visibility
    /// </summary>
    partial void OnShowAnomaliesChanged(bool value)
    {
        _sceneGraph.ShowAnomalies = value;
    }

    /// <summary>
    /// Update point size
    /// </summary>
    partial void OnPointSizeChanged(double value)
    {
        _sceneGraph.PointSize = (float)value;
    }

    /// <summary>
    /// Update opacity
    /// </summary>
    partial void OnOpacityChanged(double value)
    {
        _sceneGraph.Opacity = (float)value;
    }

    /// <summary>
    /// Reset camera to default position
    /// </summary>
    [RelayCommand]
    private void ResetCamera()
    {
        _cameraController.Reset();
        UpdateCameraInfo();
    }

    /// <summary>
    /// Fit camera to data bounds
    /// </summary>
    [RelayCommand]
    private void FitToData()
    {
        _cameraController.FitToBounds(_sceneGraph.BoundingBox);
        UpdateCameraInfo();
    }

    /// <summary>
    /// Set top-down view
    /// </summary>
    [RelayCommand]
    private void TopView()
    {
        _cameraController.SetTopView(_sceneGraph.BoundingBox);
        UpdateCameraInfo();
    }

    /// <summary>
    /// Set side view
    /// </summary>
    [RelayCommand]
    private void SideView()
    {
        _cameraController.SetSideView(_sceneGraph.BoundingBox);
        UpdateCameraInfo();
    }

    /// <summary>
    /// Set perspective view
    /// </summary>
    [RelayCommand]
    private void PerspectiveView()
    {
        _cameraController.SetPerspectiveView(_sceneGraph.BoundingBox);
        UpdateCameraInfo();
    }

    /// <summary>
    /// Export 3D view as image
    /// </summary>
    [RelayCommand]
    private async Task ExportImageAsync()
    {
        // Implementation would capture viewport to image
        _logger.Information("Export 3D view as image requested");
    }

    /// <summary>
    /// Export 3D model
    /// </summary>
    [RelayCommand]
    private async Task ExportModelAsync()
    {
        // Implementation would export scene as OBJ/STL/GLTF
        _logger.Information("Export 3D model requested");
    }

    private void UpdateCameraInfo()
    {
        CameraPosition = $"{_cameraController.Position.X:F2}, {_cameraController.Position.Y:F2}, {_cameraController.Position.Z:F2}";
        CameraTarget = $"{_cameraController.Target.X:F2}, {_cameraController.Target.Y:F2}, {_cameraController.Target.Z:F2}";
    }
}