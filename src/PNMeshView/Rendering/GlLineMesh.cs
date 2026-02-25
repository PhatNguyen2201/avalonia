using PNMeshView.Models;

namespace PNMeshView.Rendering;

/// <summary>
/// GPU mesh for rendering wireframe lines (GL_LINES).
/// Uses position-only vertex data (3 floats per vertex) + dummy normals for shader compatibility.
/// </summary>
public class GlLineMesh
{
    public int Vao { get; private set; }
    public int Vbo { get; private set; }
    public int VertexCount { get; private set; }

    /// <summary>
    /// Create an OBB wireframe box from an OrientedBoundingBoxResult.
    /// Generates 12 edges × 2 vertices = 24 vertices for GL_LINES drawing.
    /// </summary>
    public static GlLineMesh CreateObbBox(GlExtensions gl, OrientedBoundingBoxResult obb)
    {
        // Half extents
        double hw = obb.WidthMm / 2.0;
        double hh = obb.HeightMm / 2.0;
        double hd = obb.DepthMm / 2.0;

        // 8 corners in local OBB space
        var localCorners = new double[8][];
        localCorners[0] = new[] { -hw, -hh, -hd };
        localCorners[1] = new[] { +hw, -hh, -hd };
        localCorners[2] = new[] { +hw, +hh, -hd };
        localCorners[3] = new[] { -hw, +hh, -hd };
        localCorners[4] = new[] { -hw, -hh, +hd };
        localCorners[5] = new[] { +hw, -hh, +hd };
        localCorners[6] = new[] { +hw, +hh, +hd };
        localCorners[7] = new[] { -hw, +hh, +hd };

        // Transform corners to world space: world = R * local + center
        // R has eigenvectors as columns: world[row] = sum_col(R[row,col]*local[col]) + center[row]
        var worldCorners = new float[8][];
        for (int i = 0; i < 8; i++)
        {
            double wx = obb.Rotation[0, 0] * localCorners[i][0]
               + obb.Rotation[0, 1] * localCorners[i][1]
               + obb.Rotation[0, 2] * localCorners[i][2]
               + obb.Center[0];
            double wy = obb.Rotation[1, 0] * localCorners[i][0]
               + obb.Rotation[1, 1] * localCorners[i][1]
               + obb.Rotation[1, 2] * localCorners[i][2]
               + obb.Center[1];
            double wz = obb.Rotation[2, 0] * localCorners[i][0]
               + obb.Rotation[2, 1] * localCorners[i][1]
               + obb.Rotation[2, 2] * localCorners[i][2]
               + obb.Center[2];

            worldCorners[i] = new[] { (float)wx, (float)wy, (float)wz };
        }

        // 12 edges of a box
        int[][] edges = new[]
        {
            // bottom face
            new[] { 0, 1 }, new[] { 1, 2 }, new[] { 2, 3 }, new[] { 3, 0 },
            // top face
            new[] { 4, 5 }, new[] { 5, 6 }, new[] { 6, 7 }, new[] { 7, 4 },
            // vertical edges
            new[] { 0, 4 }, new[] { 1, 5 }, new[] { 2, 6 }, new[] { 3, 7 }
        };

        // Build vertex data: 24 vertices × 6 floats (pos + dummy normal for shader compatibility)
        var vertices = new float[24 * 6];
        int vi = 0;
        foreach (var edge in edges)
        {
            var a = worldCorners[edge[0]];
            var b = worldCorners[edge[1]];
            // vertex A
            vertices[vi++] = a[0]; vertices[vi++] = a[1]; vertices[vi++] = a[2];
            vertices[vi++] = 0; vertices[vi++] = 0; vertices[vi++] = 0; // dummy normal
            // vertex B
            vertices[vi++] = b[0]; vertices[vi++] = b[1]; vertices[vi++] = b[2];
            vertices[vi++] = 0; vertices[vi++] = 0; vertices[vi++] = 0; // dummy normal
        }

        // Upload to GPU
        var mesh = new GlLineMesh();
        mesh.VertexCount = 24;

        mesh.Vao = gl.GenVertexArray();
        gl.BindVertexArray(mesh.Vao);

        mesh.Vbo = gl.GenBuffer();
        gl.BindBuffer(GlExtensions.GL_ARRAY_BUFFER, mesh.Vbo);
        gl.BufferData(GlExtensions.GL_ARRAY_BUFFER, vertices, GlExtensions.GL_STATIC_DRAW);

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
