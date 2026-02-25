using System.Globalization;
using System.Text;
using PNMeshView.Models;

namespace PNMeshView.Parsers;

public static class PlyParser
{
    private enum PlyFormat { Ascii, BinaryLittleEndian, BinaryBigEndian }

    private class PlyHeader
    {
        public PlyFormat Format { get; set; } = PlyFormat.Ascii;
        public int VertexCount { get; set; }
        public int FaceCount { get; set; }
        public int HeaderEndOffset { get; set; }
        public List<string> VertexProperties { get; set; } = new();
        public bool HasNormals => VertexProperties.Contains("nx");
    }

    public static MeshData Parse(string filePath)
    {
        var bytes = File.ReadAllBytes(filePath);
        var header = ParseHeader(bytes);

        return header.Format switch
        {
            PlyFormat.Ascii => ParseAscii(filePath, header),
            PlyFormat.BinaryLittleEndian => ParseBinaryLE(bytes, header),
            PlyFormat.BinaryBigEndian => ParseBinaryBE(bytes, header),
            _ => throw new NotSupportedException($"PLY format not supported: {header.Format}")
        };
    }

    private static PlyHeader ParseHeader(byte[] bytes)
    {
        var header = new PlyHeader();
        string currentElement = "";

        // Read header as text line by line
        int offset = 0;
        while (offset < bytes.Length)
        {
            int lineEnd = Array.IndexOf(bytes, (byte)'\n', offset);
            if (lineEnd < 0) break;

            var line = Encoding.ASCII.GetString(bytes, offset, lineEnd - offset).Trim().TrimEnd('\r');
            offset = lineEnd + 1;

            if (line == "end_header")
            {
                header.HeaderEndOffset = offset;
                break;
            }

            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) continue;

            switch (parts[0])
            {
                case "format" when parts.Length >= 2:
                    header.Format = parts[1] switch
                    {
                        "ascii" => PlyFormat.Ascii,
                        "binary_little_endian" => PlyFormat.BinaryLittleEndian,
                        "binary_big_endian" => PlyFormat.BinaryBigEndian,
                        _ => PlyFormat.Ascii
                    };
                    break;

                case "element" when parts.Length >= 3:
                    currentElement = parts[1];
                    if (currentElement == "vertex")
                        header.VertexCount = int.Parse(parts[2]);
                    else if (currentElement == "face")
                        header.FaceCount = int.Parse(parts[2]);
                    break;

                case "property" when currentElement == "vertex" && parts.Length >= 3:
                    header.VertexProperties.Add(parts[^1]); // last token = property name
                    break;
            }
        }

