using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class ProjectionDataExtractor : MonoBehaviour
{
    [Header("Liên kết")]
    public ParallelTextureProjector projector;
    public Transform targetWall;

    [Header("Cấu hình trích xuất")]
    public ProjectionCaptureMode captureMode = ProjectionCaptureMode.ShadowArea;
    [Tooltip("Tự động cập nhật dữ liệu nội bộ mỗi khi Projector cập nhật bóng.")]
    public bool autoCaptureOnProjectorUpdate = true;

    [Header("Lưu ra ScriptableObject (Tùy chọn)")]
    [SerializeField] private ProjectionMaskData targetSaveAsset;

    /// <summary>Phát ra mỗi khi dữ liệu nội bộ vừa được phân tích xong.</summary>
    public event Action<ProjectionSnapshot> OnDataCaptured;

    private ProjectionSnapshot _cachedSnapshot;
    private bool _readbackPending;

    void OnEnable()
    {
        if (projector != null)
            projector.OnShadowMapUpdated += HandleProjectorUpdated;
    }

    void OnDisable()
    {
        if (projector != null)
            projector.OnShadowMapUpdated -= HandleProjectorUpdated;
    }

    private void HandleProjectorUpdated()
    {
        if (autoCaptureOnProjectorUpdate && Application.isPlaying)
            CaptureData();
    }

    /// <summary>
    /// Hàm 1: Phân tích ShadowDepthRT hiện tại và lưu dữ liệu vào bộ nhớ nội bộ.
    /// (Nếu chạy ở Play Mode sẽ dùng AsyncGPUReadback để không giật FPS; ở Edit Mode sẽ đọc đồng bộ).
    /// Lưu ý: cần chờ vài frame mới có thể dùng Data
    /// </summary>
    public void CaptureData(bool alsoSaveToAsset = false)
    {
        if (projector == null || targetWall == null) return;
        var rt = projector.ShadowDepthRT;
        if (rt == null) return;

        if (!Application.isPlaying)
        {
            CaptureSync(alsoSaveToAsset);
            return;
        }

        if (_readbackPending) return;
        _readbackPending = true;
        int res = rt.width;

        AsyncGPUReadback.Request(rt, 0, TextureFormat.RGBAFloat, req =>
        {
            _readbackPending = false;
            if (req.hasError || this == null || projector == null || targetWall == null) return;

            NativeArray<Color> pixels = req.GetData<Color>();
            BuildSnapshotFromColors(pixels, res, alsoSaveToAsset);
        });
    }

    /// <summary>
    /// Hàm 2: Trích xuất dữ liệu bóng/ánh sáng đang được lưu nội bộ cho hệ thống bên ngoài sử dụng. Lưu ý: cần chạy CaptureData để lấy Data mới nhất.
    /// </summary>
    public ProjectionSnapshot ExtractData()
    {
        return _cachedSnapshot;
    }

    /// <summary>
    /// ContextMenu: Lấy dữ liệu hiện tại ngay cả khi KHÔNG ở Play Mode và lưu vào SO (nếu đã gán).
    /// </summary>
    [ContextMenu("Capture Current Data (Save To SO)")]
    public void CaptureCurrentDataContextMenu()
    {
        if (projector == null || targetWall == null)
        {
            Debug.LogWarning("[ProjectionDataExtractor] Chưa gán Projector hoặc TargetWall!");
            return;
        }

        // Ép projector render bản đồ bóng mới nhất ngay lập tức
        projector.UpdateShadowMap();
        CaptureSync(alsoSaveToAsset: true);
    }

    private void CaptureSync(bool alsoSaveToAsset)
    {
        var rt = projector.ShadowDepthRT;
        if (rt == null) return;

        int res = rt.width;
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;

        Texture2D tempTex = new Texture2D(res, res, TextureFormat.RGBAFloat, false, true);
        tempTex.ReadPixels(new Rect(0, 0, res, res), 0, 0);
        tempTex.Apply();
        RenderTexture.active = prev;

        Color[] pixels = tempTex.GetPixels();
        DestroyImmediate(tempTex);

        BuildSnapshotFromArray(pixels, res, alsoSaveToAsset);
    }

    private void BuildSnapshotFromColors(NativeArray<Color> pixels, int res, bool alsoSaveToAsset)
    {
        float threshold = ComputeWallDepthThreshold();
        byte[] packed = new byte[(res * res + 7) / 8];

        for (int i = 0; i < pixels.Length; i++)
        {
            bool isShadow = pixels[i].r < threshold;
            bool active = (captureMode == ProjectionCaptureMode.ShadowArea) ? isShadow : !isShadow;
            if (active) packed[i >> 3] |= (byte)(1 << (i & 7));
        }

        ApplySnapshot(res, packed, alsoSaveToAsset);
    }

    private void BuildSnapshotFromArray(Color[] pixels, int res, bool alsoSaveToAsset)
    {
        float threshold = ComputeWallDepthThreshold();
        byte[] packed = new byte[(res * res + 7) / 8];

        for (int i = 0; i < pixels.Length; i++)
        {
            bool isShadow = pixels[i].r < threshold;
            bool active = (captureMode == ProjectionCaptureMode.ShadowArea) ? isShadow : !isShadow;
            if (active) packed[i >> 3] |= (byte)(1 << (i & 7));
        }

        ApplySnapshot(res, packed, alsoSaveToAsset);
    }

    private float ComputeWallDepthThreshold()
    {
        float wallDist = Vector3.Dot(targetWall.position - projector.transform.position, projector.transform.forward);
        float wallDepth01 = Mathf.Clamp01(wallDist / Mathf.Max(projector.maxDistance, 0.0001f));
        return wallDepth01 - projector.depthBias;
    }

    private void ApplySnapshot(int res, byte[] packed, bool alsoSaveToAsset)
    {
        _cachedSnapshot = new ProjectionSnapshot
        {
            width = res,
            height = res,
            captureMode = captureMode,
            packedBits = packed
        };

        if (alsoSaveToAsset && targetSaveAsset != null)
        {
            targetSaveAsset.SaveFromSnapshot(_cachedSnapshot);
#if UNITY_EDITOR
            AssetDatabase.SaveAssets();
#endif
            Debug.Log($"[ProjectionDataExtractor] Đã lưu dữ liệu ({captureMode}, {res}x{res}) vào SO '{targetSaveAsset.dataName}' lúc {targetSaveAsset.LastModifiedTime}.");
        }
        else if (alsoSaveToAsset)
        {
            Debug.Log("[ProjectionDataExtractor] Đã lưu dữ liệu nội bộ (chưa gán Target Save Asset nên không ghi ra SO).");
        }

        OnDataCaptured?.Invoke(_cachedSnapshot);
    }
}