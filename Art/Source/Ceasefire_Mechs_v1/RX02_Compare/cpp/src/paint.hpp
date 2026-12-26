// 가림(AO) 계산, 텍스처 배치, 칠하기, PNG/GLB 저장.
#pragma once
#include "design.hpp"

template <class F> inline void parallel(int n, F fn, int threads = 9) { vector<thread> t; atomic<int> next{0}; for (int k = 0; k < threads; k++) t.emplace_back([&] { for (int i; (i = next.fetch_add(16)) < n;) for (int j = i; j < min(n, i + 16); j++) fn(j); }); for (auto& x : t) x.join(); }

struct F3 { float x, y, z; }; inline F3 f3(V a) { return {(float)a.x, (float)a.y, (float)a.z}; }
struct BVH {
    struct Node { float lo[3], hi[3]; int l, n; }; struct Tri { F3 a, e1, e2; }; vector<Node> nodes; vector<Tri> tris;
    void build(vector<array<V, 3>>& t) {
        vector<int> id(t.size()); for (size_t i = 0; i < id.size(); i++) id[i] = (int)i; vector<V> c(t.size()); for (size_t i = 0; i < t.size(); i++) c[i] = (t[i][0] + t[i][1] + t[i][2]) * (1 / 3.);
        nodes.reserve(t.size() * 2); nodes.push_back({}); struct J { int node, b, e; }; vector<J> st{{0, 0, (int)t.size()}};
        while (st.size()) {
            J j = st.back(); st.pop_back(); double lo[3] = {1e9, 1e9, 1e9}, hi[3] = {-1e9, -1e9, -1e9};
            for (int i = j.b; i < j.e; i++) for (auto& p : t[id[i]]) { double q[3] = {p.x, p.y, p.z}; for (int k = 0; k < 3; k++) { lo[k] = min(lo[k], q[k]); hi[k] = max(hi[k], q[k]); } }
            Node& n = nodes[j.node]; for (int k = 0; k < 3; k++) { n.lo[k] = (float)lo[k] - 1e-4f; n.hi[k] = (float)hi[k] + 1e-4f; }
            if (j.e - j.b <= 4) { n.l = j.b; n.n = j.e - j.b; continue; }
            int ax = 0; for (int k = 1; k < 3; k++) if (hi[k] - lo[k] > hi[ax] - lo[ax]) ax = k; int m = (j.b + j.e) / 2; auto key = [&](int i) { return ax == 0 ? c[i].x : ax == 1 ? c[i].y : c[i].z; };
            nth_element(id.begin() + j.b, id.begin() + m, id.begin() + j.e, [&](int a, int b) { return key(a) < key(b); }); int L = (int)nodes.size(); n.l = L; n.n = 0; nodes.push_back({}); nodes.push_back({}); st.push_back({L, j.b, m}); st.push_back({L + 1, m, j.e});
        }
        for (int i : id) { auto& p = t[i]; tris.push_back({f3(p[0]), f3(p[1] - p[0]), f3(p[2] - p[0])}); }
    }
    float hit(V O, V D, float far) const {
        float o[3] = {(float)O.x, (float)O.y, (float)O.z}, d[3] = {(float)D.x, (float)D.y, (float)D.z}, r[3]; for (int k = 0; k < 3; k++) r[k] = 1 / (fabs(d[k]) < 1e-9f ? 1e-9f : d[k]);
        int st[64], sp = 0; st[sp++] = 0; float best = far;
        while (sp) {
            const Node& n = nodes[st[--sp]]; float a = 0, b = best; for (int k = 0; k < 3; k++) { float x = (n.lo[k] - o[k]) * r[k], y = (n.hi[k] - o[k]) * r[k]; a = max(a, min(x, y)); b = min(b, max(x, y)); } if (a > b) continue;
            if (!n.n) { const Node &L = nodes[n.l], &R = nodes[n.l + 1]; float e = 0; for (int k = 0; k < 3; k++) e += (R.lo[k] + R.hi[k] - L.lo[k] - L.hi[k]) * d[k]; st[sp++] = e > 0 ? n.l + 1 : n.l; st[sp++] = e > 0 ? n.l : n.l + 1; continue; }
            for (int i = n.l; i < n.l + n.n; i++) { auto& t = tris[i]; float px = d[1] * t.e2.z - d[2] * t.e2.y, py = d[2] * t.e2.x - d[0] * t.e2.z, pz = d[0] * t.e2.y - d[1] * t.e2.x, det = t.e1.x * px + t.e1.y * py + t.e1.z * pz; if (fabs(det) < 1e-12f) continue; float iv = 1 / det, sx = o[0] - t.a.x, sy = o[1] - t.a.y, sz = o[2] - t.a.z, u = (sx * px + sy * py + sz * pz) * iv; if (u < 0 || u > 1) continue; float qx = sy * t.e1.z - sz * t.e1.y, qy = sz * t.e1.x - sx * t.e1.z, qz = sx * t.e1.y - sy * t.e1.x, v = (d[0] * qx + d[1] * qy + d[2] * qz) * iv; if (v < 0 || u + v > 1) continue; float h = (t.e2.x * qx + t.e2.y * qy + t.e2.z * qz) * iv; if (h > 1e-4f && h < best) best = h; }
        }
        return best;
    }
};

