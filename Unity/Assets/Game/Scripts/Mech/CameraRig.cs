using UnityEngine;

namespace Ceasefire
{
    /// <summary>어깨 너머 카메라. 화면 가운데가 가리키는 곳을 조준점으로 준다.</summary>
    public sealed partial class CameraRig : MonoBehaviour
    {
        public static CameraRig I { get; private set; }
        public Mech Target; public float Yaw, Pitch = -4; public Camera Cam { get; private set; }
        public Vector3 AimPoint { get; private set; } public HitArea AimAt { get; private set; }
        static readonly Vector3 Offset = new Vector3(3.2f, 1.6f, -10.6f); const float Focus = 3.0f, BoostFov = 66; public const float Fov = 57;
        float fov = Fov, kick, distance = 10.6f, dashKick, dip, dipSpeed, push, pushSpeed; Vector3 focus; float trauma;
        /// <summary>정조준의 배율. 휠로 두 단계를 고른다</summary>
        public float Zoom => far ? Balance.Gun("ZoomFar") : Balance.Gun("Zoom"); bool far, tight; float climb, sway, climbAt; float Sights => PlayerPilot.I && PlayerPilot.I.Mech == Target ? PlayerPilot.I.Sights : 0; float Calm => Mathf.Lerp(1, 0.4f / (far ? 1.7f : 1), Sights);

        // ---- 이어 찍기: 장면이 비추던 자리에서 어깨 뒤로 미끄러져 돌아온다
        Vector3 shotAt; Quaternion shotLook; float shotFov, shotSince = -9, shotTime = 1;
        /// <summary>장면이 끝났다. 가까우면 지금 자리에서 어깨 뒤로 미끄러지고, 멀거나 벽 너머면 바로 바꾼다</summary>
        public void Return(float time = 0.9f)
        {
            var at = transform.position; var look = transform.rotation; float lens = Cam.fieldOfView; enabled = true; shotSince = -9; fov = Fov; Snap(); var to = transform.position; if (time <= 0 || Vector3.Distance(at, to) > 24 || Physics.Linecast(at, to, Layers.WorldMask)) { Bright.Cut(); return; }
            shotAt = at; shotLook = look; shotFov = lens; shotTime = time; shotSince = Time.time; Place(0);
        }
        /// <summary>등 뒤의 큰일. 단추를 누르고 있는 동안만 그쪽을 본다</summary>
        [System.NonSerialized] public Vector3? Behind; public bool Looking => glance > 0.01f; float glance;
        /// <summary>무거운 것을 받치는 동안 어깨 바로 뒤로 다가간다(0~1). 위에 얹힌 것에 가려지지 않는다</summary>
        [System.NonSerialized] public float Close; float close;

        void Awake() { I = this; Cam = GetComponent<Camera>(); }
        void OnDestroy() { if (I == this) I = null; }
        void OnDisable() { ShowAll(); if (Target) Veil(false); veiled = null; see = 0; See(0); } // 대화 장면이 카메라를 가져갈 때
        public static void Shake(Vector3 at, float power, float range)
        {
            if (!I) return; float k = power * Finisher.Calm * Mathf.Clamp01(1 - Vector3.Distance(at, I.transform.position) / range);
            I.trauma = Mathf.Min(1, I.trauma + k);
        }
        public static void Bump(float power) { if (I) I.trauma = Mathf.Min(1, I.trauma + power); }
        /// <summary>발을 디디거나 쏠 때 화면이 한 번 눌렸다 돌아온다. 떨림과 달리 천천히 한 번만 움직인다</summary>
        public static void Thump(Vector3 at, float power, float range) { if (I) I.Dip(power * Mathf.Clamp01(1 - Vector3.Distance(at, I.transform.position) / range)); }
        public void Dip(float meters) => dipSpeed -= meters * 30 * Settings.Shake;
        public void Push(float meters) => pushSpeed -= meters * 34 * Settings.Shake;
        public void Kick(float up) => kick += up;
        /// <summary>쏠수록 총구가 들린다. 마우스를 내려 누르거나 쏘기를 멈추면 돌아온다</summary>
        public void Climb(float up, float side) { climb = Mathf.Min(climb + up, 5); sway += side; climbAt = Time.time + 0.22f; }
        float tilt, lean; // lean은 처형하는 동안 살짝 다가간 정도. 보는 쪽은 언제나 플레이어의 것이다
        /// <summary>칼을 휘두르는 쪽으로 화면이 기운다</summary>
        public void Tilt(float degrees) => tilt += degrees * Settings.Shake;
        public void DashKick() => dashKick = Balance.DashFov * 0.55f;
        public void Snap() { if (Target) { focus = Target.transform.position + Vector3.up * Focus; distance = -Offset.z; Place(0); } }

