using System;
using System.Collections;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 복구 보행기의 앞이 트인 운전석. 눈높이에서 보며 걷고, 작업등과 크레인만 쓴다. 무기도 열도 없다.
    /// 운전석 틀은 몸통을 따라 돌고, 고개(카메라)는 그 안에서 먼저 돌아간다. 틀은 장면에 놓여 있고 편집기의 OctoberMission이 만든다.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public sealed class Cockpit : MonoBehaviour
    {
        public static Cockpit I { get; private set; }
        public WorkLamp Lamp; public Transform Boom, Cable, Note; public Camera Cam { get; private set; } public Mech Body { get; private set; }
        /// <summary>조종을 받는지, 걸을 수 있는지(크레인을 쓸 때는 고개만 돌린다), 대화 장면이 카메라를 가져갔는지</summary>
        [NonSerialized] public bool Control = true, Steer = true, Away; [NonSerialized] public float Yaw, Pitch, Roll;
        public const float Fov = 62, Neck = 105; static readonly Vector3 Eye = new Vector3(0, 3.3f, 0.55f), Shoulder = new Vector3(1.25f, 0.42f, 0.5f); /// <summary>접어 둔 크레인의 끝. 앞을 가리지 않게 오른쪽으로 뺀다</summary>
        public static readonly Vector3 Stowed = new Vector3(2.9f, 1.7f, 4.2f); const float Wire = 0.7f;
        Transform root; Vector3 rest; Vector3 held; float near = 1, fov = Fov, dip, dipSpeed, jolt, watchFov, reach; Func<Vector3> watch; Vector3? grip;

        void Awake() => I = this;
        void OnDestroy() { if (I == this) I = null; }
        /// <summary>보행기에 올라탄다. 내 몸은 그리지 않는다</summary>
        public void Ride(Mech body, float yaw)
        {
            Body = body; Cam = Camera.main; Yaw = yaw; Pitch = -2; root = body.Rig["Root"]; rest = body.transform.InverseTransformPoint(root.position); gameObject.SetActive(true); foreach (var r in body.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
            body.TurnRate = 95; body.TurnTime = 0.32f; body.TakenScale = 0; body.Pose.OnStep = () => { Sound.At("step_" + UnityEngine.Random.Range(1, 4), body.transform.position, 0.8f); dipSpeed -= 0.9f * Settings.Shake; Fx.Step(body.Rig, 0.6f); }; Snap();
        }
        public void Snap() { Place(); Arm(); }
        /// <summary>쇠가 부딪히거나 땅이 울린 충격</summary>
        public void Jolt(float power) { jolt = Mathf.Min(1.4f, jolt + power); dipSpeed -= power * 1.6f * Settings.Shake; }
        /// <summary>한곳을 바라보게 한다. null이면 조종을 돌려준다</summary>
        public void Watch(Func<Vector3> at, float zoom = Fov) { watch = at; watchFov = zoom; }
        /// <summary>크레인 갈고리를 걸 자리. null이면 접는다</summary>
        public void Grip(Vector3? at) => grip = at; public bool Gripping => reach > 0.98f;
        /// <summary>운전석에서 잰 자리</summary>
        public Vector3 Seat(float x, float y, float z) => transform.TransformPoint(new Vector3(x, y, z));

        void Update()
        {
            float dt = Time.deltaTime; if (!Body || dt <= 0) return; var s = Control && !Away ? GameInput.Now : default; float slow = fov / Fov, k = 1 - Mathf.Exp(-3.2f * dt);
            if (watch != null) { var to = watch() - (Away ? transform.position : Cam.transform.position); var want = Quaternion.LookRotation(to).eulerAngles; Yaw += Mathf.DeltaAngle(Yaw, want.y) * k; Pitch += Mathf.DeltaAngle(Pitch, -want.x) * k; }
            else { Yaw += s.Look.x * slow; float body = Body.transform.eulerAngles.y; if (!Steer) Yaw = body + Mathf.Clamp(Mathf.DeltaAngle(body, Yaw), -Neck, Neck); Pitch = Mathf.Clamp(Pitch + s.Look.y * slow, -48, 55); }
            var basis = Quaternion.Euler(0, Yaw, 0); if (Body.enabled && Steer) { Body.Wish = watch == null ? basis * new Vector3(s.Move.x, 0, s.Move.y) : Vector3.zero; Body.Facing = basis * Vector3.forward; } else Body.Wish = Vector3.zero; Body.AimPoint = Body.Center + Body.Facing * 30;
            fov = Mathf.Lerp(fov, watch != null ? watchFov : Fov, 1 - Mathf.Exp(-2.6f * dt)); jolt = Mathf.MoveTowards(jolt, 0, 1.5f * dt);
            int n = Mathf.Max(1, Mathf.CeilToInt(dt * 120)); float h = dt / n; for (int i = 0; i < n; i++) { dipSpeed += (-110 * dip - 13 * dipSpeed) * h; dip += dipSpeed * h; }
        }
        void LateUpdate() { if (!Body) return; Place(); Arm(); near = Mathf.Lerp(near, Near(), 1 - Mathf.Exp(-5 * Time.deltaTime)); Lamp.Dim(near); }
        /// <summary>앞에 가까운 벽이 있을 때 작업등을 얼마로 줄일지</summary>
        public float Near() { if (!Physics.SphereCast(transform.position - Vector3.up * 0.6f, 0.4f, transform.forward, out var h, 18, Layers.WorldMask)) return 1; float k = h.distance / 18; return Mathf.Clamp(k * k, 0.03f, 1); }
        void Place()
        {
            // 걸음에 따라 오르내리는 몸통을 따라간다. 멀미가 나지 않게 화면 흔들림 설정만큼만 받는다
            var bob = (Body.transform.InverseTransformPoint(root.position) - rest) * (0.7f * Settings.Shake); var tilt = Quaternion.Slerp(Quaternion.identity, root.localRotation, 0.35f * Settings.Shake); transform.SetPositionAndRotation(Body.transform.TransformPoint(Eye + bob) + Vector3.up * dip * 0.4f, Body.transform.rotation * tilt * Quaternion.Euler(0, 0, Roll));
            if (Away || !Cam) return; float t = Time.time * 14, j = jolt * jolt * Settings.Shake; Vector3 shake = new Vector3(Mathf.PerlinNoise(t, 0) - 0.5f, Mathf.PerlinNoise(0, t) - 0.5f, 0) * j;
            Cam.transform.SetPositionAndRotation(transform.position + Vector3.up * dip * 0.25f + transform.rotation * shake * 0.25f, Quaternion.Euler(-Pitch + shake.y * 7, Yaw + shake.x * 7, Roll)); Cam.fieldOfView = fov;
        }
        void Arm()
        {
            if (grip.HasValue) held = grip.Value; reach = Mathf.MoveTowards(reach, grip.HasValue ? 1 : 0, Time.deltaTime / 1.3f); float e = Mathf.SmoothStep(0, 1, reach); var tip = Vector3.Lerp(transform.TransformPoint(Stowed), held + Vector3.up * 3.4f, e); var hook = Vector3.Lerp(tip + Vector3.down * Wire, held, e);
            Stretch(Boom, transform.TransformPoint(Shoulder), tip); Stretch(Cable, tip, hook);
        }
        static void Stretch(Transform t, Vector3 a, Vector3 b) { var d = b - a; float n = d.magnitude; if (n < 0.01f) return; t.SetPositionAndRotation(a, Quaternion.LookRotation(d, Mathf.Abs(d.y) > n * 0.99f ? Vector3.forward : Vector3.up)); t.localScale = new Vector3(1, 1, n); }
    }
}
