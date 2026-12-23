using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public enum ProjectionCaptureMode
{
    ShadowArea,
    LitArea
}

/// <summary>Gói dữ liệu runtime gọn nhẹ dùng để trao đổi giữa Extractor và hệ thống bên ngoài.</summary>
[Serializable]
public struct ProjectionSnapshot
{
    public int width;
    public int height;
    public ProjectionCaptureMode captureMode;
    public byte[] packedBits; // Mỗi bit = 1 pixel (1 = có bóng/sáng, 0 = không)

    public bool IsValid => packedBits != null && width > 0 && height > 0;

    public bool GetPixel(int x, int y)
    {
        if (!IsValid) return false;
        x = Mathf.Clamp(x, 0, width - 1);
        y = Mathf.Clamp(y, 0, height - 1);
        int idx = y * width + x;
        return (packedBits[idx >> 3] & (1 << (idx & 7))) != 0;
    }

    public bool SampleUV(float u, float v)
    {
        int x = Mathf.Clamp(Mathf.FloorToInt(u * width), 0, width - 1);
        int y = Mathf.Clamp(Mathf.FloorToInt(v * height), 0, height - 1);
        return GetPixel(x, y);
    }

    public bool SampleUVStrict(float u, float v)
    {
        if (!IsValid || u < 0f || u >= 1f || v < 0f || v >= 1f) return false;
        int x = Mathf.FloorToInt(u * width);
        int y = Mathf.FloorToInt(v * height);
        return GetPixel(x, y);
    }

    public ProjectionSnapshot Clone()
    {
        return new ProjectionSnapshot
        {
            width = width,
            height = height,
            captureMode = captureMode,
            packedBits = packedBits != null ? (byte[])packedBits.Clone() : null
        };
    }
}

[CreateAssetMenu(fileName = "NewProjectionMaskData", menuName = "ShadowPuzzle/Projection Mask Data")]
public class ProjectionMaskData : ScriptableObject
{
    private struct ShapeStats
    {
        public int activeCount;
        public int sampledTotal;
        public Vector2 centroidUV;
        public int minX, maxX, minY, maxY;
    }

    private static ShapeStats AnalyzeShape(ProjectionSnapshot snap, int step)
    {
        ShapeStats stats = new ShapeStats
        {
            minX = snap.width,
            minY = snap.height,
            maxX = -1,
            maxY = -1
        };

        double sumU = 0.0;
        double sumV = 0.0;

        for (int y = 0; y < snap.height; y += step)
        {
            float v = (y + 0.5f) / snap.height;
            for (int x = 0; x < snap.width; x += step)
            {
                stats.sampledTotal++;
                if (!snap.GetPixel(x, y)) continue;

                float u = (x + 0.5f) / snap.width;
                stats.activeCount++;
                sumU += u;
                sumV += v;

                if (x < stats.minX) stats.minX = x;
                if (x > stats.maxX) stats.maxX = x;
                if (y < stats.minY) stats.minY = y;
                if (y > stats.maxY) stats.maxY = y;
            }
        }

        if (stats.activeCount > 0)
            stats.centroidUV = new Vector2((float)(sumU / stats.activeCount), (float)(sumV / stats.activeCount));

        return stats;
    }

    [Header("Thông tin")]
    public string dataName = "New Mask";

    [SerializeField, ReadOnly]
    private string lastModifiedTime = "Chưa có dữ liệu";

    [SerializeField, ReadOnly]
    private ProjectionCaptureMode captureMode;

    [SerializeField, ReadOnly]
    private int width;

    [SerializeField, ReadOnly]
    private int height;

    // Ẩn hoàn toàn dữ liệu thô khỏi Inspector
    [SerializeField, HideInInspector]
    private byte[] packedBits;

    public string LastModifiedTime => lastModifiedTime;
    public bool HasData => packedBits != null && width > 0 && height > 0;

    /// <summary>Ghi dữ liệu từ Snapshot vào ScriptableObject.</summary>
    public void SaveFromSnapshot(ProjectionSnapshot snapshot)
    {
        if (!snapshot.IsValid) return;

        width = snapshot.width;
        height = snapshot.height;
        captureMode = snapshot.captureMode;
        packedBits = (byte[])snapshot.packedBits.Clone();
        lastModifiedTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

#if UNITY_EDITOR
        EditorUtility.SetDirty(this);
#endif
    }

    /// <summary>Xuất dữ liệu của SO ra dạng Snapshot.</summary>
    public ProjectionSnapshot ToSnapshot()
    {
        return new ProjectionSnapshot
        {
            width = width,
            height = height,
            captureMode = captureMode,
            packedBits = packedBits != null ? (byte[])packedBits.Clone() : null
        };
    }


    // ==================== SO KHỚP VỊ TRÍ TUYỆT ĐỐI ====================

