using System.Globalization;
using System.Text;
using PNMeshView.Models;

namespace PNMeshView.Parsers;

public static class StlParser
{
    public static MeshData Parse(string filePath)
    {
        var bytes = File.ReadAllBytes(filePath);

        // Check if ASCII: starts with "solid" and contains "facet"
        bool isAscii = IsAsciiStl(bytes);

        return isAscii ? ParseAscii(filePath) : ParseBinary(bytes);
    }

    private static bool IsAsciiStl(byte[] bytes)
    {
        if (bytes.Length < 84) return true; // Too small for binary

        // Check if starts with "solid"
        var header = Encoding.ASCII.GetString(bytes, 0, Math.Min(80, bytes.Length)).TrimStart();
        if (!header.StartsWith("solid", StringComparison.OrdinalIgnoreCase))
            return false;

        // Additional check: binary STL can also start with "solid"
        // Binary has triangle count at byte 80
        uint triCount = BitConverter.ToUInt32(bytes, 80);
        int expectedSize = 84 + (int)triCount * 50;

        // If file size matches binary format exactly, it's binary
        if (bytes.Length == expectedSize)
            return false;

        // Otherwise check for ASCII keywords
        var text = Encoding.ASCII.GetString(bytes, 0, Math.Min(1000, bytes.Length));
        return text.Contains("facet", StringComparison.OrdinalIgnoreCase);
    }

    private static MeshData ParseAscii(string filePath)
    {
        var positions = new List<float>();
        var indices = new List<uint>();
        uint vertexIndex = 0;

        // For STL each triangle is independent, so we create separate vertices per face
        var vertices = new List<float>(); // interleaved pos+normal

        float nx = 0, ny = 0, nz = 0;

        foreach (var rawLine in File.ReadLines(filePath))
        {
            var line = rawLine.Trim();

            if (line.StartsWith("facet normal", StringComparison.OrdinalIgnoreCase))
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 5)
                {
                    nx = float.Parse(parts[2], CultureInfo.InvariantCulture);
                    ny = float.Parse(parts[3], CultureInfo.InvariantCulture);
                    nz = float.Parse(parts[4], CultureInfo.InvariantCulture);
                }
            }
            else if (line.StartsWith("vertex", StringComparison.OrdinalIgnoreCase))
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 4)
                {
                    float vx = float.Parse(parts[1], CultureInfo.InvariantCulture);
                    float vy = float.Parse(parts[2], CultureInfo.InvariantCulture);
                    float vz = float.Parse(parts[3], CultureInfo.InvariantCulture);

                    vertices.Add(vx); vertices.Add(vy); vertices.Add(vz);
                    vertices.Add(nx); vertices.Add(ny); vertices.Add(nz);

                    indices.Add(vertexIndex++);
                }
            }
        }

        var mesh = new MeshData
        {
            Vertices = vertices.ToArray(),
            Indices = indices.ToArray()
        };
        mesh.ComputeBounds();
        return mesh;
    }

    private static MeshData ParseBinary(byte[] bytes)
    {
        // Skip 80-byte header
        uint triangleCount = BitConverter.ToUInt32(bytes, 80);

        var vertices = new float[triangleCount * 3 * 6]; // 3 verts per tri, 6 floats per vert
        var indices = new uint[triangleCount * 3];

        int offset = 84;
        uint vertexIndex = 0;

        for (uint t = 0; t < triangleCount; t++)
        {
            float nx = BitConverter.ToSingle(bytes, offset); offset += 4;
            float ny = BitConverter.ToSingle(bytes, offset); offset += 4;
            float nz = BitConverter.ToSingle(bytes, offset); offset += 4;

            for (int v = 0; v < 3; v++)
            {
                float vx = BitConverter.ToSingle(bytes, offset); offset += 4;
                float vy = BitConverter.ToSingle(bytes, offset); offset += 4;
                float vz = BitConverter.ToSingle(bytes, offset); offset += 4;

                int idx = (int)vertexIndex * 6;
                vertices[idx + 0] = vx;
                vertices[idx + 1] = vy;
                vertices[idx + 2] = vz;
                vertices[idx + 3] = nx;
                vertices[idx + 4] = ny;
                vertices[idx + 5] = nz;

                indices[vertexIndex] = vertexIndex;
                vertexIndex++;
            }

            offset += 2; // attribute byte count
        }

        var mesh = new MeshData
        {
            Vertices = vertices,
            Indices = indices
        };
        mesh.ComputeBounds();
        return mesh;
    }
}
