using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

public class ParallelProjectorFeature : ScriptableRendererFeature
{
    private ParallelProjectorPass _pass;

    public override void Create()
    {
        _pass = new ParallelProjectorPass
        {
            renderPassEvent = RenderPassEvent.AfterRenderingOpaques
        };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (ParallelTextureProjector.ActiveProjectors.Count == 0) return;
        renderer.EnqueuePass(_pass);
    }

    private class ParallelProjectorPass : ScriptableRenderPass
    {
        private static readonly ShaderTagId UniversalForwardTag = new("UniversalForward");

        private class DepthPassData
        {
            public RendererListHandle rendererList;
        }

        private class ProjectPassData
        {
            public List<RendererListHandle> rendererLists = new();
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var resourceData = frameData.Get<UniversalResourceData>();
            var renderingData = frameData.Get<UniversalRenderingData>();
            var cameraData = frameData.Get<UniversalCameraData>();

            if (cameraData.cameraType == CameraType.Preview) return;

            // Nhánh 1: Nếu là Shadow Camera nội bộ -> ghi độ sâu của Blocker Layers
            if (ParallelTextureProjector.TryGetShadowCamOwner(cameraData.camera, out var owner))
            {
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
                return;
            }

            // Nhánh 2: Camera thường -> chiếu tất cả Projector lên Receiver Layers
            var lists = new List<RendererListHandle>();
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
                lists.Add(renderGraph.CreateRendererList(in rlParams));
            }

            if (lists.Count == 0) return;

            using (var builder = renderGraph.AddRasterRenderPass<ProjectPassData>("ParallelTextureProjectionPass", out var passData))
            {
                passData.rendererLists = lists;
                foreach (var handle in lists)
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
}