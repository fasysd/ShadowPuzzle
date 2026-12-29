using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ProjectionMaskData))]
public class ProjectionMaskDataEditor : Editor
{
    private const float MaxPreviewHeight = 256f;
    private const float PreviewPadding = 4f;

    private Texture2D _previewTex;
    private bool _invertColors;

    private string _cachedTime;
    private int _cachedWidth;
    private int _cachedHeight;
    private ProjectionCaptureMode _cachedCaptureMode;
    private bool _cachedInvert;
    private int _cachedActiveCount;
    private int _cachedByteLength;

    private void OnDisable()
    {
        DestroyPreviewTexture();
    }

    private void DestroyPreviewTexture()
    {
        if (_previewTex != null)
        {
            DestroyImmediate(_previewTex);
            _previewTex = null;
        }
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var data = (ProjectionMaskData)target;
        if (data == null) return;

        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField("Projection Snapshot Preview", EditorStyles.boldLabel);

        if (!data.HasData)
        {
            EditorGUILayout.HelpBox("Chưa có dữ liệu ProjectionSnapshot.", MessageType.Info);
            DestroyPreviewTexture();
            return;
        }

        EditorGUILayout.BeginHorizontal();
        bool newInvert = EditorGUILayout.ToggleLeft("Đảo màu (Invert)", _invertColors, GUILayout.Width(140f));
        if (newInvert != _invertColors)
        {
            _invertColors = newInvert;
        }
        GUILayout.FlexibleSpace();
        bool forceRefresh = GUILayout.Button("Refresh", GUILayout.Width(72f));
        EditorGUILayout.EndHorizontal();

        EnsurePreview(data, forceRefresh);

        if (_previewTex != null)
        {
            EditorGUILayout.Space(4f);

            float availableWidth = Mathf.Max(64f, EditorGUIUtility.currentViewWidth - 40f);
            float aspect = _cachedHeight > 0 ? _cachedWidth / (float)_cachedHeight : 1f;

            float drawHeight = MaxPreviewHeight;
            float drawWidth = drawHeight * aspect;
            if (drawWidth > availableWidth)
            {
                drawWidth = availableWidth;
                drawHeight = drawWidth / Mathf.Max(0.01f, aspect);
            }

            Rect outerRect = GUILayoutUtility.GetRect(
                availableWidth,
                drawHeight + PreviewPadding * 2f,
                GUILayout.ExpandWidth(true));

            float frameWidth = drawWidth + PreviewPadding * 2f;
            float frameHeight = drawHeight + PreviewPadding * 2f;
            Rect frameRect = new Rect(
                outerRect.x + (outerRect.width - frameWidth) * 0.5f,
                outerRect.y,
                frameWidth,
                frameHeight);

            EditorGUI.DrawRect(frameRect, new Color(0.18f, 0.18f, 0.18f, 1f));

            Rect texRect = new Rect(
                frameRect.x + PreviewPadding,
                frameRect.y + PreviewPadding,
                drawWidth,
                drawHeight);

            GUI.DrawTexture(texRect, _previewTex, ScaleMode.ScaleToFit, false);

            int totalPixels = _cachedWidth * _cachedHeight;
            float fillPercent = totalPixels > 0 ? (_cachedActiveCount / (float)totalPixels) * 100f : 0f;

            EditorGUILayout.Space(4f);
            EditorGUILayout.HelpBox(
                $"Kích thước: {_cachedWidth} x {_cachedHeight}  |  Mode: {_cachedCaptureMode}\n" +
                $"Pixel active: {_cachedActiveCount:N0} / {totalPixels:N0} ({fillPercent:F2}%)  |  Dung lượng bit: {_cachedByteLength:N0} bytes",
                MessageType.None);
        }
    }

    public override bool HasPreviewGUI()
    {
        return target is ProjectionMaskData data && data.HasData;
    }

    public override GUIContent GetPreviewTitle()
    {
        return new GUIContent("Projection Snapshot");
    }

    public override void OnPreviewGUI(Rect r, GUIStyle background)
    {
        if (target is not ProjectionMaskData data || !data.HasData) return;

        EnsurePreview(data, false);
        if (_previewTex == null) return;

        if (Event.current.type == EventType.Repaint)
        {
            GUI.DrawTexture(r, _previewTex, ScaleMode.ScaleToFit, false);
        }
    }

    private void EnsurePreview(ProjectionMaskData data, bool forceRebuild)
    {
        ProjectionCaptureMode currentMode = _cachedCaptureMode;
        var modeProp = serializedObject.FindProperty("captureMode");
        if (modeProp != null)
        {
            currentMode = (ProjectionCaptureMode)modeProp.enumValueIndex;
        }

        bool needsRebuild =
            forceRebuild ||
            _previewTex == null ||
            _cachedTime != data.LastModifiedTime ||
            _cachedWidth != data.Width ||
            _cachedHeight != data.Height ||
            _cachedCaptureMode != currentMode ||
            _cachedInvert != _invertColors;

        if (needsRebuild)
        {
            RebuildPreview(data);
        }
    }

    private void RebuildPreview(ProjectionMaskData data)
    {
        ProjectionSnapshot snap = data.ToSnapshot();
        if (!snap.IsValid)
        {
            DestroyPreviewTexture();
            return;
        }

        int width = snap.width;
        int height = snap.height;
        int pixelCount = width * height;

        if (_previewTex == null || _previewTex.width != width || _previewTex.height != height)
        {
            DestroyPreviewTexture();
            _previewTex = new Texture2D(width, height, TextureFormat.RGBA32, false, true)
            {
                name = $"{data.name}_SnapshotPreview",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        Color32 activeColor;
        Color32 inactiveColor;

        if (snap.captureMode == ProjectionCaptureMode.ShadowArea)
        {
            activeColor = new Color32(25, 25, 25, 255);
            inactiveColor = new Color32(235, 235, 235, 255);
        }
        else
        {
            activeColor = new Color32(245, 240, 210, 255);
            inactiveColor = new Color32(25, 25, 25, 255);
        }

        if (_invertColors)
        {
            (activeColor, inactiveColor) = (inactiveColor, activeColor);
        }

        var pixels = new Color32[pixelCount];
        byte[] packed = snap.packedBits;
        int activeCount = 0;

        for (int i = 0; i < pixelCount; i++)
        {
            bool active = (packed[i >> 3] & (1 << (i & 7))) != 0;
            if (active)
            {
                pixels[i] = activeColor;
                activeCount++;
            }
            else
            {
                pixels[i] = inactiveColor;
            }
        }

        _previewTex.SetPixels32(pixels);
        _previewTex.Apply(false, false);

        _cachedTime = data.LastModifiedTime;
        _cachedWidth = width;
        _cachedHeight = height;
        _cachedCaptureMode = snap.captureMode;
        _cachedInvert = _invertColors;
        _cachedActiveCount = activeCount;
        _cachedByteLength = packed.Length;
    }
}
