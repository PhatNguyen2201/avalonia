using PNMeshView.Models;
using OpenTK.Mathematics;

namespace PNMeshView.Rendering;

/// <summary>
/// GPU mesh for rendering a grid plane (GL_LINES) to visualize the cross-section cutting plane.
/// Creates an orange grid pattern similar to the reference image.
/// </summary>
public class GlGridMesh
{
    public int Vao { get; private set; }
    public int Vbo { get; private set; }
    public int VertexCount { get; private set; }

    /// <summary>
    /// Create a grid mesh on the cutting plane.
    /// </summary>
    /// <param name="gl">GL extensions</param>
    /// <param name="center">Center point on the plane</param>
    /// <param name="normal">Normal of the plane</param>
    /// <param name="size">Half-size of the grid in world units</param>
    /// <param name="gridCount">Number of grid lines per axis</param>
    public static GlGridMesh Create(GlExtensions gl, Vector3 center, Vector3 normal, float size, int gridCount = 20)
    {
        // Build orthonormal basis on the plane
        var candidate = MathF.Abs(Vector3.Dot(normal, Vector3.UnitY)) < 0.99f
            ? Vector3.UnitY
            : Vector3.UnitX;

        var u = Vector3.Normalize(Vector3.Cross(normal, candidate));
        var v = Vector3.Cross(normal, u);

        // Generate grid lines
        var vertices = new List<float>();
        float step = (2f * size) / gridCount;

        for (int i = 0; i <= gridCount; i++)
        {
            float offset = -size + i * step;

            // Line parallel to U
            var startU = center + v * offset - u * size;
            var endU = center + v * offset + u * size;
            AddVertex(vertices, startU);
            AddVertex(vertices, endU);

            // Line parallel to V
            var startV = center + u * offset - v * size;
            var endV = center + u * offset + v * size;
            AddVertex(vertices, startV);
            AddVertex(vertices, endV);
        }

        // Upload to GPU
        var mesh = new GlGridMesh();
        mesh.VertexCount = vertices.Count / 6;

        var vertArray = vertices.ToArray();

        mesh.Vao = gl.GenVertexArray();
        gl.BindVertexArray(mesh.Vao);

        mesh.Vbo = gl.GenBuffer();
        gl.BindBuffer(GlExtensions.GL_ARRAY_BUFFER, mesh.Vbo);
        gl.BufferData(GlExtensions.GL_ARRAY_BUFFER, vertArray, GlExtensions.GL_STATIC_DRAW);

        int stride = 6 * sizeof(float);

        // Position attribute (location = 0)
        gl.VertexAttribPointer(0, 3, GlExtensions.GL_FLOAT, false, stride, 0);
        gl.EnableVertexAttribArray(0);

        // Normal attribute (location = 1) — dummy, but needed for shader
        gl.VertexAttribPointer(1, 3, GlExtensions.GL_FLOAT, false, stride, 3 * sizeof(float));
        gl.EnableVertexAttribArray(1);

        // Unbind
        gl.BindVertexArray(0);
        gl.BindBuffer(GlExtensions.GL_ARRAY_BUFFER, 0);

        return mesh;
    }

    private static void AddVertex(List<float> vertices, Vector3 pos)
    {
        vertices.Add(pos.X);
        vertices.Add(pos.Y);
        vertices.Add(pos.Z);
        // Dummy normal for shader compatibility
        vertices.Add(0);
        vertices.Add(0);
        vertices.Add(0);
    }

    public void Draw(GlExtensions gl)
    {
        gl.BindVertexArray(Vao);
        gl.DrawArrays(GlExtensions.GL_LINES, 0, VertexCount);
        gl.BindVertexArray(0);
    }

    public void Dispose(GlExtensions gl)
    {
        if (Vbo != 0) { gl.DeleteBuffer(Vbo); Vbo = 0; }
        if (Vao != 0) { gl.DeleteVertexArray(Vao); Vao = 0; }
    }
}
