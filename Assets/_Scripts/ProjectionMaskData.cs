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

    /// <summary>So khớp với dữ liệu runtime (trả về % từ 0 đến 100 theo IoU).</summary>
    public float CompareMatchPercent(ProjectionSnapshot other)
    {
        if (!HasData || !other.IsValid) return 0f;

        ProjectionSnapshot self = ToSnapshot();
        int sampleW = Mathf.Min(self.width, other.width);
        int sampleH = Mathf.Min(self.height, other.height);
        int step = sampleW >= 256 ? 2 : 1;

        int intersection = 0;
        int union = 0;

        bool sameSize = (self.width == other.width && self.height == other.height);

        for (int y = 0; y < sampleH; y += step)
        {
            float v = (y + 0.5f) / sampleH;
            for (int x = 0; x < sampleW; x += step)
            {
                bool a = sameSize ? self.GetPixel(x, y) : self.SampleUV((x + 0.5f) / sampleW, v);
                bool b = sameSize ? other.GetPixel(x, y) : other.SampleUV((x + 0.5f) / sampleW, v);

                if (a && b) intersection++;
                if (a || b) union++;
            }
        }

        return union == 0 ? 0f : (intersection / (float)union) * 100f;
    }

    /// <summary>So khớp với một SO dữ liệu khác (trả về % từ 0 đến 100).</summary>
    public float CompareMatchPercent(ProjectionMaskData other)
    {
        return other == null ? 0f : CompareMatchPercent(other.ToSnapshot());
    }

    /// <summary>Kiểm tra có đạt ngưỡng độ chính xác theo % yêu cầu không (VD: 85f = 85%).</summary>
    public bool IsMatched(ProjectionSnapshot other, float requiredPercent)
        => CompareMatchPercent(other) >= requiredPercent;

    public bool IsMatched(ProjectionMaskData other, float requiredPercent)
        => CompareMatchPercent(other) >= requiredPercent;
}