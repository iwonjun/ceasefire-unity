// RX-02를 C++만으로 만든다: 형상 -> UV -> 가림 -> 텍스처 -> GLB. Blender 비교용으로 같은 치수표(JSON)도 남긴다.
#include "model_upper.hpp"
#include "model_lower.hpp"
#include "paint.hpp"
#include <chrono>

static string J(V a) { ostringstream s; s << setprecision(7) << "[" << a.x << "," << a.y << "," << a.z << "]"; return s.str(); }
static void dump(const fs::path& p, const Design& d, const Builder& b) {
    ofstream f(p); f << setprecision(7) << "{\"materials\":["; for (int i = 0; i < MATS; i++) f << (i ? "," : "") << "{\"name\":\"" << mats[i].name << "\",\"rgb\":[" << mats[i].r << "," << mats[i].g << "," << mats[i].b << "],\"metal\":" << mats[i].metal << ",\"rough\":" << mats[i].rough << ",\"glow\":" << mats[i].glow << "}";
    f << "],\n\"joints\":["; int k = 0; for (auto& [n, v] : d.joints) f << (k++ ? "," : "") << "{\"name\":\"" << n << "\",\"p\":" << J(v) << "}"; f << "],\n\"hulls\":["; k = 0; vector<vector<const Groove*>> g(d.hulls.size()); for (auto& q : b.grooves) g[q.hull].push_back(&q);
    for (size_t i = 0; i < d.hulls.size(); i++) { auto& h = d.hulls[i]; f << (i ? ",\n" : "") << "{\"part\":\"" << h.part << "\",\"mat\":" << h.mat << ",\"bevel\":" << h.bevel << ",\"p\":["; Pts vs; for (int a = 0; a < (int)h.planes.size(); a++) for (V q : facePoly(h.planes, a).v) { bool dup = false; for (V w : vs) dup |= len(w - q) < 1e-4; if (!dup) vs.push_back(q); } for (size_t j = 0; j < vs.size(); j++) f << (j ? "," : "") << J(vs[j]); f << "],\"lines\":["; k = 0; for (auto* q : g[i]) f << (k++ ? "," : "") << "{\"a\":" << J(q->a) << ",\"b\":" << J(q->b) << ",\"n\":" << J(q->n) << ",\"w\":" << q->w << ",\"d\":" << q->d << "}"; f << "],\"insets\":["; k = 0; for (auto& s : h.insets) if (s.face >= 0) f << (k++ ? "," : "") << "{\"p\":" << J(s.p) << ",\"n\":" << J(s.n) << ",\"m\":" << s.m << ",\"d\":" << s.d << ",\"mat\":" << s.mat << "}"; f << "]}"; }
    f << "],\n\"sweeps\":["; k = 0; for (auto& s : d.sweeps) { f << (k++ ? ",\n" : "") << "{\"part\":\"" << s.part << "\",\"kind\":\"" << s.kind << "\",\"mat\":" << s.mat << ",\"c\":" << J(s.c) << ",\"n\":" << J(s.n) << ",\"u\":" << J(s.u) << ",\"w\":" << s.w << ",\"h\":" << s.h << ",\"rc\":" << s.rc << ",\"k\":" << s.k << ",\"ch\":" << s.ch << ",\"prof\":["; for (size_t i = 0; i < s.prof.size(); i++) f << (i ? "," : "") << "[" << s.prof[i][0] << "," << s.prof[i][1] << "]"; f << "]}"; }
    f << "],\n\"tubes\":["; k = 0; for (auto& t : d.tubes) { f << (k++ ? ",\n" : "") << "{\"part\":\"" << t.part << "\",\"mat\":" << t.mat << ",\"r\":" << t.r << ",\"rib\":" << t.rib << ",\"p\":["; for (size_t i = 0; i < t.p.size(); i++) f << (i ? "," : "") << J(t.p[i]); f << "]}"; }
    f << "],\n\"decals\":["; k = 0; for (auto& q : d.decals) { f << (k++ ? ",\n" : "") << "{\"part\":\"" << q.part << "\",\"kind\":\"" << q.kind << "\",\"text\":\"" << q.text << "\",\"p\":" << J(q.p) << ",\"n\":" << J(q.n) << ",\"u\":" << J(q.u) << ",\"h\":" << q.h << ",\"mat\":" << q.mat << ",\"poly\":["; for (size_t i = 0; i < q.poly.size(); i++) f << (i ? "," : "") << "[" << q.poly[i][0] << "," << q.poly[i][1] << "]"; f << "]}"; } f << "]}\n";
}
int main(int argc, char** argv) {
    try {
        fs::path out = argc > 1 ? argv[1] : "../out"; int N = argc > 2 ? atoi(argv[2]) : 4096; auto t0 = chrono::steady_clock::now(); auto lap = [&](const char* s) { cout << fixed << setprecision(1) << setw(6) << chrono::duration<double>(chrono::steady_clock::now() - t0).count() << "s  " << s << endl; };
        Design d; d.build(); Builder b; for (auto& h : d.hulls) b.hull(h); for (auto& s : d.sweeps) b.sweep(s); for (auto& t : d.tubes) b.tube(t); lap("shapes");
        fs::create_directories(out); dump(out / "RX02_design.json", d, b);
        Atlas a(N, b, d); a.quick = argc > 3; a.occlusion(); lap("occlusion"); a.pack(); lap("pack"); a.paint(); lap("paint"); map<string, size_t> tri; size_t total = saveGlb(out / "RX02_CPP.glb", b, d, a, tri); lap("save");
        double lo = 1e9, hi = -1e9; for (auto& c : b.charts) for (auto& v : c.v) { lo = min(lo, v.p.y); hi = max(hi, v.p.y); if (!isfinite(v.p.x + v.p.y + v.p.z + v.n.x + v.n.y + v.n.z)) throw runtime_error("Bad vertex"); }
        cout << "solids " << d.hulls.size() << " hulls, " << d.sweeps.size() << " turned, " << d.tubes.size() << " cables | charts " << b.charts.size() << " | grooves " << b.grooves.size() << " | decals " << d.decals.size() << "\ntriangles " << total << " | joints " << d.joints.size() << " | texels/stud " << setprecision(0) << a.scale << " | y " << setprecision(3) << lo << " .. " << hi << "\n"; for (auto& [n, c] : tri) cout << "  " << n << " " << c << "\n";
    } catch (const exception& e) { cerr << "ERROR " << e.what() << "\n"; return 1; }
}
