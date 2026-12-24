using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

public class ParallelProjectorFeature : ScriptableRendererFeature
{
    private BlockerDepthPass _depthPass;
    private TextureProjectionPass _projectPass;

    public override void Create()
    {
        _depthPass = new BlockerDepthPass
        {
            // Chạy SAU Transparent để ClearRenderTarget xóa sạch OutlineFill/hiệu ứng trong suốt khỏi ShadowDepthRT
            renderPassEvent = RenderPassEvent.AfterRenderingTransparents
        };

        _projectPass = new TextureProjectionPass
        {
            renderPassEvent = RenderPassEvent.AfterRenderingOpaques
        };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (ParallelTextureProjector.ActiveProjectors.Count == 0) return;

        if (ParallelTextureProjector.TryGetShadowCamOwner(renderingData.cameraData.camera, out _))
            renderer.EnqueuePass(_depthPass);
        else
            renderer.EnqueuePass(_projectPass);
    }

    // Pass 1: Ghi độ sâu cho Shadow Camera nội bộ
    private class BlockerDepthPass : ScriptableRenderPass
    {
        private static readonly ShaderTagId UniversalForwardTag = new("UniversalForward");

        private class DepthPassData
        {
            public RendererListHandle rendererList;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var resourceData = frameData.Get<UniversalResourceData>();
            var renderingData = frameData.Get<UniversalRenderingData>();
            var cameraData = frameData.Get<UniversalCameraData>();

            if (!ParallelTextureProjector.TryGetShadowCamOwner(cameraData.camera, out var owner)) return;
            if (owner.DepthMaterial == null) return;

            var drawSettings = new DrawingSettings(UniversalForwardTag, new SortingSettings(cameraData.camera))
            {
                overrideMaterial = owner.DepthMaterial,
                overrideMaterialPassIndex = 0
            };
            var filterSettings = new FilteringSettings(RenderQueueRange.opaque, owner.blockerLayers);
            var rlParams = new RendererListParams(renderingData.cullResults, drawSettings, filterSettings);
            var listHandle = renderGraph.CreateRendererList(in rlParams);

            using var builder = renderGraph.AddRasterRenderPass<DepthPassData>("ParallelBlockerDepthPass", out var passData);
            passData.rendererList = listHandle;
            builder.UseRendererList(listHandle);
            builder.SetRenderAttachment(resourceData.activeColorTexture, 0, AccessFlags.Write);
            builder.SetRenderAttachmentDepth(resourceData.activeDepthTexture, AccessFlags.Write);

            builder.SetRenderFunc((DepthPassData data, RasterGraphContext ctx) =>
            {
                ctx.cmd.ClearRenderTarget(true, true, Color.white);
                ctx.cmd.DrawRendererList(data.rendererList);
            });
        }
    }

    // Pass 2: Chiếu ánh sáng & texture cho Camera chính
    private class TextureProjectionPass : ScriptableRenderPass
    {
        private static readonly ShaderTagId UniversalForwardTag = new("UniversalForward");
        private readonly List<RendererListHandle> _tempLists = new();

        private class ProjectPassData
        {
            public List<RendererListHandle> rendererLists;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var resourceData = frameData.Get<UniversalResourceData>();
            var renderingData = frameData.Get<UniversalRenderingData>();
            var cameraData = frameData.Get<UniversalCameraData>();

            if (cameraData.cameraType == CameraType.Preview) return;

            _tempLists.Clear();
            foreach (var proj in ParallelTextureProjector.ActiveProjectors)
            {
                if (proj == null || proj.ProjectionMaterial == null || proj.ShadowDepthRT == null) continue;

                var drawSettings = new DrawingSettings(UniversalForwardTag, new SortingSettings(cameraData.camera))
                {
                    overrideMaterial = proj.ProjectionMaterial,
                    overrideMaterialPassIndex = 0
                };
                var filterSettings = new FilteringSettings(RenderQueueRange.opaque, proj.receiverLayers);
                var rlParams = new RendererListParams(renderingData.cullResults, drawSettings, filterSettings);
                _tempLists.Add(renderGraph.CreateRendererList(in rlParams));
            }

            if (_tempLists.Count == 0) return;

            using var builder = renderGraph.AddRasterRenderPass<ProjectPassData>("ParallelTextureProjectionPass", out var passData);
            passData.rendererLists = new List<RendererListHandle>(_tempLists);
            foreach (var handle in passData.rendererLists)
                builder.UseRendererList(handle);

            builder.SetRenderAttachment(resourceData.activeColorTexture, 0, AccessFlags.Write);
            builder.SetRenderAttachmentDepth(resourceData.activeDepthTexture, AccessFlags.Read);

            builder.SetRenderFunc((ProjectPassData data, RasterGraphContext ctx) =>
            {
                foreach (var handle in data.rendererLists)
                    ctx.cmd.DrawRendererList(handle);
            });
        }
    }
}