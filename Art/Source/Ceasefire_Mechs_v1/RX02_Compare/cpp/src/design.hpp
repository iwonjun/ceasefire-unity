// 설계 도구: 좌표계(스터드, 1 = 0.5m, 위 +Y, 앞 -Z, 기체의 오른쪽 +X)와 좌우 대칭, 기본 부품.
#pragma once
#include "geo.hpp"

enum Mat { BLK, BLK2, BLK3, RED, RED2, GUN, DRK, STL, BRS, YEL, GLW, YGL, RUB, LNS, WHT, MATS };
struct MatDef { const char* name; int r, g, b; double metal, rough; bool glow; };
constexpr MatDef mats[MATS] = {
    {"Armor_Black", 55, 55, 58, .05, .46, false}, {"Armor_Gray", 75, 76, 80, .10, .44, false}, {"Armor_Dark", 32, 32, 35, .05, .55, false},
    {"Armor_Crimson", 112, 29, 36, .05, .40, false}, {"Armor_Crimson_Dark", 82, 22, 29, .05, .46, false}, {"Frame_Gunmetal", 104, 109, 116, .75, .42, false},
    {"Frame_Dark", 30, 31, 35, .45, .60, false}, {"Steel", 172, 174, 178, .95, .28, false}, {"Brass", 186, 124, 48, .95, .32, false}, {"Yellow", 246, 186, 10, 0, .45, false},
    {"Glow_Red", 255, 34, 58, 0, .3, true}, {"Glow_Yellow", 255, 186, 20, 0, .35, true}, {"Rubber", 24, 24, 27, 0, .85, false}, {"Lens", 88, 10, 26, .3, .08, false}, {"White", 236, 236, 230, 0, .5, false}};

struct Xf { V x{1, 0, 0}, y{0, 1, 0}, z{0, 0, 1}, o; V p(V a) const { return o + x * a.x + y * a.y + z * a.z; } V d(V a) const { return x * a.x + y * a.y + z * a.z; } };
inline Pts operator+(Pts a, const Pts& b) { a.insert(a.end(), b.begin(), b.end()); return a; }

struct Design {
    deque<Hull> hulls; deque<Sweep> sweeps; deque<Tube> tubes; deque<Decal> decals; vector<pair<string, V>> joints;
    string at; double mir = 1; Xf f;

    V P(V a) const { a = f.p(a); a.x *= mir; return a; }
    V N(V a) const { a = f.d(a); a.x *= mir; return a; }
    Pts PP(Pts a) const { for (auto& p : a) p = P(p); return a; }
    string side() const { return mir > 0 ? "R" : "L"; }
    void part(const string& n, V pivot) { at = n; for (auto& j : joints) if (j.first == n) return; pivot.x *= mir; joints.push_back({n, pivot}); }
    template <class F> void both(F fn) { for (double m : {1., -1.}) { mir = m; fn(); } mir = 1; }
    template <class F> void in(Xf x, F fn) { Xf old = f; f = x; fn(); f = old; }

