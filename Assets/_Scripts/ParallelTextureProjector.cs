using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[ExecuteAlways]
public class ParallelTextureProjector : MonoBehaviour
{
    public static readonly List<ParallelTextureProjector> ActiveProjectors = new();
    private static readonly Dictionary<Camera, ParallelTextureProjector> ShadowCamOwners = new();

    [Header("Vùng chiếu song song (Hình hộp)")]
    public float width = 5f;
    public float height = 5f;
    public float maxDistance = 15f;

    [Header("Nội dung chiếu (Để trống = đơn màu)")]
    public Sprite sourceSprite;
    public Texture2D sourceTexture;
    public Color color = Color.white;
    public float intensity = 1.5f;

    [Header("Chọn lọc Layer")]
    public LayerMask blockerLayers = ~0;
    public LayerMask receiverLayers = ~0;

    [Header("Chất lượng & Cập nhật")]
    public int shadowResolution = 256;
    [Range(0.0005f, 0.05f)] public float depthBias = 0.005f;
    public bool updateEveryFrame = true;

    [SerializeField] private bool _renderShadowOnWall = true;

    public RenderTexture ShadowDepthRT { get; private set; }
    public Material DepthMaterial { get; private set; }
    public Material ProjectionMaterial { get; private set; }

    public event System.Action OnShadowMapUpdated;

    private Camera _shadowCam;

    public static bool TryGetShadowCamOwner(Camera cam, out ParallelTextureProjector owner)
        => ShadowCamOwners.TryGetValue(cam, out owner);

    void OnEnable()
    {
        if (!ActiveProjectors.Contains(this))
            ActiveProjectors.Add(this);
        EnsureResources();
        UpdateShadowMap();
    }

    void OnDisable()
    {
        ActiveProjectors.Remove(this);
        CleanupResources();
    }

    void LateUpdate()
    {
        EnsureResources();
        SyncMaterials();
        if (updateEveryFrame)
            UpdateShadowMap();
    }

    [ContextMenu("Update Shadow Map")]
    /// <summary>Gọi thủ công khi updateEveryFrame = false và vật cản vừa di chuyển.</summary>
    public void UpdateShadowMap()
    {
        if (_shadowCam == null || ShadowDepthRT == null) return;
        SyncCamera();
        SyncMaterials();
        _shadowCam.Render();
        OnShadowMapUpdated?.Invoke();
    }

    public void SetShadowVisible(bool visible)
    {
        if (_renderShadowOnWall == visible) return;
        _renderShadowOnWall = visible;
        SyncMaterials();
    }

    private void EnsureResources()
    {
        int res = Mathf.Clamp(shadowResolution, 32, 2048);
        if (ShadowDepthRT == null || ShadowDepthRT.width != res || ShadowDepthRT.height != res)
        {
            if (ShadowDepthRT != null) ShadowDepthRT.Release();
            var rtFormat = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)
                ? RenderTextureFormat.ARGBHalf
                : RenderTextureFormat.ARGB32;
            ShadowDepthRT = new RenderTexture(res, res, 24, rtFormat)
            {
                name = $"{name}_ShadowDepthRT",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            ShadowDepthRT.Create();
        }

        if (DepthMaterial == null)
        {
            var sh = Shader.Find("Custom/ParallelBlockerDepth");
            if (sh != null) DepthMaterial = new Material(sh);
            else Debug.LogError("ParallelTextureProjector: Missing shader 'Custom/ParallelBlockerDepth'.");
        }

        if (ProjectionMaterial == null)
        {
            var sh = Shader.Find("Custom/ParallelTextureProjection");
            if (sh != null) ProjectionMaterial = new Material(sh);
            else Debug.LogError("ParallelTextureProjector: Missing shader 'Custom/ParallelTextureProjection'.");
        }

        if (_shadowCam == null)
        {
            var camObj = new GameObject("__ParallelShadowCam") { hideFlags = HideFlags.HideAndDontSave };
            camObj.transform.SetParent(transform, false);
            _shadowCam = camObj.AddComponent<Camera>();
            _shadowCam.enabled = false; // Chỉ render khi ta gọi _shadowCam.Render()
            _shadowCam.orthographic = true;
            _shadowCam.clearFlags = CameraClearFlags.SolidColor;
            _shadowCam.backgroundColor = Color.white;
            _shadowCam.allowMSAA = false;
            _shadowCam.allowHDR = false;

            var urpData = _shadowCam.GetUniversalAdditionalCameraData();
            urpData.renderShadows = false;
            urpData.renderPostProcessing = false;

            ShadowCamOwners[_shadowCam] = this;
        }
    }

