using OpenTK.Mathematics;

namespace PNMeshView.Rendering;

/// <summary>
/// Trackball camera with free rotation (left-drag), pan (middle/right-drag), zoom (scroll).
/// Uses quaternion-based rotation for gimbal-lock-free trackball behavior.
/// </summary>
public class Camera
{
    private Quaternion _rotation = Quaternion.Identity;
    private float _distance = 5f;
    private Vector3 _target = Vector3.Zero;

    public float NearPlane { get; set; } = 0.01f;
    public float FarPlane { get; set; } = 1000f;
    public float FovDegrees { get; set; } = 45f;
    public float RotationSpeed { get; set; } = 0.005f;

    public float Distance => _distance;
    public Vector3 Target => _target;

    /// <summary>
    /// Camera position computed from rotation quaternion and distance.
    /// </summary>
    public Vector3 Position
    {
        get
        {
            // Default camera looks down -Z, so we rotate +Z direction by the quaternion
            var offset = Vector3.Transform(new Vector3(0, 0, _distance), _rotation);
            return _target + offset;
        }
    }

    /// <summary>
    /// Up vector derived from the rotation quaternion.
    /// </summary>
    public Vector3 Up => Vector3.Transform(Vector3.UnitY, _rotation);

    public Matrix4 GetViewMatrix()
    {
        return Matrix4.LookAt(Position, _target, Up);
    }

    public Matrix4 GetProjectionMatrix(float aspectRatio)
    {
        return Matrix4.CreatePerspectiveFieldOfView(
            MathHelper.DegreesToRadians(FovDegrees),
            aspectRatio,
            NearPlane,
            FarPlane);
    }

    /// <summary>
    /// Trackball rotation: maps mouse delta to rotation around screen-space axes.
    /// </summary>
    public void Orbit(float deltaX, float deltaY)
    {
        if (MathF.Abs(deltaX) < 0.001f && MathF.Abs(deltaY) < 0.001f)
            return;

        // Get camera-local right and up axes in world space
        var right = Vector3.Transform(Vector3.UnitX, _rotation);
        var up = Vector3.Transform(Vector3.UnitY, _rotation);

        // Create rotation quaternions around the screen axes
        float angleX = -deltaX * RotationSpeed;  // Horizontal mouse → rotate around up axis
        float angleY = -deltaY * RotationSpeed;  // Vertical mouse → rotate around right axis

        var rotX = Quaternion.FromAxisAngle(up, angleX);
        var rotY = Quaternion.FromAxisAngle(right, angleY);

        // Combine: apply horizontal then vertical rotation
        _rotation = rotX * rotY * _rotation;
        _rotation = Quaternion.Normalize(_rotation);
    }

    public void Pan(float deltaX, float deltaY)
    {
        // Compute right and up vectors from current camera orientation
        var right = Vector3.Transform(Vector3.UnitX, _rotation);
        var up = Vector3.Transform(Vector3.UnitY, _rotation);

        float panSpeed = _distance * 0.002f;
        _target -= right * deltaX * panSpeed;
        _target += up * deltaY * panSpeed;
    }

    public void Zoom(float delta)
    {
        _distance *= 1f - delta * 0.001f;
        _distance = MathHelper.Clamp(_distance, 0.01f, 10000f);
    }

    /// <summary>
    /// Fit camera to view a bounding box
    /// </summary>
    public void FitToBounds(Vector3 center, float radius)
    {
        _target = center;
        float fovRad = MathHelper.DegreesToRadians(FovDegrees);
        _distance = radius / MathF.Sin(fovRad / 2f) * 1.2f;
        NearPlane = _distance * 0.001f;
        FarPlane = _distance * 100f;
    }

    public void Reset()
    {
        // Slight angle so the initial view is not looking straight down an axis
        _rotation = Quaternion.FromAxisAngle(Vector3.UnitX, 0.3f);
        _rotation = Quaternion.Normalize(_rotation);
        _distance = 5f;
        _target = Vector3.Zero;
    }
}

