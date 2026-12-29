using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>장대에 건 등불 하나. 사람은 그리지 않고 등불만 보인다. 걸을 때는 흔들리고, 서면 정한 곳을 비춘다. 낮의 눈밭에서도 보이게 어두운 갓이 있다</summary>
    public sealed class Torch : MonoBehaviour
    {
        const float High = 1.75f; Light ray, near; Transform glow; readonly List<Vector3> way = new List<Vector3>(); Vector3 look; float seed, speed; public bool There => way.Count == 0;
        public static Torch Put(Vector3 at, Transform parent, Color? tint = null)
        {
            var c = tint ?? new Color(1, 0.55f, 0.2f); var t = new GameObject("Torch").AddComponent<Torch>(); t.transform.SetParent(parent, false); t.seed = Random.value * 50; t.transform.position = Ground(at) + Vector3.up * High; t.look = at + Vector3.forward * 4;
            t.ray = Lamp(t.transform, LightType.Spot, c, 22, 60); t.ray.spotAngle = 38; t.ray.innerSpotAngle = 14; t.near = Lamp(t.transform, LightType.Point, c, 3.5f, 1.6f); t.glow = new GameObject("Glow").transform; t.glow.SetParent(t.transform, false); Disc(t.glow, 0.34f, c, 2.2f); Disc(t.glow, 1.4f, c, 0.35f); t.Body(); return t;
        }
        Transform pole; static Material iron;
        /// <summary>장대와 갓, 등의 통. 등불이 기울어도 장대는 선다</summary>
        void Body()
        {
            if (!iron) iron = new Material(Resources.Load<Material>("Fx/Horn")) { name = "Lantern", color = new Color(0.055f, 0.06f, 0.065f) }; pole = new GameObject("Pole").transform; pole.SetParent(transform, false);
            void Piece(PrimitiveType kind, Vector3 at, Vector3 size) { var g = GameObject.CreatePrimitive(kind); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(pole, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = iron; }
            Piece(PrimitiveType.Cylinder, new Vector3(0, -High / 2 + 0.2f, 0), new Vector3(0.055f, High / 2 + 0.1f, 0.055f)); Piece(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.24f, 0.15f, 0.24f)); Piece(PrimitiveType.Cylinder, new Vector3(0, 0.18f, 0), new Vector3(0.34f, 0.03f, 0.34f)); Piece(PrimitiveType.Cylinder, new Vector3(0, -0.17f, 0), new Vector3(0.3f, 0.02f, 0.3f));
        }
        static Light Lamp(Transform to, LightType type, Color c, float range, float power) { var l = new GameObject(type.ToString()).AddComponent<Light>(); l.transform.SetParent(to, false); l.type = type; l.color = c; l.range = range; l.intensity = power; l.shadows = LightShadows.None; return l; }
        /// <summary>전구나 둘레의 번짐. 카메라를 보는 둥근 빛이다</summary>
        public static Material Disc(Transform to, float size, Color c, float power)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.transform.SetParent(to, false); q.transform.localScale = Vector3.one * size; var r = q.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.material = new Material(GameAssets.Mat("FxFlare")); r.material.SetFloat("_Shape", 0); r.material.SetColor("_BaseColor", new Color(c.r * power, c.g * power, c.b * power, 1)); return r.material;
        }
        public void Walk(float pace, Vector3 then, params Vector3[] to) { speed = pace; look = then; way.Clear(); way.AddRange(to); }
        static Vector3 Ground(Vector3 p) => Physics.Raycast(new Vector3(p.x, p.y + 3, p.z), Vector3.down, out var h, 9, Layers.WorldMask) ? h.point : p;
        void Update()
        {
            float dt = Time.deltaTime, t = Time.time * 5.5f + seed; var at = transform.position - Vector3.up * High; Vector3 aim;
            if (way.Count > 0) { var to = way[0]; var d = to - at; d.y = 0; if (d.magnitude < 0.3f) way.RemoveAt(0); at = Ground(at + Vector3.ClampMagnitude(d, speed * dt)); aim = d.sqrMagnitude > 0.01f ? d.normalized + Vector3.down * 0.35f + Vector3.right * (Mathf.Sin(t) * 0.12f) : transform.forward; at.y = Mathf.Lerp(transform.position.y - High, at.y, 1 - Mathf.Exp(-10 * dt)); }
            else aim = look - transform.position + new Vector3(Mathf.PerlinNoise(t * 0.12f, seed) - 0.5f, Mathf.PerlinNoise(seed, t * 0.12f) - 0.5f, 0) * 0.5f;
            transform.position = at + Vector3.up * High; if (aim.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(aim), 1 - Mathf.Exp(-5 * dt));
        }
        void LateUpdate() { pole.rotation = There ? Quaternion.identity : Quaternion.Euler(Mathf.Sin(Time.time * 5.5f + seed) * 5, 0, Mathf.Sin(Time.time * 2.7f + seed) * 4); var c = Camera.main; if (!c) return; glow.rotation = c.transform.rotation; glow.position = transform.position + (c.transform.position - transform.position).normalized * 0.2f; /* 통 앞에서 빛난다 */ }
    }
}
