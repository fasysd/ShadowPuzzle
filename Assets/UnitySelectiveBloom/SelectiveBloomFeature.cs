using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if UNITY_6000_0_OR_NEWER
using UnityEngine.Rendering.RenderGraphModule;
#endif

namespace ShadowPuzzle
{
    /// <summary>
    /// URP Renderer Feature that renders a true soft Kawase Bloom ONLY for objects on the selected LayerMask.
    /// Works identically for 3D MeshRenderers, SkinnedMeshRenderers, 2D SpriteRenderers, and Particles
    /// WITHOUT modifying any original Material or Shader.
    /// Supports both Unity 6 (RenderGraph) and Unity 2022.3 LTS (Compatibility Mode).
    /// </summary>
    public class SelectiveBloomFeature : ScriptableRendererFeature
    {
        [Serializable]
        public class Settings
        {
            [Tooltip("Objects on these layers will receive selective bloom.")]
            public LayerMask glowLayerMask = 0;

            public RenderPassEvent renderPassEvent = RenderPassEvent.AfterRenderingTransparents;

            [Header("Bloom Look")]
            [ColorUsage(false, true)]
            public Color tintColor = Color.white;

            [Tooltip("Strength of the blurred outer bloom halo.")]
            [Range(0f, 5f)]
            public float bloomIntensity = 1.4f;

            [Tooltip("Extra additive brightness applied directly on top of the glowing objects.")]
            [Range(0f, 3f)]
            public float surfaceBoost = 0.35f;

            [Header("Blur Quality & Performance")]
            [Range(1, 4)]
            public int downsample = 2;

            [Range(1, 8)]
            public int blurIterations = 4;

            [Range(0.5f, 3f)]
            public float blurSpread = 1.25f;

            [Header("Shader")]
            [Tooltip("Optional reference to ShadowPuzzle/URP/SelectiveBloom shader.")]
            public Shader bloomShader;
        }

        public Settings settings = new Settings();

        private SelectiveBloomPass _pass;
        private Material _material;

        public override void Create()
        {
            Shader shader = settings.bloomShader != null
                ? settings.bloomShader
                : Shader.Find("ShadowPuzzle/URP/SelectiveBloom");

            if (shader != null)
            {
                _material = CoreUtils.CreateEngineMaterial(shader);
            }

            _pass = new SelectiveBloomPass(settings, _material)
            {
                renderPassEvent = settings.renderPassEvent
            };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (settings.glowLayerMask.value == 0) return;
            if (settings.bloomIntensity <= 0.001f && settings.surfaceBoost <= 0.001f && !SelectiveBloomOverride.HasActiveOverrides) return;

            var cameraType = renderingData.cameraData.cameraType;
            if (cameraType != CameraType.Game && cameraType != CameraType.SceneView) return;
            if (ParallelTextureProjector.TryGetShadowCamOwner(renderingData.cameraData.camera, out _)) return;

            if (_material == null)
            {
                Shader shader = settings.bloomShader != null
                    ? settings.bloomShader
                    : Shader.Find("ShadowPuzzle/URP/SelectiveBloom");
                if (shader == null) return;
                _material = CoreUtils.CreateEngineMaterial(shader);
                _pass.SetMaterial(_material);
            }

            _pass.renderPassEvent = settings.renderPassEvent;
            _pass.ConfigureInput(ScriptableRenderPassInput.Depth);
            renderer.EnqueuePass(_pass);
        }

        protected override void Dispose(bool disposing)
        {
            _pass?.Dispose();
            CoreUtils.Destroy(_material);
            _material = null;
        }

        private class SelectiveBloomPass : ScriptableRenderPass
        {
            private const string PassProfilerTag = "SelectiveBloom";

            private static readonly int BlurOffsetId = Shader.PropertyToID("_BlurOffset");
            private static readonly int BloomIntensityId = Shader.PropertyToID("_BloomIntensity");
            private static readonly int SurfaceBoostId = Shader.PropertyToID("_SurfaceBoost");
            private static readonly int TintColorId = Shader.PropertyToID("_TintColor");
            private static readonly int SelectiveMaskTexId = Shader.PropertyToID("_SelectiveMaskTex");
            private static readonly int BloomParamsTexId = Shader.PropertyToID("_SelectiveBloomParamsTex");
            private static readonly int SurfaceParamsTexId = Shader.PropertyToID("_SelectiveSurfaceParamsTex");
            private static readonly int OverrideBloomFactorId = Shader.PropertyToID("_OverrideBloomFactor");
            private static readonly int OverrideSurfaceFactorId = Shader.PropertyToID("_OverrideSurfaceFactor");
            private static readonly int OverrideUseAlphaClipId = Shader.PropertyToID("_OverrideUseAlphaClip");
            private static readonly int BlitTextureId = Shader.PropertyToID("_BlitTexture");
            private static readonly int BlitScaleBiasId = Shader.PropertyToID("_BlitScaleBias");

