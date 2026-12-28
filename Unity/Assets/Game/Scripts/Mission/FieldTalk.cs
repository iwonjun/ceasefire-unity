using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>싸움터 한가운데에서 벌어지는 대화. 전투 카메라를 멈추고 정해 둔 자리에서 비춘다.</summary>
    public sealed class FieldTalk : MonoBehaviour
    {
        Dictionary<string, HangarStage.Shot> shots; HangarStage.Shot now; float at; Transform cam, fill; Camera lens; DialogueView view; float close, wantClose; public static FieldTalk I { get; private set; } void Awake() => I = this; void OnDestroy() { if (I == this) I = null; }

        /// <summary>까만 화면을 거치지 않는다. 카메라가 바뀌는 순간에 기체를 제자리에 세우고 자세까지 갖춰 두어 옮긴 것이 보이지 않는다</summary>
        /// <param name="set">기체를 제자리에 세우고 카메라 자리를 돌려준다</param> <param name="act">대본의 do</param> <param name="light">얼굴을 비추는 빛의 세기</param> <param name="last">끝나면 화면을 어둡게 한다. 바로 다른 장면을 불러올 때만 쓴다</param>
        public static IEnumerator Run(string scene, Func<Dictionary<string, HangarStage.Shot>> set, Func<string, IEnumerator> act = null, float light = 55, bool last = false)
        {
            var rig = CameraRig.I; var cab = Cockpit.I; if (rig) rig.enabled = false; if (cab) cab.Away = true; var t = new GameObject("FieldTalk").AddComponent<FieldTalk>(); t.lens = rig ? rig.Cam : cab.Cam; t.cam = t.lens.transform; t.shots = set(); var fill = new GameObject("Fill").AddComponent<Light>(); fill.transform.SetParent(t.transform, false); t.fill = fill.transform; fill.type = LightType.Spot; fill.spotAngle = 80; fill.innerSpotAngle = 30; fill.range = 22; fill.intensity = light; fill.color = new Color(1, 0.95f, 0.88f); /* 해를 등진 얼굴이 새까맣지 않게 */ var lines = Story.Now.Scene(scene); foreach (var s in t.shots.Values) { t.now = s; break; } if (!lines[0].Cam.StartsWith("still:")) t.Look(lines[0].Cam); /* 그림으로 시작해도 카메라는 제자리에 있어야 글자가 보인다 */ Physics.SyncTransforms(); foreach (var m in Mech.All) m.Poised(); Bright.Cut(); yield return new WaitForSeconds(0.9f); // 말보다 먼저 장면을 본다
            var view = DialogueView.Create(); view.OnCamera = t.Look; view.OnAction = act; view.OnLine = t.Said; t.view = view; view.OnPick = HangarStage.Picked; yield return view.Play(lines); if (last) yield return Game.Shade(1, 0.7f); Destroy(view.gameObject); Destroy(t.gameObject); if (rig) rig.Return(1.1f); if (cab) { cab.Away = false; Bright.Cut(); }
        }
        void Look(string id) { if (shots.TryGetValue(id, out var s)) now = s; else Debug.LogError("야외 대화에 없는 카메라: " + id); at = 0; close = wantClose = 0; Bright.Cut(); }
        /// <summary>연출이 카메라 자리를 바로 정한다</summary>
        public void Shoot(HangarStage.Shot s) { now = s; at = 0; close = wantClose = 0; Bright.Cut(); }
        /// <summary>표정이 적힌 줄에서는 조금 다가가고, 말하는 사람의 기체가 고개를 움직인다</summary>
        void Said(Line l)
        {
            if (l.Mood != null && l.Mood != "calm") wantClose = 1; if (l.Who == null) return; Mech who = l.Who == "kaya" ? Mission.I ? Mission.I.Kaya : null : null; foreach (var m in Mech.All) if (l.Who == "vilma" && m.name.StartsWith("R9") || l.Who == "sea" && m.GetComponent<AllyPilot>()) who = m;
            if (who && !who.Stopped && who.Pose && who.Pose.enabled) who.Pose.Nod(l.Mood == "hard" ? -1 : 1);
        }
        void LateUpdate()
        {
            at += Time.unscaledDeltaTime; var from = now.From + now.Drift * (1 - Mathf.Exp(-at * 0.12f)); from.y += Mathf.Sin(Time.unscaledTime * 0.7f) * 0.012f; close = Mathf.Lerp(close, wantClose, 1 - Mathf.Exp(-1.1f * Time.unscaledDeltaTime)); from = Vector3.Lerp(from, now.To, 0.11f * close); cam.SetPositionAndRotation(from, Quaternion.LookRotation(now.To - from)); lens.fieldOfView = now.Fov; fill.SetPositionAndRotation(from + cam.right * 1.6f + Vector3.up * 1.2f, Quaternion.LookRotation(now.To - from - cam.right * 1.6f - Vector3.up * 1.2f));
        }
    }
}
