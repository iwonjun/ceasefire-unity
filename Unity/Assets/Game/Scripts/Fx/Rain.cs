using UnityEngine;

namespace Ceasefire
{
    /// <summary>카메라 둘레에만 내리는 비와 젖은 바닥에 튀는 물방울</summary>
    public sealed class Rain : MonoBehaviour
    {
        Transform cam; ParticleSystem fall, splash; float carry; public static bool On { get; private set; }
        void OnEnable() => On = true; void OnDisable() => On = false;
        public static Rain Begin(Transform cam) { var r = new GameObject("Rain").AddComponent<Rain>(); r.cam = cam; r.Build(); return r; }
        void Build()
        {
            fall = Make("Fall", 1500, 0.75f, 0.022f, new Color(0.62f, 0.7f, 0.82f, 0.3f)); var m = fall.main; m.startSpeed = 30; var e = fall.emission; e.enabled = true; e.rateOverTime = 1500; var s = fall.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(46, 46, 1); s.rotation = Vector3.zero; fall.transform.rotation = Quaternion.Euler(84, 20, 0);
            var r = fall.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.022f; r.lengthScale = 1; fall.Play();
            splash = Make("Splash", 500, 0.22f, 0.1f, new Color(0.7f, 0.78f, 0.9f, 0.34f)); var g = splash.sizeOverLifetime; g.enabled = true; g.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.4f, 1, 1.6f)); var c = splash.colorOverLifetime; c.enabled = true; var q = new Gradient(); q.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }); c.color = q; splash.Play();
        }
        ParticleSystem Make(string name, int max, float life, float size, Color color)
        {
            var go = new GameObject(name); go.transform.SetParent(transform); var p = go.AddComponent<ParticleSystem>(); p.Stop(); var m = p.main; m.maxParticles = max; m.startLifetime = life; m.startSize = size; m.startColor = color; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startSpeed = 0; m.playOnAwake = false; var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false; var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = GameAssets.Mat("FxRain"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return p;
        }
        void LateUpdate()
        {
            if (!cam) return; var ahead = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized * 12; fall.transform.position = cam.position + ahead + Vector3.up * 13; carry += Time.deltaTime * 260;
            while (carry > 1) { carry--; var p = cam.position + ahead + new Vector3(Random.Range(-18f, 18f), 6, Random.Range(-18f, 18f)); if (Physics.Raycast(p, Vector3.down, out var h, 30, Layers.WorldMask) && h.normal.y > 0.7f) splash.Emit(new ParticleSystem.EmitParams { position = h.point + Vector3.up * 0.05f }, 1); }
        }
    }
}
