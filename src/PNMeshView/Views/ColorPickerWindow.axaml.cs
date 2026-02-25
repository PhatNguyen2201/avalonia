using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace PNMeshView.Views;

public partial class ColorPickerWindow : Window
{
    private Color _selectedColor;
    private bool _isUpdating;

    private static readonly Color[] PresetColors =
    {
        // Grays
        Color.FromRgb(255, 255, 255),
        Color.FromRgb(200, 200, 200),
        Color.FromRgb(140, 140, 140),
        Color.FromRgb(80, 80, 80),

        // Reds & Pinks
        Color.FromRgb(220, 80, 80),
        Color.FromRgb(240, 120, 120),
        Color.FromRgb(220, 140, 160),
        Color.FromRgb(200, 100, 140),

        // Oranges & Yellows
        Color.FromRgb(230, 160, 80),
        Color.FromRgb(240, 200, 100),
        Color.FromRgb(220, 220, 120),
        Color.FromRgb(180, 200, 100),

        // Greens
        Color.FromRgb(100, 200, 100),
        Color.FromRgb(80, 180, 140),
        Color.FromRgb(100, 200, 180),
        Color.FromRgb(140, 220, 200),

        // Blues
        Color.FromRgb(100, 160, 220),
        Color.FromRgb(80, 120, 200),
        Color.FromRgb(120, 140, 220),
        Color.FromRgb(160, 180, 240),

        // Purples
        Color.FromRgb(180, 140, 220),
        Color.FromRgb(200, 120, 200),
        Color.FromRgb(160, 100, 180),
        Color.FromRgb(140, 120, 200),
    };

    public ColorPickerWindow() : this(Colors.LightGray) { }

    public ColorPickerWindow(Color initialColor)
    {
        InitializeComponent();
        _selectedColor = initialColor;
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        // Populate preset buttons
        var panel = this.FindControl<WrapPanel>("ColorPresetsPanel")!;
        foreach (var color in PresetColors)
        {
            var btn = new Button
            {
                Width = 36,
                Height = 36,
                Padding = new Thickness(0),
                CornerRadius = new CornerRadius(6),
                Margin = new Thickness(2),
                Background = new SolidColorBrush(color),
                BorderThickness = new Thickness(2),
                BorderBrush = Brushes.Transparent,
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
                Tag = color
            };
            btn.Click += OnPresetClick;
            panel.Children.Add(btn);
        }

        // Set initial slider values
        _isUpdating = true;
        this.FindControl<Slider>("RedSlider")!.Value = _selectedColor.R;
        this.FindControl<Slider>("GreenSlider")!.Value = _selectedColor.G;
        this.FindControl<Slider>("BlueSlider")!.Value = _selectedColor.B;
        _isUpdating = false;

        UpdatePreview();
    }

    private void OnPresetClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Color color)
        {
            _isUpdating = true;
            _selectedColor = color;
            this.FindControl<Slider>("RedSlider")!.Value = color.R;
            this.FindControl<Slider>("GreenSlider")!.Value = color.G;
            this.FindControl<Slider>("BlueSlider")!.Value = color.B;
            _isUpdating = false;
            UpdatePreview();
        }
    }

    private void OnSliderChanged(object? sender, Avalonia.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (_isUpdating) return;

        var r = (byte)this.FindControl<Slider>("RedSlider")!.Value;
        var g = (byte)this.FindControl<Slider>("GreenSlider")!.Value;
        var b = (byte)this.FindControl<Slider>("BlueSlider")!.Value;

        _selectedColor = Color.FromRgb(r, g, b);
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        var preview = this.FindControl<Border>("PreviewBorder");
        if (preview != null)
            preview.Background = new SolidColorBrush(_selectedColor);

        var redText = this.FindControl<TextBlock>("RedText");
        var greenText = this.FindControl<TextBlock>("GreenText");
        var blueText = this.FindControl<TextBlock>("BlueText");

        if (redText != null) redText.Text = _selectedColor.R.ToString();
        if (greenText != null) greenText.Text = _selectedColor.G.ToString();
        if (blueText != null) blueText.Text = _selectedColor.B.ToString();
    }

    private void OnOkClick(object? sender, RoutedEventArgs e)
    {
        Close(_selectedColor);
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e)
    {
        Close(null);
    }
}
