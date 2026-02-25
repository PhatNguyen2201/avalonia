using Avalonia;
using Avalonia.Input;
using Avalonia.OpenGL;
using Avalonia.OpenGL.Controls;
using Avalonia.Threading;
using PNMeshView.Models;
using OpenTK.Mathematics;

namespace PNMeshView.Rendering;

/// <summary>
/// Custom OpenGL viewport for rendering 3D scene.
/// Subclasses OpenGlControlBase to use Avalonia's managed GL context.
/// </summary>
public class Viewport3DControl : OpenGlControlBase
{
    private GlExtensions _gl = null!;
    private ShaderProgram _shader = null!;
    private Camera _camera = new();

    private readonly Dictionary<int, GlMesh> _meshes = new();
    private readonly Dictionary<int, GlLineMesh> _obbMeshes = new();
    private int _nextMeshId = 1;

    private bool _isInitialized;
    private bool _showObb = true;
    private bool _isWireframe;
    private float _bgR = 0.12f, _bgG = 0.12f, _bgB = 0.14f;
    private Point _lastMousePos;
    private bool _isLeftDragging;
    private bool _isMiddleDragging;
    private bool _isRightDragging;

    public Viewport3DControl()
    {
        // Required for receiving pointer/keyboard events in Avalonia
        Focusable = true;
        ClipToBounds = true;
    }

    // Public API
    public Camera Camera => _camera;

    public bool IsWireframe
    {
        get => _isWireframe;
        set
        {
            _isWireframe = value;
            RequestNextFrameRendering();
        }
    }

    // Scene objects reference (set by MainViewModel)
    public List<SceneObject> SceneObjects { get; set; } = new();

    public bool ShowObb
    {
        get => _showObb;
        set
        {
            _showObb = value;
            RequestNextFrameRendering();
        }
    }

    // Pending mesh uploads (thread-safe queue)
    private readonly Queue<(int id, MeshData mesh)> _pendingUploads = new();
    private readonly Queue<int> _pendingDeletes = new();
    private readonly Queue<(int id, OrientedBoundingBoxResult obb)> _pendingObbUploads = new();
    private readonly Queue<int> _pendingObbDeletes = new();

    public int AddMesh(MeshData mesh)
    {
        int id = _nextMeshId++;
        lock (_pendingUploads)
        {
            _pendingUploads.Enqueue((id, mesh));
        }
        RequestNextFrameRendering();
        return id;
    }

    public void RemoveMesh(int meshId)
    {
        lock (_pendingDeletes)
        {
            _pendingDeletes.Enqueue(meshId);
        }
        RequestNextFrameRendering();
    }

    public int AddObbMesh(OrientedBoundingBoxResult obb)
    {
        int id = _nextMeshId++;
        lock (_pendingObbUploads)
        {
            _pendingObbUploads.Enqueue((id, obb));
        }
        RequestNextFrameRendering();
        return id;
    }

    public void RemoveObbMesh(int meshId)
    {
        lock (_pendingObbDeletes)
        {
            _pendingObbDeletes.Enqueue(meshId);
        }
        RequestNextFrameRendering();
    }

    public void FitCamera()
    {
        if (SceneObjects.Count == 0) return;

        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);

        foreach (var obj in SceneObjects)
        {
            if (!obj.IsVisible) continue;
            min = Vector3.ComponentMin(min, obj.Mesh.BoundsMin);
            max = Vector3.ComponentMax(max, obj.Mesh.BoundsMax);
        }

        if (min.X > max.X) return; // No visible objects

