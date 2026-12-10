using HelixToolkit.Wpf.SharpDX;
using SharpDX;
using CalvertKS700.Core.Domain.CoordinateGeometry;
using Serilog;
using WpfPoint3D = System.Windows.Media.Media3D.Point3D;
using WpfVector3D = System.Windows.Media.Media3D.Vector3D;

namespace CalvertKS700.Visualization3D.ViewModels;

/// <summary>
/// Camera controller for 3D viewport
/// </summary>
public sealed class CameraController
{
    private readonly ILogger _logger;
    private HelixToolkit.Wpf.SharpDX.PerspectiveCamera _camera = null!;

    public HelixToolkit.Wpf.SharpDX.PerspectiveCamera Camera
    {
        get => _camera;
        set => _camera = value;
    }

    public SharpDX.Vector3 Position => _camera?.Position.ToVector3() ?? new SharpDX.Vector3(0, 0, 0);
    public SharpDX.Vector3 Target => _camera?.Target.ToVector3() ?? new SharpDX.Vector3(0, 0, 0);
    public SharpDX.Vector3 UpDirection => _camera?.UpDirection.ToVector3() ?? new SharpDX.Vector3(0, 1, 0);

    public CameraController(ILogger logger)
    {
        _logger = logger;
        InitializeCamera();
    }

    private void InitializeCamera()
    {
        _camera = new HelixToolkit.Wpf.SharpDX.PerspectiveCamera
        {
            Position = new WpfPoint3D(0, 0, 100),
            LookDirection = new WpfVector3D(0, 0, -1),
            UpDirection = new WpfVector3D(0, 1, 0),
            FieldOfView = 45,
            NearPlaneDistance = 0.1f,
            FarPlaneDistance = 10000
        };
    }

    /// <summary>
    /// Reset camera to default position
    /// </summary>
    public void Reset()
    {
        if (_camera != null)
        {
            _camera.Position = new WpfPoint3D(0, 0, 100);
            _camera.LookDirection = new WpfVector3D(0, 0, -1);
            _camera.UpDirection = new WpfVector3D(0, 1, 0);
        }
    }

    /// <summary>
    /// Check if bounds are empty
    /// </summary>
    private static bool IsBoundsEmpty(BoundingBox3D bounds)
    {
        var empty = BoundingBox3D.Empty;
        return bounds.Min == empty.Min && bounds.Max == empty.Max;
    }

    /// <summary>
    /// Fit camera to bounding box
    /// </summary>
    public void FitToBounds(BoundingBox3D bounds)
    {
        if (_camera == null || IsBoundsEmpty(bounds)) return;

        var center = new WpfPoint3D(
            (bounds.Min.X + bounds.Max.X) / 2,
            (bounds.Min.Y + bounds.Max.Y) / 2,
            (bounds.Min.Z + bounds.Max.Z) / 2);

        var size = new WpfVector3D(
            bounds.Max.X - bounds.Min.X,
            bounds.Max.Y - bounds.Min.Y,
            bounds.Max.Z - bounds.Min.Z);

        var maxDim = Math.Max(size.X, Math.Max(size.Y, size.Z));
        var distance = maxDim * 1.5; // 1.5x the max dimension

        _camera.Position = new WpfPoint3D(center.X, center.Y, center.Z + distance);
        _camera.LookDirection = new WpfVector3D(0, 0, -1);
        _camera.UpDirection = new WpfVector3D(0, 1, 0);
    }

    /// <summary>
    /// Set top-down view (looking down -Z axis)
    /// </summary>
    public void SetTopView(BoundingBox3D bounds)
    {
        if (_camera == null || IsBoundsEmpty(bounds)) return;

        var center = new WpfPoint3D(
            (bounds.Min.X + bounds.Max.X) / 2,
            (bounds.Min.Y + bounds.Max.Y) / 2,
            (bounds.Min.Z + bounds.Max.Z) / 2);

        var size = new WpfVector3D(
            bounds.Max.X - bounds.Min.X,
            bounds.Max.Y - bounds.Min.Y,
            bounds.Max.Z - bounds.Min.Z);

        var maxDim = Math.Max(size.X, Math.Max(size.Y, size.Z));
        var distance = maxDim * 1.5;

        _camera.Position = new WpfPoint3D(center.X, center.Y, center.Z + distance);
        _camera.LookDirection = new WpfVector3D(0, 0, -1);
        _camera.UpDirection = new WpfVector3D(0, 1, 0);
    }

    /// <summary>
    /// Set side view (looking along -X axis)
    /// </summary>
    public void SetSideView(BoundingBox3D bounds)
    {
        if (_camera == null || IsBoundsEmpty(bounds)) return;

        var center = new WpfPoint3D(
            (bounds.Min.X + bounds.Max.X) / 2,
            (bounds.Min.Y + bounds.Max.Y) / 2,
            (bounds.Min.Z + bounds.Max.Z) / 2);

        var size = new WpfVector3D(
            bounds.Max.X - bounds.Min.X,
            bounds.Max.Y - bounds.Min.Y,
            bounds.Max.Z - bounds.Min.Z);

        var maxDim = Math.Max(size.X, Math.Max(size.Y, size.Z));
        var distance = maxDim * 1.5;

        _camera.Position = new WpfPoint3D(center.X + distance, center.Y, center.Z);
        _camera.LookDirection = new WpfVector3D(-1, 0, 0);
        _camera.UpDirection = new WpfVector3D(0, 0, 1);
    }

    /// <summary>
    /// Set perspective view (isometric-like)
    /// </summary>
    public void SetPerspectiveView(BoundingBox3D bounds)
    {
        if (_camera == null || IsBoundsEmpty(bounds)) return;

        var center = new WpfPoint3D(
            (bounds.Min.X + bounds.Max.X) / 2,
            (bounds.Min.Y + bounds.Max.Y) / 2,
            (bounds.Min.Z + bounds.Max.Z) / 2);

        var size = new WpfVector3D(
            bounds.Max.X - bounds.Min.X,
            bounds.Max.Y - bounds.Min.Y,
            bounds.Max.Z - bounds.Min.Z);

        var maxDim = Math.Max(size.X, Math.Max(size.Y, size.Z));
        var distance = maxDim * 1.5;

        // Isometric view: equal angles to all three axes
        var offset = distance / MathF.Sqrt(3);
        _camera.Position = new WpfPoint3D(center.X + offset, center.Y + offset, center.Z + offset);
        _camera.LookDirection = new WpfVector3D(-1, -1, -1);
        _camera.UpDirection = new WpfVector3D(0, 0, 1);
    }
}