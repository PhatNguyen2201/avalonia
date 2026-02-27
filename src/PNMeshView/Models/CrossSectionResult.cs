using OpenTK.Mathematics;

namespace PNMeshView.Models;

/// <summary>
/// Result of computing a cross-section: 2D line segments representing the contour.
/// </summary>
public class CrossSectionResult
{
    /// <summary>
    /// 2D line segments of the cross-section contour (projected onto the plane).
    /// </summary>
    public List<(Vector2 A, Vector2 B)> Segments { get; set; } = new();

    /// <summary>
    /// The clip plane in world space (ax + by + cz + d = 0 stored as (a,b,c,d)).
    /// </summary>
    public Vector4 ClipPlane { get; set; }

    /// <summary>
    /// Origin point on the plane (used for 2D projection).
    /// </summary>
    public Vector3 PlaneOrigin { get; set; }

    /// <summary>
    /// Normal of the cutting plane.
    /// </summary>
    public Vector3 PlaneNormal { get; set; }

    /// <summary>
    /// U-axis for 2D projection on the plane.
    /// </summary>
    public Vector3 PlaneU { get; set; }

    /// <summary>
    /// V-axis for 2D projection on the plane.
    /// </summary>
    public Vector3 PlaneV { get; set; }

    /// <summary>
    /// 2D bounding box min (for fitting the view).
    /// </summary>
    public Vector2 BoundsMin { get; set; }

    /// <summary>
    /// 2D bounding box max (for fitting the view).
    /// </summary>
    public Vector2 BoundsMax { get; set; }
}
