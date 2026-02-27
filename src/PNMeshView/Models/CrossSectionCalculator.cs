using OpenTK.Mathematics;

namespace PNMeshView.Models;

/// <summary>
/// Computes the cross-section contour by intersecting a mesh with a plane.
/// For each triangle, determines if the plane cuts through it, and if so,
/// computes the intersection segment and projects it to 2D.
/// </summary>
public static class CrossSectionCalculator
{
    /// <summary>
    /// Compute the cross-section of a mesh with a given clip plane.
    /// The clip plane is (nx, ny, nz, d) where nx*x + ny*y + nz*z + d = 0.
    /// </summary>
    public static CrossSectionResult Compute(MeshData mesh, Vector4 clipPlane)
    {
        var normal = new Vector3(clipPlane.X, clipPlane.Y, clipPlane.Z);
        float d = clipPlane.W;
        float normalLen = normal.Length;
        if (normalLen < 1e-8f)
            return new CrossSectionResult { ClipPlane = clipPlane };

        normal /= normalLen;
        d /= normalLen;

        // Build 2D coordinate system on the plane
        // Find a point on the plane: p such that dot(normal, p) + d = 0
        Vector3 planeOrigin = -normal * d;

        // Choose U and V axes on the plane
        var (planeU, planeV) = BuildPlaneAxes(normal);

        var segments3D = new List<(Vector3 A, Vector3 B)>();

        // Extract vertices from interleaved data (6 floats per vertex: px,py,pz,nx,ny,nz)
        int vertexCount = mesh.Vertices.Length / 6;

        // For each triangle, check intersection with the plane
        for (int i = 0; i < mesh.Indices.Length; i += 3)
        {
            int i0 = (int)mesh.Indices[i];
            int i1 = (int)mesh.Indices[i + 1];
            int i2 = (int)mesh.Indices[i + 2];

            var v0 = new Vector3(mesh.Vertices[i0 * 6], mesh.Vertices[i0 * 6 + 1], mesh.Vertices[i0 * 6 + 2]);
            var v1 = new Vector3(mesh.Vertices[i1 * 6], mesh.Vertices[i1 * 6 + 1], mesh.Vertices[i1 * 6 + 2]);
            var v2 = new Vector3(mesh.Vertices[i2 * 6], mesh.Vertices[i2 * 6 + 1], mesh.Vertices[i2 * 6 + 2]);

            // Signed distances from the plane
            float d0 = Vector3.Dot(normal, v0) + d;
            float d1 = Vector3.Dot(normal, v1) + d;
            float d2 = Vector3.Dot(normal, v2) + d;

            var intersections = new List<Vector3>();

            // Check each edge for plane intersection
            CheckEdge(v0, v1, d0, d1, intersections);
            CheckEdge(v1, v2, d1, d2, intersections);
            CheckEdge(v2, v0, d2, d0, intersections);

            if (intersections.Count >= 2)
            {
                segments3D.Add((intersections[0], intersections[1]));
            }
        }

        // Project 3D segments to 2D
        var segments2D = new List<(Vector2 A, Vector2 B)>();
        var boundsMin = new Vector2(float.MaxValue);
        var boundsMax = new Vector2(float.MinValue);

        foreach (var (a3d, b3d) in segments3D)
        {
            var a2d = ProjectToPlane(a3d, planeOrigin, planeU, planeV);
            var b2d = ProjectToPlane(b3d, planeOrigin, planeU, planeV);
            segments2D.Add((a2d, b2d));

            boundsMin = Vector2.ComponentMin(boundsMin, Vector2.ComponentMin(a2d, b2d));
            boundsMax = Vector2.ComponentMax(boundsMax, Vector2.ComponentMax(a2d, b2d));
        }

        return new CrossSectionResult
        {
            Segments = segments2D,
            ClipPlane = clipPlane,
            PlaneOrigin = planeOrigin,
            PlaneNormal = normal,
            PlaneU = planeU,
            PlaneV = planeV,
            BoundsMin = segments2D.Count > 0 ? boundsMin : Vector2.Zero,
            BoundsMax = segments2D.Count > 0 ? boundsMax : Vector2.One,
        };
    }

    /// <summary>
    /// Check if a plane intersects an edge and add the intersection point.
    /// </summary>
    private static void CheckEdge(Vector3 va, Vector3 vb, float da, float db, List<Vector3> intersections)
    {
        // If both on same side, no intersection
        if ((da > 0 && db > 0) || (da < 0 && db < 0))
            return;

        // If one is exactly on the plane
        if (MathF.Abs(da) < 1e-8f)
        {
            intersections.Add(va);
            return;
        }
        if (MathF.Abs(db) < 1e-8f)
        {
            intersections.Add(vb);
            return;
        }

        // Compute interpolation parameter
        float t = da / (da - db);
        var intersection = va + t * (vb - va);
        intersections.Add(intersection);
    }

    /// <summary>
    /// Project a 3D point onto the 2D coordinate system of the plane.
    /// </summary>
    private static Vector2 ProjectToPlane(Vector3 point, Vector3 origin, Vector3 u, Vector3 v)
    {
        var offset = point - origin;
        return new Vector2(Vector3.Dot(offset, u), Vector3.Dot(offset, v));
    }

    /// <summary>
    /// Build orthonormal U, V axes on a plane given its normal.
    /// </summary>
    private static (Vector3 U, Vector3 V) BuildPlaneAxes(Vector3 normal)
    {
        // Choose a vector not parallel to normal
        var candidate = MathF.Abs(Vector3.Dot(normal, Vector3.UnitY)) < 0.99f
            ? Vector3.UnitY
            : Vector3.UnitX;

        var u = Vector3.Normalize(Vector3.Cross(normal, candidate));
        var v = Vector3.Cross(normal, u);
        return (u, v);
    }
}