inline uint32_t hsh(uint32_t x) { x ^= x >> 16; x *= 0x7feb352dU; x ^= x >> 15; x *= 0x846ca68bU; return x ^ (x >> 16); }
inline double rnd(uint32_t x) { return hsh(x) / 4294967296.; }
inline double noise(V p) {
    int X = (int)floor(p.x), Y = (int)floor(p.y), Z = (int)floor(p.z); double fx = p.x - X, fy = p.y - Y, fz = p.z - Z; auto s = [](double t) { return t * t * (3 - 2 * t); }; fx = s(fx); fy = s(fy); fz = s(fz); double r = 0;
    for (int i = 0; i < 8; i++) { int a = i & 1, b = i >> 1 & 1, c = i >> 2; r += rnd(uint32_t(X + a) * 73856093u ^ uint32_t(Y + b) * 19349663u ^ uint32_t(Z + c) * 83492791u) * (a ? fx : 1 - fx) * (b ? fy : 1 - fy) * (c ? fz : 1 - fz); }
    return r;
}
inline double fbm(V p, int o = 4) { double a = .5, r = 0, t = 0; for (int i = 0; i < o; i++) { r += a * noise(p); t += a; a *= .5; p = p * 2.03 + V{17.1, 3.7, 9.2}; } return r / t; }
inline double sstep(double a, double b, double x) { double t = max(0., min(1., (x - a) / (b - a))); return t * t * (3 - 2 * t); }

struct Eval { V p, n; bool in; };
// 조각 안의 (u,v) 가 입체의 어디인지. 밖이면 가장 가까운 삼각형으로 늘려 구한다.
inline Eval evalAt(const Chart& c, double u, double v) {
    double best = 1e18; Eval r{c.v[0].p, c.v[0].n, false};
    for (auto& t : c.t) {
        auto &A = c.v[t[0]], &B = c.v[t[1]], &C = c.v[t[2]]; double d = (B.v - C.v) * (A.u - C.u) + (C.u - B.u) * (A.v - C.v); if (fabs(d) < 1e-14) continue;
        double a = ((B.v - C.v) * (u - C.u) + (C.u - B.u) * (v - C.v)) / d, b = ((C.v - A.v) * (u - C.u) + (A.u - C.u) * (v - C.v)) / d, g = 1 - a - b, out = max(0., -min(a, min(b, g)));
        if (out < best) { best = out; if (out > 0) { a = max(0., a); b = max(0., b); g = max(0., g); double s = a + b + g; a /= s; b /= s; g /= s; } r.p = A.p * a + B.p * b + C.p * g; r.n = unit(A.n * a + B.n * b + C.n * g); r.in = out <= 1e-9; if (r.in) return r; }
    }
    return r;
}
inline double segDist(double u, double v, const array<double, 4>& e) { double dx = e[2] - e[0], dy = e[3] - e[1], l = dx * dx + dy * dy, t = l > 1e-12 ? max(0., min(1., ((u - e[0]) * dx + (v - e[1]) * dy) / l)) : 0; return hypot(u - e[0] - t * dx, v - e[1] - t * dy); }

