using Avalonia.Media;
using OpenTK.Mathematics;

namespace PNMeshView.Models;

public class SceneObject
{
    public string Name { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public MeshData Mesh { get; set; } = new();
    public Color ObjectColor { get; set; } = Colors.LightGray;
    public float Opacity { get; set; } = 1.0f;
    public bool IsVisible { get; set; } = true;
    public Matrix4 ModelMatrix { get; set; } = Matrix4.Identity;

    /// <summary>
    /// GPU mesh handle, set by the renderer
    /// </summary>
    public int GlMeshId { get; set; } = -1;

    /// <summary>
    /// Oriented Bounding Box result (computed after loading)
    /// </summary>
    public OrientedBoundingBoxResult? Obb { get; set; }

    /// <summary>
    /// GPU mesh handle for OBB wireframe, set by the renderer
    /// </summary>
    public int GlObbMeshId { get; set; } = -1;
}