            private static readonly List<ShaderTagId> ShaderTagIds = new List<ShaderTagId>
            {
                new ShaderTagId("UniversalForward"),
                new ShaderTagId("UniversalForwardOnly"),
                new ShaderTagId("SRPDefaultUnlit"),
                new ShaderTagId("Universal2D")
            };

            private readonly Settings _settings;
            private Material _material;
            private FilteringSettings _filteringSettings;
            private readonly MaterialPropertyBlock _mpb = new MaterialPropertyBlock();

            private struct OverrideDrawEntry
            {
                public Renderer renderer;
                public int submeshCount;
                public bool isSprite;
                public Vector4 bloomFactor;
                public Vector4 surfaceFactor;
            }

            private readonly List<OverrideDrawEntry> _overrideEntries = new List<OverrideDrawEntry>();

#if !UNITY_6000_0_OR_NEWER
            // Compatibility-mode (URP 14 / Unity 2022.3) temporary RTs
            private RTHandle _maskRT;
            private RTHandle _blurRT1;
            private RTHandle _blurRT2;
#endif

            public SelectiveBloomPass(Settings settings, Material material)
            {
                _settings = settings;
                _material = material;
                _filteringSettings = new FilteringSettings(RenderQueueRange.all, settings.glowLayerMask);
            }

            public void SetMaterial(Material material)
            {
                _material = material;
            }

#if !UNITY_6000_0_OR_NEWER
            private void UpdateMaterialUniforms()
            {
                _material.SetFloat(BloomIntensityId, _settings.bloomIntensity);
                _material.SetFloat(SurfaceBoostId, _settings.surfaceBoost);
                _material.SetColor(TintColorId, _settings.tintColor);
            }
#endif

            public void Dispose()
            {
#if !UNITY_6000_0_OR_NEWER
                _maskRT?.Release();
                _blurRT1?.Release();
                _blurRT2?.Release();
                _maskRT = null;
                _blurRT1 = null;
                _blurRT2 = null;
#endif
            }

#if UNITY_6000_0_OR_NEWER
            private void CollectOverrideEntries()
            {
                _overrideEntries.Clear();
                if (!SelectiveBloomOverride.HasActiveOverrides) return;

                int layerMask = _settings.glowLayerMask.value;
                foreach (var ov in SelectiveBloomOverride.ActiveOverrides)
                {
                    if (ov == null || !ov.isActiveAndEnabled) continue;

                    ov.ResolveFactors(_settings, out Vector4 bloomFactor, out Vector4 surfaceFactor);
                    var renderers = ov.Renderers;
                    for (int i = 0; i < renderers.Count; i++)
                    {
                        var r = renderers[i];
                        if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                        if ((layerMask & (1 << r.gameObject.layer)) == 0) continue;

                        var mats = r.sharedMaterials;
                        _overrideEntries.Add(new OverrideDrawEntry
                        {
                            renderer = r,
                            submeshCount = (mats != null && mats.Length > 0) ? mats.Length : 1,
                            isSprite = r is SpriteRenderer,
                            bloomFactor = bloomFactor,
                            surfaceFactor = surfaceFactor
                        });
                    }
                }
            }

            private class DrawMaskPassData
            {
                public RendererListHandle rendererList;
            }

            private class DrawOverridesPassData
            {
                public List<OverrideDrawEntry> entries;
                public Material material;
            }

            private class BlurPassData
            {
                public TextureHandle source;
                public TextureHandle bloomParamsTex;
                public bool useWeightedPass;
                public Material material;
                public MaterialPropertyBlock mpb;
                public float blurOffset;
            }

            private class CompositePassData
            {
                public TextureHandle blurTex;
                public TextureHandle maskTex;
                public TextureHandle surfaceParamsTex;
                public bool hasOverrides;
                public Material material;
                public MaterialPropertyBlock mpb;
                public float bloomIntensity;
                public float surfaceBoost;
                public Color tintColor;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                if (_material == null) return;