    private void SyncCamera()
    {
        _shadowCam.orthographicSize = Mathf.Max(0.01f, height * 0.5f);
        _shadowCam.aspect = Mathf.Max(0.01f, width / Mathf.Max(0.01f, height));
        _shadowCam.nearClipPlane = 0.01f;
        _shadowCam.farClipPlane = Mathf.Max(0.05f, maxDistance);
        _shadowCam.cullingMask = blockerLayers;
        _shadowCam.targetTexture = ShadowDepthRT;
    }

    private void SyncMaterials()
    {
        if (DepthMaterial != null)
        {
            DepthMaterial.SetVector("_ProjOrigin", transform.position);
            DepthMaterial.SetVector("_ProjForward", transform.forward);
            DepthMaterial.SetFloat("_ProjMaxDist", maxDistance);
        }

        if (ProjectionMaterial != null)
        {
            Matrix4x4 worldToProj = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one).inverse;
            ProjectionMaterial.SetMatrix("_WorldToProjector", worldToProj);
            ProjectionMaterial.SetVector("_ProjForward", transform.forward);
            ProjectionMaterial.SetVector("_ProjSize", new Vector2(width, height));
            ProjectionMaterial.SetFloat("_ProjMaxDist", maxDistance);
            ProjectionMaterial.SetFloat("_DepthBias", depthBias);
            ProjectionMaterial.SetTexture("_ShadowDepthTex", ShadowDepthRT);
            ProjectionMaterial.SetColor("_Color", color);
            ProjectionMaterial.SetFloat("_Intensity", intensity);
            ProjectionMaterial.SetTexture(
                "_ShadowDepthTex",
                _renderShadowOnWall ? ShadowDepthRT : Texture2D.whiteTexture);

            // Hỗ trợ cả Sprite lẫn Texture2D; nếu trống thì dùng Texture2D.whiteTexture (đơn màu)
            if (sourceSprite != null)
            {
                Texture2D tex = sourceSprite.texture;
                Rect r = sourceSprite.textureRect;
                ProjectionMaterial.SetTexture("_SourceTex", tex);
                ProjectionMaterial.SetVector("_SpriteUVRect", new Vector4(
                    r.width / tex.width, r.height / tex.height,
                    r.x / tex.width, r.y / tex.height));
            }
            else
            {
                ProjectionMaterial.SetTexture("_SourceTex", sourceTexture != null ? sourceTexture : Texture2D.whiteTexture);
                ProjectionMaterial.SetVector("_SpriteUVRect", new Vector4(1f, 1f, 0f, 0f));
            }
        }
    }

    private void CleanupResources()
    {
        if (_shadowCam != null)
        {
            ShadowCamOwners.Remove(_shadowCam);
            if (Application.isPlaying) Destroy(_shadowCam.gameObject);
            else DestroyImmediate(_shadowCam.gameObject);
            _shadowCam = null;
        }
        if (ShadowDepthRT != null) { ShadowDepthRT.Release(); ShadowDepthRT = null; }
        if (DepthMaterial != null) { DestroyImmediate(DepthMaterial); DepthMaterial = null; }
        if (ProjectionMaterial != null) { DestroyImmediate(ProjectionMaterial); ProjectionMaterial = null; }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.color = new Color(color.r, color.g, color.b, 0.8f);
        Gizmos.DrawWireCube(new Vector3(0, 0, maxDistance * 0.5f), new Vector3(width, height, maxDistance));
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(width, height, 0.02f));
    }
}