        void LateUpdate()
        {
            if (!Target) return;
            float dt = Time.deltaTime; lean = Mathf.Lerp(lean, Finisher.On ? Settings.Shake : 0, 1 - Mathf.Exp(-6 * Time.unscaledDeltaTime));
            if (dt > 0)
            {
                var input = GameInput.Now; float slow = Cam.fieldOfView / Fov;
                bool back = Behind.HasValue && input.Back; glance = Mathf.MoveTowards(glance, back ? 1 : 0, dt / 0.28f); close = Mathf.MoveTowards(close, Close, dt / 0.7f); if (back) input.Look = Vector2.zero; // 돌아보는 동안에는 보던 쪽을 그대로 둔다
                Yaw += input.Look.x * slow * Assist(input); float down = input.Look.y * slow; if (down < 0 && climb > 0) { float took = Mathf.Min(climb, -down); climb -= took; down += took; } Pitch = Mathf.Clamp(Pitch + down, -48, 58);
                if (Mathf.Abs(input.Zoom) > 0.01f && Sights > 0.3f && far != input.Zoom > 0) { far = input.Zoom > 0; Sound.Ui("ui_move", 0.7f); } if (Time.time > climbAt) { climb = Mathf.Lerp(climb, 0, 1 - Mathf.Exp(-7 * dt)); sway = Mathf.Lerp(sway, 0, 1 - Mathf.Exp(-7 * dt)); }
                kick = Mathf.Lerp(kick, 0, 1 - Mathf.Exp(-6 * dt)); dashKick = Mathf.MoveTowards(dashKick, 0, 15 * dt);
                // 카메라가 한 박자 늦게 따라가서, 기체가 붙을 때는 앞서 나가고 멈출 때는 다가온다
                var to = Target.transform.position + Vector3.up * Focus; focus = Vector3.Lerp(focus, to, 1 - Mathf.Exp(-9.5f * dt));
                var turn = Quaternion.Euler(0, Yaw, 0); var lag = Quaternion.Inverse(turn) * (focus - to); lag = new Vector3(Mathf.Clamp(lag.x, -1.3f, 1.3f), Mathf.Clamp(lag.y, -1.1f, 1.1f), Mathf.Clamp(lag.z, -2.6f, 1.8f)); focus = to + turn * lag;
                tilt = Mathf.Lerp(tilt, 0, 1 - Mathf.Exp(-7 * dt)); Spring(ref dip, ref dipSpeed, 11, dt); Spring(ref push, ref pushSpeed, 12, dt); trauma = Mathf.MoveTowards(trauma, 0, 1.35f * dt);
            }
            Place(dt); Unblock(); See(dt);
        }
        static readonly int seeEye = Shader.PropertyToID("_SeeEye"), seeBody = Shader.PropertyToID("_SeeBody"), seeAim = Shader.PropertyToID("_SeeAim"); float see, heldAt;
        /// <summary>카메라와 내 기체 사이, 조준선의 앞부분에 걸린 구조물을 솎아 내게 한다(Surface.hlsl). 조준이 건너뛰는 거리까지만이라 탄이 막히는 곳과 보이는 곳은 바뀌지 않는다</summary>
        void See(float dt)
        {
            see = enabled ? Mathf.MoveTowards(see, 1, dt / 0.25f) : 0; if (see <= 0 || !Target) { Shader.SetGlobalVector(seeBody, Vector4.zero); Shader.SetGlobalVector(seeAim, Vector4.zero); return; }
            Vector3 at = transform.position, body = Target.transform.position + Vector3.up * 2.7f, aim = at + transform.forward * distance; float mine = glance > 0 || close > 0.5f || veiled != null ? 0 : see; // 뒤를 돌아볼 때와 기체를 감췄을 때는 그대로 둔다
            Shader.SetGlobalVector(seeEye, new Vector4(at.x, at.y, at.z, Target.transform.position.y + 0.25f)); Shader.SetGlobalVector(seeBody, new Vector4(body.x, body.y, body.z, mine)); Shader.SetGlobalVector(seeAim, new Vector4(aim.x, aim.y, aim.z, glance > 0 || close > 0.5f ? 0 : see));
        }
        float Assist(GameInput.State s) => AimAt && AimAt.Owner.Hostile && !AimAt.Owner.Stopped ? 1 - (GameInput.UsingPad ? 0.45f : 0.12f) * Settings.Assist : 1; // 적 위에서는 살짝 무거워진다