                var resourceData = frameData.Get<UniversalResourceData>();
                var renderingData = frameData.Get<UniversalRenderingData>();
                var cameraData = frameData.Get<UniversalCameraData>();

                if (resourceData.isActiveTargetBackBuffer) return;

                _filteringSettings = new FilteringSettings(RenderQueueRange.all, _settings.glowLayerMask);
                CollectOverrideEntries();
                bool hasOverrides = _overrideEntries.Count > 0;

                var baseDesc = renderGraph.GetTextureDesc(resourceData.activeColorTexture);
                var maskDesc = baseDesc;
                maskDesc.clearBuffer = true;
                maskDesc.clearColor = Color.clear;
                maskDesc.depthBufferBits = DepthBits.None;
                maskDesc.msaaSamples = resourceData.activeDepthTexture.IsValid()
                    ? renderGraph.GetTextureDesc(resourceData.activeDepthTexture).msaaSamples
                    : MSAASamples.None;
                maskDesc.bindTextureMS = false;

                // 1. Sharp mask RT (isolated glow objects)
                maskDesc.name = "_SelectiveBloomMask";
                TextureHandle maskTex = renderGraph.CreateTexture(maskDesc);

                using (var builder = renderGraph.AddRasterRenderPass<DrawMaskPassData>("SelectiveBloom_DrawMask", out var passData))
                {
                    var sortingCriteria = cameraData.defaultOpaqueSortFlags;
                    var drawSettings = RenderingUtils.CreateDrawingSettings(ShaderTagIds, renderingData, cameraData, frameData.Get<UniversalLightData>(), sortingCriteria);
                    var rlParams = new RendererListParams(renderingData.cullResults, drawSettings, _filteringSettings);
                    passData.rendererList = renderGraph.CreateRendererList(rlParams);

                    builder.UseRendererList(passData.rendererList);
                    builder.SetRenderAttachment(maskTex, 0, AccessFlags.Write);
                    if (resourceData.activeDepthTexture.IsValid())
                    {
                        builder.SetRenderAttachmentDepth(resourceData.activeDepthTexture, AccessFlags.Read);
                    }

                    builder.SetRenderFunc((DrawMaskPassData data, RasterGraphContext ctx) =>
                    {
                        ctx.cmd.DrawRendererList(data.rendererList);
                    });
                }

                // 1b. Optional MRT pass for per-object SelectiveBloomOverride parameters
                TextureHandle bloomParamsTex = TextureHandle.nullHandle;
                TextureHandle surfaceParamsTex = TextureHandle.nullHandle;
                if (hasOverrides)
                {
                    Color defaultLinearTint = (QualitySettings.activeColorSpace == ColorSpace.Linear)
                        ? _settings.tintColor.linear
                        : _settings.tintColor;
                    Color defaultBloomClear = new Color(
                        defaultLinearTint.r * _settings.bloomIntensity,
                        defaultLinearTint.g * _settings.bloomIntensity,
                        defaultLinearTint.b * _settings.bloomIntensity,
                        1f);
                    Color defaultSurfaceClear = new Color(
                        defaultLinearTint.r * _settings.surfaceBoost,
                        defaultLinearTint.g * _settings.surfaceBoost,
                        defaultLinearTint.b * _settings.surfaceBoost,
                        1f);

                    var paramsDesc = maskDesc;
                    paramsDesc.colorFormat = GraphicsFormat.R16G16B16A16_SFloat;
                    paramsDesc.clearBuffer = true;
                    paramsDesc.bindTextureMS = false;

                    paramsDesc.name = "_SelectiveBloomParams";
                    paramsDesc.clearColor = defaultBloomClear;
                    bloomParamsTex = renderGraph.CreateTexture(paramsDesc);

                    paramsDesc.name = "_SelectiveSurfaceParams";
                    paramsDesc.clearColor = defaultSurfaceClear;
                    surfaceParamsTex = renderGraph.CreateTexture(paramsDesc);

                    using (var builder = renderGraph.AddRasterRenderPass<DrawOverridesPassData>("SelectiveBloom_DrawOverrides", out var passData))
                    {
                        passData.entries = _overrideEntries;
                        passData.material = _material;

                        builder.SetRenderAttachment(bloomParamsTex, 0, AccessFlags.Write);
                        builder.SetRenderAttachment(surfaceParamsTex, 1, AccessFlags.Write);
                        if (resourceData.activeDepthTexture.IsValid())
                        {
                            builder.SetRenderAttachmentDepth(resourceData.activeDepthTexture, AccessFlags.Read);
                        }
                        builder.AllowGlobalStateModification(true);

                        builder.SetRenderFunc((DrawOverridesPassData data, RasterGraphContext ctx) =>
                        {
                            var entries = data.entries;
                            for (int i = 0; i < entries.Count; i++)
                            {
                                var e = entries[i];
                                if (e.renderer == null) continue;

                                ctx.cmd.SetGlobalVector(OverrideBloomFactorId, e.bloomFactor);
                                ctx.cmd.SetGlobalVector(OverrideSurfaceFactorId, e.surfaceFactor);
                                ctx.cmd.SetGlobalFloat(OverrideUseAlphaClipId, e.isSprite ? 1f : 0f);
                                for (int s = 0; s < e.submeshCount; s++)
                                {
                                    ctx.cmd.DrawRenderer(e.renderer, data.material, s, 2);
                                }
                            }
                        });
                    }
                }

