using System.Globalization;
using PNMeshView.Models;

namespace PNMeshView.Parsers;

public static class ObjParser
{
    public static MeshData Parse(string filePath)
    {
        var positions = new List<float>(); // x,y,z triples
        var normals = new List<float>();   // nx,ny,nz triples
        var faceVertices = new List<(int posIdx, int normIdx)>();
        var faceIndices = new List<uint>();
        bool hasNormals = false;

        foreach (var rawLine in File.ReadLines(filePath))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line[0] == '#') continue;

            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            switch (parts[0])
            {
                case "v" when parts.Length >= 4:
                    positions.Add(float.Parse(parts[1], CultureInfo.InvariantCulture));
                    positions.Add(float.Parse(parts[2], CultureInfo.InvariantCulture));
                    positions.Add(float.Parse(parts[3], CultureInfo.InvariantCulture));
                    break;

                case "vn" when parts.Length >= 4:
                    normals.Add(float.Parse(parts[1], CultureInfo.InvariantCulture));
                    normals.Add(float.Parse(parts[2], CultureInfo.InvariantCulture));
                    normals.Add(float.Parse(parts[3], CultureInfo.InvariantCulture));
                    hasNormals = true;
                    break;

                case "f" when parts.Length >= 4:
                    // Parse face, triangulate via fan method
                    var faceVerts = new List<(int posIdx, int normIdx)>();
                    for (int i = 1; i < parts.Length; i++)
                    {
                        var (posIdx, normIdx) = ParseFaceVertex(parts[i]);
                        faceVerts.Add((posIdx, normIdx));
                    }

                    // Fan triangulation
                    for (int i = 1; i < faceVerts.Count - 1; i++)
                    {
                        uint baseIdx = (uint)faceVertices.Count;
                        faceVertices.Add(faceVerts[0]);
                        faceVertices.Add(faceVerts[i]);
                        faceVertices.Add(faceVerts[i + 1]);
                        faceIndices.Add(baseIdx);
                        faceIndices.Add(baseIdx + 1);
                        faceIndices.Add(baseIdx + 2);
                    }
                    break;
            }
        }

        // Build interleaved vertex array
        if (hasNormals && normals.Count > 0)
        {
            var vertices = new float[faceVertices.Count * 6];
            for (int i = 0; i < faceVertices.Count; i++)
            {
                var (posIdx, normIdx) = faceVertices[i];
                int pi = posIdx * 3;
                vertices[i * 6 + 0] = positions[pi + 0];
                vertices[i * 6 + 1] = positions[pi + 1];
                vertices[i * 6 + 2] = positions[pi + 2];

                if (normIdx >= 0 && normIdx * 3 + 2 < normals.Count)
                {
                    int ni = normIdx * 3;
                    vertices[i * 6 + 3] = normals[ni + 0];
                    vertices[i * 6 + 4] = normals[ni + 1];
                    vertices[i * 6 + 5] = normals[ni + 2];
                }
            }

            var mesh = new MeshData
            {
                Vertices = vertices,
                Indices = faceIndices.ToArray()
            };
            mesh.ComputeBounds();
            return mesh;
        }
        else
        {
            // No normals - build from positions and compute normals
            var posArray = new float[faceVertices.Count * 3];
            for (int i = 0; i < faceVertices.Count; i++)
            {
                var (posIdx, _) = faceVertices[i];
                int pi = posIdx * 3;
                posArray[i * 3 + 0] = positions[pi + 0];
                posArray[i * 3 + 1] = positions[pi + 1];
                posArray[i * 3 + 2] = positions[pi + 2];
            }

            return MeshData.FromPositionsAndIndices(posArray, faceIndices.ToArray());
        }
    }

    private static (int posIdx, int normIdx) ParseFaceVertex(string s)
    {
        // Formats: v, v/vt, v/vt/vn, v//vn
        var parts = s.Split('/');
        int posIdx = int.Parse(parts[0]) - 1; // OBJ is 1-indexed
        int normIdx = -1;

        if (parts.Length >= 3 && parts[2].Length > 0)
        {
            normIdx = int.Parse(parts[2]) - 1;
        }

        return (posIdx, normIdx);
    }
}