        static void Spring(ref float x, ref float v, float w, float dt) { int n = Mathf.Max(1, Mathf.CeilToInt(dt * 120)); float h = dt / n; for (int i = 0; i < n; i++) { v += (-w * w * x - 1.5f * w * v) * h; x += v * h; } }
        /// <summary>벽에 막히지 않는 어깨 자리와 물러설 거리. 몸이 서 있는 빈 곳에서 출발해 한 단계씩 벽을 확인한다. 벽 속에서 출발한 검사는 그 벽을 보지 못한다</summary>
        public static Vector3 Fit(Vector3 body, Vector3 focus, Quaternion look, out float back)
        {
            var from = Slide(body, focus); var side = Slide(from, from + look * new Vector3(Offset.x, Offset.y, 0)); back = Room(side, look);
            // 승강대나 정비소처럼 속이 빈 구조물은 충돌 상자가 겉모양보다 작다. 기체가 거의 다 가려지면 보일 때까지 다가가고, 그래도 안 되면 어깨 옆에서 등 뒤로 모은다. 기둥이나 난간 하나에는 움직이지 않는다
            var yaw = Quaternion.Euler(0, look.eulerAngles.y, 0); if (Near(body, yaw, side, look, ref back)) return side;
            for (int i = 0; i < 2; i++) { var s = i == 0 ? Vector3.Lerp(from, side, 0.35f) : Vector3.Lerp(body, side, 0.15f); float b = Room(s, look); if (Near(body, yaw, s, look, ref b)) { back = b; return s; } }
            return side;
        }
        static float Room(Vector3 side, Quaternion look) => Physics.SphereCast(side, 0.85f, look * Vector3.back, out var h, -Offset.z, Layers.WorldMask) ? h.distance : -Offset.z;
        /// <summary>기체가 보일 때까지 거리를 줄인다. 끝까지 안 보이면 false</summary>
        static bool Near(Vector3 body, Quaternion yaw, Vector3 side, Quaternion look, ref float back)
        {
            float least = Mathf.Min(1.4f, back); while (Hidden(body, yaw, side + look * Vector3.back * back) || Covered(side, look, back)) { if (back <= least) return false; back = Mathf.Max(least, back - 0.7f); } return true;
        }
        static readonly Vector3[] Body = { new Vector3(0, -0.4f, 0), new Vector3(0, 1.2f, 0), new Vector3(0, -1.8f, 0), new Vector3(1.1f, -0.4f, 0), new Vector3(-1.1f, -0.4f, 0) };
        /// <summary>몸의 다섯 곳 가운데 넷 이상이 구조물에 가렸는지. 면은 앞쪽만 맞으므로 양쪽에서 본다</summary>
        static bool Hidden(Vector3 body, Quaternion yaw, Vector3 eye)
        {
            int n = 0; foreach (var b in Body) { var at = body + yaw * b; if (Physics.Linecast(at, eye, 1 << Layers.Sight) || Physics.Linecast(eye, at, 1 << Layers.Sight)) n++; } return n >= 4;
        }
        /// <summary>화면 한가운데, 곧 조준원이 가렸는지. 다섯 줄 가운데 둘 이상 막혀야 가린 것으로 보아, 가는 기둥에는 움직이지 않는다</summary>
        static bool Covered(Vector3 side, Quaternion look, float back)
        {
            int n = 0; for (int i = -2; i <= 2; i++) { var at = side + look * new Vector3(i * 0.45f, 0, 0); var eye = at + look * Vector3.back * back; if (Physics.Linecast(at, eye, 1 << Layers.Sight) || Physics.Linecast(eye, at, 1 << Layers.Sight)) n++; } return n >= 2;
        }
        Renderer[] veiled;
        /// <summary>구석에 몰려 카메라가 기체 속으로 들어가면 내 기체를 잠시 그리지 않는다</summary>
        void Veil(bool on)
        {
            if (on == (veiled != null)) return; if (on) veiled = Target.GetComponentsInChildren<Renderer>(true); foreach (var r in veiled) if (r) r.forceRenderingOff = on; if (!on) veiled = null;
        }
        static Vector3 Slide(Vector3 from, Vector3 to) { var d = to - from; float n = d.magnitude; return n > 0.001f && Physics.SphereCast(from, 0.95f, d / n, out var h, n, Layers.WorldMask) ? from + d / n * h.distance : to; }
        void Place(float dt)
        {
            var look = Quaternion.Euler(-Pitch - kick - climb, Yaw + sway, 0); var side = Fit(Target.transform.position + Vector3.up * Focus, focus, look, out float want); float sights = Sights; want = Mathf.Min(want, Mathf.Lerp(-Offset.z, Balance.Gun("Near"), sights));
            var aside = side - Target.transform.position; aside.y = 0; tight = sights > 0.4f && aside.magnitude < (tight ? 2.8f : 2.5f); if (tight) want = Mathf.Min(want, 0.6f); // 벽에 붙어 카메라가 안쪽으로 밀리면 내 어깨가 조준점을 가린다. 앞으로 나와 겨눈다
            if (want < distance) { if (want < distance - 0.05f) heldAt = Time.time; distance = want; } // 막히면 바로 당기고, 트이면 잠깐 두었다가 0.2초쯤에 걸쳐 돌아온다. 모서리를 스칠 때 앞뒤로 튀지 않는다
            else if (sights > 0.02f || Time.time > heldAt + 0.12f) distance = Mathf.Lerp(distance, want, 1 - Mathf.Exp(-(sights > 0.02f ? 14 : 6) * Mathf.Max(dt, 0.0001f)));
            transform.SetPositionAndRotation(side + look * Vector3.back * Mathf.Max(Mathf.Min(1, distance), distance * (1 - 0.14f * lean) - push * Calm) + Vector3.up * (Mathf.Clamp(dip, -0.9f, 0.5f) * Calm), look);
            float gap = Vector3.Distance(transform.position, Target.transform.position + Vector3.up * Focus); Veil(tight || gap < (veiled != null ? 2.4f : 2f));
            float shake = trauma * trauma * Settings.Shake * Calm;
            if (shake > 0)
            {
                float t = Time.time * 15; transform.position += look * new Vector3(Mathf.PerlinNoise(t, 0) - 0.5f, Mathf.PerlinNoise(0, t) - 0.5f, 0) * (shake * 1.1f);
                transform.rotation = look * Quaternion.Euler((Mathf.PerlinNoise(t, 9) - 0.5f) * 3.4f * shake, 0, (Mathf.PerlinNoise(9, t) - 0.5f) * 4.5f * shake);
            }
            float to = Target.Boosting ? BoostFov : Fov; if (sights > 0) to = Mathf.Lerp(to, 2 * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(Fov / 2 * Mathf.Deg2Rad) / Zoom), sights); fov = Mathf.Lerp(fov, to, 1 - Mathf.Exp(-(sights > 0 || fov < Fov - 1 ? 16 : 3.2f) * Mathf.Max(dt, 0.0001f))); Cam.fieldOfView = fov + dashKick - 3 * lean; if (Mathf.Abs(tilt) > 0.01f) transform.rotation *= Quaternion.Euler(0, 0, tilt);

