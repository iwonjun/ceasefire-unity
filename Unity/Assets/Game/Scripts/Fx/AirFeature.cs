using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Ceasefire
{
    /// <summary>높이 안개와 빛줄기. 절반 크기로 빛이 닿는 자리를 따라가며 모으고, 깊이를 보며 원래 크기로 펴서 얹는다. 값은 Air가 정한다</summary>
    public sealed class AirFeature : ScriptableRendererFeature
    {
        public Shader Shader; Material mat; Pass pass;
        public override void Create() { pass = new Pass { renderPassEvent = RenderPassEvent.AfterRenderingSkybox }; pass.ConfigureInput(ScriptableRenderPassInput.Depth); }
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
        {
            if (!Air.Foggy || !Shader || data.cameraData.cameraType != CameraType.Game) return; if (!mat) mat = CoreUtils.CreateEngineMaterial(Shader);
            pass.Mat = mat; renderer.EnqueuePass(pass);
        }
        protected override void Dispose(bool disposing) { CoreUtils.Destroy(mat); mat = null; }

        sealed class Pass : ScriptableRenderPass
        {
            static readonly int fog = Shader.PropertyToID("_AirFog"), more = Shader.PropertyToID("_AirMore"), tint = Shader.PropertyToID("_AirTint"), half = Shader.PropertyToID("_AirTex"), texel = Shader.PropertyToID("_AirTexel");
            public Material Mat;
            sealed class Data { public Material Mat; public TextureHandle Half; public Vector4 Texel; }
            public Pass() { profilingSampler = new ProfilingSampler("Air"); }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>(); var cam = frame.Get<UniversalCameraData>(); if (!res.cameraDepthTexture.IsValid()) return;
                Mat.SetVector(fog, new Vector4(Air.Density, Air.Floor, 1 / Mathf.Max(0.5f, Air.Height), Air.Rays)); Mat.SetVector(more, new Vector4(Air.Most, 220, 0, 0)); Mat.SetColor(tint, RenderSettings.fogColor.linear);
                int w = Mathf.Max(1, cam.cameraTargetDescriptor.width / 2), h = Mathf.Max(1, cam.cameraTargetDescriptor.height / 2);
                var small = graph.CreateTexture(new TextureDesc(w, h) { name = "_AirHalf", format = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp });
                using (var b = graph.AddRasterRenderPass<Data>("Air march", out var d, profilingSampler))
                {
                    d.Mat = Mat; b.UseTexture(res.cameraDepthTexture); if (res.mainShadowsTexture.IsValid()) b.UseTexture(res.mainShadowsTexture); b.SetRenderAttachment(small, 0, AccessFlags.Write);
                    b.SetRenderFunc(static (Data x, RasterGraphContext c) => c.cmd.DrawProcedural(Matrix4x4.identity, x.Mat, 0, MeshTopology.Triangles, 3));
                }
                using (var b = graph.AddRasterRenderPass<Data>("Air blend", out var d, profilingSampler))
                {
                    d.Mat = Mat; d.Half = small; d.Texel = new Vector4(1f / w, 1f / h, w, h); b.UseTexture(small); b.UseTexture(res.cameraDepthTexture); b.SetRenderAttachment(res.activeColorTexture, 0, AccessFlags.ReadWrite);
                    b.SetRenderFunc(static (Data x, RasterGraphContext c) => { var p = c.renderGraphPool.GetTempMaterialPropertyBlock(); p.SetTexture(half, x.Half); p.SetVector(texel, x.Texel); c.cmd.DrawProcedural(Matrix4x4.identity, x.Mat, 1, MeshTopology.Triangles, 3, 1, p); });
                }
            }
        }
    }
}