inline const uint8_t* glyph(char c) {
    static const map<char, array<uint8_t, 7>> f = {{'A', {14, 17, 17, 31, 17, 17, 17}}, {'B', {30, 17, 17, 30, 17, 17, 30}}, {'C', {14, 17, 16, 16, 16, 17, 14}}, {'D', {30, 17, 17, 17, 17, 17, 30}}, {'E', {31, 16, 16, 30, 16, 16, 31}}, {'F', {31, 16, 16, 30, 16, 16, 16}}, {'G', {14, 17, 16, 23, 17, 17, 14}}, {'H', {17, 17, 17, 31, 17, 17, 17}}, {'I', {14, 4, 4, 4, 4, 4, 14}}, {'J', {7, 2, 2, 2, 2, 18, 12}}, {'K', {17, 18, 20, 24, 20, 18, 17}}, {'L', {16, 16, 16, 16, 16, 16, 31}}, {'M', {17, 27, 21, 21, 17, 17, 17}}, {'N', {17, 25, 21, 19, 17, 17, 17}}, {'O', {14, 17, 17, 17, 17, 17, 14}}, {'P', {30, 17, 17, 30, 16, 16, 16}}, {'R', {30, 17, 17, 30, 20, 18, 17}}, {'S', {15, 16, 16, 14, 1, 1, 30}}, {'T', {31, 4, 4, 4, 4, 4, 4}}, {'U', {17, 17, 17, 17, 17, 17, 14}}, {'V', {17, 17, 17, 17, 17, 10, 4}}, {'W', {17, 17, 17, 21, 21, 27, 17}}, {'X', {17, 17, 10, 4, 10, 17, 17}}, {'Y', {17, 17, 10, 4, 4, 4, 4}}, {'0', {14, 17, 19, 21, 25, 17, 14}}, {'1', {4, 12, 4, 4, 4, 4, 14}}, {'2', {14, 17, 1, 2, 4, 8, 31}}, {'4', {2, 6, 10, 18, 31, 2, 2}}, {'7', {31, 1, 2, 4, 8, 8, 8}}, {'-', {0, 0, 0, 31, 0, 0, 0}}};
    auto i = f.find(c); return i == f.end() ? nullptr : i->second.data();
}
inline double decalWidth(const Decal& d) { return d.kind == "big" ? 1.40 * d.h : d.kind == "text" ? d.h * (d.text.size() * 6 - 1) / 7. : d.h; }
// 데칼 좌표 (x 오른쪽, y 위, 가운데가 원점)에서 칠해지는지
inline bool covers(const Decal& d, double x, double y) {
    if (d.kind == "poly") { bool pos = false, neg = false; for (size_t i = 0; i < d.poly.size(); i++) { auto a = d.poly[i], b = d.poly[(i + 1) % d.poly.size()]; double k = (b[0] - a[0]) * (y - a[1]) - (b[1] - a[1]) * (x - a[0]); (k > 0 ? pos : neg) = true; } return !(pos && neg); }
    x /= d.h; y /= d.h;
    if (d.kind == "big") {
        x += .70; y += .5; if (y < 0 || y > 1) return false;
        if (x < .62) { double dx = fabs(x - .31), dy = fabs(y - .5); return x >= 0 && dx + dy < .67 && !(dx < .125 && dy < .31) && dx > .03; }
        x -= .78; if (x < 0 || x > .62) return false; if (y > .80) return true; double t = y / .8; return x > .10 + .30 * t && x < .33 + .29 * t;
    }
    if (d.kind == "tri") { y += .45; return y > 0 && y < .87 && fabs(x) < (.87 - y) * .577 && !(y > .13 && y < .62 && fabs(x) < (.62 - y) * .36 && !(fabs(x) < .045 && (y > .27 || y < .2))); }
    if (d.kind == "haz") { if (fabs(y) > .5 || fabs(x) > 2.1) return false; double k = x - y * .5 + 2.1; return fmod(k, 1.) < .58 && k > 0 && k < 3.6; }
    double cell = 1 / 7., X = x / cell + (d.text.size() * 6 - 1) / 2., Y = 3.5 - y / cell; if (X < 0 || Y < 0 || Y >= 7) return false; int i = int(X / 6), cx = int(X - i * 6); if (i >= (int)d.text.size() || cx > 4) return false; auto g = glyph(d.text[i]); return g && (g[int(Y)] >> (4 - cx) & 1);
}

struct Atlas {
    bool quick = false; set<const Chart*> textCharts;
    int N; vector<uint8_t> color, mr, normal; Builder& b; const Design& d; double scale = 0;
    Atlas(int n, Builder& b, const Design& d) : N(n), color(size_t(n) * n * 3), mr(size_t(n) * n * 3), normal(size_t(n) * n * 3, 128), b(b), d(d) { for (size_t i = 2; i < normal.size(); i += 3) normal[i] = 255; }

