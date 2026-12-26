using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>빛줄기, 불꽃, 증기 같은 화면 효과. 입자는 코드로 만들고 재질만 자산에서 가져온다.</summary>
    public sealed class Fx : MonoBehaviour
    {
        public enum Style { Player, Enemy, Bullet, Ally, Saber, Volen }
        static Fx it; static Fx I { get { if (!it) it = new GameObject("Fx").AddComponent<Fx>(); return it; } }

        static Color Of(Style s) => s == Style.Player ? new Color(1f, 0.32f, 0.42f) : s == Style.Enemy || s == Style.Volen ? new Color(1f, 0.5f, 0.16f) : s == Style.Ally ? new Color(0.45f, 0.95f, 1f) : s == Style.Saber ? new Color(1f, 0.45f, 0.6f) : new Color(1f, 0.82f, 0.5f);

        sealed class Line { public LineRenderer R; public float Age, Life, Width; public Color Color; }
        readonly List<Line> lines = new List<Line>(); readonly Stack<LineRenderer> spare = new Stack<LineRenderer>();
        sealed class Flash { public Light L; public float Age, Life, Power; }
        readonly List<Flash> flashes = new List<Flash>(); readonly Stack<Light> spareLights = new Stack<Light>();
        ParticleSystem sparks, smoke, fire, chips, steam, drops;

        void Awake()
        {
            sparks = Make("Sparks", "FxSpark", 900, 0.35f, 0.7f, 0.05f, 0.14f, 2.2f, ParticleSystemRenderMode.Stretch, 0);
            smoke = Make("Smoke", "FxPuff", 500, 1.2f, 2.6f, 1.2f, 2.6f, -0.05f, ParticleSystemRenderMode.Billboard, 1.6f);
            fire = Make("Fire", "FxFlare", 400, 0.18f, 0.42f, 1.0f, 2.4f, 0, ParticleSystemRenderMode.Billboard, 0.5f);
            chips = Make("Chips", "FxChip", 300, 0.8f, 1.6f, 0.08f, 0.26f, 2f, ParticleSystemRenderMode.Billboard, 0);
            steam = Make("Steam", "FxPuff", 500, 0.5f, 1.1f, 0.35f, 0.8f, -0.15f, ParticleSystemRenderMode.Billboard, 2.4f);
        }
        static Gradient Fade(Color a, Color b, float alpha) { var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(a, 0), new GradientColorKey(b, 1) }, new[] { new GradientAlphaKey(alpha, 0), new GradientAlphaKey(alpha * 0.7f, 0.4f), new GradientAlphaKey(0, 1) }); return g; }
        ParticleSystem Make(string name, string material, int max, float life0, float life1, float size0, float size1, float gravity, ParticleSystemRenderMode mode, float grow)
        {
            var go = new GameObject(name); go.transform.SetParent(transform); var ps = go.AddComponent<ParticleSystem>(); ps.Stop();
            var m = ps.main; m.maxParticles = max; m.startLifetime = new ParticleSystem.MinMaxCurve(life0, life1); m.startSize = new ParticleSystem.MinMaxCurve(size0, size1); m.gravityModifier = gravity; m.simulationSpace = ParticleSystemSimulationSpace.World; m.playOnAwake = false; m.startSpeed = 0; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            var e = ps.emission; e.enabled = false; var sh = ps.shape; sh.enabled = false;
            var c = ps.colorOverLifetime; c.enabled = true; c.color = Fade(Color.white, Color.white, 1);
            if (grow > 0) { var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 1 + grow)); }
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = GameAssets.Mat(material); r.renderMode = mode; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; if (mode == ParticleSystemRenderMode.Stretch) { r.velocityScale = 0.05f; r.lengthScale = 1.2f; }
            ps.Play(); return ps;
        }
        static void Emit(ParticleSystem ps, int count, Vector3 at, Vector3 dir, float speed, float spread, Color color, float size = 1, float around = 0)
        {
            for (int i = 0; i < count; i++)
            {
                var v = (dir + Random.insideUnitSphere * spread).normalized * speed * Random.Range(0.35f, 1f);
                var p = new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * around, velocity = v, startColor = color };
                if (size != 1) p.startSize = Random.Range(ps.main.startSize.constantMin, ps.main.startSize.constantMax) * size;
                ps.Emit(p, 1);
            }
        }
        public static void Light(Vector3 at, Color color, float power, float range, float life)
        {
            var f = I; if (f.flashes.Count > 10) return;
            var l = f.spareLights.Count > 0 ? f.spareLights.Pop() : new GameObject("Flash").AddComponent<Light>();
            l.transform.SetParent(f.transform); l.gameObject.SetActive(true); l.type = LightType.Point; l.shadows = LightShadows.None; l.transform.position = at; l.color = color; l.range = range; l.intensity = power;
            f.flashes.Add(new Flash { L = l, Life = life, Power = power });
        }
        public static void Trace(Vector3 a, Vector3 b, Color color, float width, float life)
        {
            var f = I; var r = f.spare.Count > 0 ? f.spare.Pop() : null;
            if (!r) { r = new GameObject("Beam").AddComponent<LineRenderer>(); r.transform.SetParent(f.transform); r.sharedMaterial = GameAssets.Mat("FxBeam"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.numCapVertices = 3; r.textureMode = LineTextureMode.Stretch; }
            r.gameObject.SetActive(true); r.positionCount = 2; r.SetPosition(0, a); r.SetPosition(1, b);
            f.lines.Add(new Line { R = r, Life = life, Width = width, Color = color });
        }
        public static void Beam(Vector3 a, Vector3 b, Style s)
        {
            var c = Of(s);
            if (s == Style.Bullet) { Trace(a, b, c * 1.4f, 0.05f, 0.07f); return; }
            float w = s == Style.Ally ? 0.16f : s == Style.Volen ? 0.62f : 0.3f; Trace(a, b, c * 2.2f, w, s == Style.Volen ? 0.34f : 0.2f); Trace(a, b, Color.white * 2.4f, w * 0.33f, s == Style.Volen ? 0.22f : 0.13f);
            Light(a, c, 95, 15, 0.12f);
        }
        public static void Muzzle(Vector3 at, Vector3 dir, Style s)
        {
            var c = Of(s); Emit(I.fire, s == Style.Bullet ? 3 : 4, at, dir, 3, 0.4f, c * 1.6f, 0.45f); Emit(I.sparks, 8, at, dir, 22, 0.35f, c * 2); Light(at, c, 60, 12, 0.09f);
        }
        public static void Impact(Vector3 at, Vector3 normal, Style s)
        {
            var c = Of(s); bool small = s == Style.Bullet;
            Emit(I.sparks, small ? 3 : 18, at, normal, small ? 12 : 20, 0.9f, Color.Lerp(c, Color.white, 0.35f) * 2.2f);
            if (small) return;
            Emit(I.smoke, 3, at, normal, 2.5f, 0.6f, new Color(0.42f, 0.44f, 0.48f, 0.35f), 0.7f); Light(at, c, 130, 12, 0.16f);
        }
        public static void Explosion(Vector3 at, float size)
        {
            Emit(I.fire, (int)(12 * size), at, Vector3.up, 7 * size, 1.4f, new Color(1.9f, 0.95f, 0.36f), size, 0.6f * size); Emit(I.sparks, (int)(26 * size), at, Vector3.up, 26, 1.3f, new Color(2f, 1.3f, 0.6f));
            Emit(I.smoke, (int)(10 * size), at, Vector3.up, 4 * size, 1.2f, new Color(0.2f, 0.2f, 0.22f, 0.55f), 1.1f * size, 0.8f * size); Light(at, new Color(1f, 0.62f, 0.3f), 900 * size, 30 * size, 0.3f);
            CameraRig.Shake(at, 0.8f * size, 60);
        }
        public static void PartBreak(Vector3 at)
        {
            Emit(I.sparks, 46, at, Vector3.up, 24, 1.5f, new Color(2f, 1.5f, 0.8f)); Emit(I.chips, 16, at, Vector3.up, 9, 1.2f, new Color(0.5f, 0.52f, 0.56f)); Emit(I.fire, 7, at, Vector3.up, 4, 1.2f, new Color(1.8f, 0.9f, 0.4f), 0.8f); Emit(I.smoke, 9, at, Vector3.up, 3, 1, new Color(0.28f, 0.28f, 0.3f, 0.6f));
            Light(at, new Color(1f, 0.7f, 0.4f), 420, 20, 0.25f); CameraRig.Shake(at, 0.5f, 45);
        }
        /// <summary>들이받힌 기체에서 튀는 전기</summary>
        public static void Jolt(Vector3 at) { Emit(I.sparks, 7, at, Vector3.up * 0.3f, 13, 1.6f, new Color(0.7f, 1.4f, 2.4f), 0.75f); Light(at, new Color(0.5f, 0.8f, 1f), 110, 11, 0.09f); }
        /// <summary>쇳덩이끼리 부딪쳤다</summary>
        public static void Ram(Vector3 at, Vector3 dir)
        {
            Emit(I.sparks, 44, at, dir * 0.5f + Vector3.up * 0.4f, 23, 1.3f, new Color(2.2f, 1.5f, 0.7f)); Emit(I.chips, 14, at, dir + Vector3.up * 0.5f, 11, 1, new Color(0.5f, 0.52f, 0.56f)); Emit(I.smoke, 10, at, Vector3.up * 0.4f, 6, 1.4f, new Color(0.5f, 0.52f, 0.56f, 0.4f), 1.2f, 0.6f); Light(at, new Color(1f, 0.75f, 0.45f), 200, 18, 0.14f); CameraRig.Shake(at, 0.45f, 40);
        }
        public static void Dash(Mech m, Vector3 dir)
        {
            var back = m.Rig["Back"] ? m.Rig["Back"].position : m.Center; Emit(I.fire, 16, back, -dir, 18, 0.3f, new Color(0.5f, 1.2f, 2f), 0.85f, 0.5f); Emit(I.smoke, 11, m.transform.position + Vector3.up * 0.4f, -dir, 9, 0.6f, new Color(0.55f, 0.58f, 0.62f, 0.34f), 1.1f, 0.6f); Emit(I.sparks, 12, m.transform.position + Vector3.up * 0.2f, -dir, 14, 0.4f, new Color(1.6f, 1.1f, 0.6f), 0.8f, 0.5f);
            Light(back, new Color(0.45f, 0.8f, 1f), 150, 18, 0.28f);
        }
        static readonly Color Grit = new Color(0.46f, 0.48f, 0.52f, 0.3f), Water = new Color(0.45f, 0.52f, 0.62f, 0.7f);
        /// <summary>한 걸음. 낮은 쪽 발밑에서 물과 흙이 옆으로 튄다</summary>
        public static void Step(MechRig rig, float k)
        {
            Transform l = rig["AnkleL"], r = rig["AnkleR"]; if (!l || !r) return; var at = (l.position.y < r.position.y ? l : r).position + Vector3.down * 0.35f; Ring(at, 7, 4.2f, 0.45f * k); Emit(I.sparks, 5, at, Vector3.up, 4.5f, 1.1f, Water, 0.7f, 0.4f);
        }
        /// <summary>착지와 쓰러짐. 바닥을 따라 먼지가 둥글게 퍼진다</summary>
        public static void Slam(Vector3 at, float k) { Ring(at + Vector3.up * 0.2f, 16, 8 + 3 * k, 0.8f * k); Emit(I.sparks, (int)(14 * k), at, Vector3.up, 9, 1.1f, Water, 0.8f, 1); Emit(I.chips, (int)(6 * k), at, Vector3.up, 6, 0.8f, new Color(0.3f, 0.31f, 0.33f), 0.7f, 0.8f); }
        static void Ring(Vector3 at, int n, float speed, float size)
        {
            for (int i = 0; i < n; i++) { var d = Quaternion.Euler(0, (i + Random.value) * 360f / n, 0) * Vector3.forward; Emit(I.smoke, 1, at + d * 0.5f, d + Vector3.up * 0.12f, speed, 0.12f, Grit, size); }
        }
        /// <summary>분사를 처음 켤 때 한 번 크게 터지는 불꽃</summary>
        public static void Ignite(Vector3 at, Vector3 back) { Emit(I.fire, 5, at, Vector3.down * 0.4f + back, 9, 0.3f, new Color(0.5f, 1.1f, 1.9f), 0.5f, 0.2f); Emit(I.smoke, 3, at, back + Vector3.up * 0.15f, 6, 0.5f, Grit, 0.7f, 0.3f); Light(at, new Color(0.45f, 0.8f, 1f), 110, 10, 0.16f); }
        /// <summary>발을 끌며 멈출 때 발밑에서 튀는 불꽃과 먼지</summary>
        public static void Skid(Vector3 at, Vector3 move, float dt)
        {
            float k = Mathf.Clamp01(move.magnitude / 20), n = dt * 70 * k; if (Random.value < n) Emit(I.sparks, 2, at, move.normalized + Vector3.up * 0.35f, 12 * k + 3, 0.3f, new Color(1.9f, 1.15f, 0.45f), 0.8f, 0.15f); if (Random.value < n * 0.4f) Emit(I.smoke, 1, at, move.normalized * 0.6f + Vector3.up * 0.2f, 5, 0.5f, Grit, 0.6f, 0.3f);
        }
        public static void Dust(Vector3 at, float k) => Emit(I.smoke, Mathf.Max(1, (int)(3 * k)), at, Vector3.up * 0.4f, 2.6f, 1, new Color(0.5f, 0.53f, 0.58f, 0.22f), 0.55f);
        public static void Splash(Vector3 at, int n) => Emit(I.sparks, n, at, Vector3.up, 5, 0.8f, new Color(0.45f, 0.52f, 0.62f, 0.7f), 0.7f);
        public static void Steam(Vector3 at, Vector3 dir, float k) { if (Random.value < k) Emit(I.steam, 1, at, dir, 5.5f, 0.25f, new Color(0.86f, 0.92f, 1f, 0.42f)); }
        /// <summary>엔진에서 새는 검은 연기</summary>
        public static void Fume(Vector3 at, float k) => Emit(I.smoke, 1, at, Vector3.up, 2.4f, 0.35f, new Color(0.13f, 0.13f, 0.14f, 0.3f + 0.3f * k), 0.7f + 0.5f * k, 0.3f);
        public static void Jet(Vector3 at, Vector3 dir, float k) { if (Random.value < k) Emit(I.fire, 1, at, dir, 7, 0.12f, new Color(0.35f, 0.8f, 1f, 0.5f), 0.15f); }
        public static void Shutdown(Mech m) { Emit(I.smoke, 12, m.Center, Vector3.up, 2.5f, 0.8f, new Color(0.3f, 0.31f, 0.34f, 0.5f), 1, 0.8f); Emit(I.sparks, 22, m.Center, Vector3.up, 12, 1.2f, new Color(1f, 1.4f, 2f)); }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                var l = lines[i]; l.Age += dt; float k = 1 - l.Age / l.Life;
                if (k <= 0) { l.R.gameObject.SetActive(false); spare.Push(l.R); lines.RemoveAt(i); continue; }
                l.R.startWidth = l.R.endWidth = l.Width * (0.35f + 0.65f * k); var c = l.Color * k; c.a = k; l.R.startColor = l.R.endColor = c;
            }
            for (int i = flashes.Count - 1; i >= 0; i--)
            {
                var f = flashes[i]; f.Age += dt; float k = 1 - f.Age / f.Life;
                if (k <= 0) { f.L.gameObject.SetActive(false); spareLights.Push(f.L); flashes.RemoveAt(i); continue; }
                f.L.intensity = f.Power * k * k;
            }
        }
        void OnDestroy() { if (it == this) it = null; }
    }

    /// <summary>적의 예고 표시: 붉은 조준선과 바닥 원</summary>
    public sealed class Telegraph
    {
        LineRenderer line; GameObject ring; Material mat;
        public void Aim(Vector3 from, Vector3 to, float progress)
        {
            if (!line)
            {
                line = new GameObject("AimLine").AddComponent<LineRenderer>(); line.sharedMaterial = GameAssets.Mat("FxBeam"); line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            line.gameObject.SetActive(true); line.positionCount = 2; line.SetPosition(0, from); line.SetPosition(1, to);
            float blink = progress > 0.7f ? (Mathf.Repeat(Time.time * 14, 1) < 0.5f ? 1 : 0.25f) : 0.65f; var c = Settings.Enemy * (1.6f * blink); c.a = blink;
            line.startColor = line.endColor = c; line.startWidth = 0.05f + 0.05f * progress; line.endWidth = 0.1f + 0.1f * progress;
        }
        public void Ring(Vector3 at, float radius, float progress)
        {
            if (!ring)
            {
                ring = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(ring.GetComponent<Collider>()); ring.name = "AimRing";
                var r = ring.GetComponent<MeshRenderer>(); mat = new Material(GameAssets.Mat("FxRing")); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            ring.SetActive(true); ring.transform.SetPositionAndRotation(at + Vector3.up * 0.12f, Quaternion.Euler(90, 0, 0)); ring.transform.localScale = Vector3.one * radius * 2;
            var c = Settings.Enemy * (0.9f + 1.2f * progress); c.a = 0.45f + 0.5f * progress; mat.SetColor("_BaseColor", c); mat.SetFloat("_Fill", progress);
        }
        public void HideLine() { if (line) line.gameObject.SetActive(false); }
        public void HideRing() { if (ring) ring.SetActive(false); }
        public void Clear() { if (line) Object.Destroy(line.gameObject); if (ring) Object.Destroy(ring); if (mat) Object.Destroy(mat); }
    }
}
