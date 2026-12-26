using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>정비고 이야기 한 편. 대본은 Docs/이야기/대본/정비고_1장~4장.md이고 Data/talks.json은 Tools/ScriptToData/talks.py가 만든다</summary>
    public sealed class Talk
    {
        public string Id, Who, Title, After, Stage, Time, Kind, Gift, GiftName, GiftNote; public int Chapter; public List<Line> Lines;
        /// <summary>after의 미션을 끝내면 들을 수 있다</summary>
        public bool Open => Settings.Save.Cleared(After); public bool Heard => Settings.Save.heard.Contains(Id); public bool Fresh => Open && !Heard;
        public string GiftLine => $"{(Kind == "paint" ? "도색" : Kind == "mark" ? "부대 마크" : "일러스트")} 「{GiftName}」";
    }
    public static class Talks
    {
        static List<Talk> all;
        public static List<Talk> All => all ??= ((JArray)JObject.Parse(Resources.Load<TextAsset>("Data/talks").text)["talks"]).Select(t => new Talk
        {
            Id = (string)t["id"], Chapter = (int)t["chapter"], Who = (string)t["who"], Title = (string)t["title"], After = (string)t["after"], Stage = (string)t["stage"], Time = (string)t["time"], Kind = (string)t["gift"]["kind"], Gift = (string)t["gift"]["id"], GiftName = (string)t["gift"]["name"], GiftNote = (string)t["gift"]["note"], Lines = Story.All(t["lines"])
        }).ToList();
        public static int Fresh => All.Count(t => t.Fresh);
        public static IEnumerable<Talk> Gifts(string kind) => All.Where(t => t.Kind == kind);
        /// <summary>이야기를 듣고 받은 것인지</summary>
        public static bool Has(string gift) => All.Any(t => t.Gift == gift && t.Heard);
        public static void Hear(Talk t) { if (t.Heard) return; Settings.Save.heard.Add(t.Id); Settings.SaveProgress(); }
    }

    /// <summary>도색과 부대 마크. 도색은 큰 그림이라 고른 것만 Resources/Paints에서 읽는다. 모양과 관절은 건드리지 않고 재질만 바꾼다</summary>
    public static class Paints
    {
        /// <summary>도색마다 입힐 수 있는 기체</summary>
        public static readonly Dictionary<string, string> For = new Dictionary<string, string> { ["nor"] = "B2", ["contour"] = "B2", ["minutes"] = "B2", ["plates"] = "B2", ["pencil"] = "B1", ["first"] = "B1" };
        public static string Worn(bool b2) => (b2 ? Settings.Save.paintB2 : Settings.Save.paintB1) is string p && p != "" && Talks.Has(p) && For[p] == (b2 ? "B2" : "B1") ? p : "";
        public static string Mark => Settings.Save.mark != "" && Talks.Has(Settings.Save.mark) ? Settings.Save.mark : "";
        /// <summary>카야의 기체에 고른 도색과 마크를 입힌다. 다시 부르면 갈아입힌다</summary>
        public static void Dress(MechRig rig) { Wear(rig, Worn(rig.IsB2)); Badge(rig, Mark); }
        public static void Wear(MechRig rig, string paint)
        {
            string plain = rig.IsB2 ? "Mech_RX-02" : "Mech_B1"; var kept = rig.GetComponent<Coat>() ?? rig.gameObject.AddComponent<Coat>(); Material to = null; if (paint != "") { to = Resources.Load<Material>("Paints/" + paint); if (!to) { Debug.LogError("도색이 없다: " + paint); return; } }
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials; bool changed = false; for (int i = 0; i < ms.Length; i++) { if (!ms[i]) continue; if (!kept.Plain && ms[i].name == plain) kept.Plain = ms[i]; if (ms[i].name == plain || kept.Now && ms[i] == kept.Now) { ms[i] = to ? to : kept.Plain; changed = true; } }
                if (changed) r.sharedMaterials = ms;
            }
            kept.Now = to;
        }
        static readonly Dictionary<string, Material> badges = new Dictionary<string, Material>();
        /// <summary>편집기가 찾아 둔 MarkSpot 자리에 마크를 붙인다</summary>
        public static void Badge(MechRig rig, string mark)
        {
            foreach (var spot in rig.GetComponentsInChildren<Transform>(true).Where(t => t.name == "MarkSpot").ToList())
            {
                var r = spot.GetComponent<MeshRenderer>(); r.enabled = mark != ""; if (mark == "") continue;
                if (!badges.TryGetValue(mark, out var m) || !m) { m = badges[mark] = new Material(Resources.Load<Material>("Paints/mark")); m.SetTexture("_BaseMap", Icon(mark)); } r.sharedMaterial = m;
            }
        }
        public static Texture2D Icon(string mark) => Resources.Load<Texture2D>("Marks/" + mark);
    }
    /// <summary>원래 재질과 지금 입은 재질을 기억한다</summary>
    public sealed class Coat : MonoBehaviour { [System.NonSerialized] public Material Plain, Now; }
}