    void occlusion() {
        vector<array<V, 3>> t; for (auto& c : b.charts) for (auto& k : c.t) t.push_back({c.v[k[0]].p, c.v[k[1]].p, c.v[k[2]].p}); BVH bvh; bvh.build(t); const int RAYS = quick ? 14 : 72; const double FAR = 2.2;
        parallel((int)b.charts.size(), [&](int i) {
            Chart& c = b.charts[i]; if (c.flat) { c.aw = c.ah = 1; c.ao = {(float)c.shade}; return; } double g = 22; c.aw = max(2, min(96, int(c.w * g) + 2)); c.ah = max(2, min(96, int(c.h * g) + 2)); c.ao.resize(size_t(c.aw) * c.ah); c.aoMax = 0;
            for (int y = 0; y < c.ah; y++) for (int x = 0; x < c.aw; x++) {
                Eval e = evalAt(c, min(c.w * .999, max(c.w * .001, c.w * x / (c.aw - 1))), min(c.h * .999, max(c.h * .001, c.h * y / (c.ah - 1)))); V n = e.n, u = unit(cross(n, fabs(n.y) < .8 ? V{0, 1, 0} : V{1, 0, 0})), v = cross(n, u), o = e.p + n * .006; double sum = 0, rot = rnd(uint32_t(i * 7919 + y * 131 + x));
                for (int k = 0; k < RAYS; k++) { double r1 = (k + .5) / RAYS, a = 2 * M_PI * fmod(k * .61803398875 + rot, 1), s = sqrt(r1); V dir = u * (s * cos(a)) + v * (s * sin(a)) + n * sqrt(1 - r1); float h = bvh.hit(o, dir, (float)FAR); if (h < FAR) sum += pow(1 - h / FAR, .7); if (dir.y < 0) { double g = -o.y / dir.y; if (g > 0 && g < FAR && h >= FAR) sum += .5 * (1 - g / FAR); } }
                float ao = (float)max(0., 1 - sum / RAYS); c.ao[y * c.aw + x] = ao; c.aoMax = max(c.aoMax, ao);
            }
        });
    }
    double aoAt(const Chart& c, double u, double v) const { double x = c.w > 1e-9 ? u / c.w * (c.aw - 1) : 0, y = c.h > 1e-9 ? v / c.h * (c.ah - 1) : 0; x = max(0., min(c.aw - 1.001, x)); y = max(0., min(c.ah - 1.001, y)); if (c.aw < 2) return c.ao[0]; int X = (int)x, Y = (int)y; double fx = x - X, fy = y - Y; auto A = [&](int i, int j) { return c.ao[min(j, c.ah - 1) * c.aw + min(i, c.aw - 1)]; }; return (A(X, Y) * (1 - fx) + A(X + 1, Y) * fx) * (1 - fy) + (A(X, Y + 1) * (1 - fx) + A(X + 1, Y + 1) * fx) * fy; }

    // 높이순 선반 배치. 들어갈 때까지 밀도를 낮춘다.
    void pack() {
        vector<int> id; for (size_t i = 0; i < b.charts.size(); i++) if (!mats[b.charts[i].mat].glow) id.push_back((int)i); const int pad = 2;
        auto density = [&](const Chart& c) { double k = c.flat ? .04 : c.aoMax < .05 ? .1 : c.aoMax < .16 ? .45 : 1; if (c.mat == DRK || c.mat == RUB) k *= .5; else if (c.mat == GUN || c.mat == STL || c.mat == BRS || c.mat == BLK3) k *= .72; if (textCharts.count(&c)) k *= 1.75; return k; };
        for (auto& c : b.charts) if (!c.flat && !c.bevel && c.mat <= RED2) for (auto& k : d.decals) if (k.kind == "text" && b.parts[c.part] == k.part && dot(c.v[0].n, k.n) > .6 && fabs(dot(c.v[0].p - k.p, k.n)) < .14) { P2 lo{1e9, 1e9}, hi{-1e9, -1e9}; for (auto& q : c.v) { P2 t{dot(q.p - k.p, cross(k.u, k.n)), dot(q.p - k.p, k.u)}; for (int i = 0; i < 2; i++) { lo[i] = min(lo[i], t[i]); hi[i] = max(hi[i], t[i]); } } if (lo[0] < 0 && hi[0] > 0 && lo[1] < 0 && hi[1] > 0) textCharts.insert(&c); }
        auto attempt = [&](double s) {
            for (int i : id) { Chart& c = b.charts[i]; c.dens = s * density(c); c.W = max(c.flat ? 1 : 2, (int)ceil(c.w * c.dens)); c.H = max(c.flat ? 1 : 2, (int)ceil(c.h * c.dens)); if (c.W > N - 2 * pad) c.W = N - 2 * pad; }
            sort(id.begin(), id.end(), [&](int a, int e) { return b.charts[a].H != b.charts[e].H ? b.charts[a].H > b.charts[e].H : b.charts[a].W > b.charts[e].W; }); int x = 0, y = 0, row = 0;
            for (int i : id) { Chart& c = b.charts[i]; int w = c.W + 2 * pad, h = c.H + 2 * pad; if (x + w > N) { x = 0; y += row; row = 0; } if (!row) row = h; if (y + h > N) return false; c.X = x + pad; c.Y = y + pad; x += w; } return true;
        };
        double lo = 20, hi = 400; for (int i = 0; i < 14; i++) { double m = (lo + hi) / 2; (attempt(m) ? lo : hi) = m; } attempt(lo); scale = lo;
    }
    P2 uv(const Chart& c, double u, double v) const { return {(c.X + (c.w > 1e-9 ? u / c.w : .5) * c.W) / N, (c.Y + (c.h > 1e-9 ? v / c.h : .5) * c.H) / N}; }

