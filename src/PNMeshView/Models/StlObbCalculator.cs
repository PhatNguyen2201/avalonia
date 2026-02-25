using MathNet.Numerics.LinearAlgebra;

namespace PNMeshView.Models;

public class StlObbCalculator
{
    // Hàm chính: input file path, output kích thước mm
    public OrientedBoundingBoxResult GetBoundingBoxFromFile(string stlPath, double inputUnitScale = 1.0)
    {
        var triangles = ReadStl(stlPath);
        var vertices = GetVerticesNoFilter(triangles);
        // scale to mm if needed (inputUnitScale: multiply to convert to mm)
        for (int i = 0; i < vertices.Count; i++)
            vertices[i] = new double[] { vertices[i][0] * inputUnitScale, vertices[i][1] * inputUnitScale, vertices[i][2] * inputUnitScale };
        return ComputeOrientedBoundingBoxPCA(vertices);
    }

    /// <summary>
    /// Compute OBB from already-loaded MeshData vertices (works for STL, OBJ, PLY).
    /// MeshData.Vertices is interleaved [px,py,pz,nx,ny,nz,...] with stride 6.
    /// </summary>
    public OrientedBoundingBoxResult GetBoundingBoxFromMesh(MeshData mesh, double inputUnitScale = 1.0)
    {
        var vertices = new List<double[]>();
        for (int i = 0; i < mesh.Vertices.Length; i += 6)
        {
            vertices.Add(new double[]
            {
                mesh.Vertices[i + 0] * inputUnitScale,
                mesh.Vertices[i + 1] * inputUnitScale,
                mesh.Vertices[i + 2] * inputUnitScale
            });
        }
        return ComputeOrientedBoundingBoxPCA(vertices);
    }

    // Đọc STL (binary)
    private List<double[][]> ReadStl(string path)
    {
        var tris = new List<double[][]>();
        using (var fs = File.OpenRead(path))
        using (var br = new BinaryReader(fs))
        {
            // try binary: 80-byte header + uint32 count
            if (fs.Length > 84)
            {
                fs.Seek(80, SeekOrigin.Begin);
                uint triCount = br.ReadUInt32();
                long expected = 84 + triCount * 50;
                if (expected == fs.Length)
                {
                    fs.Seek(84, SeekOrigin.Begin);
                    for (uint i = 0; i < triCount; i++)
                    {
                        br.ReadSingle(); br.ReadSingle(); br.ReadSingle(); // normal
                        var v1 = new double[] { br.ReadSingle(), br.ReadSingle(), br.ReadSingle() };
                        var v2 = new double[] { br.ReadSingle(), br.ReadSingle(), br.ReadSingle() };
                        var v3 = new double[] { br.ReadSingle(), br.ReadSingle(), br.ReadSingle() };
                        tris.Add(new[] { v1, v2, v3 });
                        br.ReadUInt16(); // attr
                    }
                    return tris;
                }
            }
        }

        throw new NotSupportedException("Binary STL expected; ASCII parser omitted for brevity.");
    }

    private List<double[]> GetVerticesNoFilter(List<double[][]> triangles)
    {
        var result = new List<double[]>(triangles.Count * 3);

        foreach (var tri in triangles)
            result.AddRange(tri);

        return result;
    }

    // PCA-based OBB (xấp xỉ). Cài NuGet MathNet.Numerics
    internal static OrientedBoundingBoxResult ComputeOrientedBoundingBoxPCA(List<double[]> points)
    {
        int n = points.Count;
        var mat = Matrix<double>.Build;
        var data = mat.Dense(n, 3);
        for (int i = 0; i < n; i++)
            for (int j = 0; j < 3; j++) data[i, j] = points[i][j];

        var mean = data.ColumnSums() / n;
        var meanVector = Vector<double>.Build.DenseOfArray(new double[] { mean[0], mean[1], mean[2] });
        var meanMatrix = Matrix<double>.Build.Dense(n, 3, (i, j) => meanVector[j]);
        var centered = data - meanMatrix;

        var cov = (centered.TransposeThisAndMultiply(centered)) / (n - 1);
        var evd = cov.Evd();
        var eigVecs = evd.EigenVectors; // columns are eigenvectors

        // rotate points into eigen frame
        var R = eigVecs;
        var rotated = centered * R;
        double minX = rotated.Column(0).Minimum(), maxX = rotated.Column(0).Maximum();
        double minY = rotated.Column(1).Minimum(), maxY = rotated.Column(1).Maximum();
        double minZ = rotated.Column(2).Minimum(), maxZ = rotated.Column(2).Maximum();

        var extents = new double[] { maxX - minX, maxY - minY, maxZ - minZ };
        var centerLocal = new double[] { (minX + maxX) / 2, (minY + maxY) / 2, (minZ + maxZ) / 2 };
        var centerWorld = R * Vector<double>.Build.DenseOfArray(centerLocal) + Vector<double>.Build.DenseOfArray(new double[] { mean[0], mean[1], mean[2] });

        return new OrientedBoundingBoxResult
        {
            WidthMm = extents[0],
            HeightMm = extents[1],
            DepthMm = extents[2],
            Center = centerWorld.ToArray(),
            Rotation = R.ToArray()
        };
    }
}
