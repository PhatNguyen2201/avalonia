using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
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

        // Auto-load files from command-line arguments
        foreach (var arg in _startupFiles)
        {
            if (File.Exists(arg) && SupportedExtensions.Contains(Path.GetExtension(arg)))
            {
                await _viewModel.LoadFileAsync(Path.GetFullPath(arg));
            }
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
            _isLeftDragging = true;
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

        if (!props.IsLeftButtonPressed) _isLeftDragging = false;
        if (!props.IsMiddleButtonPressed) _isMiddleDragging = false;
        if (!props.IsRightButtonPressed) _isRightDragging = false;

        if (!_isLeftDragging && !_isMiddleDragging && !_isRightDragging)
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