                // 2. Downsampled Kawase blur ping-pong
                int ds = Mathf.Max(1, _settings.downsample);
                var blurDesc = baseDesc;
                blurDesc.clearBuffer = true;
                blurDesc.clearColor = Color.clear;
                blurDesc.depthBufferBits = DepthBits.None;
                blurDesc.msaaSamples = MSAASamples.None;
                blurDesc.bindTextureMS = false;
                blurDesc.width = Mathf.Max(1, baseDesc.width / ds);
                blurDesc.height = Mathf.Max(1, baseDesc.height / ds);

                blurDesc.name = "_SelectiveBloomBlurA";
                TextureHandle blurA = renderGraph.CreateTexture(blurDesc);
                blurDesc.name = "_SelectiveBloomBlurB";
                TextureHandle blurB = renderGraph.CreateTexture(blurDesc);

                TextureHandle currentSrc = maskTex;
                TextureHandle currentDst = blurA;

                int iterations = Mathf.Max(1, _settings.blurIterations);
                for (int i = 0; i < iterations; i++)
                {
                    float offset = i * _settings.blurSpread + 0.5f;
                    bool useWeightedPass = hasOverrides && i == 0;
                    using (var builder = renderGraph.AddRasterRenderPass<BlurPassData>($"SelectiveBloom_Blur_{i}", out var passData))
                    {
                        passData.source = currentSrc;
                        passData.bloomParamsTex = bloomParamsTex;
                        passData.useWeightedPass = useWeightedPass;
                        passData.material = _material;
                        passData.mpb = _mpb;
                        passData.blurOffset = offset;

                        builder.UseTexture(currentSrc, AccessFlags.Read);
                        if (useWeightedPass)
                        {
                            builder.UseTexture(bloomParamsTex, AccessFlags.Read);
                        }
                        builder.SetRenderAttachment(currentDst, 0, AccessFlags.Write);

                        builder.SetRenderFunc((BlurPassData data, RasterGraphContext ctx) =>
                        {
                            data.mpb.Clear();
                            data.mpb.SetTexture(BlitTextureId, data.source);
                            data.mpb.SetVector(BlitScaleBiasId, new Vector4(1f, 1f, 0f, 0f));
                            data.mpb.SetFloat(BlurOffsetId, data.blurOffset);
                            if (data.useWeightedPass)
                            {
                                data.mpb.SetTexture(BloomParamsTexId, data.bloomParamsTex);
                            }
                            int passIndex = data.useWeightedPass ? 3 : 0;
                            ctx.cmd.DrawProcedural(Matrix4x4.identity, data.material, passIndex, MeshTopology.Triangles, 3, 1, data.mpb);
                        });
                    }

                    currentSrc = currentDst;
                    currentDst = (currentDst.Equals(blurA)) ? blurB : blurA;
                }

