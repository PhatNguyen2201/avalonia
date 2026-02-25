using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Media;
using PNMeshView.Models;
using PNMeshView.Parsers;
using PNMeshView.Rendering;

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

