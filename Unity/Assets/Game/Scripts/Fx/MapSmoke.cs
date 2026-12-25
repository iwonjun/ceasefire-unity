using UnityEngine;

namespace Ceasefire
{
    /// <summary>폐허에서 오르는 연기 기둥과 잔불. 장면을 만들 때 자리에 놓아 둔다.</summary>
    public static class MapSmoke
    {
        static ParticleSystem Make(string name, Transform parent, Vector3 at, Material m, int max)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = at; var p = go.AddComponent<ParticleSystem>(); p.Stop(); var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.sortMode = ParticleSystemSortMode.Distance; r.maxParticleSize = 3;
            var a = p.main; a.maxParticles = max; a.simulationSpace = ParticleSystemSimulationSpace.World; a.playOnAwake = true; a.prewarm = true; a.loop = true; a.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); var c = p.colorOverLifetime; c.enabled = true; return p;
        }
        static Gradient Fade(Color a, Color b, float peak) { var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(a, 0), new GradientColorKey(b, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(peak, 0.12f), new GradientAlphaKey(peak * 0.55f, 0.6f), new GradientAlphaKey(0, 1) }); return g; }
        public static void Column(Transform parent, Vector3 at, Material smoke, bool night)
        {
            var p = Make("Smoke", parent, at, smoke, 90); var m = p.main; m.duration = 20; m.startLifetime = 20; m.startSpeed = new ParticleSystem.MinMaxCurve(2.4f, 3.4f); m.startSize = new ParticleSystem.MinMaxCurve(6, 9); var e = p.emission; e.rateOverTime = 4; var s = p.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 5; s.radius = 2.5f; s.rotation = new Vector3(-90, 0, 0);
            var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.5f, 1, 3.2f)); var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(1.1f, 2f); v.y = new ParticleSystem.MinMaxCurve(0.2f, 0.5f); v.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.1f);
            var r = p.rotationOverLifetime; r.enabled = true; r.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f); var c = p.colorOverLifetime; float k = night ? 0.06f : 0.17f; c.color = Fade(new Color(k, k, k), new Color(k * 1.9f, k * 1.9f, k * 1.9f), 0.5f); p.Play();
        }
        /// <summary>냉각탑의 김. 위로 곧게 오르다 흩어진다.</summary>
        public static void Steam(Transform parent, Vector3 at, Material smoke, bool night)
        {
            var p = Make("Steam", parent, at, smoke, 60); var m = p.main; m.duration = 14; m.startLifetime = 14; m.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 2.6f); m.startSize = new ParticleSystem.MinMaxCurve(7, 11); var e = p.emission; e.rateOverTime = 3.4f; var s = p.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 6; s.radius = 5; s.rotation = new Vector3(-90, 0, 0);
            var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.7f, 1, 2.6f)); var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(0.6f, 1.2f); v.y = new ParticleSystem.MinMaxCurve(0.1f, 0.4f); v.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.1f);
            var c = p.colorOverLifetime; float k = night ? 0.2f : 0.62f; c.color = Fade(new Color(k, k, k), new Color(k * 1.15f, k * 1.15f, k * 1.18f), 0.26f); p.Play();
        }
        public static void Fire(Transform parent, Vector3 at, Material fire, Material smoke, float k = 1)
        {
            var p = Make("Fire", parent, at, fire, 40); var m = p.main; m.duration = 2; m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1); m.startSpeed = new ParticleSystem.MinMaxCurve(0.8f * k, 2.2f * k); m.startSize = new ParticleSystem.MinMaxCurve(0.7f * k, 1.6f * k); var e = p.emission; e.rateOverTime = 26; var s = p.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 9; s.radius = 0.9f * k; s.rotation = new Vector3(-90, 0, 0); var c = p.colorOverLifetime; c.color = Fade(new Color(1.6f, 0.75f, 0.25f), new Color(0.8f, 0.16f, 0.04f), 0.7f); p.Play();
            var q = Make("FireSmoke", parent, at + Vector3.up * k, smoke, 40); m = q.main; m.duration = 6; m.startLifetime = 6 * k; m.startSpeed = 1.6f; m.startSize = new ParticleSystem.MinMaxCurve(1.4f * k, 2.4f * k); e = q.emission; e.rateOverTime = 5; s = q.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 7; s.radius = 0.7f; s.rotation = new Vector3(-90, 0, 0); var z = q.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.6f, 1, 2.6f)); c = q.colorOverLifetime; c.color = Fade(new Color(0.08f, 0.07f, 0.07f), new Color(0.24f, 0.23f, 0.23f), 0.4f); q.Play();
        }
    }
}
