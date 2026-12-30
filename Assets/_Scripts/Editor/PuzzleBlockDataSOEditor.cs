using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PuzzleBlockDataSO))]
public class PuzzleBlockDataSOEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var data = (PuzzleBlockDataSO)target;
        Sprite prevImage = data != null ? data.DisplayImage : null;

        DrawDefaultInspector();

        if (data != null && data.DisplayImage != prevImage)
        {
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
            EditorApplication.RepaintProjectWindow();
        }
    }

    public override Texture2D RenderStaticPreview(string assetPath, Object[] subAssets, int width, int height)
    {
        var data = target as PuzzleBlockDataSO;
        if (data == null || data.DisplayImage == null || data.DisplayImage.texture == null)
        {
            return base.RenderStaticPreview(assetPath, subAssets, width, height);
        }

        Sprite sprite = data.DisplayImage;
        Texture2D srcTex = sprite.texture;
        Rect texRect = sprite.textureRect;

        if (texRect.width <= 0f || texRect.height <= 0f || srcTex.width <= 0 || srcTex.height <= 0 || width <= 0 || height <= 0)
        {
            return base.RenderStaticPreview(assetPath, subAssets, width, height);
        }

        float spriteAspect = texRect.width / texRect.height;
        float targetAspect = width / (float)height;

        int dstW;
        int dstH;
        if (spriteAspect >= targetAspect)
        {
            dstW = width;
            dstH = Mathf.Max(1, Mathf.RoundToInt(width / spriteAspect));
        }
        else
        {
            dstH = height;
            dstW = Mathf.Max(1, Mathf.RoundToInt(height * spriteAspect));
        }

        Vector2 scale = new Vector2(texRect.width / srcTex.width, texRect.height / srcTex.height);
        Vector2 offset = new Vector2(texRect.x / srcTex.width, texRect.y / srcTex.height);

        RenderTexture rt = RenderTexture.GetTemporary(
            dstW,
            dstH,
            0,
            RenderTextureFormat.ARGB32,
            RenderTextureReadWrite.sRGB);

        RenderTexture prevActive = RenderTexture.active;
        try
        {
            Graphics.Blit(srcTex, rt, scale, offset);
            RenderTexture.active = rt;

            Texture2D preview = new Texture2D(width, height, TextureFormat.RGBA32, false);
            if (dstW != width || dstH != height)
            {
                var clearPixels = new Color32[width * height];
                preview.SetPixels32(clearPixels);
            }

            int offsetX = (width - dstW) / 2;
            int offsetY = (height - dstH) / 2;
            preview.ReadPixels(new Rect(0, 0, dstW, dstH), offsetX, offsetY);
            preview.Apply(false, false);

            return preview;
        }
        finally
        {
            RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(rt);
        }
    }
}