                // 3. Additive composite onto camera color target
                using (var builder = renderGraph.AddRasterRenderPass<CompositePassData>("SelectiveBloom_Composite", out var passData))
                {
                    passData.blurTex = currentSrc;
                    passData.maskTex = maskTex;
                    passData.surfaceParamsTex = surfaceParamsTex;
                    passData.hasOverrides = hasOverrides;
                    passData.material = _material;
                    passData.mpb = _mpb;
                    passData.bloomIntensity = _settings.bloomIntensity;
                    passData.surfaceBoost = _settings.surfaceBoost;
                    passData.tintColor = _settings.tintColor;

                    builder.UseTexture(currentSrc, AccessFlags.Read);
                    builder.UseTexture(maskTex, AccessFlags.Read);
                    if (hasOverrides)
                    {
                        builder.UseTexture(surfaceParamsTex, AccessFlags.Read);
                    }
                    builder.SetRenderAttachment(resourceData.activeColorTexture, 0, AccessFlags.Write);

                    builder.SetRenderFunc((CompositePassData data, RasterGraphContext ctx) =>
                    {
                        data.mpb.Clear();
                        data.mpb.SetTexture(BlitTextureId, data.blurTex);
                        data.mpb.SetVector(BlitScaleBiasId, new Vector4(1f, 1f, 0f, 0f));
                        data.mpb.SetTexture(SelectiveMaskTexId, data.maskTex);
                        if (data.hasOverrides)
                        {
                            data.mpb.SetTexture(SurfaceParamsTexId, data.surfaceParamsTex);
                            ctx.cmd.DrawProcedural(Matrix4x4.identity, data.material, 4, MeshTopology.Triangles, 3, 1, data.mpb);
                        }
                        else
                        {
                            data.mpb.SetFloat(BloomIntensityId, data.bloomIntensity);
                            data.mpb.SetFloat(SurfaceBoostId, data.surfaceBoost);
                            data.mpb.SetColor(TintColorId, data.tintColor);
                            ctx.cmd.DrawProcedural(Matrix4x4.identity, data.material, 1, MeshTopology.Triangles, 3, 1, data.mpb);
                        }
                    });
                }
            }
#else
            // Unity 2022.3 LTS / URP 14 Compatibility Mode fallback
            public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
            {
                if (_material == null) return;

                _filteringSettings = new FilteringSettings(RenderQueueRange.all, _settings.glowLayerMask);

                var desc = renderingData.cameraData.cameraTargetDescriptor;
                desc.depthBufferBits = 0;
                desc.msaaSamples = 1;

                RenderingUtils.ReAllocateIfNeeded(ref _maskRT, desc, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_SelectiveBloomMask");

                int ds = Mathf.Max(1, _settings.downsample);
                desc.width = Mathf.Max(1, desc.width / ds);
                desc.height = Mathf.Max(1, desc.height / ds);

                RenderingUtils.ReAllocateIfNeeded(ref _blurRT1, desc, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_SelectiveBloomBlur1");
                RenderingUtils.ReAllocateIfNeeded(ref _blurRT2, desc, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_SelectiveBloomBlur2");
            }

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                if (_material == null || _maskRT == null || _blurRT1 == null || _blurRT2 == null) return;

                UpdateMaterialUniforms();
                CommandBuffer cmd = CommandBufferPool.Get(PassProfilerTag);

                var renderer = renderingData.cameraData.renderer;
                RTHandle cameraColor = renderer.cameraColorTargetHandle;
                RTHandle cameraDepth = renderer.cameraDepthTargetHandle;

                // 1. Render only objects in glowLayerMask into _maskRT using camera depth (so walls occlude glow!)
                CoreUtils.SetRenderTarget(cmd, _maskRT, cameraDepth, ClearFlag.Color, Color.clear);
                context.ExecuteCommandBuffer(cmd);
                cmd.Clear();

                var sortingCriteria = renderingData.cameraData.defaultOpaqueSortFlags;
                var drawSettings = CreateDrawingSettings(ShaderTagIds, ref renderingData, sortingCriteria);
                context.DrawRenderers(renderingData.cullResults, ref drawSettings, ref _filteringSettings);

                // 2. Ping-pong Kawase blur
                RTHandle src = _maskRT;
                RTHandle dst = _blurRT1;
                int iterations = Mathf.Max(1, _settings.blurIterations);
                for (int i = 0; i < iterations; i++)
                {
                    float offset = i * _settings.blurSpread + 0.5f;
                    _material.SetFloat(BlurOffsetId, offset);
                    Blitter.BlitCameraTexture(cmd, src, dst, _material, 0);
                    src = dst;
                    dst = (dst == _blurRT1) ? _blurRT2 : _blurRT1;
                }

                // 3. Additive composite back onto camera color target
                _material.SetTexture(SelectiveMaskTexId, _maskRT);
                Blitter.BlitCameraTexture(cmd, src, cameraColor, _material, 1);

                context.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }
#endif
        }
    }
}
