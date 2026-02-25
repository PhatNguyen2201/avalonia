using OpenTK.Mathematics;

namespace PNMeshView.Models;

public class MeshData
{
    /// <summary>
    /// Interleaved vertex data: [px, py, pz, nx, ny, nz] per vertex
    /// </summary>
    public float[] Vertices { get; set; } = Array.Empty<float>();

    /// <summary>
    /// Triangle indices
    /// </summary>
    public uint[] Indices { get; set; } = Array.Empty<uint>();

    public Vector3 BoundsMin { get; set; }
    public Vector3 BoundsMax { get; set; }

    public Vector3 Center => (BoundsMin + BoundsMax) * 0.5f;
    public float Radius => (BoundsMax - BoundsMin).Length * 0.5f;

    public int VertexCount => Vertices.Length / 6;
    public int TriangleCount => Indices.Length / 3;

    public void ComputeBounds()
    {
        if (Vertices.Length < 6) return;

        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);

        for (int i = 0; i < Vertices.Length; i += 6)
        {
            var p = new Vector3(Vertices[i], Vertices[i + 1], Vertices[i + 2]);
            min = Vector3.ComponentMin(min, p);
            max = Vector3.ComponentMax(max, p);
        }

        BoundsMin = min;
        BoundsMax = max;
    }

    /// <summary>
    /// Compute flat normals for faces that don't have normals
    /// </summary>
    public static MeshData FromPositionsAndIndices(float[] positions, uint[] indices)
    {
        // positions = [x,y,z, x,y,z, ...] (3 floats per vertex)
        // We need to compute normals and create interleaved data
        var vertices = new float[positions.Length * 2]; // 6 floats per vertex instead of 3

        // Copy positions and initialize normals to zero
        int vertexCount = positions.Length / 3;
        for (int i = 0; i < vertexCount; i++)
        {
            vertices[i * 6 + 0] = positions[i * 3 + 0];
            vertices[i * 6 + 1] = positions[i * 3 + 1];
            vertices[i * 6 + 2] = positions[i * 3 + 2];
            // normals start as 0
        }

        // Accumulate face normals
        for (int i = 0; i < indices.Length; i += 3)
        {
            int i0 = (int)indices[i + 0];
            int i1 = (int)indices[i + 1];
            int i2 = (int)indices[i + 2];

            var v0 = new Vector3(positions[i0 * 3], positions[i0 * 3 + 1], positions[i0 * 3 + 2]);
            var v1 = new Vector3(positions[i1 * 3], positions[i1 * 3 + 1], positions[i1 * 3 + 2]);
            var v2 = new Vector3(positions[i2 * 3], positions[i2 * 3 + 1], positions[i2 * 3 + 2]);

            var edge1 = v1 - v0;
            var edge2 = v2 - v0;
            var normal = Vector3.Cross(edge1, edge2);

            // Add to each vertex's normal
            for (int j = 0; j < 3; j++)
            {
                int idx = (int)indices[i + j];
                vertices[idx * 6 + 3] += normal.X;
                vertices[idx * 6 + 4] += normal.Y;
                vertices[idx * 6 + 5] += normal.Z;
            }
        }

        // Normalize normals
        for (int i = 0; i < vertexCount; i++)
        {
            var n = new Vector3(vertices[i * 6 + 3], vertices[i * 6 + 4], vertices[i * 6 + 5]);
            if (n.LengthSquared > 0.0001f)
            {
                n.Normalize();
                vertices[i * 6 + 3] = n.X;
                vertices[i * 6 + 4] = n.Y;
                vertices[i * 6 + 5] = n.Z;
            }
            else
            {
                vertices[i * 6 + 3] = 0;
                vertices[i * 6 + 4] = 1;
                vertices[i * 6 + 5] = 0;
            }
        }

        var mesh = new MeshData { Vertices = vertices, Indices = indices };
        mesh.ComputeBounds();
        return mesh;
    }
}
