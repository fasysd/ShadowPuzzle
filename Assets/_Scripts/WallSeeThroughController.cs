using UnityEngine;

[ExecuteAlways]
public class WallSeeThroughController : MonoBehaviour
{
    public enum DepthMode
    {
        OrbitTarget,
        FixedDistance
    }

    private static readonly int EnabledId = Shader.PropertyToID("_SeeThroughEnabled");
    private static readonly int MainCamOnlyId = Shader.PropertyToID("_SeeThroughMainCamOnly");
    private static readonly int CamPosId = Shader.PropertyToID("_SeeThroughCamPos");
    private static readonly int CamForwardId = Shader.PropertyToID("_SeeThroughCamForward");
    private static readonly int ScreenCenterId = Shader.PropertyToID("_SeeThroughScreenCenter");
    private static readonly int ParamsId = Shader.PropertyToID("_SeeThroughParams");
    private static readonly int DitherScaleId = Shader.PropertyToID("_SeeThroughDitherScale");

    [Header("Tham chiếu Camera & Target")]
    [SerializeField] private Camera _targetCamera;
    [SerializeField] private CameraController _cameraController;
    [Tooltip("Nếu gán Transform này, khoảng cách cắt sẽ tính theo Transform này thay vì TargetPosition của CameraController.")]
    [SerializeField] private Transform _customTarget;

    [Header("Bật / Tắt & Chế độ")]
    [SerializeField] private bool _enableSeeThrough = true;
    [Tooltip("Chỉ làm mờ trên Game Camera, giữ tường đặc trong Scene View.")]
    [SerializeField] private bool _onlyFadeInGameCamera = true;
    [SerializeField] private DepthMode _depthMode = DepthMode.OrbitTarget;

    [Header("Giới hạn độ sâu (chỉ làm mờ tường phía trước)")]
    [Tooltip("Khoảng lùi về phía camera so với tâm target để các khối puzzle quanh tâm không bị mờ.")]
    [SerializeField, Min(0f)] private float _depthOffset = 3.5f;
    [Tooltip("Độ dày vùng chuyển tiếp theo chiều sâu.")]
    [SerializeField, Min(0.1f)] private float _depthFadeWidth = 1.5f;
    [Tooltip("Khoảng cách tối đa tính từ camera khi dùng chế độ FixedDistance.")]
    [SerializeField, Min(0.1f)] private float _fixedMaxDistance = 20f;

    [Header("Vùng mờ quanh tâm nhìn")]
    [SerializeField] private Vector2 _screenCenter = new Vector2(0.5f, 0.5f);
    [Tooltip("Bán kính vùng mờ hoàn toàn (tính theo chiều cao màn hình).")]
    [SerializeField, Range(0f, 1f)] private float _innerRadius = 0.22f;
    [Tooltip("Độ rộng vùng chuyển tiếp từ trong suốt sang đặc.")]
    [SerializeField, Range(0.01f, 1f)] private float _falloff = 0.25f;
    [Tooltip("Độ đục tối thiểu tại tâm nhìn (0 = trong suốt hoàn toàn).")]
    [SerializeField, Range(0f, 1f)] private float _minOpacity = 0f;
    [Tooltip("Kích thước hạt dither (1 = mịn nhất).")]
    [SerializeField, Range(1f, 8f)] private float _ditherScale = 1f;
    [SerializeField] private float _transitionSpeed = 10f;

    private float _currentWeight;

    private void Reset()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        ResolveReferences();
        _currentWeight = _enableSeeThrough ? 1f : 0f;
        PushShaderGlobals();
    }

    private void OnDisable()
    {
        Shader.SetGlobalFloat(EnabledId, 0f);
    }

    private void LateUpdate()
    {
        if (_targetCamera == null)
        {
            ResolveReferences();
            if (_targetCamera == null) return;
        }

        float targetWeight = _enableSeeThrough ? 1f : 0f;
        if (Application.isPlaying)
            _currentWeight = Mathf.MoveTowards(_currentWeight, targetWeight, _transitionSpeed * Time.deltaTime);
        else
            _currentWeight = targetWeight;

        PushShaderGlobals();
    }

    public void SetEnabled(bool enabled)
    {
        _enableSeeThrough = enabled;
    }

    public void SetRadius(float innerRadius, float falloff)
    {
        _innerRadius = Mathf.Clamp01(innerRadius);
        _falloff = Mathf.Clamp(falloff, 0.01f, 1f);
    }

    public void SetFixedDistance(float distance)
    {
        _fixedMaxDistance = Mathf.Max(0.1f, distance);
    }

    private void ResolveReferences()
    {
        if (_targetCamera == null)
            _targetCamera = GetComponent<Camera>();
        if (_targetCamera == null)
            _targetCamera = Camera.main;

        if (_cameraController == null)
            _cameraController = GetComponent<CameraController>();
    }

    private float ComputeMaxFadeDepth(Vector3 camPos, Vector3 camForward)
    {
        if (_depthMode == DepthMode.FixedDistance)
            return _fixedMaxDistance;

        Vector3 targetPos = _customTarget != null
            ? _customTarget.position
            : (_cameraController != null ? _cameraController.TargetPosition : Vector3.zero);

        return Mathf.Max(0f, Vector3.Dot(targetPos - camPos, camForward) - _depthOffset);
    }

    private void PushShaderGlobals()
    {
        if (_targetCamera == null) return;

        Transform camTransform = _targetCamera.transform;
        Vector3 camPos = camTransform.position;
        Vector3 camForward = camTransform.forward;
        float maxFadeDepth = ComputeMaxFadeDepth(camPos, camForward);
        float outerRadius = _innerRadius + _falloff;

        Shader.SetGlobalFloat(EnabledId, _currentWeight);
        Shader.SetGlobalFloat(MainCamOnlyId, _onlyFadeInGameCamera ? 1f : 0f);
        Shader.SetGlobalVector(CamPosId, camPos);
        Shader.SetGlobalVector(CamForwardId, camForward);
        Shader.SetGlobalVector(ScreenCenterId, new Vector4(_screenCenter.x, _screenCenter.y, 0f, maxFadeDepth));
        Shader.SetGlobalVector(ParamsId, new Vector4(_innerRadius, outerRadius, _depthFadeWidth, _minOpacity));
        Shader.SetGlobalFloat(DitherScaleId, _ditherScale);
    }

    private void OnDrawGizmosSelected()
    {
        Camera cam = _targetCamera != null ? _targetCamera : GetComponent<Camera>();
        if (cam == null) return;

        Transform camTransform = cam.transform;
        Vector3 camPos = camTransform.position;
        Vector3 camForward = camTransform.forward;
        float maxFadeDepth = ComputeMaxFadeDepth(camPos, camForward);
        Vector3 planeCenter = camPos + camForward * maxFadeDepth;

        Gizmos.color = new Color(0f, 1f, 1f, 0.85f);
        Gizmos.DrawLine(camPos, planeCenter);

        float halfHeight = maxFadeDepth * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * Mathf.Clamp01(_innerRadius * 2f);
        float size = Mathf.Max(0.25f, halfHeight);

        Matrix4x4 prevMatrix = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.TRS(planeCenter, camTransform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(size * 2f, size * 2f, 0.02f));
        Gizmos.matrix = prevMatrix;
    }
}