        var center = (min + max) * 0.5f;
        float radius = (max - min).Length * 0.5f;
        _camera.FitToBounds(center, radius);
        RequestNextFrameRendering();
    }

    public void ResetCamera()
    {
        _camera.Reset();
        FitCamera();
    }

    public void Refresh()
    {
        RequestNextFrameRendering();
    }

    public void SetBackgroundLight(bool light)
    {
        if (light)
        {
            _bgR = 0.88f; _bgG = 0.88f; _bgB = 0.90f;
        }
        else
        {
            _bgR = 0.12f; _bgG = 0.12f; _bgB = 0.14f;
        }
        RequestNextFrameRendering();
    }

    // ============ OpenGL lifecycle ============

    protected override void OnOpenGlInit(GlInterface glInterface)
    {
        _gl = new GlExtensions();
        _gl.Initialize(glInterface);

        _shader = new ShaderProgram();
        _shader.Compile(_gl);

        _gl.Enable(GlExtensions.GL_DEPTH_TEST);
        _gl.DepthFunc(GlExtensions.GL_LEQUAL);
        _gl.ClearColor(_bgR, _bgG, _bgB, 1.0f);

        _isInitialized = true;
    }

    protected override void OnOpenGlDeinit(GlInterface gl)
    {
        foreach (var mesh in _meshes.Values)
            mesh.Dispose(_gl);
        _meshes.Clear();

        foreach (var obbMesh in _obbMeshes.Values)
            obbMesh.Dispose(_gl);
        _obbMeshes.Clear();

        _shader.Dispose(_gl);
        _isInitialized = false;
    }

    protected override void OnOpenGlRender(GlInterface gl, int fb)
    {
        if (!_isInitialized) return;

        // Update clear color (may change dynamically with theme)
        _gl.ClearColor(_bgR, _bgG, _bgB, 1.0f);

        // Process pending uploads
        lock (_pendingUploads)
        {
            while (_pendingUploads.Count > 0)
            {
                var (id, meshData) = _pendingUploads.Dequeue();
                var glMesh = GlMesh.Upload(_gl, meshData);
                _meshes[id] = glMesh;
            }
        }

        // Process pending deletes
        lock (_pendingDeletes)
        {
            while (_pendingDeletes.Count > 0)
            {
                int id = _pendingDeletes.Dequeue();
                if (_meshes.TryGetValue(id, out var mesh))
                {
                    mesh.Dispose(_gl);
                    _meshes.Remove(id);
                }
            }
        }

        // Process pending OBB uploads
        lock (_pendingObbUploads)
        {
            while (_pendingObbUploads.Count > 0)
            {
                var (id, obb) = _pendingObbUploads.Dequeue();
                var glLineMesh = GlLineMesh.CreateObbBox(_gl, obb);
                _obbMeshes[id] = glLineMesh;
            }
        }

        // Process pending OBB deletes
        lock (_pendingObbDeletes)
        {
            while (_pendingObbDeletes.Count > 0)
            {
                int id = _pendingObbDeletes.Dequeue();
                if (_obbMeshes.TryGetValue(id, out var obbMesh))
                {
                    obbMesh.Dispose(_gl);
                    _obbMeshes.Remove(id);
                }
            }
        }

        var scaling = this.VisualRoot switch
        {
            Avalonia.Controls.TopLevel topLevel => topLevel.RenderScaling,
            _ => 1.0
        };

        int width = Math.Max(1, (int)(Bounds.Width * scaling));
        int height = Math.Max(1, (int)(Bounds.Height * scaling));

        _gl.Viewport(0, 0, width, height);
        _gl.Clear(GlExtensions.GL_COLOR_BUFFER_BIT | GlExtensions.GL_DEPTH_BUFFER_BIT);

        if (SceneObjects.Count == 0 || _meshes.Count == 0) return;

        float aspect = (float)width / height;
        var view = _camera.GetViewMatrix();
        var projection = _camera.GetProjectionMatrix(aspect);

        _shader.Use(_gl);
        _gl.UniformMatrix4f(_shader.LocView, false, ref view);
        _gl.UniformMatrix4f(_shader.LocProjection, false, ref projection);

        // Set wireframe mode
        if (_isWireframe)
        {
            _gl.PolygonMode(GlExtensions.GL_FRONT_AND_BACK, GlExtensions.GL_LINE);
            _gl.LineWidth(1.5f);
        }
        else
        {
            _gl.PolygonMode(GlExtensions.GL_FRONT_AND_BACK, GlExtensions.GL_FILL);
        }

        // Separate opaque and transparent objects
        var opaqueObjects = new List<SceneObject>();
        var transparentObjects = new List<SceneObject>();

        foreach (var obj in SceneObjects)
        {
            if (!obj.IsVisible || obj.GlMeshId < 0 || !_meshes.ContainsKey(obj.GlMeshId))
                continue;

            if (obj.Opacity < 0.999f)
                transparentObjects.Add(obj);
            else
                opaqueObjects.Add(obj);
        }

        // Render opaque objects first
        _gl.DepthMask(true);
        _gl.Disable(GlExtensions.GL_BLEND);
        foreach (var obj in opaqueObjects)
        {
            RenderObject(obj);
        }

        // Render transparent objects (sorted back-to-front)
        if (transparentObjects.Count > 0)
        {
            _gl.Enable(GlExtensions.GL_BLEND);
            _gl.BlendFunc(GlExtensions.GL_SRC_ALPHA, GlExtensions.GL_ONE_MINUS_SRC_ALPHA);
            _gl.DepthMask(false);

            var camPos = _camera.Position;
            transparentObjects.Sort((a, b) =>
            {
                float distA = (a.Mesh.Center - camPos).LengthSquared;
                float distB = (b.Mesh.Center - camPos).LengthSquared;
                return distB.CompareTo(distA); // Back to front
            });

            foreach (var obj in transparentObjects)
            {
                RenderObject(obj);
            }

            _gl.DepthMask(true);
            _gl.Disable(GlExtensions.GL_BLEND);
        }

        // Reset polygon mode
        if (_isWireframe)
        {
            _gl.PolygonMode(GlExtensions.GL_FRONT_AND_BACK, GlExtensions.GL_FILL);
        }

        // Render OBB wireframe boxes
        if (_showObb)
        {
            _gl.PolygonMode(GlExtensions.GL_FRONT_AND_BACK, GlExtensions.GL_FILL);
            _gl.LineWidth(2.0f);
            _gl.Disable(GlExtensions.GL_BLEND);
            _gl.DepthMask(true);

            foreach (var obj in SceneObjects)
            {
                if (!obj.IsVisible || obj.GlObbMeshId < 0 || !_obbMeshes.ContainsKey(obj.GlObbMeshId))
                    continue;

                var model = obj.ModelMatrix;
                _gl.UniformMatrix4f(_shader.LocModel, false, ref model);
                _gl.Uniform3f(_shader.LocObjectColor, 0.0f, 1.0f, 0.4f); // Green color for OBB
                _gl.Uniform1f(_shader.LocOpacity, 1.0f);
                _gl.Uniform1i(_shader.LocIsWireframe, 1); // Use wireframe path (flat color)

                _obbMeshes[obj.GlObbMeshId].Draw(_gl);
            }

            _gl.LineWidth(1.0f);
        }
    }

    private void RenderObject(SceneObject obj)
    {
        if (!_meshes.TryGetValue(obj.GlMeshId, out var mesh)) return;

        var model = obj.ModelMatrix;
        _gl.UniformMatrix4f(_shader.LocModel, false, ref model);

        float r = obj.ObjectColor.R / 255f;
        float g = obj.ObjectColor.G / 255f;
        float b = obj.ObjectColor.B / 255f;
        _gl.Uniform3f(_shader.LocObjectColor, r, g, b);
        _gl.Uniform1f(_shader.LocOpacity, obj.Opacity);
        _gl.Uniform1i(_shader.LocIsWireframe, _isWireframe ? 1 : 0);

        mesh.Draw(_gl);
    }

    // ============ Mouse interaction ============
    // Left-drag = Orbit (rotate), Right-drag or Middle-drag = Pan, Scroll = Zoom

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var props = e.GetCurrentPoint(this).Properties;
        _lastMousePos = e.GetPosition(this);

        if (props.IsLeftButtonPressed)
        {
            _isLeftDragging = true;
            e.Handled = true;
        }

        if (props.IsMiddleButtonPressed)
        {
            _isMiddleDragging = true;
            e.Handled = true;
        }

        if (props.IsRightButtonPressed)
        {
            _isRightDragging = true;
            e.Handled = true;
        }

        // Capture pointer for drag tracking
        e.Pointer.Capture(this);
        Focus();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);

        var props = e.GetCurrentPoint(this).Properties;

        // Only release the specific button that was released
        if (!props.IsLeftButtonPressed) _isLeftDragging = false;
        if (!props.IsMiddleButtonPressed) _isMiddleDragging = false;
        if (!props.IsRightButtonPressed) _isRightDragging = false;

        if (!_isLeftDragging && !_isMiddleDragging && !_isRightDragging)
        {
            e.Pointer.Capture(null);
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var pos = e.GetPosition(this);
        var delta = pos - _lastMousePos;
        _lastMousePos = pos;

        bool needsRender = false;

        if (_isLeftDragging)
        {
            _camera.Orbit((float)delta.X, (float)delta.Y);
            needsRender = true;
        }

        if (_isMiddleDragging || _isRightDragging)
        {
            _camera.Pan((float)delta.X, (float)delta.Y);
            needsRender = true;
        }

        if (needsRender)
        {
            RequestNextFrameRendering();
            e.Handled = true;
        }
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        _camera.Zoom((float)e.Delta.Y * 120f);
        RequestNextFrameRendering();
        e.Handled = true;
    }
}
