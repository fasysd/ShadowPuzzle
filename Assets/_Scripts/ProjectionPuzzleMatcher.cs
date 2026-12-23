using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public class ProjectionPuzzleMatcher : MonoBehaviour
{
    public enum MatchMode { ShadowArea, LitArea }

    [Header("Liên kết")]
    public ParallelTextureProjector projector;
    public Transform targetWall; // Mặt phẳng tường nhận sáng

    [Header("Cấu hình so khớp Puzzle")]
    public MatchMode matchMode = MatchMode.ShadowArea;
    [Tooltip("Ảnh mẫu đen-trắng (Trắng = vùng mục tiêu). Nhớ bật Read/Write trong Import Settings!")]
    public Texture2D targetMask;
    [Range(0.5f, 0.99f)] public float winThreshold = 0.85f;
    public float checkInterval = 0.15f; // Kiểm tra ~6-7 lần/giây cho nhẹ CPU

    public float CurrentMatchScore { get; private set; }
    public bool IsMatched => CurrentMatchScore >= winThreshold;

    public event Action<float> OnMatchUpdated;

    private float _timer;
    private bool _readbackPending;
    private float[] _lastDepthData;
    private int _lastRes;

    void Update()
    {
        if (projector == null || targetWall == null || targetMask == null) return;

        _timer += Time.deltaTime;
        if (_timer >= checkInterval && !_readbackPending)
        {
            _timer = 0f;
            RequestEvaluation();
        }
    }

    /// <summary>Yêu cầu đọc dữ liệu từ GPU (bất đồng bộ, không gây giật FPS).</summary>
    public void RequestEvaluation()
    {
        var rt = projector.ShadowDepthRT;
        if (rt == null || _readbackPending) return;

        _readbackPending = true;
        int res = rt.width;

        AsyncGPUReadback.Request(rt, 0, TextureFormat.RFloat, req =>
        {
            _readbackPending = false;
            if (req.hasError || this == null || targetMask == null) return;

            NativeArray<float> depths = req.GetData<float>();
            if (_lastDepthData == null || _lastDepthData.Length != depths.Length)
                _lastDepthData = new float[depths.Length];

            depths.CopyTo(_lastDepthData);
            _lastRes = res;

            CurrentMatchScore = ComputeIoU(_lastDepthData, res);
            OnMatchUpdated?.Invoke(CurrentMatchScore);
        });
    }

    private float ComputeIoU(float[] depths, int res)
    {
        // Tính độ sâu chuẩn hóa [0..1] từ nguồn sáng tới mặt phẳng tường
        float wallDist = Vector3.Dot(targetWall.position - projector.transform.position, projector.transform.forward);
        float wallDepth01 = Mathf.Clamp01(wallDist / Mathf.Max(projector.maxDistance, 0.0001f));
        float thresholdDepth = wallDepth01 - projector.depthBias;

        int intersection = 0;
        int union = 0;

        // Duyệt mẫu với bước nhảy (nếu res lớn có thể tăng step = 2 cho nhanh hơn)
        int step = res >= 256 ? 2 : 1;

        for (int y = 0; y < res; y += step)
        {
            float v = (y + 0.5f) / res;
            for (int x = 0; x < res; x += step)
            {
                float u = (x + 0.5f) / res;
                float blockerDepth = depths[y * res + x];

                bool isShadow = blockerDepth < thresholdDepth;
                bool actualActive = (matchMode == MatchMode.ShadowArea) ? isShadow : !isShadow;
                bool targetActive = targetMask.GetPixelBilinear(u, v).grayscale > 0.5f;

                if (actualActive && targetActive) intersection++;
                if (actualActive || targetActive) union++;
            }
        }

        return union == 0 ? 0f : (float)intersection / union;
    }

    /// <summary>Truy vấn nhanh 1 điểm bất kỳ trên tường đang sáng hay bị che bóng.</summary>
    public bool IsPointLit(Vector3 worldPos)
    {
        if (_lastDepthData == null || _lastRes == 0 || projector == null) return false;

        Matrix4x4 worldToProj = Matrix4x4.TRS(projector.transform.position, projector.transform.rotation, Vector3.one).inverse;
        Vector3 localP = worldToProj.MultiplyPoint3x4(worldPos);

        float u = localP.x / projector.width + 0.5f;
        float v = localP.y / projector.height + 0.5f;
        float depth01 = localP.z / Mathf.Max(projector.maxDistance, 0.0001f);

        if (u < 0 || u > 1 || v < 0 || v > 1 || depth01 < 0 || depth01 > 1) return false;

        int px = Mathf.Clamp(Mathf.FloorToInt(u * _lastRes), 0, _lastRes - 1);
        int py = Mathf.Clamp(Mathf.FloorToInt(v * _lastRes), 0, _lastRes - 1);
        float blockerDepth = _lastDepthData[py * _lastRes + px];

        return (depth01 - projector.depthBias) <= blockerDepth;
    }
}