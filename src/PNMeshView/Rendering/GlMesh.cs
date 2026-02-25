using PNMeshView.Models;

namespace PNMeshView.Rendering;

/// <summary>
/// Manages GPU buffers (VAO, VBO, EBO) for a mesh.
/// </summary>
public class GlMesh
{
    public int Vao { get; private set; }
    public int Vbo { get; private set; }
    public int Ebo { get; private set; }
    public int IndexCount { get; private set; }

    public static GlMesh Upload(GlExtensions gl, MeshData mesh)
    {
        var glMesh = new GlMesh();
        glMesh.IndexCount = mesh.Indices.Length;

        // Create VAO
        glMesh.Vao = gl.GenVertexArray();
        gl.BindVertexArray(glMesh.Vao);

        // Create VBO
        glMesh.Vbo = gl.GenBuffer();
        gl.BindBuffer(GlExtensions.GL_ARRAY_BUFFER, glMesh.Vbo);
        gl.BufferData(GlExtensions.GL_ARRAY_BUFFER, mesh.Vertices, GlExtensions.GL_STATIC_DRAW);

        // Create EBO
        glMesh.Ebo = gl.GenBuffer();
        gl.BindBuffer(GlExtensions.GL_ELEMENT_ARRAY_BUFFER, glMesh.Ebo);
        gl.BufferData(GlExtensions.GL_ELEMENT_ARRAY_BUFFER, mesh.Indices, GlExtensions.GL_STATIC_DRAW);

        int stride = 6 * sizeof(float); // pos(3) + normal(3)

        // Position attribute (location = 0)
        gl.VertexAttribPointer(0, 3, GlExtensions.GL_FLOAT, false, stride, 0);
        gl.EnableVertexAttribArray(0);

        // Normal attribute (location = 1)
        gl.VertexAttribPointer(1, 3, GlExtensions.GL_FLOAT, false, stride, 3 * sizeof(float));
        gl.EnableVertexAttribArray(1);

        // Unbind
        gl.BindVertexArray(0);
        gl.BindBuffer(GlExtensions.GL_ARRAY_BUFFER, 0);

        return glMesh;
    }

    public void Draw(GlExtensions gl)
    {
        gl.BindVertexArray(Vao);
        gl.DrawElements(GlExtensions.GL_TRIANGLES, IndexCount, GlExtensions.GL_UNSIGNED_INT);
        gl.BindVertexArray(0);
    }

    public void Dispose(GlExtensions gl)
    {
        if (Ebo != 0) { gl.DeleteBuffer(Ebo); Ebo = 0; }
        if (Vbo != 0) { gl.DeleteBuffer(Vbo); Vbo = 0; }
        if (Vao != 0) { gl.DeleteVertexArray(Vao); Vao = 0; }
    }
}
