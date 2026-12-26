// 볼록 입체 엔진: 점으로 장갑을 만들고, 모서리를 깎고, 패널 라인을 파고, UV 조각(Chart)으로 나눈다.
#pragma once
#include <algorithm>
#include <array>
#include <atomic>
#include <cmath>
#include <cstdint>
#include <cstring>
#include <deque>
#include <filesystem>
#include <fstream>
#include <functional>
#include <iomanip>
#include <iostream>
#include <map>
#include <set>
#include <sstream>
#include <stdexcept>
#include <string>
#include <thread>
#include <vector>
using namespace std;
namespace fs = std::filesystem;

struct V {
    double x = 0, y = 0, z = 0;
    V operator+(V b) const { return {x + b.x, y + b.y, z + b.z}; }
    V operator-(V b) const { return {x - b.x, y - b.y, z - b.z}; }
    V operator*(double k) const { return {x * k, y * k, z * k}; }
};
inline double dot(V a, V b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
inline V cross(V a, V b) { return {a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x}; }
inline double len(V a) { return sqrt(dot(a, a)); }
inline V unit(V a) { double l = len(a); return l > 1e-12 ? a * (1 / l) : V{0, 1, 0}; }
inline V mix(V a, V b, double t) { return a + (b - a) * t; }
using Pts = vector<V>;
using P2 = array<double, 2>;

// ---- 설계 기록: C++와 Blender가 같은 치수표를 읽는다 ----
struct PlaneT { V n; double d; int i, j; };
struct Line { V a, b; double w, d; bool plane = false; int face = -1; };   // plane: a를 지나고 b에 수직인 선
struct Groove { int hull; V a, b, n; double w, d; };
struct Inset { V p; double m, d; int mat; int face = -1; V n; };
struct Hull { string part; int mat; double bevel; Pts p; vector<Line> lines; vector<Inset> insets; vector<Line> scribes; vector<struct PlaneT> planes; };
struct Sweep { string part; int mat; V c, n, u; double w, h, rc; int k; vector<P2> prof; double ch; string kind; };
struct Tube { string part; int mat; Pts p; double r; int seg; double rib; };
struct Decal { string part, kind, text; V p, n, u; double h; int mat; vector<P2> poly; };

// ---- 화면에 나갈 조각 ----
struct CV { double u, v; V p, n; };
struct Chart {
    int part, mat, solid; bool bevel = false, flat = false;
    double shade = 1;                       // flat(단색) 조각의 밝기
    vector<CV> v; vector<array<int, 3>> t;
    vector<array<double, 4>> edge;          // 닳음과 테두리선을 그릴 바깥 모서리
    vector<array<double, 4>> scribe;
    V ax, ay; double w = 0, h = 0;
    int aw = 0, ah = 0; vector<float> ao; float aoMax = 1;
    int X = 0, Y = 0, W = 0, H = 0; double dens = 0;
};

struct Poly { Pts v; vector<int> tag; };

inline void clip(Poly& s, V n, double d, int tag, double eps = 1e-9) {
    Poly o; size_t N = s.v.size();
    for (size_t i = 0; i < N; i++) {
        V P = s.v[i], Q = s.v[(i + 1) % N]; double a = dot(n, P) - d, b = dot(n, Q) - d;
        if (a <= eps) {
            if (b > eps) {
                o.v.push_back(P); o.tag.push_back(s.tag[i]);
                double t = a / (a - b); if (a > -eps) { o.tag.back() = tag; continue; }
                o.v.push_back(P + (Q - P) * t); o.tag.push_back(tag);
            } else { o.v.push_back(P); o.tag.push_back(s.tag[i]); }
        } else if (b <= eps) {
            double t = a / (a - b); if (b > -eps) continue;
            o.v.push_back(P + (Q - P) * t); o.tag.push_back(s.tag[i]);
        }
    }
    s = move(o);
}
inline void tidy(Poly& s, double eps = 1e-5) {
    for (size_t i = 0; i < s.v.size() && s.v.size() > 2;) {
        size_t j = (i + 1) % s.v.size();
        if (len(s.v[i] - s.v[j]) < eps) { s.tag[i] = s.tag[j]; s.v.erase(s.v.begin() + j); s.tag.erase(s.tag.begin() + j); if (j < i) i--; }
        else i++;
    }
}
inline Poly facePoly(const vector<PlaneT>& pl, int a) {
    V n = pl[a].n, u = unit(cross(n, fabs(n.x) < .8 ? V{1, 0, 0} : V{0, 1, 0})), v = cross(n, u), c = n * pl[a].d; double R = 60;
    Poly s; s.v = {c - u * R - v * R, c + u * R - v * R, c + u * R + v * R, c - u * R + v * R}; s.tag = {-1, -1, -1, -1};
    for (int b = 0; b < (int)pl.size() && s.v.size() > 2; b++) if (b != a) clip(s, pl[b].n, pl[b].d, b);
    tidy(s); if (s.v.size() < 3) { s.v.clear(); s.tag.clear(); }
    return s;
}
inline vector<PlaneT> hullPlanes(const Pts& p) {
    vector<PlaneT> r; int N = (int)p.size();
    for (int i = 0; i < N; i++) for (int j = i + 1; j < N; j++) for (int k = j + 1; k < N; k++) {
        V n = cross(p[j] - p[i], p[k] - p[i]); double l = len(n); if (l < 1e-7) continue; n = n * (1 / l); double d = dot(n, p[i]);
        int lo = 0, hi = 0; for (auto& q : p) { double e = dot(n, q) - d; if (e > 1e-5) hi++; if (e < -1e-5) lo++; if (lo && hi) break; }
        if (lo && hi) continue; if (!lo && !hi) continue;
        if (hi) { n = n * -1; d = -d; }
        bool dup = false; for (auto& q : r) if (dot(q.n, n) > 1 - 1e-7 && fabs(q.d - d) < 1e-4) { dup = true; break; }
        if (!dup) r.push_back({n, d, (int)r.size(), -1});
    }
    return r;
}
// 거의 평평한데 살짝 뒤틀린 면들을 한 면으로 합친다(대각선 금 방지).
inline vector<PlaneT> flatten(const vector<PlaneT>& in, double lim = .19) {
    int N = (int)in.size(); vector<Poly> f(N); vector<double> A(N, 0); vector<V> C(N); vector<int> ord, grp(N, -1);
    for (int i = 0; i < N; i++) { f[i] = facePoly(in, i); ord.push_back(i); auto& v = f[i].v; for (size_t k = 1; k + 1 < v.size(); k++) { double a = len(cross(v[k] - v[0], v[k + 1] - v[0])) / 2; A[i] += a; C[i] = C[i] + (v[0] + v[k] + v[k + 1]) * (a / 3); } }
    sort(ord.begin(), ord.end(), [&](int a, int b) { return A[a] > A[b]; }); vector<PlaneT> out;
    for (int s : ord) {
        if (grp[s] >= 0 || A[s] < 1e-9) continue; vector<int> m = {s}; grp[s] = (int)out.size(); V n = in[s].n * A[s], c = C[s]; double a = A[s];
        for (size_t k = 0; k < m.size(); k++) for (int t : f[m[k]].tag) if (t >= 0 && grp[t] < 0 && A[t] > 1e-9 && dot(unit(n), in[t].n) > cos(lim)) { grp[t] = grp[s]; m.push_back(t); n = n + in[t].n * A[t]; c = c + C[t]; a += A[t]; }
        n = unit(n); out.push_back({n, dot(n, c) / a, (int)out.size(), -1});
    }
    return out.size() < 4 ? in : out;
}
inline V center(const Pts& p) { V c; for (auto& q : p) c = c + q; return c * (1. / p.size()); }

struct Builder {
    vector<string> parts; map<string, int> partId;
    vector<Chart> charts; int solids = 0, hulls = 0; vector<Groove> grooves;
    int part(const string& s) { auto it = partId.find(s); if (it != partId.end()) return it->second; parts.push_back(s); return partId[s] = (int)parts.size() - 1; }

    Chart& planar(int part, int mat, const Pts& p, V n, const Pts* normals = nullptr) {
        Chart c; c.part = part; c.mat = mat; c.solid = solids; size_t N = p.size(); double best = 0; V u{1, 0, 0};
        for (size_t i = 0; i < N; i++) { V e = p[(i + 1) % N] - p[i]; double l = len(e); if (l > best) { best = l; u = e * (1 / l); } }
        V v = cross(n, u); double lu = 1e9, lv = 1e9, hu = -1e9, hv = -1e9;
        for (auto& q : p) { double a = dot(q, u), b = dot(q, v); lu = min(lu, a); hu = max(hu, a); lv = min(lv, b); hv = max(hv, b); }
        for (size_t i = 0; i < N; i++) c.v.push_back({dot(p[i], u) - lu, dot(p[i], v) - lv, p[i], normals ? (*normals)[i] : n});
        for (size_t i = 1; i + 1 < N; i++) c.t.push_back({0, (int)i, (int)i + 1});
        c.ax = u; c.ay = v; c.w = hu - lu; c.h = hv - lv;
        charts.push_back(move(c)); return charts.back();
    }
    void flat(int part, int mat, const Pts& p, V n, double shade) { Chart& c = planar(part, mat, p, n); c.flat = true; c.shade = shade; }
    // 안쪽을 향한 벽. a→b 는 위 모서리, d 만큼 안으로 판다.
    void wall(int part, int mat, V a, V b, V n, V facing, double d, double shade) {
        V m = cross(b - a, n); Pts q = {a, b, b - n * d, a - n * d}; if (dot(m, facing) < 0) { swap(q[0], q[1]); swap(q[2], q[3]); m = m * -1; }
        V k = unit(cross(q[1] - q[0], q[2] - q[0])); if (dot(k, facing) < 0) { reverse(q.begin(), q.end()); k = k * -1; }
        flat(part, mat, q, k, shade);
    }

    void hull(Hull& h) {
        int id = part(h.part); solids++;
        auto main = flatten(hullPlanes(h.p)); h.planes = main; if (main.size() < 4) throw runtime_error("Flat hull in " + h.part);
        double thin = 1e9; for (auto& q : main) { double lo = 1e9; for (auto& p : h.p) lo = min(lo, dot(q.n, p)); thin = min(thin, q.d - lo); }
        double w = min(h.bevel, thin * .3);
        vector<PlaneT> all = main;
        if (w > .002) for (int a = 0; a < (int)main.size(); a++) {
            Poly f = facePoly(main, a);
            for (size_t i = 0; i < f.v.size(); i++) {
                int b = f.tag[i]; if (b <= a) continue; double cs = max(-1., min(1., dot(main[a].n, main[b].n))), th = acos(cs); if (th < .22) continue;
                V n = unit(main[a].n + main[b].n); all.push_back({n, dot(n, f.v[i]) - w * sin(th / 2), a, b});
            }
        }
        // 선과 오목판이 어느 면의 것인지 정한다.
        auto pick = [&](V p, V q) { int best = -1; double e = .3; for (int a = 0; a < (int)main.size(); a++) { double k = max(fabs(dot(main[a].n, p) - main[a].d), fabs(dot(main[a].n, q) - main[a].d)); if (k >= e) continue; Poly f = facePoly(main, a); V m = (p + q) * .5; if (f.v.size() > 2 && inside(f.v, main[a].n, m - main[a].n * (dot(main[a].n, m) - main[a].d), 1e-3)) { e = k; best = a; } } return best; };
        for (auto& s : h.insets) { s.face = pick(s.p, s.p); if (s.face >= 0) s.n = main[s.face].n; else cerr << "inset miss " << h.part << " " << hulls << "\n"; }
        for (auto& l : h.lines) {
            l.face = l.plane ? pick(l.a, l.a) : pick(l.a, l.b); if (l.face < 0) { cerr << "line miss " << h.part << " " << hulls << "\n"; continue; }
            if (l.plane) { V n = main[l.face].n, d = unit(cross(n, l.b)), a = l.a - n * (dot(n, l.a) - main[l.face].d); l.a = a - d * .02; l.b = a + d * .02; l.plane = false; }
        }
        for (auto& s : h.scribes) s.face = pick(s.a, s.b);
        for (int a = 0; a < (int)all.size(); a++) {
            Poly f = facePoly(all, a); if (f.v.size() < 3) continue;
            if (all[a].j < 0) { mainFace(id, h, f, all[a].n, all[a].d, a); continue; }
            Pts ns; for (auto& p : f.v) {
                V n; bool on = false; for (auto& m : main) if (fabs(dot(m.n, p) - m.d) < 2e-5) { n = n + m.n; on = true; }
                if (!on) for (size_t k = main.size(); k < all.size(); k++) if (fabs(dot(all[k].n, p) - all[k].d) < 2e-5) n = n + main[all[k].i].n + main[all[k].j].n;
                ns.push_back(len(n) > 1e-6 ? unit(n) : all[a].n);
            }
            Chart& c = planar(id, h.mat, f.v, all[a].n, &ns); c.bevel = true;
        }
        hulls++;
    }
    struct Cell { Pts v; vector<int> groove; double depth; int mat; bool ring; };
    static bool inside(const Pts& p, V n, V q, double eps = 1e-6) { for (size_t i = 0; i < p.size(); i++) if (dot(cross(n, p[(i + 1) % p.size()] - p[i]), q - p[i]) < -eps) return false; return true; }
    static void cut(Cell& c, V n, double d, int tag) { Poly s{c.v, c.groove}; clip(s, n, d, tag); tidy(s); c.v = s.v; c.groove = s.tag; if (c.v.size() < 3) c.v.clear(); }

    void mainFace(int id, const Hull& h, const Poly& f, V n, double d, int face) {
        vector<Cell> cells = {{f.v, vector<int>(f.v.size(), 0), 0, h.mat, false}};
        for (auto& s : h.insets) {
            if (s.face != face) continue;
            Cell in = cells[0], ring = cells[0]; vector<Cell> out; size_t N = f.v.size(); vector<pair<V, double>> es;
            for (size_t i = 0; i < N; i++) { V e = unit(cross(f.v[(i + 1) % N] - f.v[i], n)); es.push_back({e, dot(e, f.v[i]) - s.m}); }
            for (auto& [e, k] : es) if (in.v.size()) cut(in, e, k, 0);
            if (in.v.empty()) continue;
            for (auto& [e, k] : es) { if (ring.v.empty()) break; Cell o = ring; cut(o, e * -1, -k, 0); o.ring = true; if (o.v.size()) out.push_back(o); cut(ring, e, k, 0); }
            for (size_t i = 0; i < in.v.size(); i++) {
                V a = in.v[i], b = in.v[(i + 1) % in.v.size()], m = cross(b - a, n);
                if (s.d > 0) wall(id, h.mat, a, b, n, m * -1, s.d, .42); else wall(id, h.mat, a - n * s.d, b - n * s.d, n, m, -s.d, 1.12);
            }
            in.depth = s.d; if (s.mat >= 0) in.mat = s.mat; cells = out; cells.push_back(in); break;
        }
        for (auto& l : h.lines) {
            if (l.face != face) continue; V a = l.a - n * (dot(n, l.a) - d), b = l.b - n * (dot(n, l.b) - d), m = (a + b) * .5, e = unit(cross(b - a, n));
            for (size_t i = 0; i < cells.size(); i++) if (!cells[i].ring && inside(cells[i].v, n, m)) {
                Cell p = cells[i], q = p; double k = dot(e, a); int tag = 1 + int(&l - &h.lines[0]);
                cut(p, e, k - l.w / 2, tag); cut(q, e * -1, -k - l.w / 2, tag); if (p.v.empty() || q.v.empty()) break;
                V g[2]; int gi = 0; for (auto* c : {&p, &q}) for (size_t t = 0; t < c->v.size(); t++) if (c->groove[t] == tag) { V x = c->v[t], y = c->v[(t + 1) % c->v.size()]; if (gi == 0) { g[0] = x; g[1] = y; } else { g[0] = (g[0] + y) * .5; g[1] = (g[1] + x) * .5; } gi++; }
                if (gi) grooves.push_back({hulls, g[0] - n * p.depth, g[1] - n * p.depth, n, l.w, l.d});
                cells[i] = p; cells.push_back(q); break;
            }
        }
        bool deep = false;
        for (auto& c : cells) {
            Pts p = c.v; for (auto& q : p) q = q - n * c.depth;
            Chart& k = planar(id, c.mat, p, n);
            for (size_t i = 0; i < p.size(); i++) { auto &a = k.v[i], &b = k.v[(i + 1) % p.size()]; if (!c.ring) k.edge.push_back({a.u, a.v, b.u, b.v}); }
            for (auto& s : h.scribes) { if (s.face != face) continue; auto uv = [&](V q) { return P2{dot(q, k.ax) - (dot(p[0], k.ax) - k.v[0].u), dot(q, k.ay) - (dot(p[0], k.ay) - k.v[0].v)}; }; auto a = uv(s.a), b = uv(s.b); k.scribe.push_back({a[0], a[1], b[0], b[1]}); }
            for (size_t i = 0; i < p.size(); i++) if (c.groove[i] > 0) { deep = true; double dp = h.lines[c.groove[i] - 1].d; V a = p[i], b = p[(i + 1) % p.size()]; wall(id, h.mat, a, b, n, cross(b - a, n), dp, .3); }
        }
        if (deep) {
            double dp = h.lines[0].d, base = 0; for (auto& c : cells) if (!c.ring) base = max(base, c.depth);
            Pts p = f.v; for (auto& q : p) q = q - n * (dp + base); flat(id, h.mat, p, n, .16);
            for (size_t i = 0; i < f.v.size(); i++) { V a = f.v[i], b = f.v[(i + 1) % f.v.size()]; wall(id, h.mat, a, b, n, cross(b - a, n) * -1, dp + base, .3); }
        }
    }

    // 원통, 노즐, 틀: 둥근 사각형(원 포함) 둘레를 따라 단면을 돌린다. 단면은 (바깥에서 들어온 거리, 높이).
    void sweep(const Sweep& s) {
        int id = part(s.part); solids++;
        V n = unit(s.n), u = unit(s.u - n * dot(s.u, n)), r = cross(u, n);
        struct S { V N; double sx, sy; double arc; }; vector<S> path; bool circle = fabs(s.w - 2 * s.rc) < 1e-6 && fabs(s.h - 2 * s.rc) < 1e-6;
        int k = max(1, s.k); const int sx[] = {1, -1, -1, 1}, sy[] = {1, 1, -1, -1};
        for (int q = 0; q < 4; q++) for (int j = 0; j <= k; j++) { if (circle && j == k) continue; double a = (q + double(j) / k) * M_PI / 2; path.push_back({r * cos(a) + u * sin(a), (double)sx[q], (double)sy[q], 0}); }
        auto at = [&](const S& p, double in, double hgt) { double cx = max(0., min(s.w / 2 - s.rc, s.w / 2 - in)), cy = max(0., min(s.h / 2 - s.rc, s.h / 2 - in)); return s.c + r * (cx * p.sx) + u * (cy * p.sy) + p.N * max(0., s.rc - in) + n * hgt; };
        // 모서리 깎기
        struct Q { double s, h; }; struct Seg { Q a, b; P2 na, nb; bool ch; }; vector<Seg> segs; size_t M = s.prof.size();
        vector<P2> dir(M - 1), nor(M - 1); vector<double> L(M - 1);
        for (size_t i = 0; i + 1 < M; i++) { double dx = -(s.prof[i + 1][0] - s.prof[i][0]), dh = s.prof[i + 1][1] - s.prof[i][1]; L[i] = max(1e-9, hypot(dx, dh)); dir[i] = {dx / L[i], dh / L[i]}; nor[i] = {dir[i][1], -dir[i][0]}; }
        vector<double> c0(M, 0); vector<char> soft(M, 0);
        for (size_t i = 1; i + 1 < M; i++) { double cs = dir[i - 1][0] * dir[i][0] + dir[i - 1][1] * dir[i][1]; if (cs > .82) soft[i] = 1; else c0[i] = min({s.ch, L[i - 1] * .35, L[i] * .35}); }
        for (size_t i = 0; i + 1 < M; i++) {
            Q a{s.prof[i][0] - dir[i][0] * c0[i], s.prof[i][1] + dir[i][1] * c0[i]}, b{s.prof[i + 1][0] + dir[i][0] * c0[i + 1], s.prof[i + 1][1] - dir[i][1] * c0[i + 1]};
            auto avg = [&](size_t x, size_t y) { double p = nor[x][0] + nor[y][0], q = nor[x][1] + nor[y][1], l = hypot(p, q); return P2{p / l, q / l}; };
            segs.push_back({a, b, soft[i] ? avg(i - 1, i) : nor[i], i + 1 < M - 1 && soft[i + 1] ? avg(i, i + 1) : nor[i], false});
            if (i + 2 < M && c0[i + 1] > 1e-4) { Q c{s.prof[i + 1][0] - dir[i + 1][0] * c0[i + 1], s.prof[i + 1][1] + dir[i + 1][1] * c0[i + 1]}; segs.push_back({b, c, nor[i], nor[i + 1], true}); }
        }
        size_t N = path.size();
        for (auto& g : segs) {
            double nh = (g.na[1] + g.nb[1]) * .5; bool cap = fabs(nh) > .97 && !g.ch;
            Chart c; c.part = id; c.mat = s.mat; c.solid = solids; c.bevel = g.ch; vector<double> arc(N + 1, 0); double mid = (g.a.s + g.b.s) / 2, sl = max(1e-4, hypot(g.a.s - g.b.s, g.a.h - g.b.h));
            for (size_t j = 0; j < N; j++) arc[j + 1] = arc[j] + max(1e-5, len(at(path[(j + 1) % N], mid, 0) - at(path[j], mid, 0)));
            if (cap && g.a.s > min(s.w, s.h) / 2 - 1e-6 && g.b.s > min(s.w, s.h) / 2 - 1e-6) continue;
            for (size_t j = 0; j <= N; j++) {
                const S& p = path[j % N]; V A = at(p, g.a.s, g.a.h), B = at(p, g.b.s, g.b.h); V nA = unit(p.N * g.na[0] + n * g.na[1]), nB = unit(p.N * g.nb[0] + n * g.nb[1]);
                if (cap) { auto uv = [&](V q) { q = q - s.c; return P2{dot(q, r) + s.w / 2, dot(q, u) + s.h / 2}; }; auto a = uv(A), b = uv(B); c.v.push_back({a[0], a[1], A, nA}); c.v.push_back({b[0], b[1], B, nB}); }
                else { c.v.push_back({arc[j], 0, A, nA}); c.v.push_back({arc[j], sl, B, nB}); }
            }
            c.ax = r; c.ay = u; c.w = cap ? s.w : arc[N]; c.h = cap ? s.h : sl;
            for (size_t j = 0; j < N; j++) {
                int a = int(2 * j), b = a + 1, d = a + 2, e = a + 3; V want = c.v[a].n + c.v[e].n;
                auto tri = [&](int x, int y, int z) { V m = cross(c.v[y].p - c.v[x].p, c.v[z].p - c.v[x].p); if (len(m) < 1e-10) return; if (dot(m, want) < 0) swap(y, z); c.t.push_back({x, y, z}); };
                tri(a, d, b); tri(b, d, e);
            }
            if (!g.ch && !cap && sl > .05) { c.edge.push_back({0, 0, arc[N], 0}); c.edge.push_back({0, sl, arc[N], sl}); }
            if (c.t.size()) charts.push_back(move(c));
        }
    }
    void tube(const Tube& t) {
        int id = part(t.part); solids++; Pts c; int per = 8;
        for (size_t i = 0; i + 1 < t.p.size(); i++) for (int j = 0; j < per; j++) {
            V a = t.p[i ? i - 1 : 0], b = t.p[i], d = t.p[i + 1], e = t.p[min(i + 2, t.p.size() - 1)]; double s = double(j) / per;
            c.push_back((b * 2 + (d - a) * s + (a * 2 - b * 5 + d * 4 - e) * (s * s) + (b * 3 - a - d * 3 + e) * (s * s * s)) * .5);
        }
        c.push_back(t.p.back()); double run = 0; V up = unit(cross(c[1] - c[0], fabs(unit(c[1] - c[0]).y) < .8 ? V{0, 1, 0} : V{1, 0, 0}));
        vector<Pts> ring, nr; vector<double> at;
        for (size_t i = 0; i < c.size(); i++) {
            V d = unit(c[min(i + 1, c.size() - 1)] - c[i ? i - 1 : 0]); up = unit(up - d * dot(up, d)); V w = cross(d, up); Pts a, b; if (i) run += len(c[i] - c[i - 1]); at.push_back(run);
            double r = t.r * (t.rib > 0 && i % 2 ? 1 - t.rib : 1);
            for (int j = 0; j <= t.seg; j++) { double q = 2 * M_PI * j / t.seg; V o = up * cos(q) + w * sin(q); a.push_back(c[i] + o * r); b.push_back(o); }
            ring.push_back(a); nr.push_back(b);
        }
        Chart k; k.part = id; k.mat = t.mat; k.solid = solids; k.w = run; k.h = 2 * M_PI * t.r; k.ax = {1, 0, 0}; k.ay = {0, 1, 0};
        for (size_t i = 0; i < ring.size(); i++) for (int j = 0; j <= t.seg; j++) k.v.push_back({at[i], k.h * j / t.seg, ring[i][j], nr[i][j]});
        for (size_t i = 0; i + 1 < ring.size(); i++) for (int j = 0; j < t.seg; j++) {
            int a = int(i * (t.seg + 1) + j), b = a + 1, d = a + t.seg + 1, e = d + 1; V m = cross(k.v[b].p - k.v[a].p, k.v[d].p - k.v[a].p); bool f = dot(m, k.v[a].n) < 0;
            if (f) { k.t.push_back({a, d, b}); k.t.push_back({b, d, e}); } else { k.t.push_back({a, b, d}); k.t.push_back({b, e, d}); }
        }
        charts.push_back(move(k));
    }
};
