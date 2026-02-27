using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using OpenTK.Mathematics;
using PNMeshView.Rendering;
using PNMeshView.ViewModels;

namespace PNMeshView.Views;

public partial class MainWindow : Window
{
    private MainViewModel _viewModel = null!;
    private string[] _startupFiles = Array.Empty<string>();

    // Viewport mouse interaction state
    private Point _lastMousePos;
    private bool _isLeftDragging;
    private bool _isMiddleDragging;
    private bool _isRightDragging;

    // Cross-section drawing state
    private bool _isCrossSectionDrawing;
    private Point _crossSectionStart;
    private Point _crossSectionEnd;

    // Supported file extensions
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".stl", ".obj", ".ply"
    };

    public MainWindow() : this(Array.Empty<string>()) { }

    public MainWindow(string[] args)
    {
        InitializeComponent();
        _startupFiles = args;
    }

    protected override async void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        _viewModel = new MainViewModel();
        DataContext = _viewModel;

        var viewport = this.FindControl<Viewport3DControl>("Viewport");
        if (viewport != null)
        {
            _viewModel.SetViewport(viewport);
        }

        // Register drag-and-drop handlers
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DropEvent, OnDrop);

        // Sync theme UI with saved preference
        bool isDark = Application.Current?.ActualThemeVariant == ThemeVariant.Dark;
        UpdateThemeUI(isDark);
        viewport?.SetBackgroundLight(!isDark);

        // Listen for cross-section mode changes
        _viewModel.PropertyChanged += (s, args) =>
        {
            if (args.PropertyName == nameof(MainViewModel.IsCrossSectionMode))
            {
                UpdateCrossSectionUI();
            }
            if (args.PropertyName == nameof(MainViewModel.CrossSectionResult))
            {
                UpdateCrossSectionPanel();
            }
        };

        // Auto-load files from command-line arguments
        foreach (var arg in _startupFiles)
        {
            if (File.Exists(arg) && SupportedExtensions.Contains(Path.GetExtension(arg)))
            {
                await _viewModel.LoadFileAsync(Path.GetFullPath(arg));
            }
        }
    }

    private void UpdateCrossSectionUI()
    {
        var splitter = this.FindControl<GridSplitter>("CrossSectionSplitter");
        var border = this.FindControl<Border>("CrossSectionBorder");
        var statusHint = this.FindControl<TextBlock>("StatusBarHint");

        bool active = _viewModel.IsCrossSectionMode;

        if (splitter != null) splitter.IsVisible = active;
        if (border != null) border.IsVisible = active;

        if (statusHint != null)
        {
            statusHint.Text = active
                ? "Cross-section: Left=Draw Cut Line | Middle/Right=Pan | Scroll=Zoom"
                : "Mouse: Left=Rotate | Middle/Right=Pan | Scroll=Zoom";
        }
    }

    private void UpdateCrossSectionPanel()
    {
        var panel = this.FindControl<CrossSectionPanel>("CrossSectionView");
        if (panel != null)
        {
            panel.CrossSection = _viewModel.CrossSectionResult;
        }
    }

    // ============ Viewport pointer event handlers ============
    // These are on the Border wrapping the viewport, which receives hit-testing
    // because it has a Background. OpenGlControlBase does not receive pointer events.

    private void OnViewportPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var props = e.GetCurrentPoint(sender as Visual).Properties;
        _lastMousePos = e.GetPosition(sender as Visual);

        if (props.IsLeftButtonPressed)
        {
            if (_viewModel.IsCrossSectionMode)
            {
                // Start drawing cross-section line
                _isCrossSectionDrawing = true;
                _crossSectionStart = _lastMousePos;
                _crossSectionEnd = _lastMousePos;
            }
            else
            {
                _isLeftDragging = true;
            }
        }
        if (props.IsMiddleButtonPressed)
            _isMiddleDragging = true;
        if (props.IsRightButtonPressed)
            _isRightDragging = true;

        e.Pointer.Capture(sender as IInputElement);
        e.Handled = true;
    }

    private void OnViewportPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        var props = e.GetCurrentPoint(sender as Visual).Properties;

        if (!props.IsLeftButtonPressed)
        {
            if (_isCrossSectionDrawing)
            {
                _isCrossSectionDrawing = false;
                _crossSectionEnd = e.GetPosition(sender as Visual);

                // Compute and apply cross-section from the drawn line
                ApplyCrossSectionFromLine(sender as Visual);
            }
            _isLeftDragging = false;
        }
        if (!props.IsMiddleButtonPressed) _isMiddleDragging = false;
        if (!props.IsRightButtonPressed) _isRightDragging = false;

        if (!_isLeftDragging && !_isMiddleDragging && !_isRightDragging && !_isCrossSectionDrawing)
        {
            e.Pointer.Capture(null);
        }
        e.Handled = true;
    }

    private void OnViewportPointerMoved(object? sender, PointerEventArgs e)
    {
        var pos = e.GetPosition(sender as Visual);
        var delta = pos - _lastMousePos;
        _lastMousePos = pos;

        var viewport = this.FindControl<Viewport3DControl>("Viewport");
        if (viewport == null) return;

        if (_isCrossSectionDrawing)
        {
            _crossSectionEnd = pos;
            // Visual feedback could be added here (e.g., overlay line)
            e.Handled = true;
            return;
        }

        bool needsRender = false;

        if (_isLeftDragging)
        {
            viewport.Camera.Orbit((float)delta.X, (float)delta.Y);
            needsRender = true;
        }

        if (_isMiddleDragging || _isRightDragging)
        {
            viewport.Camera.Pan((float)delta.X, (float)delta.Y);
            needsRender = true;
        }

        if (needsRender)
        {
            viewport.Refresh();
            e.Handled = true;
        }
    }

    private void OnViewportPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        var viewport = this.FindControl<Viewport3DControl>("Viewport");
        if (viewport == null) return;

        viewport.Camera.Zoom((float)e.Delta.Y * 120f);
        viewport.Refresh();
        e.Handled = true;
    }

    /// <summary>
    /// Convert the drawn 2D line on the viewport to a 3D cutting plane and apply cross-section.
    /// The plane passes through the scene center, perpendicular to the camera view,
    /// with normal direction determined by the drawn line.
    /// </summary>
    private void ApplyCrossSectionFromLine(Visual? viewportVisual)
    {
        var viewport = this.FindControl<Viewport3DControl>("Viewport");
        if (viewport == null) return;

        // Need a meaningful line (at least some pixels)
        var dx = _crossSectionEnd.X - _crossSectionStart.X;
        var dy = _crossSectionEnd.Y - _crossSectionStart.Y;
        double lineLength = Math.Sqrt(dx * dx + dy * dy);
        if (lineLength < 10) return; // Too short, ignore

        // Get camera basis vectors
        var camera = viewport.Camera;
        var camForward = Vector3.Normalize(camera.Target - camera.Position);
        var camRight = Vector3.Normalize(Vector3.Cross(camForward, camera.Up));
        var camUp = Vector3.Normalize(Vector3.Cross(camRight, camForward));

        // The drawn 2D line direction in screen space
        var lineDir2D = new Vector2((float)dx, (float)-dy); // Flip Y for screen coords
        lineDir2D = Vector2.Normalize(lineDir2D);

        // Convert the 2D line direction to a 3D direction on the camera plane
        var lineDir3D = camRight * lineDir2D.X + camUp * lineDir2D.Y;
        lineDir3D = Vector3.Normalize(lineDir3D);

        // The cutting plane normal is perpendicular to the line direction
        // and lies on the camera view plane (perpendicular to camera forward)
        var planeNormal = Vector3.Cross(lineDir3D, camForward);
        planeNormal = Vector3.Normalize(planeNormal);

        // The plane passes through the scene center
        var (sceneCenter, _) = viewport.GetSceneBounds();

        // Plane equation: dot(normal, point) + d = 0, so d = -dot(normal, center)
        float d = -Vector3.Dot(planeNormal, sceneCenter);

        // Also offset the plane based on where the midpoint of the line is
        // relative to the viewport center
        var viewportBorder = this.FindControl<Border>("ViewportBorder");
        if (viewportBorder != null)
        {
            double viewW = viewportBorder.Bounds.Width;
            double viewH = viewportBorder.Bounds.Height;
            double midX = (_crossSectionStart.X + _crossSectionEnd.X) / 2.0;
            double midY = (_crossSectionStart.Y + _crossSectionEnd.Y) / 2.0;

            // Offset from center (-1 to 1)
            double offsetX = (midX - viewW / 2.0) / (viewW / 2.0);
            double offsetY = -(midY - viewH / 2.0) / (viewH / 2.0);

            // Calculate world-space offset using camera pan logic
            float panScale = camera.Distance * 0.5f;
            var worldOffset = camRight * (float)offsetX * panScale + camUp * (float)offsetY * panScale;

            // Recalculate plane through offset point
            var planePoint = sceneCenter + worldOffset;
            d = -Vector3.Dot(planeNormal, planePoint);
        }

        var clipPlane = new Vector4(planeNormal.X, planeNormal.Y, planeNormal.Z, d);
        _viewModel.ApplyCrossSection(clipPlane);
    }

    // ============ UI event handlers ============

    private void OnThemeToggleClick(object? sender, RoutedEventArgs e)
    {
        var app = Application.Current;
        if (app == null) return;

        bool isDark = app.ActualThemeVariant == ThemeVariant.Dark;

        // Toggle theme
        var newTheme = isDark ? ThemeVariant.Light : ThemeVariant.Dark;
        app.RequestedThemeVariant = newTheme;

        // Save preference
        AppSettings.Instance.Theme = isDark ? "Light" : "Dark";
        AppSettings.Instance.Save();

        // Update icon and label
        UpdateThemeUI(!isDark);

        // Update viewport GL background
        var viewport = this.FindControl<Viewport3DControl>("Viewport");
        viewport?.SetBackgroundLight(isDark);
    }

    /// <summary>Updates the theme toggle button icon and label.</summary>
    private void UpdateThemeUI(bool isDark)
    {
        var icon = this.FindControl<TextBlock>("ThemeIcon");
        var label = this.FindControl<TextBlock>("ThemeLabel");
        if (icon != null) icon.Text = isDark ? "🌙" : "☀️";
        if (label != null) label.Text = isDark ? "Dark" : "Light";
    }

    private async void OnOpenFileClick(object? sender, RoutedEventArgs e)
    {
        var storage = StorageProvider;

        var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open 3D Model",
            AllowMultiple = true,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("3D Files")
                {
                    Patterns = new[] { "*.stl", "*.obj", "*.ply" }
                },
                new FilePickerFileType("STL Files") { Patterns = new[] { "*.stl" } },
                new FilePickerFileType("OBJ Files") { Patterns = new[] { "*.obj" } },
                new FilePickerFileType("PLY Files") { Patterns = new[] { "*.ply" } },
                new FilePickerFileType("All Files") { Patterns = new[] { "*" } }
            }
        });

        foreach (var file in files)
        {
            var path = file.TryGetLocalPath();
            if (path != null)
            {
                await _viewModel.LoadFileAsync(path);
            }
        }
    }

    private async void OnColorButtonClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is SceneObjectViewModel objVm)
        {
            var colorWindow = new ColorPickerWindow(objVm.ObjectColor);
            var result = await colorWindow.ShowDialog<Color?>(this);
            if (result.HasValue)
            {
                objVm.ObjectColor = result.Value;
            }
        }
    }

    // ============ Drag & Drop handlers ============

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = e.Data.GetFiles() != null
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        var files = e.Data.GetFiles();
        if (files == null)
            return;

        foreach (var item in files)
        {
            var path = item.TryGetLocalPath();
            if (path != null && File.Exists(path)
                && SupportedExtensions.Contains(Path.GetExtension(path)))
            {
                await _viewModel.LoadFileAsync(path);
            }
        }
    }
}
