using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Media;
using PNMeshView.Models;

namespace PNMeshView.ViewModels;

public partial class SceneObjectViewModel : ObservableObject
{
    private readonly SceneObject _model;
    private readonly Action _onPropertyChanged;

    public SceneObjectViewModel(SceneObject model, Action onPropertyChanged)
    {
        _model = model;
        _onPropertyChanged = onPropertyChanged;
        _name = model.Name;
        _objectColor = model.ObjectColor;
        _opacity = model.Opacity;
        _isVisible = model.IsVisible;
    }

    public SceneObject Model => _model;

    [ObservableProperty]
    private string _name;

    [ObservableProperty]
    private Color _objectColor;

    [ObservableProperty]
    private double _opacity;

    [ObservableProperty]
    private bool _isVisible;

    partial void OnObjectColorChanged(Color value)
    {
        _model.ObjectColor = value;
        _onPropertyChanged();
    }

    partial void OnOpacityChanged(double value)
    {
        _model.Opacity = (float)value;
        _onPropertyChanged();
    }

    partial void OnIsVisibleChanged(bool value)
    {
        _model.IsVisible = value;
        _onPropertyChanged();
    }

    // Color as SolidColorBrush for binding
    public SolidColorBrush ColorBrush => new SolidColorBrush(ObjectColor);

    partial void OnObjectColorChanged(Color oldValue, Color newValue)
    {
        OnPropertyChanged(nameof(ColorBrush));
    }

    /// <summary>
    /// OBB dimensions text for display (e.g. "W×H×D: 50.2 × 30.1 × 20.0 mm")
    /// </summary>
    public string ObbDimensionsText
    {
        get
        {
            var obb = _model.Obb;
            if (obb == null) return string.Empty;
            return $"OBB: {obb.WidthMm:F1} × {obb.HeightMm:F1} × {obb.DepthMm:F1} mm";
        }
    }

    public bool HasObb => _model.Obb != null;
}

