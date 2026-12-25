using UnityEngine;

namespace Ceasefire
{
    /// <summary>카메라 둘레에만 내리는 눈. 바람에 비스듬히 날린다.</summary>
    public sealed class Snowfall : MonoBehaviour
    {
        Transform cam; ParticleSystem near, far;
        public static Snowfall Begin(Transform cam) { var r = new GameObject("Snowfall").AddComponent<Snowfall>(); r.cam = cam; r.near = r.Make("Near", 1400, 0.045f, 34); r.far = r.Make("Far", 1600, 0.1f, 80); r.LateUpdate(); foreach (var p in new[] { r.near, r.far }) { p.Simulate(6, true, true); p.Play(); } return r; }
        ParticleSystem Make(string name, int max, float size, float wide)
        {
            var go = new GameObject(name); go.transform.SetParent(transform); var p = go.AddComponent<ParticleSystem>(); p.Stop(); var m = p.main; m.maxParticles = max; m.startLifetime = 7; m.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f); m.startColor = new Color(0.9f, 0.94f, 1f, 0.75f); m.simulationSpace = ParticleSystemSimulationSpace.World; m.startSpeed = 0; m.playOnAwake = false;
            var e = p.emission; e.rateOverTime = max / 7f; var s = p.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(wide, 16, wide); var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(-2.6f, -1.2f); v.y = new ParticleSystem.MinMaxCurve(-3.2f, -2.2f); v.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.8f);
            var n = p.noise; n.enabled = true; n.strength = 0.5f; n.frequency = 0.35f; n.quality = ParticleSystemNoiseQuality.Low; var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = GameAssets.Mat("FxRain"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return p;
        }
        void LateUpdate() { if (!cam) return; var at = cam.position + Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized * 10 + Vector3.up * 7; near.transform.position = at; far.transform.position = at + Vector3.up * 3; }
    }
}