    void paint() {
        parallel((int)b.charts.size(), [&](int ci) {
            const Chart& c = b.charts[ci]; const MatDef& m = mats[c.mat]; if (m.glow) return; bool armor = c.mat <= RED2, metal = m.metal > .5; const int pad = 2; int W = c.W + 2 * pad, H = c.H + 2 * pad;
            vector<const Decal*> dec; if (!c.flat) for (auto& k : d.decals) if (b.parts[c.part] == k.part) { double r = k.kind == "poly" ? 1 : k.kind == "haz" ? 2.2 * k.h : decalWidth(k); V n = c.v[0].n; if (dot(n, k.n) < .6) continue; bool near = false; for (auto& q : c.v) if (len(q.p - k.p) < r + 1.6) near = true; if (near && fabs(dot(c.v[0].p - k.p, k.n)) < .25) dec.push_back(&k); }
            double tone = 1 + (rnd(c.solid * 31 + 7) - .5) * .13 + (rnd(ci * 17 + 3) - .5) * .05, dirt = .5 + rnd(c.solid * 13) * .5; bool outline = armor && !c.bevel && min(c.w, c.h) > .22 && rnd(ci * 5 + 1) < .55;
            struct Scr { double x, y, dx, dy, l; }; vector<Scr> scr; if (armor && !c.bevel && !c.flat) { int n = int(c.w * c.h * 4 + rnd(ci)); for (int i = 0; i < n; i++) { double a = rnd(ci * 91 + i) * 6.28; scr.push_back({rnd(ci * 77 + i * 3) * c.w, rnd(ci * 55 + i * 5) * c.h, cos(a), sin(a), .02 + .09 * rnd(ci + i * 9)}); } }
            vector<float> hgt(size_t(W) * H, 0); vector<array<float, 6>> px(size_t(W) * H);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) {
                double u = max(0., min(1., (x - pad + .5) / c.W)) * c.w, v = max(0., min(1., (y - pad + .5) / c.H)) * c.h, k = 1; double r = m.r, g = m.g, bl = m.b, me = m.metal, ro = m.rough, ao = aoAt(c, u, v), h = 0;
                if (c.flat) { k = .5 + .5 * c.shade; px[y * W + x] = {float(r * k), float(g * k), float(bl * k), (float)me, .75f, (float)min(1., c.shade)}; continue; }
                Eval e = evalAt(c, u, v); V p = e.p; double n1 = fbm(p * 1.7), n2 = fbm(p * 7.5), n3 = noise(p * 38), ed = 9; for (auto& q : c.edge) ed = min(ed, segDist(u, v, q));
                k = tone * (1 + (n1 - .5) * .16 + (n2 - .5) * .10 + (n3 - .5) * .03); ro += (n2 - .5) * .22;
                if (fabs(e.n.y) < .75) k *= 1 - .10 * sstep(.52, .75, fbm(V{p.x * 9, p.y * .8, p.z * 9}));                       // 흘러내린 자국
                double lift = 0; if (armor) { if (c.bevel) lift = .28 + .34 * sstep(.45, .72, n2); else if (ed < .012) lift = .42 * (1 - ed / .012) * sstep(.45, .65, fbm(p * 11)); }
                r *= k; g *= k; bl *= k; if (lift > 0) { r += (r * .6 + 14) * lift; g += (g * .6 + 14) * lift; bl += (bl * .6 + 15) * lift; }
                double chip = armor ? (c.bevel ? sstep(.72, .75, fbm(p * 15)) * .7 : sstep(.665, .70, fbm(p * 17)) * (1 - sstep(.003, .022, ed)) * .8) : 0;   // 모서리 칠 벗겨짐
                for (auto& s : scr) { double t = max(0., min(1., ((u - s.x) * s.dx + (v - s.y) * s.dy) / s.l)), q = hypot(u - s.x - s.dx * t * s.l, v - s.y - s.dy * t * s.l); if (q < .0045) { chip = max(chip, .13 * (1 - q / .0045)); h -= .002; } }
                if (chip > 0) { r += (126 - r) * chip; g += (128 - g) * chip; bl += (132 - bl) * chip; me += (.85 - me) * chip; ro += (.38 - ro) * chip; h -= .003 * chip; }
                if (outline) { double q = fabs(ed - .042); if (q < .006) { double a = .55 * (1 - q / .006); r *= 1 - a; g *= 1 - a; bl *= 1 - a; h -= .006 * (1 - q / .006); } }
                for (auto& s : c.scribe) { double q = segDist(u, v, s); if (q < .008) { double a = .65 * (1 - q / .008); r *= 1 - a; g *= 1 - a; bl *= 1 - a; h -= .008 * (1 - q / .008); } }
                for (auto* q : dec) { V o = p - q->p; double dn = fabs(dot(o, q->n)); if (dn > .14 || dot(e.n, q->n) < .6) continue; V ri = cross(q->u, q->n); double dx = dot(o, ri), dy = dot(o, q->u), st = .3 / c.dens; int hit = 0; for (int a = -1; a <= 1; a++) for (int z = -1; z <= 1; z++) hit += covers(*q, dx + a * st, dy + z * st); if (!hit) continue; double a = hit / 9. * (q->kind == "text" ? .78 : .95) * (1 - .7 * sstep(.66, .71, fbm(p * 16 + V{4, 4, 4}))) * (1 - chip); auto& w = mats[q->mat]; double kk = 1 + (n1 - .5) * .15; r += (w.r * kk - r) * a; g += (w.g * kk - g) * a; bl += (w.b * kk - bl) * a; me *= 1 - a; ro += (.5 - ro) * a; }
                double grime = (1 - ao) * dirt * (.35 + .9 * n1); grime = min(.75, grime); r += (r * .30 + 5 - r) * grime * .8; g += (g * .28 + 4 - g) * grime * .8; bl += (bl * .26 + 3 - bl) * grime * .8; ro += .25 * grime; if (metal && n2 > .60 && ao < .75) { double a = .35 * sstep(.60, .72, n2); r += (112 - r) * a; g += (74 - g) * a; bl += (42 - bl) * a; ro += .2 * a; me -= .3 * a; }
                h += (n3 - .5) * .0012; px[y * W + x] = {(float)r, (float)g, (float)bl, (float)me, (float)max(.08, min(1., ro)), (float)ao}; hgt[y * W + x] = (float)h;
            }
            auto put = [](double v) { return (uint8_t)max(0., min(255., v + .5)); };
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) {
                size_t o = (size_t(c.Y - pad + y) * N + (c.X - pad + x)) * 3; auto& q = px[y * W + x]; color[o] = put(q[0]); color[o + 1] = put(q[1]); color[o + 2] = put(q[2]); mr[o] = put(q[5] * 255); mr[o + 1] = put(q[4] * 255); mr[o + 2] = put(q[3] * 255);
                if (!c.flat) { auto Hh = [&](int i, int j) { return hgt[max(0, min(H - 1, j)) * W + max(0, min(W - 1, i))]; }; double sx = (Hh(x - 1, y) - Hh(x + 1, y)) * c.dens * .5, sy = (Hh(x, y - 1) - Hh(x, y + 1)) * c.dens * .5, l = 1 / sqrt(sx * sx + sy * sy + 1); normal[o] = put((sx * l * .5 + .5) * 255); normal[o + 1] = put((-sy * l * .5 + .5) * 255); normal[o + 2] = put((l * .5 + .5) * 255); }
            }
        });
    }
};