    /// <summary>So khớp 2 Snapshot theo đúng vị trí tuyệt đối trên tường (0% -> 100%).</summary>
    public static float CompareSnapshotsAbsolute(ProjectionSnapshot a, ProjectionSnapshot b)
    {
        if (!a.IsValid || !b.IsValid) return 0f;

        int sampleW = Mathf.Min(a.width, b.width);
        int sampleH = Mathf.Min(a.height, b.height);
        int step = sampleW >= 256 ? 2 : 1;
        bool sameSize = (a.width == b.width && a.height == b.height);

        int intersection = 0;
        int union = 0;

        for (int y = 0; y < sampleH; y += step)
        {
            float v = (y + 0.5f) / sampleH;
            for (int x = 0; x < sampleW; x += step)
            {
                bool pa = sameSize ? a.GetPixel(x, y) : a.SampleUV((x + 0.5f) / sampleW, v);
                bool pb = sameSize ? b.GetPixel(x, y) : b.SampleUV((x + 0.5f) / sampleW, v);

                if (pa && pb) intersection++;
                if (pa || pb) union++;
            }
        }

        return union == 0 ? 0f : (intersection / (float)union) * 100f;
    }

    public float CompareAbsoluteMatchPercent(ProjectionSnapshot other)
        => HasData ? CompareSnapshotsAbsolute(ToSnapshot(), other) : 0f;

    public float CompareAbsoluteMatchPercent(ProjectionMaskData other)
        => (HasData && other != null && other.HasData) ? CompareSnapshotsAbsolute(ToSnapshot(), other.ToSnapshot()) : 0f;

    public bool IsAbsoluteMatched(ProjectionSnapshot other, float requiredPercent)
        => CompareAbsoluteMatchPercent(other) >= requiredPercent;

    public bool IsAbsoluteMatched(ProjectionMaskData other, float requiredPercent)
        => CompareAbsoluteMatchPercent(other) >= requiredPercent;

    // ==================== SO KHỚP VỊ TRÍ TƯƠNG ĐỐI ====================

    /// <summary>So khớp 2 Snapshot theo vị trí tương đối (bỏ qua tịnh tiến, vẫn kiểm tra chặt hình dạng + diện tích + góc).</summary>
    public static float CompareSnapshotsRelative(ProjectionSnapshot a, ProjectionSnapshot b)
    {
        if (!a.IsValid || !b.IsValid) return 0f;

        int stepA = a.width >= 256 ? 2 : 1;
        int stepB = b.width >= 256 ? 2 : 1;

        ShapeStats statsA = AnalyzeShape(a, stepA);
        ShapeStats statsB = AnalyzeShape(b, stepB);

        if (statsA.activeCount == 0 || statsB.activeCount == 0) return 0f;

        Vector2 offsetUV = statsB.centroidUV - statsA.centroidUV;

        int intersection = 0;
        for (int y = statsA.minY; y <= statsA.maxY; y += stepA)
        {
            float vB = (y + 0.5f) / a.height + offsetUV.y;
            for (int x = statsA.minX; x <= statsA.maxX; x += stepA)
            {
                if (!a.GetPixel(x, y)) continue;

                float uB = (x + 0.5f) / a.width + offsetUV.x;
                if (b.SampleUVStrict(uB, vB))
                    intersection++;
            }
        }

        float areaA = statsA.activeCount / (float)statsA.sampledTotal;
        float areaB = statsB.activeCount / (float)statsB.sampledTotal;
        float interArea = intersection / (float)statsA.sampledTotal;

        float unionArea = Mathf.Max(interArea, areaA + areaB - interArea);
        return unionArea <= 0f ? 0f : Mathf.Clamp01(interArea / unionArea) * 100f;
    }

    public float CompareRelativeMatchPercent(ProjectionSnapshot other)
        => HasData ? CompareSnapshotsRelative(ToSnapshot(), other) : 0f;

    public float CompareRelativeMatchPercent(ProjectionMaskData other)
        => (HasData && other != null && other.HasData) ? CompareSnapshotsRelative(ToSnapshot(), other.ToSnapshot()) : 0f;

    public bool IsRelativeMatched(ProjectionSnapshot other, float requiredPercent)
        => CompareRelativeMatchPercent(other) >= requiredPercent;

    public bool IsRelativeMatched(ProjectionMaskData other, float requiredPercent)
        => CompareRelativeMatchPercent(other) >= requiredPercent;

    // ==================== HÀM GỌI CHUNG (TÙY CHỌN CHẾ ĐỘ) ====================

    public float CompareMatchPercent(ProjectionSnapshot other, bool relativePosition = true)
        => relativePosition ? CompareRelativeMatchPercent(other) : CompareAbsoluteMatchPercent(other);

    public bool IsMatched(ProjectionSnapshot other, float requiredPercent, bool relativePosition = true)
        => CompareMatchPercent(other, relativePosition) >= requiredPercent;
}