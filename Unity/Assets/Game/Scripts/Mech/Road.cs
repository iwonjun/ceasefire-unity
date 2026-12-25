using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 큰 차가 다닐 길. 거리를 반 미터 칸으로 나눠 벽까지의 여유를 재고, 여유가 넓은 쪽으로 이어지는 길을 찾는다.
    /// 걷는 기체의 길찾기(Nav)는 모서리에 바짝 붙어서 긴 차에는 쓸 수 없다.
    /// </summary>
    public sealed class Road
    {
        const float Cell = 0.5f; readonly int w, h; readonly Vector2 origin; readonly bool[] wall; readonly float floor; float[] room; const float Far = 1e9f;

        /// <param name="area">살필 넓이(월드 x, z)</param> <param name="floor">길바닥의 높이. 이보다 0.45~4m 위에 걸리는 것만 벽으로 본다</param>
        public Road(Rect area, float floor)
        {
            this.floor = floor; origin = area.min; w = Mathf.CeilToInt(area.width / Cell); h = Mathf.CeilToInt(area.height / Cell); wall = new bool[w * h]; var half = new Vector3(Cell * 0.5f, 1.78f, Cell * 0.5f);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) wall[y * w + x] = Physics.CheckBox(At(x, y) + Vector3.up * 2.23f, half, Quaternion.identity, Layers.WorldMask);
            Measure();
        }
        Vector3 At(int x, int y) => new Vector3(origin.x + (x + 0.5f) * Cell, floor, origin.y + (y + 0.5f) * Cell);
        int Index(Vector3 p) => Mathf.Clamp((int)((p.z - origin.y) / Cell), 0, h - 1) * w + Mathf.Clamp((int)((p.x - origin.x) / Cell), 0, w - 1);
        /// <summary>그 자리에서 가장 가까운 벽까지(m). 벽 속이면 음수</summary>
        public float Room(Vector3 p) => room[Index(p)];
        /// <summary>쓰러진 기체처럼 새로 생긴 장애물</summary>
        public void Block(Vector3 at, float radius)
        {
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { var p = At(x, y); if (new Vector2(p.x - at.x, p.z - at.z).sqrMagnitude < radius * radius) wall[y * w + x] = true; }
            Measure();
        }
        // 벽까지의 정확한 거리: 세로로 한 번, 가로로 한 번 훑는다
        void Measure()
        {
            room = Nearest(true); var inside = Nearest(false); for (int i = 0; i < room.Length; i++) if (wall[i]) room[i] = -inside[i]; // 벽 속은 빠져나올 거리를 음수로
        }
        float[] Nearest(bool solid)
        {
            var f = new float[w * h]; var col = new float[h]; var row = new float[w]; for (int i = 0; i < f.Length; i++) f[i] = wall[i] == solid ? 0 : Far;
            for (int x = 0; x < w; x++) { for (int y = 0; y < h; y++) col[y] = f[y * w + x]; Spread(col, h); for (int y = 0; y < h; y++) f[y * w + x] = col[y]; }
            for (int y = 0; y < h; y++) { Array.Copy(f, y * w, row, 0, w); Spread(row, w); for (int x = 0; x < w; x++) f[y * w + x] = Mathf.Max(0, Mathf.Sqrt(row[x]) - 0.5f) * Cell; } return f;
        }
        static void Spread(float[] f, int n)
        {
            var g = (float[])f.Clone(); var v = new int[n]; var z = new float[n + 1]; int k = 0; v[0] = 0; z[0] = -Far; z[1] = Far;
            float Meet(int q) { int p = v[k]; return (float)(((double)g[q] + q * q - g[p] - p * p) / (2.0 * (q - p))); } // 두 포물선이 만나는 곳
            for (int q = 1; q < n; q++) { float s = Meet(q); while (k > 0 && s <= z[k]) { k--; s = Meet(q); } k++; v[k] = q; z[k] = s; z[k + 1] = Far; }
            k = 0; for (int q = 0; q < n; q++) { while (z[k + 1] < q) k++; float d = q - v[k]; f[q] = d * d + g[v[k]]; }
        }

        /// <summary>차의 크기와 돌 수 있는 가장 작은 반지름. 앞뒤 축이 같은 선을 밟으므로 꺾인 곳에서는 차체가 안쪽을 파고든다</summary>
        public struct Shape { public float HalfWidth, HalfLength, Axle, Turn; }
        const float Step = 1.5f; struct Node { public float X, Z, Face, Bend, Cost; public int From; }
        readonly Dictionary<int, float[]> fields = new Dictionary<int, float[]>();

        /// <summary>
        /// 차가 갈 길을 찾는다. 자리만이 아니라 바라보는 방향까지 따라가며, 한 걸음마다 차체 테두리가 벽에 닿는지 본다. 그래서 꺾기 전에 미리 벌린다.
        /// 길이 없으면 null. margin은 차체와 벽이 가장 가까워지는 거리
        /// </summary>
        /// <param name="lead">앞축이 지나온 자리(반 미터 간격). 끝이 지금 자리다</param> <param name="face">다 왔을 때 바라볼 방향</param>
        public List<Vector3> Find(List<Vector3> lead, Vector3 to, Vector3 face, Shape car, out float margin)
        {
            margin = -99; int goal = Index(to); if (!fields.TryGetValue(goal, out var left)) fields[goal] = left = Field(goal, car.HalfWidth + 0.2f); // 목적지까지 남은 거리. 새 장애물이 생겨도 어림으로는 그대로 쓸 만하다
            int gw = w / 2 + 1, gh = h / 2 + 1; float unit = Step * 0.5f / car.Turn; int ways = Mathf.CeilToInt(2 * Mathf.PI / unit); var best = new float[gw * gh * ways]; for (int i = 0; i < best.Length; i++) best[i] = Far; var all = new List<Node>(4096); var heap = new List<(float, int)>(); int hop = Mathf.RoundToInt(Step / Cell), last = lead.Count - 1;
            for (int k = 6; k >= 0; k--) { var p = lead[Mathf.Max(0, last - k * hop)]; all.Add(new Node { X = p.x, Z = p.z, From = all.Count - 1 }); } var d0 = lead[last] - lead[last - 1]; int start = all.Count - 1; var s = all[start]; s.Face = Mathf.Atan2(d0.x, d0.z); all[start] = s; Push(heap, (0, start));
            float want = Mathf.Atan2(face.x, face.z); int end = -1; var bends = new[] { 0, -0.5f / car.Turn, 0.5f / car.Turn, -1 / car.Turn, 1 / car.Turn };
            while (heap.Count > 0 && all.Count < 160000)
            {
                int n = Pop(heap).Item2; var at = all[n]; if (n != start && at.Cost > best[Key(at)]) continue; if (new Vector2(at.X - to.x, at.Z - to.z).sqrMagnitude < 1.4f && Mathf.Abs(Mathf.DeltaAngle(at.Face * Mathf.Rad2Deg, want * Mathf.Rad2Deg)) < 25) { end = n; break; }
                foreach (float bend in bends)
                {
                    float turn = at.Face + bend * Step, mid = at.Face + bend * Step / 2; var q = new Node { X = at.X + Mathf.Sin(mid) * Step, Z = at.Z + Mathf.Cos(mid) * Step, Face = turn, Bend = bend, From = n }; int cell = Index(new Vector3(q.X, 0, q.Z)); if (left[cell] >= Far) continue;
                    float room = Far; for (int part = 1; part <= 3 && room >= 0.2f; part++) { float l = Step * part / 3, m = at.Face + bend * l / 2; var on = new Node { X = at.X + Mathf.Sin(m) * l, Z = at.Z + Mathf.Cos(m) * l, From = n }; room = Mathf.Min(room, Tightest(new Vector3(on.X, 0, on.Z), Back(all, on, 2 * car.Axle), car)); } if (room < 0.2f) continue; float tight = Mathf.Max(0, 1.2f - room);
                    q.Cost = at.Cost + Step * (1 + tight * tight * 2) + (Mathf.Abs(bend) + Mathf.Abs(bend - at.Bend)) * car.Turn * 0.35f; int key = Key(q); if (q.Cost >= best[key] - 1e-3f) continue; best[key] = q.Cost; all.Add(q); Push(heap, (q.Cost + left[cell] * 1.1f, all.Count - 1));
                }
            }
            if (end < 0) return null; var chain = new List<int>(); for (int n = end; n != start; n = all[n].From) chain.Add(n); chain.Reverse(); var line = new List<Vector3>(lead);
            foreach (int n in chain) { var q = all[n]; var f = all[q.From]; for (int i = 1; i <= hop; i++) { float l = Step * i / hop, m = f.Face + q.Bend * l / 2; line.Add(new Vector3(f.X + Mathf.Sin(m) * l, lead[last].y, f.Z + Mathf.Cos(m) * l)); } } margin = Margin(new Track(line), car, last * Cell); return line;
            int Key(Node q) { int f = (Mathf.RoundToInt((q.Face - s.Face) / unit) % ways + ways) % ways; // 방향 칸을 한 걸음에 꺾는 각과 맞춘다. 어긋나면 꺾는 길이 직진과 한 칸에 묶여 사라진다
                 return (Mathf.Clamp((int)(q.Z - origin.y), 0, gh - 1) * gw + Mathf.Clamp((int)(q.X - origin.x), 0, gw - 1)) * ways + f; }
        }
        // 뒤축은 지나온 자국 위에 있다
        static Vector3 Back(List<Node> all, Node q, float far)
        {
            var p = new Vector3(q.X, 0, q.Z); int n = q.From; while (n >= 0) { var o = new Vector3(all[n].X, 0, all[n].Z); float d = Vector3.Distance(p, o); if (d >= far) return Vector3.MoveTowards(p, o, far); far -= d; p = o; n = all[n].From; } return p;
        }
        // 차체 테두리에서 벽까지 가장 가까운 거리
        float Tightest(Vector3 f, Vector3 r, Shape car)
        {
            Vector3 mid = (f + r) / 2, ahead = (f - r).normalized, side = new Vector3(ahead.z, 0, -ahead.x) * car.HalfWidth; float least = Far; ahead *= car.HalfLength / 4; for (int k = -4; k <= 4; k++) least = Mathf.Min(least, Mathf.Min(Room(mid + ahead * k + side), Room(mid + ahead * k - side))); return least;
        }
        /// <summary>차체를 길 끝까지 옮기며 벽과 가장 가까웠던 거리(m)를 잰다</summary>
        public float Margin(Track t, Shape car, float from) { float least = Far; for (float s = from + 0.5f; s <= t.Length; s += 0.5f) least = Mathf.Min(least, Tightest(t.Point(s), t.Point(s - 2 * car.Axle), car)); return least; }
        // 목적지에서 거꾸로 잰 거리(m)
        float[] Field(int goal, float least)
        {
            var cost = new float[w * h]; var done = new bool[w * h]; for (int i = 0; i < cost.Length; i++) cost[i] = Far; var heap = new List<(float, int)>(); cost[goal] = 0; Push(heap, (0, goal));
            while (heap.Count > 0)
            {
                int p = Pop(heap).Item2; if (done[p]) continue; done[p] = true; int px = p % w, py = p / w;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { int x = px + dx, y = py + dy; if (dx == 0 && dy == 0 || x < 0 || y < 0 || x >= w || y >= h) continue; int q = y * w + x; if (done[q] || room[q] < least) continue; float c = cost[p] + (dx != 0 && dy != 0 ? 1.4142f : 1) * Cell; if (c < cost[q]) { cost[q] = c; Push(heap, (c, q)); } }
            }
            return cost;
        }
        static void Push(List<(float, int)> a, (float, int) v) { a.Add(v); int i = a.Count - 1; while (i > 0) { int p = (i - 1) / 2; if (a[p].Item1 <= a[i].Item1) break; (a[p], a[i]) = (a[i], a[p]); i = p; } }
        static (float, int) Pop(List<(float, int)> a)
        {
            var top = a[0]; int n = a.Count - 1; a[0] = a[n]; a.RemoveAt(n); int i = 0; while (true) { int l = i * 2 + 1, r = l + 1, m = i; if (l < n && a[l].Item1 < a[m].Item1) m = l; if (r < n && a[r].Item1 < a[m].Item1) m = r; if (m == i) break; (a[m], a[i]) = (a[i], a[m]); i = m; } return top;
        }
    }

    /// <summary>차가 따라가는 선. 처음부터 잰 길이로 자리를 찾는다</summary>
    public sealed class Track
    {
        readonly List<Vector3> at; readonly List<float> along = new List<float>(); public float Length => along[along.Count - 1];
        public Track(List<Vector3> points) { at = points; float s = 0; for (int i = 0; i < at.Count; i++) { if (i > 0) s += Vector3.Distance(at[i - 1], at[i]); along.Add(s); } }
        public Vector3 Point(float s)
        {
            if (s <= 0) return at[0] + (at[0] - at[1]).normalized * -s; if (s >= Length) return at[at.Count - 1]; int i = along.BinarySearch(s); if (i < 0) i = ~i; if (i == 0) return at[0]; float a = along[i - 1], b = along[i]; return Vector3.Lerp(at[i - 1], at[i], b > a ? (s - a) / (b - a) : 1);
        }
        /// <summary>그 x를 처음 지나는 곳. 서쪽으로 가는 길이 기본이다</summary>
        public float Reach(float x, float from = 0, bool east = false) { for (int i = 0; i < at.Count; i++) if (along[i] >= from && (east ? at[i].x >= x : at[i].x <= x)) return along[i]; return Length; }
        public List<Vector3> Between(float a, float b) { var r = new List<Vector3>(); for (int i = 0; i < at.Count; i++) if (along[i] >= a && along[i] <= b) r.Add(at[i]); return r; }
        /// <summary>앞으로 갈 길에서 그 자리까지 가장 가까운 거리</summary>
        public float Gap(Vector3 p, float from) { float d = 1e9f; for (int i = 0; i < at.Count; i++) if (along[i] >= from) d = Mathf.Min(d, new Vector2(at[i].x - p.x, at[i].z - p.z).magnitude); return d; }
    }
}
