using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Ceasefire
{
    public sealed class Line { public string Who, Mood, Text, Act, Cam, Do, Place, /* 그 줄과 함께 나는 소리. "이름@크기", 끝에 ~를 붙이면 그 줄 동안 이어진다 */ Sound; public float Wait; /// <summary>고르기의 이름과 고를 말. 없으면 보통 대사다</summary>
        public string Pick; public List<Option> Options; /// <summary>앞에서 고른 답이 맞을 때만 나오는 줄. "04.manner=silent"처럼 적는다</summary>
        public string If; public bool Fits { get { if (If == null) return true; var a = If.Split('.', '='); return Settings.Save.Pick(a[0], a[1]) == a[2]; } } }
    public sealed class Option { public string Id, Label, Cam, Role; /* 탈 기체처럼 하는 일이 달라지는 고르기에만 적는다 */ public List<Line> Then; }
    public sealed class Person { public string Id, Name, Full; public Color Color; }

    /// <summary>미션 대본 파일. 대사는 코드가 아니라 여기에서만 고친다. 인물 이름은 모든 미션이 Data/people을 함께 쓴다.</summary>
    public sealed class Story
    {
        public readonly string Title, Number, Place, Time, Go, Back; readonly JObject data; static Dictionary<string, Person> people; static readonly Dictionary<string, Story> all = new Dictionary<string, Story>();
        /// <summary>지금 진행하는 미션의 대본</summary>
        public static Story Now => Of(Game.Mission);
        public static Story Of(string number) => all.TryGetValue(number, out var s) ? s : all[number] = new Story("Data/mission" + number);
        Story(string path)
        {
            data = JObject.Parse(Resources.Load<TextAsset>(path).text); Title = (string)data["title"]; Number = (string)data["number"]; Place = (string)data["place"]; Time = (string)data["time"]; Go = (string)data["go"]; Back = (string)data["back"];
            if (people != null) return; people = new Dictionary<string, Person>();
            foreach (var p in JObject.Parse(Resources.Load<TextAsset>("Data/people").text).Properties()) if (p.Value is JObject o) people[p.Name] = new Person { Id = p.Name, Name = (string)o["name"], Full = (string)o["full"], Color = Ui.FromHex((string)o["color"]) };
        }
        public Person Who(string id) => id != null && people.TryGetValue(id, out var p) ? p : null;
        public IEnumerable<string> People => people.Keys;
        static Line Read(JToken t) => new Line { Who = (string)t["who"], Mood = (string)t["mood"] ?? "calm", Text = (string)t["text"], Act = (string)t["act"], Cam = (string)t["cam"], Do = (string)t["do"], Place = (string)t["place"], Sound = (string)t["sound"], Wait = (float?)t["wait"] ?? 0, Pick = (string)t["pick"], If = (string)t["if"], Options = t["options"] is JArray o ? o.Select(x => new Option { Id = (string)x["id"], Label = (string)x["label"], Cam = (string)x["cam"], Role = (string)x["role"], Then = All(x["then"]) }).ToList() : null };
        public static List<Line> All(JToken list) { var r = new List<Line>(); if (list != null) foreach (var t in (JArray)list) r.Add(Read(t)); return r; }
        public List<Line> Scene(string id) => All(data[id]);
        /// <summary>정비고 대화 없이 앞 미션에서 바로 이어지는지</summary>
        public bool Straight => data["briefing"] == null;
        /// <summary>그 미션에 없는 무전이면 빈 목록</summary>
        public List<Line> Radio(string id) => All(data["radio"][id]);
        /// <summary>출격하기 전에 한눈에 볼 목표. 없는 미션이 많다</summary>
        public List<string> Aims => data["aims"] is JArray a ? a.Select(x => (string)x).ToList() : new List<string>(); /// <summary>일시 정지에서 다시 펼쳐 볼 서류의 그림</summary>
        public string Paper => (string)data["paper"];
        public IEnumerable<string> RadioIds { get { foreach (var p in ((JObject)data["radio"]).Properties()) yield return p.Name; } }

        /// <summary>6번에서 들리는 봉인 기록의 숫자. 7번에서도 같은 간격을 써야 한다</summary>
        public static class Record
        {
            static float N(string key) => (float)Of("06").data["record"][key];
            /// <summary>세 발 사이의 간격(초)</summary>
            public static float Gap => N("gap"); /// <summary>세 발 뒤 이 기체가 쏘기까지(초)</summary>
            public static float After => N("after"); public static int Own => (int)N("own");
        }
    }
}