            // 조준점: 카메라에서 기체 앞쪽부터 찾는다
            float skip = distance + 1.5f; var from = transform.position + look * Vector3.forward * skip; AimAt = null;
            if (Shots.Ray(from, look * Vector3.forward, 300, Target, out var hit, out var area)) { AimPoint = hit.point; AimAt = area; }
            else AimPoint = from + look * Vector3.forward * 300;
            // 자동 조준: 바로 옆을 스치는 조준을 살짝 당긴다
            if (!AimAt && Settings.Assist > 0 && Shots.Ray(from, look * Vector3.forward, 260, Target, out _, out var near, false, 0.35f + 0.55f * Settings.Assist * (GameInput.UsingPad ? 1.6f : 1)) && near) { AimAt = near; AimPoint = near.GetComponent<Collider>().bounds.center; }
            if (close > 0) Draw_(close); if (glance > 0) Glance(); float back = (Time.time - shotSince) / shotTime; if (back >= 1) return; back = Mathf.SmoothStep(0, 1, back); transform.SetPositionAndRotation(Vector3.Lerp(shotAt, transform.position, back), Quaternion.Slerp(shotLook, transform.rotation, back)); Cam.fieldOfView = Mathf.Lerp(shotFov, Cam.fieldOfView, back);
        }
        // 어깨 바로 뒤. 위에 얹힌 것이 화면을 덮지 않게 낮게 붙는다
        void Draw_(float k)
        {
            k = Mathf.SmoothStep(0, 1, k); var look = Quaternion.Euler(-Mathf.Clamp(Pitch, -16, 40), Yaw, 0); var at = Target.transform.position + Vector3.up * 2.9f + look * new Vector3(2.7f, 0.1f, -6.6f); at.y = Mathf.Max(at.y, Target.transform.position.y + 0.9f);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, at, k), Quaternion.Slerp(transform.rotation, look * Quaternion.Euler(0, -4, 0), k)); Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, 62, k); if (k > 0.5f) Veil(false);
        }
        // 보던 쪽에서 등 뒤로 돌아간다. 카메라가 기체 둘레를 돈다
        void Glance()
        {
            if (!(Behind is Vector3 b)) { glance = 0; return; } float k = Mathf.SmoothStep(0, 1, glance); var body = Target.transform.position + Vector3.up * Focus; var to = Quaternion.LookRotation(b - body).eulerAngles; var look = Quaternion.Euler(Mathf.Lerp(-Pitch, Mathf.Clamp(Mathf.DeltaAngle(0, to.x), -30, 25), k), Yaw + Mathf.DeltaAngle(Yaw, to.y - 5) * k, 0);
            var side = Fit(body, focus, look, out float room); transform.SetPositionAndRotation(side + look * Vector3.back * room, look);
        }
    }
}