// ---- 파일 ----
using Bytes = vector<uint8_t>;
inline void be(Bytes& b, uint32_t x) { for (int i = 3; i >= 0; i--) b.push_back(x >> (8 * i)); }
inline Bytes deflate(const Bytes& in) { // 고정 허프만 + LZ77
    Bytes out{0x78, 0x9c}; uint64_t bit = 0; int nb = 0; auto put = [&](uint32_t v, int n) { bit |= uint64_t(v) << nb; nb += n; while (nb >= 8) { out.push_back(bit & 255); bit >>= 8; nb -= 8; } }; auto rev = [](uint32_t v, int n) { uint32_t r = 0; while (n--) { r = r << 1 | (v & 1); v >>= 1; } return r; };
    auto lit = [&](int s) { if (s < 144) put(rev(0x30 + s, 8), 8); else if (s < 256) put(rev(0x190 + s - 144, 9), 9); else if (s < 280) put(rev(s - 256, 7), 7); else put(rev(0xC0 + s - 280, 8), 8); };
    static const int LB[] = {3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 15, 17, 19, 23, 27, 31, 35, 43, 51, 59, 67, 83, 99, 115, 131, 163, 195, 227, 258}, LE[] = {0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 0}, DB[] = {1, 2, 3, 4, 5, 7, 9, 13, 17, 25, 33, 49, 65, 97, 129, 193, 257, 385, 513, 769, 1025, 1537, 2049, 3073, 4097, 6145, 8193, 12289, 16385, 24577}, DE[] = {0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12, 13, 13};
    put(1, 1); put(1, 2); vector<int> head(1 << 15, -1), prev(in.size(), -1); size_t n = in.size(), i = 0; auto key = [&](size_t p) { return ((in[p] << 10) ^ (in[p + 1] << 5) ^ in[p + 2]) & 32767; };
    while (i < n) { int bl = 0, bd = 0; if (i + 2 < n) { int c = head[key(i)], tries = 12; while (c >= 0 && i - c <= 32768 && tries--) { int l = 0; while (l < 258 && i + l < n && in[c + l] == in[i + l]) l++; if (l > bl) { bl = l; bd = int(i - c); } c = prev[c]; } } int step = 1; if (bl >= 4) { int k = 28; while (LB[k] > bl) k--; lit(257 + k); put(bl - LB[k], LE[k]); int q = 29; while (DB[q] > bd) q--; put(rev(q, 5), 5); put(bd - DB[q], DE[q]); step = bl; } else lit(in[i]); while (step--) { if (i + 2 < n) { int k = key(i); prev[i] = head[k]; head[k] = (int)i; } i++; } }
    lit(256); put(0, 7); uint32_t a = 1, s = 0; for (auto c : in) { a = (a + c) % 65521; s = (s + a) % 65521; } be(out, s << 16 | a); return out;
}
inline Bytes png(const vector<uint8_t>& rgb, int N) {
    static uint32_t T[256]; if (!T[1]) for (uint32_t i = 0; i < 256; i++) { uint32_t c = i; for (int k = 0; k < 8; k++) c = c & 1 ? 0xedb88320u ^ (c >> 1) : c >> 1; T[i] = c; }
    Bytes o{137, 80, 78, 71, 13, 10, 26, 10}; auto chunk = [&](const char* t, const Bytes& d) { be(o, (uint32_t)d.size()); size_t s = o.size(); o.insert(o.end(), t, t + 4); o.insert(o.end(), d.begin(), d.end()); uint32_t c = ~0u; for (size_t i = s; i < o.size(); i++) c = T[(c ^ o[i]) & 255] ^ (c >> 8); be(o, ~c); };
    Bytes h; be(h, N); be(h, N); for (int v : {8, 2, 0, 0, 0}) h.push_back(v); chunk("IHDR", h); Bytes raw; raw.reserve(size_t(N) * (N * 3 + 1)); for (int y = 0; y < N; y++) { raw.push_back(1); const uint8_t* p = &rgb[size_t(y) * N * 3]; for (int x = 0; x < N * 3; x++) raw.push_back(x < 3 ? p[x] : p[x] - p[x - 3]); } chunk("IDAT", deflate(raw)); chunk("IEND", {}); return o;
}
inline void writeFile(const fs::path& p, const Bytes& b) { fs::create_directories(p.parent_path()); ofstream f(p, ios::binary); f.write((const char*)b.data(), b.size()); if (!f) throw runtime_error("Cannot write " + p.string()); }