    struct HB {
        Design* d; Hull* h;
        HB& line(V a, V b, double w = .022, double dp = .03) { h->lines.push_back({d->P(a), d->P(b), w, dp}); return *this; }
        // p를 지나고 축에 수직인 홈: s('y', p)는 가로줄, s('x', p)는 세로줄.
        HB& s(char ax, V p, double w = .022, double dp = .03) { Line l{d->P(p), d->N(ax == 'x' ? V{1, 0, 0} : ax == 'y' ? V{0, 1, 0} : V{0, 0, 1}), w, dp}; l.plane = true; h->lines.push_back(l); return *this; }
        HB& inset(V p, double m = .06, double dp = .02, int mat = -1) { h->insets.push_back({d->P(p), m, dp, mat, -1, {}}); return *this; }
        HB& scribe(V a, V b) { h->scribes.push_back({d->P(a), d->P(b), 0, 0}); return *this; }
    };
    HB hull(int m, double bevel, Pts p) { hulls.push_back({at, m, bevel, PP(p), {}, {}, {}, {}}); return {this, &hulls.back()}; }
    // 좌우 대칭 입체: 오른쪽 점만 주면 왼쪽을 채운다.
    static Pts S(Pts p) { Pts q = p; for (auto a : p) if (fabs(a.x) > 1e-9) { a.x = -a.x; q.push_back(a); } return q; }
    static Pts box(double x0, double x1, double y0, double y1, double z0, double z1) { Pts r; for (double x : {x0, x1}) for (double y : {y0, y1}) for (double z : {z0, z1}) r.push_back({x, y, z}); return r; }
    static Pts boxc(V c, V s) { return box(c.x - s.x / 2, c.x + s.x / 2, c.y - s.y / 2, c.y + s.y / 2, c.z - s.z / 2, c.z + s.z / 2); }
    // 모서리를 딴 상자. axis 방향에서 본 네 귀를 c 만큼 자른다.
    static Pts oct(double x0, double x1, double y0, double y1, double z0, double z1, double c, char axis = 'y') {
        Pts r; auto four = [&](double a0, double a1, double b0, double b1) { vector<P2> q; for (int i : {0, 1}) for (int j : {0, 1}) { double a = i ? a1 : a0, b = j ? b1 : b0, da = i ? -c : c, db = j ? -c : c; q.push_back({a + da, b}); q.push_back({a, b + db}); } return q; };
        if (axis == 'y') for (auto q : four(x0, x1, z0, z1)) for (double y : {y0, y1}) r.push_back({q[0], y, q[1]});
        if (axis == 'x') for (auto q : four(y0, y1, z0, z1)) for (double x : {x0, x1}) r.push_back({x, q[0], q[1]});
        if (axis == 'z') for (auto q : four(x0, x1, y0, y1)) for (double z : {z0, z1}) r.push_back({q[0], q[1], z});
        return r;
    }
    static Pts exZ(vector<P2> xy, double z0, double z1, double shrink = 0) { Pts r; P2 c{0, 0}; for (auto& q : xy) { c[0] += q[0] / xy.size(); c[1] += q[1] / xy.size(); } for (auto& q : xy) { r.push_back({q[0], q[1], z0}); r.push_back({q[0] + (c[0] - q[0]) * shrink, q[1] + (c[1] - q[1]) * shrink, z1}); } return r; }
    static Pts exX(vector<P2> zy, double x0, double x1, double shrink = 0) { Pts r; P2 c{0, 0}; for (auto& q : zy) { c[0] += q[0] / zy.size(); c[1] += q[1] / zy.size(); } for (auto& q : zy) { r.push_back({x0, q[1], q[0]}); r.push_back({x1, q[1] + (c[1] - q[1]) * shrink, q[0] + (c[0] - q[0]) * shrink}); } return r; }

