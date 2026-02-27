using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Media;
using PNMeshView.Models;
using PNMeshView.Parsers;
using PNMeshView.Rendering;
using OpenTK.Mathematics;

namespace PNMeshView.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private Viewport3DControl? _viewport;

    public ObservableCollection<SceneObjectViewModel> Objects { get; } = new();

    [ObservableProperty]
    private bool _isWireframe;

    [ObservableProperty]
    private bool _showObb = true;

    [ObservableProperty]
    private bool _isCrossSectionMode;

    [ObservableProperty]
    private CrossSectionResult? _crossSectionResult;

    [ObservableProperty]
    private string _statusText = "Ready — Drop or open 3D files (STL, OBJ, PLY)";

    // Default colors to cycle through when adding objects
    private static readonly Color[] DefaultColors =
    {
        Color.FromRgb(180, 200, 220),  // Light Steel Blue
        Color.FromRgb(220, 180, 180),  // Light Rose
        Color.FromRgb(180, 220, 180),  // Light Green
        Color.FromRgb(220, 200, 160),  // Light Gold
        Color.FromRgb(200, 180, 220),  // Light Lavender
        Color.FromRgb(180, 220, 220),  // Light Teal
        Color.FromRgb(220, 190, 200),  // Light Pink
        Color.FromRgb(200, 220, 180),  // Light Lime
    };

    private int _colorIndex = 0;

    public void SetViewport(Viewport3DControl viewport)
    {
        _viewport = viewport;
        _viewport.SceneObjects = Objects.Select(o => o.Model).ToList();
    }

    partial void OnIsWireframeChanged(bool value)
    {
        if (_viewport != null)
        {
            _viewport.IsWireframe = value;
        }
    }

    partial void OnShowObbChanged(bool value)
    {
        if (_viewport != null)
        {
            _viewport.ShowObb = value;
        }
    }

    partial void OnIsCrossSectionModeChanged(bool value)
    {
        if (!value)
        {
            // Exiting cross-section mode: clear clip plane and result
            _viewport?.ClearClipPlane();
            CrossSectionResult = null;
            StatusText = Objects.Count > 0
                ? $"{Objects.Count} object(s) in scene"
                : "Ready — Drop or open 3D files (STL, OBJ, PLY)";
        }
        else
        {
            StatusText = "Cross-section mode: Draw a line on the viewport";
        }
    }

    /// <summary>
    /// Apply a cross-section cut from a drawn line on the viewport.
    /// </summary>
    public void ApplyCrossSection(Vector4 clipPlane)
    {
        if (_viewport == null || Objects.Count == 0) return;

        var (center, radius) = _viewport.GetSceneBounds();

        // Set clip plane on viewport for GL rendering
        _viewport.SetClipPlane(clipPlane, center, radius);

        // Compute 2D cross-section for all visible meshes
        var allSegments = new List<(Vector2 A, Vector2 B)>();
        CrossSectionResult? firstResult = null;

        foreach (var obj in Objects)
        {
            if (!obj.Model.IsVisible) continue;

            var result = CrossSectionCalculator.Compute(obj.Model.Mesh, clipPlane);
            if (result.Segments.Count > 0)
            {
                if (firstResult == null)
                    firstResult = result;

                allSegments.AddRange(result.Segments);
            }
        }

        if (firstResult != null && allSegments.Count > 0)
        {
            // Merge all segments into one result
            var merged = new CrossSectionResult
            {
                Segments = allSegments,
                ClipPlane = clipPlane,
                PlaneOrigin = firstResult.PlaneOrigin,
                PlaneNormal = firstResult.PlaneNormal,
                PlaneU = firstResult.PlaneU,
                PlaneV = firstResult.PlaneV,
            };

            // Recompute bounds for merged segments
            var boundsMin = new Vector2(float.MaxValue);
            var boundsMax = new Vector2(float.MinValue);
            foreach (var (a, b) in allSegments)
            {
                boundsMin = Vector2.ComponentMin(boundsMin, Vector2.ComponentMin(a, b));
                boundsMax = Vector2.ComponentMax(boundsMax, Vector2.ComponentMax(a, b));
            }
            merged.BoundsMin = boundsMin;
            merged.BoundsMax = boundsMax;

            CrossSectionResult = merged;
            StatusText = $"Cross-section: {allSegments.Count} segments";
        }
        else
        {
            CrossSectionResult = null;
            StatusText = "Cross-section: No intersection found";
        }
    }

    public async Task LoadFileAsync(string filePath)
    {
        try
        {
            StatusText = $"Loading {Path.GetFileName(filePath)}...";

            var meshData = await Task.Run(() => ModelParserFactory.Parse(filePath));

            var color = DefaultColors[_colorIndex % DefaultColors.Length];
            _colorIndex++;

            var sceneObj = new SceneObject
            {
                Name = Path.GetFileName(filePath),
                FilePath = filePath,
                Mesh = meshData,
                ObjectColor = color,
                Opacity = 1.0f,
                IsVisible = true
            };

            if (_viewport != null)
            {
                sceneObj.GlMeshId = _viewport.AddMesh(meshData);
            }

            // Compute OBB from mesh data
            OrientedBoundingBoxResult? obb = null;
            try
            {
                obb = await Task.Run(() =>
                {
                    var calculator = new StlObbCalculator();
                    return calculator.GetBoundingBoxFromMesh(meshData);
                });
                sceneObj.Obb = obb;

                if (_viewport != null && obb != null)
                {
                    sceneObj.GlObbMeshId = _viewport.AddObbMesh(obb);
                }
            }
            catch
            {
                // OBB computation failed — skip silently
            }

            var vm = new SceneObjectViewModel(sceneObj, OnObjectPropertyChanged);
            Objects.Add(vm);
            UpdateSceneObjectsList();

            if (Objects.Count == 1)
            {
                _viewport?.FitCamera();
            }
            else
            {
                _viewport?.FitCamera();
            }

            int triCount = meshData.TriangleCount;
            string obbInfo = obb != null
                ? $" | OBB: {obb.WidthMm:F1} × {obb.HeightMm:F1} × {obb.DepthMm:F1} mm"
                : "";
            StatusText = $"Loaded {sceneObj.Name} — {triCount:N0} triangles{obbInfo} | {Objects.Count} object(s) in scene";
        }
        catch (Exception ex)
        {
            StatusText = $"Error loading file: {ex.Message}";
        }
    }

    [RelayCommand]
    private void RemoveObject(SceneObjectViewModel? obj)
    {
        if (obj == null) return;

        if (obj.Model.GlMeshId >= 0)
        {
            _viewport?.RemoveMesh(obj.Model.GlMeshId);
        }

        if (obj.Model.GlObbMeshId >= 0)
        {
            _viewport?.RemoveObbMesh(obj.Model.GlObbMeshId);
        }

        Objects.Remove(obj);
        UpdateSceneObjectsList();
        _viewport?.Refresh();

        StatusText = Objects.Count > 0
            ? $"{Objects.Count} object(s) in scene"
            : "Ready — Drop or open 3D files (STL, OBJ, PLY)";
    }

    [RelayCommand]
    private void ResetCamera()
    {
        _viewport?.ResetCamera();
    }

    private void OnObjectPropertyChanged()
    {
        _viewport?.Refresh();
    }

    private void UpdateSceneObjectsList()
    {
        if (_viewport != null)
        {
            _viewport.SceneObjects = Objects.Select(o => o.Model).ToList();
        }
    }
}