inline size_t saveGlb(const fs::path& out, const Builder& b, const Design& d, const Atlas& a, map<string, size_t>& tri) {
    Bytes bin; ostringstream views, acc, meshes, nodes; int nv = 0, na = 0, nm = 0; views << setprecision(9); acc << setprecision(9); nodes << setprecision(9); size_t total = 0;
    auto view = [&](const void* p, size_t n, int target) { while (bin.size() % 4) bin.push_back(0); views << (nv ? "," : "") << "{\"buffer\":0,\"byteOffset\":" << bin.size() << ",\"byteLength\":" << n; if (target) views << ",\"target\":" << target; views << "}"; bin.insert(bin.end(), (const uint8_t*)p, (const uint8_t*)p + n); return nv++; };
    auto accessor = [&](int v, int type, size_t count, const char* t, string extra = "") { acc << (na ? "," : "") << "{\"bufferView\":" << v << ",\"componentType\":" << type << ",\"count\":" << count << ",\"type\":\"" << t << "\"" << extra << "}"; return na++; };
    vector<string> tex; vector<int> glowIds; map<int, int> matIndex; ostringstream materials; materials << R"({"name":"RX02","pbrMetallicRoughness":{"baseColorTexture":{"index":0},"metallicRoughnessTexture":{"index":1}},"normalTexture":{"index":2},"occlusionTexture":{"index":1}})"; int nmat = 1;
    for (size_t j = 0; j < d.joints.size(); j++) {
        auto& [name, piv] = d.joints[j]; int id = b.partId.count(name) ? b.partId.at(name) : -1; string prims;
        for (int group = -1; group < MATS; group++) {
            if (group >= 0 && !mats[group].glow) continue; vector<float> P, Nn, U, T; vector<uint32_t> I; float lo[3] = {1e9f, 1e9f, 1e9f}, hi[3] = {-1e9f, -1e9f, -1e9f};
            for (auto& c : b.charts) if (c.part == id && (group < 0 ? !mats[c.mat].glow : c.mat == group)) {
                uint32_t base = uint32_t(P.size() / 3); for (auto& v : c.v) { V p = v.p - piv; float q[3] = {(float)p.x, (float)p.y, (float)p.z}; for (int k = 0; k < 3; k++) { P.push_back(q[k]); lo[k] = min(lo[k], q[k]); hi[k] = max(hi[k], q[k]); } V n = unit(v.n); for (double k : {n.x, n.y, n.z}) Nn.push_back((float)k); auto uv = a.uv(c, v.u, v.v); U.push_back((float)uv[0]); U.push_back((float)uv[1]); V t = unit(c.ax - n * dot(c.ax, n)); for (double k : {t.x, t.y, t.z, -1.}) T.push_back((float)k); }
                for (auto& t : c.t) for (int k : t) I.push_back(base + k);
            }
            if (I.empty()) continue; int mi = 0; if (group >= 0) { if (!matIndex.count(group)) { auto& m = mats[group]; auto lin = [](int c) { return pow(c / 255., 2.2); }; materials << ",{\"name\":\"" << m.name << "\",\"pbrMetallicRoughness\":{\"baseColorFactor\":[" << lin(m.r) * .4 << "," << lin(m.g) * .4 << "," << lin(m.b) * .4 << ",1],\"metallicFactor\":0,\"roughnessFactor\":0.3},\"emissiveFactor\":[" << lin(m.r) << "," << lin(m.g) << "," << lin(m.b) << "]}"; matIndex[group] = nmat++; } mi = matIndex[group]; }
            ostringstream mm; mm << ",\"min\":[" << lo[0] << "," << lo[1] << "," << lo[2] << "],\"max\":[" << hi[0] << "," << hi[1] << "," << hi[2] << "]"; size_t nvx = P.size() / 3; int ap = accessor(view(P.data(), P.size() * 4, 34962), 5126, nvx, "VEC3", mm.str()), an = accessor(view(Nn.data(), Nn.size() * 4, 34962), 5126, nvx, "VEC3"), au = accessor(view(U.data(), U.size() * 4, 34962), 5126, nvx, "VEC2"), at = accessor(view(T.data(), T.size() * 4, 34962), 5126, nvx, "VEC4"), ai = accessor(view(I.data(), I.size() * 4, 34963), 5125, I.size(), "SCALAR");
            ostringstream s; s << (prims.empty() ? "" : ",") << "{\"attributes\":{\"POSITION\":" << ap << ",\"NORMAL\":" << an << ",\"TEXCOORD_0\":" << au << ",\"TANGENT\":" << at << "},\"indices\":" << ai << ",\"material\":" << mi << "}"; prims += s.str(); total += I.size() / 3; tri[name] += I.size() / 3;
        }
        if (prims.empty()) continue; meshes << (nm ? "," : "") << "{\"name\":\"" << name << "\",\"primitives\":[" << prims << "]}"; nodes << (nm ? "," : "") << "{\"name\":\"" << name << "\",\"mesh\":" << nm << ",\"translation\":[" << piv.x << "," << piv.y << "," << piv.z << "]}"; nm++;
    }
    string imgs; int k = 0; Bytes P[3]; thread th[3] = {thread([&] { P[0] = png(a.color, a.N); }), thread([&] { P[1] = png(a.mr, a.N); }), thread([&] { P[2] = png(a.normal, a.N); })}; for (auto& t : th) t.join(); for (auto n : {"BaseColor", "ORM", "Normal"}) { imgs += string(k ? "," : "") + "{\"name\":\"" + n + "\",\"mimeType\":\"image/png\",\"bufferView\":" + to_string(view(P[k].data(), P[k].size(), 0)) + "}"; writeFile(out.parent_path() / ("RX02_" + string(n) + ".png"), P[k]); k++; }
    while (bin.size() % 4) bin.push_back(0); string scene; for (int i = 0; i < nm; i++) scene += (i ? "," : "") + to_string(i);
    string j = "{\"asset\":{\"version\":\"2.0\",\"generator\":\"Ceasefire MechBuilder C++17\"},\"scene\":0,\"scenes\":[{\"nodes\":[" + scene + "]}],\"nodes\":[" + nodes.str() + "],\"meshes\":[" + meshes.str() + "],\"materials\":[" + materials.str() + "],\"textures\":[{\"source\":0,\"sampler\":0},{\"source\":1,\"sampler\":0},{\"source\":2,\"sampler\":0}],\"samplers\":[{\"magFilter\":9729,\"minFilter\":9987}],\"images\":[" + imgs + "],\"accessors\":[" + acc.str() + "],\"bufferViews\":[" + views.str() + "],\"buffers\":[{\"byteLength\":" + to_string(bin.size()) + "}]}"; while (j.size() % 4) j += ' ';
    Bytes o; auto le = [&](uint32_t x) { for (int i = 0; i < 4; i++) o.push_back(x >> (8 * i)); }; le(0x46546c67); le(2); le(uint32_t(28 + j.size() + bin.size())); le((uint32_t)j.size()); le(0x4e4f534a); o.insert(o.end(), j.begin(), j.end()); le((uint32_t)bin.size()); le(0x004e4942); o.insert(o.end(), bin.begin(), bin.end()); writeFile(out, o); return total;
}
