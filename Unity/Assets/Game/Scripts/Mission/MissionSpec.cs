namespace Ceasefire
{
    /// <summary>플레이할 수 있는 미션의 목록. 장면, 시작 자리, 체크포인트 이름만 둔다. 대사는 Data/mission번호.json에 있다.</summary>
    public sealed class MissionSpec
    {
        public string Number, Scene, Start, Ending; /// <summary>싸움이 없는 미션. 결과와 멈춤 화면에 전투 항목을 넣지 않는다</summary>
        public bool Quiet; /// <summary>B1과 B2 가운데 골라 탄다</summary>
        public bool Rides; /// <summary>카야가 늘 B1을 탄다</summary>
        public bool B1; public (string Id, string Name)[] Points;
        public static readonly MissionSpec[] All =
        {
            new MissionSpec { Number = "01", Scene = "Camp_M01", Start = "start", B1 = true, Points = new[] { ("wave1", "훈련이 끝난 뒤") }, Ending = "다음 — 02. 보급로" },
            new MissionSpec { Number = "02", Scene = "Factory_M02", Start = "start", B1 = true, Points = new[] { ("wave2", "창고 앞 골목") }, Ending = "다음 — 03. 능선의 불빛" },
            new MissionSpec { Number = "03", Scene = "Ridge_M03", Start = "start", B1 = true, Points = new[] { ("relay", "탑의 불이 켜진 뒤"), ("rival", "철골이 무너진 뒤") }, Ending = "다음 — 04. 검은 화물" },
            new MissionSpec { Number = "04", Scene = "Ridge_M04", Start = "start", B1 = true, Points = new[] { ("boss", "화물이 일어난 뒤") }, Ending = "다음 — 05. 남의 기체" },
            new MissionSpec { Number = "05", Scene = "Camp07", Start = "wave1", Points = new[] { ("wave2", "2차 교전") }, Ending = "다음 — 06. 내일 아침, C-7" },
            new MissionSpec { Number = "06", Scene = "City_M06", Start = "start", Points = new[] { ("plaza", "시계탑 광장"), ("west", "서쪽 교차로") }, Ending = "다음 — 07. 10월의 밤" },
            new MissionSpec { Number = "07", Scene = "City_M07", Start = "start", Quiet = true, Points = new[] { ("station", "변전소") }, Ending = "다음 — 08. 파수" },
            new MissionSpec { Number = "08", Scene = "Factory_M08", Start = "start", Rides = true, Points = new[] { ("pasu", "불이 켜진 뒤") }, Ending = "다음 — 09. 냉각탑" },
            new MissionSpec { Number = "09", Scene = "Plant_M09", Start = "start", Points = new[] { ("duel", "R-9 앞") }, Ending = "다음 — 10. 명령 불복" },
            new MissionSpec { Number = "10", Scene = "Camp_M10", Start = "start", Points = new[] { ("inspect", "확인반"), ("gate", "정문") }, Ending = "다음 — 11. 송출" },
            new MissionSpec { Number = "11", Scene = "Ridge_M11", Start = "start", Points = new[] { ("send", "송출 시작"), ("half", "R-9가 돌아간 뒤") }, Ending = "다음 — 12. 정전" },
            new MissionSpec { Number = "12", Scene = "Plant_M12", Start = "start", Points = new[] { ("boss", "R-7 앞"), ("half", "오른쪽 코어가 멎은 뒤") }, Ending = "다음 — 13. 가로등" },
            new MissionSpec { Number = "13", Scene = "City_End", Start = "start", Quiet = true, Points = new[] { ("lamps", "첫 등이 켜진 뒤") }, Ending = "끝 — 골목에 불이 켜져 있다" },
        };
        public string Name => $"{Number} 「{Story.Of(Number).Title}」";
        public string Place => Story.Of(Number).Place.Split('·')[0].Trim();
        public static MissionSpec Now => Of(Game.Mission); /// <summary>이번 미션에서 카야가 B1을 탄다</summary>
        public static bool OnB1 => Now.B1 || Now.Rides && Settings.Save.ride == "B1"; /// <summary>B2로 싸우는 미션이라 오른손 무장을 고를 수 있다</summary>
        public static bool Picks => !Now.Quiet && !OnB1; /// <summary>기관단총을 들고 나간다</summary>
        public static bool Live => Picks && Settings.Save.gun == "smg";
        public static MissionSpec Of(string number) { foreach (var m in All) if (m.Number == number) return m; return All[0]; }
        public static MissionSpec After(string number) { for (int i = 0; i + 1 < All.Length; i++) if (All[i].Number == number) return All[i + 1]; return null; }
        /// <summary>체크포인트의 이름. 처음이거나 모르는 곳이면 null</summary>
        public string Point(string id) { foreach (var p in Points) if (p.Id == id) return p.Name; return null; }
    }
}