    static V anyUp(V n) { n = unit(n); return fabs(n.y) < .9 ? V{0, 1, 0} : V{0, 0, -1}; }
    // 단면 (반지름, 높이) 로 돌린 부품
    void lathe(int m, V c, V n, vector<P2> prof, int seg = 24, double ch = .012, string kind = "lathe") {
        double R = 0; for (auto& p : prof) R = max(R, p[0]); for (auto& p : prof) p[0] = R - p[0]; V nn = N(n);
        sweeps.push_back({at, m, P(c), nn, anyUp(nn), 2 * R, 2 * R, R, max(2, seg / 4), prof, ch, kind});
    }
    void rod(int m, V a, V b, double r, int seg = 20, double ch = .014) { double l = len(f.d(b - a)); lathe(m, a, b - a, {{0, 0}, {r, 0}, {r, l}, {0, l}}, seg, ch, "rod"); }
    void cone(int m, V a, V b, double r0, double r1, int seg = 20, double ch = .012) { double l = len(f.d(b - a)); lathe(m, a, b - a, {{0, 0}, {r0, 0}, {r1, l}, {0, l}}, seg, ch, "rod"); }
    void tube(int m, Pts p, double r, int seg = 10, double rib = 0) { tubes.push_back({at, m, PP(p), r, seg, rib}); }
    // 둥근 사각형 틀. 앞면 높이 0, 뒤로 depth.
    void frame(int m, V c, V n, V up, double w, double h, double rc, double t, double depth, int k = 3, double ch = .02) { sweeps.push_back({at, m, P(c), N(n), N(up), w, h, rc, k, {{0, -depth}, {0, 0}, {t, 0}, {t, -depth}}, ch, "frame"}); }
    void bolt(V p, V n, double r = .032, int m = STL) { double t = r * .5; lathe(m, P0(p, n, -.004), n, {{r, 0}, {r, t}, {r * .55, t}, {r * .45, t * .35}, {0, t * .35}}, 8, r * .18, "bolt"); }
    static V P0(V p, V n, double d) { return p + unit(n) * d; }
    void piston(V a, V b, double r, bool brass = true) {
        double l = len(f.d(b - a)); V n = b - a;
        lathe(GUN, a, n, {{0, 0}, {r * 1.15, 0}, {r * 1.15, l * .16}, {r * .95, l * .2}, {r * .95, l * .24}, {0, l * .24}}, 18, .01);
        if (brass) lathe(BRS, a + n * .24, n, {{0, 0}, {r * 1.08, 0}, {r * 1.08, l * .07}, {0, l * .07}}, 18, .008);
        lathe(STL, a + n * .3, n, {{0, 0}, {r * .9, 0}, {r * .9, l * .42}, {0, l * .42}}, 18, .006);
        if (brass) lathe(BRS, a + n * .7, n, {{0, 0}, {r * 1.02, 0}, {r * 1.02, l * .05}, {0, l * .05}}, 18, .008);
        lathe(GUN, a + n * .75, n, {{0, 0}, {r * 1.2, 0}, {r * 1.2, l * .1}, {r, l * .14}, {r, l * .25}, {0, l * .25}}, 18, .01);
    }
    // 루버가 든 흡기구
    void vent(V c, V n, V up, double w, double h, int slats, int mf = GUN, int ms = STL, double t = .055, double depth = .09, double rc = .07) {
        n = unit(n); up = unit(up - n * dot(up, n)); V r = cross(up, n); frame(mf, c, n, up, w, h, rc, t, depth);
        Xf x; x.x = f.d(r); x.y = f.d(up); x.z = f.d(n); x.o = f.p(c); double iw = w - 2 * t + .02, ih = h - 2 * t + .02;
        in(x, [&] {
            hull(DRK, 0, box(-iw / 2, iw / 2, -ih / 2, ih / 2, -depth - .02, -depth + .012)); double s = ih / slats;
            for (int i = 0; i < slats; i++) { double y = -ih / 2 + s * (i + .5); hull(ms, .006, {{-iw / 2, y - s * .34, -.022}, {iw / 2, y - s * .34, -.022}, {-iw / 2, y - s * .06, -.022}, {iw / 2, y - s * .06, -.022}, {-iw / 2, y + s * .3, -depth + .02}, {iw / 2, y + s * .3, -depth + .02}, {-iw / 2, y + s * .04, -depth + .02}, {iw / 2, y + s * .04, -depth + .02}}); }
        });
    }
    void bell(V c, V n, double r, double l) { // 종 모양 주 추진구
        lathe(GUN, c, n, {{0, 0}, {r * .5, 0}, {r * .55, l * .18}, {r * .72, l * .2}, {r * .78, l * .36}}, 36, .014);
        lathe(STL, c, n, {{r * .78, l * .34}, {r * .9, l * .36}, {r * .92, l * .56}, {r * .86, l * .58}}, 36, .014);
        lathe(GUN, c, n, {{r * .86, l * .56}, {r * .95, l * .6}, {r * .97, l * .74}, {r * .9, l * .76}}, 36, .014);
        lathe(STL, c, n, {{r * .9, l * .74}, {r, l * .78}, {r, l}, {r * .86, l}, {r * .8, l * .8}, {r * .62, l * .42}}, 36, .018);
        lathe(DRK, c, n, {{r * .64, l * .46}, {r * .5, l * .3}, {0, l * .26}}, 28, .01);
        for (int i = 0; i < 3; i++) lathe(i == 1 ? BRS : GUN, c, n, {{r * (.44 - i * .13), l * .26}, {r * (.42 - i * .13), l * (.36 + i * .07)}, {r * (.33 - i * .13), l * (.36 + i * .07)}, {r * (.31 - i * .13), l * .26}}, 24, .008);
        lathe(BRS, c, n, {{r * .1, l * .26}, {r * .07, l * .58}, {0, l * .62}}, 12, .006);
    }
    void jet(V c, V n, double r, double l) {
        lathe(GUN, c, n, {{0, 0}, {r * .7, 0}, {r * .74, l * .5}, {r * .92, l * .55}, {r, l}, {r * .8, l}, {r * .55, l * .45}}, 20, .01); lathe(DRK, c, n, {{r * .6, l * .5}, {0, l * .4}}, 20, .006); lathe(BRS, c, n, {{r * .3, l * .4}, {r * .22, l * .72}, {0, l * .74}}, 12, .006);
    }
    // 종아리의 네모 추진구: 틀, 안쪽 경사, 위아래 덮개
    void nozzleRect(V c, V n, V up, double w, double h, double depth) {
        n = unit(n); up = unit(up - n * dot(up, n)); V r = cross(up, n); V cw = P(c);
        sweeps.push_back({at, STL, cw, N(n), N(up), w, h, .1, 3, {{-.035, -depth * .55}, {-.035, -depth * .4}, {0, -depth * .3}, {0, 0}, {.065, 0}, {.085, -depth * .25}, {.15, -depth}}, .016, "frame"});
        Xf x; x.x = f.d(r); x.y = f.d(up); x.z = f.d(n); x.o = f.p(c);
        in(x, [&] {
            hull(DRK, 0, box(-w / 2 + .14, w / 2 - .14, -h / 2 + .14, h / 2 - .14, -depth - .02, -depth + .015));
            for (int i = 0; i < 3; i++) rod(i == 1 ? BRS : GUN, {(i - 1) * w * .2, 0, -depth}, {(i - 1) * w * .2, 0, -depth * .62}, h * .11, 12, .006);
            for (int s : {-1, 1}) { hull(GUN, .01, {{-w * .33, s * (h / 2 - .1), -.05}, {w * .33, s * (h / 2 - .1), -.05}, {-w * .33, s * (h / 2 - .072), -.05}, {w * .33, s * (h / 2 - .072), -.05}, {-w * .29, s * (h / 2 - .17), -depth * .8}, {w * .29, s * (h / 2 - .17), -depth * .8}, {-w * .29, s * (h / 2 - .14), -depth * .8}, {w * .29, s * (h / 2 - .14), -depth * .8}}); }
        });
    }
    void text(const string& s, V p, V n, V up, double h, int m = WHT) { n = unit(n); if (s != "07") h *= 1.3; decals.push_back({at, s == "07" ? "big" : "text", s, P(p), N(n), N(unit(up - n * dot(up, n))), h, m, {}}); }
    void mark(const string& kind, V p, V n, V up, double h, int m, vector<P2> poly = {}) { n = unit(n); if (mir < 0) for (auto& q : poly) q[0] = -q[0]; decals.push_back({at, kind, "", P(p), N(n), N(unit(up - n * dot(up, n))), h, m, poly}); }
    // 볼트 여러 개를 판의 네 귀에
    void bolts(Pts p, V n, double r = .03, int m = STL) { for (auto& q : p) bolt(q, n, r, m); }

    void head(); void torso(); void shoulder(); void arm(); void hand(); void pelvis(); void thigh(); void shin(); void foot(); void backpack();
    void build();
};
