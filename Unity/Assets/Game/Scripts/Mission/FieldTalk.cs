using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>싸움터 한가운데에서 벌어지는 대화. 전투 카메라를 멈추고 정해 둔 자리에서 비춘다.</summary>
    public sealed class FieldTalk : MonoBehaviour
    {
        Dictionary<string, HangarStage.Shot> shots; HangarStage.Shot now; float at; Transform cam, fill; Camera lens;

        /// <param name="set">화면이 어두워진 동안 기체를 제자리에 세우고 카메라 자리를 돌려준다</param> <param name="act">대본의 do</param> <param name="light">얼굴을 비추는 빛의 세기</param>
        public static IEnumerator Run(string scene, Func<Dictionary<string, HangarStage.Shot>> set, Func<string, IEnumerator> act = null, float light = 55)
        {
            yield return Game.Shade(1, 0.5f); var rig = CameraRig.I; var cab = Cockpit.I; if (rig) rig.enabled = false; if (cab) cab.Away = true; var t = new GameObject("FieldTalk").AddComponent<FieldTalk>(); t.lens = rig ? rig.Cam : cab.Cam; t.cam = t.lens.transform; t.shots = set(); var fill = new GameObject("Fill").AddComponent<Light>(); fill.transform.SetParent(t.transform, false); t.fill = fill.transform; fill.type = LightType.Spot; fill.spotAngle = 80; fill.innerSpotAngle = 30; fill.range = 22; fill.intensity = light; fill.color = new Color(1, 0.95f, 0.88f); /* 해를 등진 얼굴이 새까맣지 않게 */ var lines = Story.Now.Scene(scene); foreach (var s in t.shots.Values) { t.now = s; break; } if (!lines[0].Cam.StartsWith("still:")) t.Look(lines[0].Cam); /* 그림으로 시작해도 카메라는 제자리에 있어야 글자가 보인다 */ yield return new WaitForSeconds(0.7f);
            var view = DialogueView.Create(); view.OnCamera = t.Look; view.OnAction = act; view.OnPick = HangarStage.Picked; t.StartCoroutine(Game.Shade(0, 0.7f)); yield return view.Play(lines); yield return Game.Shade(1, 0.5f); Destroy(view.gameObject); Destroy(t.gameObject); if (rig) rig.enabled = true; if (cab) cab.Away = false;
        }
        void Look(string id) { if (shots.TryGetValue(id, out var s)) now = s; else Debug.LogError("야외 대화에 없는 카메라: " + id); at = 0; }
        void LateUpdate()
        {
            at += Time.unscaledDeltaTime; var from = now.From + now.Drift * (1 - Mathf.Exp(-at * 0.12f)); from.y += Mathf.Sin(Time.unscaledTime * 0.7f) * 0.012f; cam.SetPositionAndRotation(from, Quaternion.LookRotation(now.To - from)); lens.fieldOfView = now.Fov; fill.SetPositionAndRotation(from + cam.right * 1.6f + Vector3.up * 1.2f, Quaternion.LookRotation(now.To - from - cam.right * 1.6f - Vector3.up * 1.2f));
        }
    }
}
