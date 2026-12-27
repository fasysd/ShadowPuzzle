
using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Orbit Target")]
    [SerializeField] private Vector3 targetPosition;

    public Vector3 TargetPosition => targetPosition;

    [SerializeField, Range(0f, -89f)] private float minVerticalAngle = -45f;
    [SerializeField, Range(0f, 89f)] private float maxVerticalAngle = 45f;
    [SerializeField, Min(0)] private float minSize = 10f;
    [SerializeField, Min(1)] private float maxSize = 30f;

    private float _horizontalAngle;
    private float _verticalAngle;
    private float _distance;

    private void Start()
    {
        Vector3 offset = targetPosition - transform.position;

        _distance = offset.magnitude;

        Vector3 direction = offset.normalized;

        _horizontalAngle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        _verticalAngle = Mathf.Asin(direction.y) * Mathf.Rad2Deg;
    }

    /// <summary>
    /// Xoay camera quanh Target và giữ nguyên khoảng cách.
    /// direction: hướng xoay (+1 hoặc -1).
    /// delta: góc xoay tính bằng độ.
    /// </summary>
    public void RotateAroundTarget(Vector2 direction, float delta)
    {
        _horizontalAngle += direction.x * delta;
        _verticalAngle -= direction.y * delta;

        _verticalAngle = Mathf.Clamp(
            _verticalAngle,
            minVerticalAngle,
            maxVerticalAngle
        );

        UpdateCameraTransform();
    }

    public void ScaleCamera(float delta)
    {
        Camera.main.fieldOfView = Mathf.Clamp(Camera.main.fieldOfView + delta, minSize, maxSize);
    }

    private void UpdateCameraTransform()
    {
        Quaternion rotation = Quaternion.Euler(
            _verticalAngle,
            _horizontalAngle,
            0f
        );

        Vector3 offset = rotation * Vector3.forward * _distance;

        transform.position = targetPosition - offset;
        transform.LookAt(targetPosition);
    }
}
