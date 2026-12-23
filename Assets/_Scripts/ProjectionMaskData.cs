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

/// <summary>Gói dữ liệu bitmap nhị phân (1 bit/pixel) dùng để trao đổi giữa Extractor và bên ngoài.</summary>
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
        if (!IsValid || x < 0 || x >= width || y < 0 || y >= height) return false;
        int idx = y * width + x;
        return (packedBits[idx >> 3] & (1 << (idx & 7))) != 0;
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
    public int Width => width;
    public int Height => height;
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

    /// <summary>So từng bit tại cùng index (x, y) bằng && và || (yêu cầu cùng kích thước bitmap).</summary>
    public static float CompareSnapshotsAbsolute(ProjectionSnapshot a, ProjectionSnapshot b)
    {
        if (!a.IsValid || !b.IsValid) return 0f;
        if (a.width != b.width || a.height != b.height)
        {
            Debug.LogWarning($"[ProjectionMaskData] Khác kích thước bitmap: ({a.width}x{a.height}) vs ({b.width}x{b.height}).");
            return 0f;
        }

        int intersection = 0;
        int union = 0;

        for (int y = 0; y < a.height; y++)
        {
            for (int x = 0; x < a.width; x++)
            {
                bool pa = a.GetPixel(x, y);
                bool pb = b.GetPixel(x, y);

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

    /// <summary>Căn tâm theo pixel nguyên (offsetX, offsetY) rồi so từng bit (x, y) bằng && và ||.</summary>
    public static float CompareSnapshotsRelative(ProjectionSnapshot a, ProjectionSnapshot b)
    {
        if (!a.IsValid || !b.IsValid) return 0f;
        if (a.width != b.width || a.height != b.height)
        {
            Debug.LogWarning($"[ProjectionMaskData] Khác kích thước bitmap: ({a.width}x{a.height}) vs ({b.width}x{b.height}).");
            return 0f;
        }

        int areaA = GetCenterAndArea(a, out int cxA, out int cyA);
        int areaB = GetCenterAndArea(b, out int cxB, out int cyB);

        if (areaA == 0 || areaB == 0) return 0f;

        int offsetX = cxB - cxA;
        int offsetY = cyB - cyA;

        int intersection = 0;
        for (int y = 0; y < a.height; y++)
        {
            for (int x = 0; x < a.width; x++)
            {
                bool pa = a.GetPixel(x, y);
                bool pb = b.GetPixel(x + offsetX, y + offsetY);

                if (pa && pb) intersection++;
            }
        }

        int union = areaA + areaB - intersection;
        return union == 0 ? 0f : (intersection / (float)union) * 100f;
    }

    private static int GetCenterAndArea(ProjectionSnapshot snap, out int centerX, out int centerY)
    {
        long sumX = 0;
        long sumY = 0;
        int count = 0;

        for (int y = 0; y < snap.height; y++)
        {
            for (int x = 0; x < snap.width; x++)
            {
                if (!snap.GetPixel(x, y)) continue;
                sumX += x;
                sumY += y;
                count++;
            }
        }

        if (count == 0)
        {
            centerX = 0;
            centerY = 0;
            return 0;
        }

        centerX = Mathf.RoundToInt(sumX / (float)count);
        centerY = Mathf.RoundToInt(sumY / (float)count);
        return count;
    }

    public float CompareRelativeMatchPercent(ProjectionSnapshot other)
        => HasData ? CompareSnapshotsRelative(ToSnapshot(), other) : 0f;

    public float CompareRelativeMatchPercent(ProjectionMaskData other)
        => (HasData && other != null && other.HasData) ? CompareSnapshotsRelative(ToSnapshot(), other.ToSnapshot()) : 0f;

    public bool IsRelativeMatched(ProjectionSnapshot other, float requiredPercent)
        => CompareRelativeMatchPercent(other) >= requiredPercent;

    public bool IsRelativeMatched(ProjectionMaskData other, float requiredPercent)
        => CompareRelativeMatchPercent(other) >= requiredPercent;

    // ==================== HÀM GỌI CHUNG ====================

    public float CompareMatchPercent(ProjectionSnapshot other, bool relativePosition = true)
        => relativePosition ? CompareRelativeMatchPercent(other) : CompareAbsoluteMatchPercent(other);

    public bool IsMatched(ProjectionSnapshot other, float requiredPercent, bool relativePosition = true)
        => CompareMatchPercent(other, relativePosition) >= requiredPercent;
}