        return header;
    }

    private static MeshData ParseAscii(string filePath, PlyHeader header)
    {
        var lines = File.ReadAllLines(filePath);
        int lineIdx = 0;

        // Skip header
        while (lineIdx < lines.Length && lines[lineIdx].Trim() != "end_header")
            lineIdx++;
        lineIdx++; // skip "end_header"

        int xIdx = header.VertexProperties.IndexOf("x");
        int yIdx = header.VertexProperties.IndexOf("y");
        int zIdx = header.VertexProperties.IndexOf("z");
        int nxIdx = header.VertexProperties.IndexOf("nx");
        int nyIdx = header.VertexProperties.IndexOf("ny");
        int nzIdx = header.VertexProperties.IndexOf("nz");

        var positions = new float[header.VertexCount * 3];
        var normalData = header.HasNormals ? new float[header.VertexCount * 3] : null;

        // Read vertices
        for (int i = 0; i < header.VertexCount && lineIdx < lines.Length; i++, lineIdx++)
        {
            var parts = lines[lineIdx].Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);

            positions[i * 3 + 0] = xIdx >= 0 && xIdx < parts.Length ? float.Parse(parts[xIdx], CultureInfo.InvariantCulture) : 0;
            positions[i * 3 + 1] = yIdx >= 0 && yIdx < parts.Length ? float.Parse(parts[yIdx], CultureInfo.InvariantCulture) : 0;
            positions[i * 3 + 2] = zIdx >= 0 && zIdx < parts.Length ? float.Parse(parts[zIdx], CultureInfo.InvariantCulture) : 0;

            if (normalData != null)
            {
                normalData[i * 3 + 0] = nxIdx >= 0 && nxIdx < parts.Length ? float.Parse(parts[nxIdx], CultureInfo.InvariantCulture) : 0;
                normalData[i * 3 + 1] = nyIdx >= 0 && nyIdx < parts.Length ? float.Parse(parts[nyIdx], CultureInfo.InvariantCulture) : 0;
                normalData[i * 3 + 2] = nzIdx >= 0 && nzIdx < parts.Length ? float.Parse(parts[nzIdx], CultureInfo.InvariantCulture) : 0;
            }
        }

        // Read faces
        var indices = new List<uint>();
        for (int i = 0; i < header.FaceCount && lineIdx < lines.Length; i++, lineIdx++)
        {
            var parts = lines[lineIdx].Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int vertCount = int.Parse(parts[0]);

            // Fan triangulation
            for (int j = 1; j < vertCount - 1; j++)
            {
                indices.Add(uint.Parse(parts[1]));
                indices.Add(uint.Parse(parts[j + 1]));
                indices.Add(uint.Parse(parts[j + 2]));
            }
        }

        if (header.HasNormals && normalData != null)
        {
            // Build interleaved
            var vertices = new float[header.VertexCount * 6];
            for (int i = 0; i < header.VertexCount; i++)
            {
                vertices[i * 6 + 0] = positions[i * 3 + 0];
                vertices[i * 6 + 1] = positions[i * 3 + 1];
                vertices[i * 6 + 2] = positions[i * 3 + 2];
                vertices[i * 6 + 3] = normalData[i * 3 + 0];
                vertices[i * 6 + 4] = normalData[i * 3 + 1];
                vertices[i * 6 + 5] = normalData[i * 3 + 2];
            }

            var mesh = new MeshData { Vertices = vertices, Indices = indices.ToArray() };
            mesh.ComputeBounds();
            return mesh;
        }
        else
        {
            return MeshData.FromPositionsAndIndices(positions, indices.ToArray());
        }
    }

    private static MeshData ParseBinaryLE(byte[] bytes, PlyHeader header)
    {
        return ParseBinaryInternal(bytes, header, false);
    }

    private static MeshData ParseBinaryBE(byte[] bytes, PlyHeader header)
    {
        return ParseBinaryInternal(bytes, header, true);
    }

    private static MeshData ParseBinaryInternal(byte[] bytes, PlyHeader header, bool bigEndian)
    {
        int offset = header.HeaderEndOffset;
        int propCount = header.VertexProperties.Count;
        int xIdx = header.VertexProperties.IndexOf("x");
        int yIdx = header.VertexProperties.IndexOf("y");
        int zIdx = header.VertexProperties.IndexOf("z");
        int nxIdx = header.VertexProperties.IndexOf("nx");
        int nyIdx = header.VertexProperties.IndexOf("ny");
        int nzIdx = header.VertexProperties.IndexOf("nz");

        var positions = new float[header.VertexCount * 3];
        var normalData = header.HasNormals ? new float[header.VertexCount * 3] : null;

        for (int i = 0; i < header.VertexCount; i++)
        {
            var props = new float[propCount];
            for (int p = 0; p < propCount; p++)
            {
                props[p] = ReadFloat(bytes, offset, bigEndian);
                offset += 4;
            }

            positions[i * 3 + 0] = xIdx >= 0 ? props[xIdx] : 0;
            positions[i * 3 + 1] = yIdx >= 0 ? props[yIdx] : 0;
            positions[i * 3 + 2] = zIdx >= 0 ? props[zIdx] : 0;

            if (normalData != null)
            {
                normalData[i * 3 + 0] = nxIdx >= 0 ? props[nxIdx] : 0;
                normalData[i * 3 + 1] = nyIdx >= 0 ? props[nyIdx] : 0;
                normalData[i * 3 + 2] = nzIdx >= 0 ? props[nzIdx] : 0;
            }
        }

        // Read faces
        var indices = new List<uint>();
        for (int i = 0; i < header.FaceCount; i++)
        {
            byte vertCount = bytes[offset++];

            var faceIndices = new uint[vertCount];
            for (int j = 0; j < vertCount; j++)
            {
                faceIndices[j] = ReadUInt32(bytes, offset, bigEndian);
                offset += 4;
            }

            // Fan triangulation
            for (int j = 1; j < vertCount - 1; j++)
            {
                indices.Add(faceIndices[0]);
                indices.Add(faceIndices[j]);
                indices.Add(faceIndices[j + 1]);
            }
        }

        if (header.HasNormals && normalData != null)
        {
            var vertices = new float[header.VertexCount * 6];
            for (int i = 0; i < header.VertexCount; i++)
            {
                vertices[i * 6 + 0] = positions[i * 3 + 0];
                vertices[i * 6 + 1] = positions[i * 3 + 1];
                vertices[i * 6 + 2] = positions[i * 3 + 2];
                vertices[i * 6 + 3] = normalData[i * 3 + 0];
                vertices[i * 6 + 4] = normalData[i * 3 + 1];
                vertices[i * 6 + 5] = normalData[i * 3 + 2];
            }

            var mesh = new MeshData { Vertices = vertices, Indices = indices.ToArray() };
            mesh.ComputeBounds();
            return mesh;
        }
        else
        {
            return MeshData.FromPositionsAndIndices(positions, indices.ToArray());
        }
    }

    private static float ReadFloat(byte[] bytes, int offset, bool bigEndian)
    {
        if (bigEndian)
        {
            var temp = new byte[4];
            Array.Copy(bytes, offset, temp, 0, 4);
            Array.Reverse(temp);
            return BitConverter.ToSingle(temp, 0);
        }
        return BitConverter.ToSingle(bytes, offset);
    }

    private static uint ReadUInt32(byte[] bytes, int offset, bool bigEndian)
    {
        if (bigEndian)
        {
            var temp = new byte[4];
            Array.Copy(bytes, offset, temp, 0, 4);
            Array.Reverse(temp);
            return BitConverter.ToUInt32(temp, 0);
        }
        return BitConverter.ToUInt32(bytes, offset);
    }
}
