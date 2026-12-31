using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using System.Threading;

using System.Threading.Tasks;

#if UNITY_EDITOR
using System.IO;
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

    [Header("Xuất ảnh tham chiếu (Editor PNG)")]
    [Tooltip("Cạnh lớn nhất (pixel) của ảnh PNG xuất ra, tự giữ đúng tỉ lệ Width/Height của Projector.")]
    [Range(64, 2048)]
    [SerializeField] private int exportResolution = 1024;

    private Task<ProjectionSnapshot> _pendingCaptureTask;

    private void HandleProjectorUpdated()
    {
        if (autoCaptureOnProjectorUpdate && Application.isPlaying)
            _ = CaptureDataAsync();
    }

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

    public Task<ProjectionSnapshot> CaptureDataAsync(
    bool alsoSaveToAsset = false,
    CancellationToken cancellationToken = default)
    {
        if (projector == null || targetWall == null)
            return Task.FromResult(_cachedSnapshot);

        var rt = projector.ShadowDepthRT;
        if (rt == null)
            return Task.FromResult(_cachedSnapshot);

        // Ở Edit Mode: đọc đồng bộ và trả về kết quả ngay
        if (!Application.isPlaying)
        {
            CaptureSync(alsoSaveToAsset);
            return Task.FromResult(_cachedSnapshot);
        }

        // Nếu đang có readback chạy sẵn (vd vừa chạy từ HandleProjectorUpdated),
        // trả về chính Task đang chờ đó thay vì return sớm với dữ liệu cũ
        if (_pendingCaptureTask != null && !_pendingCaptureTask.IsCompleted)
            return _pendingCaptureTask;

        var tcs = new TaskCompletionSource<ProjectionSnapshot>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pendingCaptureTask = tcs.Task;

        // Hủy Task nếu caller hủy hoặc GameObject bị Destroy
        CancellationTokenRegistration reg = default;
        if (cancellationToken.CanBeCanceled)
        {
            reg = cancellationToken.Register(() => tcs.TrySetCanceled(cancellationToken));
        }

        int res = rt.width;
        AsyncGPUReadback.Request(rt, 0, TextureFormat.RGBAFloat, req =>
        {
            reg.Dispose();
            _pendingCaptureTask = null;

            if (req.hasError || this == null || projector == null || targetWall == null)
            {
                tcs.TrySetResult(_cachedSnapshot);
                return;
            }

            NativeArray<Color> pixels = req.GetData<Color>();
            BuildSnapshotFromColors(pixels, res, alsoSaveToAsset);
            tcs.TrySetResult(_cachedSnapshot);
        });

        return _pendingCaptureTask;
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

#if UNITY_EDITOR
    /// <summary>
    /// ContextMenu: Xuất ảnh PNG khớp 1:1 hệ tọa độ UV của Projector gồm bóng + source sprite/texture hiện tại.
    /// </summary>
    [ContextMenu("Export Projection PNG (Shadow + Source)")]
    public void ExportProjectionPngContextMenu()
    {
        ExportReferencePng(includeSourceTexture: true);
    }

    /// <summary>
    /// ContextMenu: Xuất ảnh PNG khớp 1:1 hệ tọa độ UV của Projector chỉ gồm vùng bóng trên nền trong suốt.
    /// </summary>
    [ContextMenu("Export Shadow Silhouette PNG (Transparent BG)")]
    public void ExportShadowSilhouettePngContextMenu()
    {
        ExportReferencePng(includeSourceTexture: false);
    }

    private void ExportReferencePng(bool includeSourceTexture)
    {
        if (projector == null || targetWall == null)
        {
            Debug.LogWarning("[ProjectionDataExtractor] Chưa gán Projector hoặc TargetWall!");
            return;
        }

        projector.UpdateShadowMap();
        var shadowRT = projector.ShadowDepthRT;
        if (shadowRT == null)
        {
            Debug.LogWarning("[ProjectionDataExtractor] Không thể cập nhật ShadowDepthRT!");
            return;
        }

        int maxRes = Mathf.Clamp(exportResolution, 64, 2048);
        float projW = Mathf.Max(0.01f, projector.width);
        float projH = Mathf.Max(0.01f, projector.height);

        int outW;
        int outH;
        if (projW >= projH)
        {
            outW = maxRes;
            outH = Mathf.Max(1, Mathf.RoundToInt(maxRes * (projH / projW)));
        }
        else
        {
            outH = maxRes;
            outW = Mathf.Max(1, Mathf.RoundToInt(maxRes * (projW / projH)));
        }

        string title = includeSourceTexture
            ? "Export Projection PNG (Shadow + Source)"
            : "Export Shadow Silhouette PNG";
        string defaultFileName = includeSourceTexture
            ? $"{projector.name}_Projection"
            : $"{projector.name}_Shadow";

        string relativePath = EditorUtility.SaveFilePanelInProject(
            title,
            defaultFileName,
            "png",
            "Chọn nơi lưu ảnh PNG",
            "Assets");

        if (string.IsNullOrEmpty(relativePath)) return;

        // 1. Đọc depth từ ShadowDepthRT ở kích thước outW x outH
        Color[] depthPixels;
        RenderTexture depthRT = RenderTexture.GetTemporary(
            outW, outH, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
        Texture2D tempDepthTex = null;
        RenderTexture prevActive = RenderTexture.active;
        try
        {
            Graphics.Blit(shadowRT, depthRT);
            RenderTexture.active = depthRT;
            tempDepthTex = new Texture2D(outW, outH, TextureFormat.RGBAFloat, false, true);
            tempDepthTex.ReadPixels(new Rect(0, 0, outW, outH), 0, 0);
            tempDepthTex.Apply();
            depthPixels = tempDepthTex.GetPixels();
        }
        finally
        {
            RenderTexture.active = prevActive;
            if (tempDepthTex != null) DestroyImmediate(tempDepthTex);
            RenderTexture.ReleaseTemporary(depthRT);
        }

        // 2. Nếu cần, đọc sourceSprite/sourceTexture theo đúng _SpriteUVRect giống ParallelTextureProjector
        Color[] srcPixels = null;
        if (includeSourceTexture && (projector.sourceSprite != null || projector.sourceTexture != null))
        {
            Texture2D srcTex;
            Vector2 scale;
            Vector2 offset;

            if (projector.sourceSprite != null && projector.sourceSprite.texture != null)
            {
                srcTex = projector.sourceSprite.texture;
                Rect r = projector.sourceSprite.textureRect;
                scale = new Vector2(r.width / srcTex.width, r.height / srcTex.height);
                offset = new Vector2(r.x / srcTex.width, r.y / srcTex.height);
            }
            else
            {
                srcTex = projector.sourceTexture;
                scale = Vector2.one;
                offset = Vector2.zero;
            }

            if (srcTex != null && srcTex.width > 0 && srcTex.height > 0)
            {
                RenderTexture srcRT = RenderTexture.GetTemporary(
                    outW, outH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Texture2D tempSrcTex = null;
                prevActive = RenderTexture.active;
                try
                {
                    Graphics.Blit(srcTex, srcRT, scale, offset);
                    RenderTexture.active = srcRT;
                    tempSrcTex = new Texture2D(outW, outH, TextureFormat.RGBA32, false);
                    tempSrcTex.ReadPixels(new Rect(0, 0, outW, outH), 0, 0);
                    tempSrcTex.Apply();
                    srcPixels = tempSrcTex.GetPixels();
                }
                finally
                {
                    RenderTexture.active = prevActive;
                    if (tempSrcTex != null) DestroyImmediate(tempSrcTex);
                    RenderTexture.ReleaseTemporary(srcRT);
                }
            }
        }

        // 3. Ghép thành ảnh PNG (không dính texture của tường)
        float threshold = ComputeWallDepthThreshold();
        int pixelCount = outW * outH;
        Color[] outPixels = new Color[pixelCount];
        Color projColor = projector.color;

        for (int i = 0; i < pixelCount; i++)
        {
            bool isShadow = depthPixels[i].r < threshold;

            if (!includeSourceTexture)
            {
                outPixels[i] = isShadow
                    ? new Color(0f, 0f, 0f, 1f)
                    : new Color(0f, 0f, 0f, 0f);
            }
            else if (isShadow)
            {
                outPixels[i] = new Color(0f, 0f, 0f, 1f);
            }
            else if (srcPixels != null)
            {
                Color s = srcPixels[i];
                float alpha = s.a * projColor.a;
                outPixels[i] = new Color(
                    s.r * projColor.r * alpha,
                    s.g * projColor.g * alpha,
                    s.b * projColor.b * alpha,
                    1f);
            }
            else
            {
                outPixels[i] = new Color(projColor.r, projColor.g, projColor.b, 1f);
            }
        }

        Texture2D outTex = new Texture2D(outW, outH, TextureFormat.RGBA32, false);
        byte[] pngBytes;
        try
        {
            outTex.SetPixels(outPixels);
            outTex.Apply();
            pngBytes = outTex.EncodeToPNG();
        }
        finally
        {
            DestroyImmediate(outTex);
        }

        string fullPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, relativePath);
        File.WriteAllBytes(fullPath, pngBytes);
        AssetDatabase.Refresh();

        var savedAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(relativePath);
        if (savedAsset != null)
            EditorGUIUtility.PingObject(savedAsset);

        Debug.Log($"[ProjectionDataExtractor] Đã xuất PNG ({outW}x{outH}) tại '{relativePath}'.");
    }
#endif
}