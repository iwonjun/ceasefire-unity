#pragma once
// 좌석 아래 배선반. 카야가 3번 배선을 다시 꽂는 장면에서만 가까이 비춘다.
// 실제보다 약 8배 크게 만든다(소켓 간격 1.8스터드). 카메라가 아주 가까이 가도 모서리와 그림자가 깨지지 않게 하기 위해서다.
// 원점 = 배선반 뒷판의 가운데, +Z = 들여다보는 쪽.
#include "modules.hpp"

namespace wiring {
using namespace modules;
constexpr unsigned WIRES[5] = {0xB4B8BE, 0x2F6FB2, 0xE8AC1C, 0x3F8A50, 0xB0392E};
constexpr unsigned RUBBER=0x1B1D21, SHELL=0x2B2F36, BRASS=0xC79A3E, STEEL=0x8A9099, PLATE=0xD9CFA8, INK=0x1D1F22, FABRIC=0x23282F, STITCH=0x5B6470;
constexpr double SOCKET_Y=0.75, FACE_Z=0.98; // 플러그가 다 들어갔을 때 맞닿는 면
inline double slot(int i) { return (i-2)*1.8; }

// 둥근 면의 법선을 부드럽게 잇는 삼각형
inline void soft(Mesh& m, V a, V na, V b, V nb, V c, V nc, unsigned rgb) {
    V n=cross(b-a,c-a); if (length(n)<1e-12) return;
    if (dot(n,na+nb+nc)<0) { std::swap(b,c); std::swap(nb,nc); }
    V p[3]={a,b,c}, q[3]={na,nb,nc};
    for (int i=0;i<3;i++) { m.indices.push_back((unsigned)m.vertices.size()); Vertex o; o.p=p[i]; o.n=unit(q[i]); o.s=o.p.x*.12f+o.p.z*.05f; o.t=o.p.y*.12f+o.p.z*.07f; o.col=kit::Mk::rgba(rgb,.2); o.ex[0]=rgb==RUBBER?surf::Rubber:rgb==BRASS||rgb==STEEL?surf::Steel:surf::Paint; o.ex[1]=0; o.ex[2]=1; o.ex[3]=.15f; m.vertices.push_back(o); }
    m.surf=true;
}
struct Fine : Brush {
    Mesh& pal(bool glowing=false) { return scene.mesh(name+(glowing?"_Pal_Neon":"_Pal")); }
    // 축을 따라 (거리, 반지름)을 돌려 깎은 모양: 나사, 핀, 고무 부트, 전구
    void lathe(V base, V axis, const std::vector<std::pair<double,double>>& prof, unsigned rgb, int seg=24, bool glowing=false) {
        Mesh& m=pal(glowing); V d=unit(axis), s=unit(cross(d,std::abs(d.y)>0.9?V(1,0,0):V(0,1,0))), t=cross(s,d);
        auto dir=[&](int i){ double g=i*2*3.14159265358979/seg; return s*std::cos(g)+t*std::sin(g); };
        for (size_t k=1;k<prof.size();k++) {
            auto [z0,r0]=prof[k-1]; auto [z1,r1]=prof[k]; double dz=z1-z0, dr=r1-r0, l=std::hypot(dz,dr); if (l<1e-9) continue;
            for (int i=0;i<seg;i++) {
                V u=dir(i), v=dir(i+1), nu=basis*(u*(dz/l)+d*(-dr/l)), nv=basis*(v*(dz/l)+d*(-dr/l));
                V a=at(base+d*z0+u*r0), b=at(base+d*z0+v*r0), c=at(base+d*z1+v*r1), e=at(base+d*z1+u*r1);
                soft(m,a,nu,b,nv,c,nv,rgb); soft(m,a,nu,c,nv,e,nu,rgb);
            }
        }
    }
    void rod(V a, V b, double r, unsigned rgb, int seg=18) { double l=length(b-a), e=std::min(r*0.25,l*0.2); lathe(a,b-a,{{0,0},{0,r-e},{e,r},{l-e,r},{l,r-e},{l,0}},rgb,seg); }
    void screw(V p, V axis, double r) { // 육각 홈이 난 둥근 머리 나사
        lathe(p,axis,{{0,r*1.35},{0.03,r*1.35},{0.05,r*1.05},{0.05,r},{r*0.55,r},{r*0.75,r*0.8},{r*0.75,r*0.45},{r*0.35,r*0.42},{r*0.35,0}},STEEL,18);
    }
    // 점들을 부드럽게 잇는 전선
    void sweep(const std::vector<V>& p, double r, unsigned rgb, int seg=14, int sub=10) {
        std::vector<V> c; int n=(int)p.size();
        for (int i=0;i+1<n;i++) { V a=p[std::max(0,i-1)], b=p[i], d=p[i+1], e=p[std::min(n-1,i+2)];
            for (int k=0;k<sub;k++) { double t=double(k)/sub, t2=t*t, t3=t2*t; c.push_back((b*2+(d-a)*t+(a*2-b*5+d*4-e)*t2+(b*3-a-d*3+e)*t3)*0.5); } }
        c.push_back(p[n-1]); Mesh& m=pal(); V s, last; std::vector<std::vector<V>> ring(c.size()), nor(c.size());
        for (size_t i=0;i<c.size();i++) {
            V d=unit(c[std::min(i+1,c.size()-1)]-c[i?i-1:0]);
            if (!i) s=unit(cross(d,std::abs(d.y)>0.9?V(1,0,0):V(0,1,0))); else s=unit(s-d*dot(s,d));
            V t=cross(s,d); for (int k=0;k<seg;k++) { double g=k*2*3.14159265358979/seg; V n=s*std::cos(g)+t*std::sin(g); ring[i].push_back(at(c[i]+n*r)); nor[i].push_back(basis*n); }
        }
        for (size_t i=1;i<c.size();i++) for (int k=0;k<seg;k++) { int q=(k+1)%seg; soft(m,ring[i-1][k],nor[i-1][k],ring[i-1][q],nor[i-1][q],ring[i][q],nor[i][q],rgb); soft(m,ring[i-1][k],nor[i-1][k],ring[i][q],nor[i][q],ring[i][k],nor[i][k],rgb); }
    }
    // 스텐실 숫자. 가운데 기준, +Z를 본다
    void digit(int n, V c, double w, double h, unsigned rgb, double deep=0.03) {
        static const int MASK[6]={0b1110111,0b0100100,0b1011101,0b1101101,0b0101110,0b1101011}; const double t=w*0.24; // 위, 왼위, 오른위, 가운데, 왼아래, 오른아래, 아래
        auto bar=[&](double x,double y,double sx,double sy){ paint(c+V(x,y,0),{sx,sy,deep},rgb,{{},0}); }; int k=MASK[n];
        if (n==1) { bar(0,0,t,h); bar(-t,h/2-t*0.7,t,t*0.7); bar(0,-h/2+t*0.3,t*3,t*0.6); return; }
        if (k&1) bar(0,h/2-t/2,w,t); if (k&2) bar(-w/2+t/2,h/4,t,h/2-t*0.3); if (k&4) bar(w/2-t/2,h/4,t,h/2-t*0.3); if (k&8) bar(0,0,w,t);
        if (k&16) bar(-w/2+t/2,-h/4,t,h/2-t*0.3); if (k&32) bar(w/2-t/2,-h/4,t,h/2-t*0.3); if (k&64) bar(0,-h/2+t/2,w,t);
    }
    // 플러그. o = 맞닿는 면의 가운데, 몸통은 +Z로 뻗는다
    void plug(V o, unsigned rgb) {
        paint(o+V(0,0,-0.16),{0.66,0.66,0.34},0x3A3E45,{{},0.05}); // 소켓 안으로 들어가는 목
        paint(o+V(0,0,0.36),{0.94,0.94,0.7},SHELL,{{},0.13}); paint(o+V(0,0,0.5),{1.0,1.0,0.2},rgb,{{},0.08});
        for (int k=0;k<4;k++) for (int s : {-1,1}) paint(o+V(s*0.47,0,0.12+k*0.075),{0.05,0.62,0.035},0x15171A,{{},0}); // 손가락이 걸리는 홈
        paint(o+V(0,0.53,0.24),{0.3,0.12,0.52},0x4A5058,{{-6,0,0},0.03}); paint(o+V(0,0.6,0.02),{0.34,0.1,0.1},0x6B727B,{{},0.02}); // 위쪽 걸쇠
        std::vector<std::pair<double,double>> boot={{0,0},{0,0.36}}; for (int k=0;k<4;k++) { double z=0.06+k*0.13, r=0.36-k*0.035; boot.push_back({z,r}); boot.push_back({z+0.07,r}); boot.push_back({z+0.075,r-0.06}); boot.push_back({z+0.125,r-0.06}); }
        boot.push_back({0.62,0.2}); boot.push_back({0.62,0.0}); lathe(o+V(0,0,0.7),{0,0,1},boot,RUBBER,24);
    }
};

// 움직이지 않는 부분: 좌석 밑판, 열린 배선반, 꽂혀 있는 네 줄
inline void bay(Scene& s) {
    Fine b{{s,"WIR_Bay",{},{}}};
    // 배선반 상자
    b.box({0,0,-0.3},{12.4,6.8,0.5},Slate,{{},0.05,3.1});
    for (int x : {-1,1}) { b.box({x*6.0,0,1.15},{0.4,6.8,2.7},Iron,{{},0.06,2.4}); b.box({x*6.0,0,2.62},{0.95,7.6,0.24},Pale,{{},0.08,2.6}); }
    for (int y : {-1,1}) { b.box({0,y*3.4,1.15},{12.4,0.4,2.7},Iron,{{},0.06,2.4}); b.box({0,y*3.5,2.62},{12.9,0.85,0.24},Pale,{{},0.08,2.6}); }
    for (int i=0;i<7;i++) for (int y : {-1,1}) b.screw({-5.4+i*1.8,y*3.52,2.74},{0,0,1},0.13);
    for (int i=0;i<3;i++) for (int x : {-1,1}) b.screw({x*6.05,-1.9+i*1.9,2.74},{0,0,1},0.13);
    b.paint({0,3.02,2.45},{11.4,0.12,0.14},RUBBER,{{},0.04}); b.paint({0,-3.02,2.45},{11.4,0.12,0.14},RUBBER,{{},0.04}); for (int x : {-1,1}) b.paint({x*5.68,0,2.45},{0.12,6.0,0.14},RUBBER,{{},0.04}); // 물막이 고무
    // 단자대
    b.box({0,SOCKET_Y,0.2},{9.9,2.1,0.62},Dark,{{},0.12,2.4}); b.paint({0,SOCKET_Y+1.0,0.3},{9.9,0.08,0.66},STEEL,{{},0.02}); b.paint({0,SOCKET_Y-1.0,0.3},{9.9,0.08,0.66},STEEL,{{},0.02});
    for (int x : {-1,1}) b.screw({x*4.72,SOCKET_Y,0.5},{0,0,1},0.15);
    for (int i=0;i<5;i++) {
        const V c(slot(i),SOCKET_Y,0); const bool open=i==2;
        // 소켓 테두리 넷과 안쪽 바닥. 가운데가 정말로 비어 있다
        for (int k : {-1,1}) { b.paint(c+V(k*0.55,0,0.74),{0.26,1.36,0.46},0x565D66,{{},0.06}); b.paint(c+V(0,k*0.55,0.74),{0.9,0.26,0.46},0x565D66,{{},0.06}); }
        b.paint(c+V(0,0,0.53),{0.9,0.9,0.05},0x0C0D0F,{{},0});
        for (int k : {-1,1}) b.paint(c+V(k*0.76,0,0.7),{0.14,0.5,0.3},0x3A4048,{{},0.03});
        b.paint(c+V(0,0.78,0.72),{0.42,0.16,0.4},0x3A4048,{{},0.03}); // 걸쇠가 물리는 턱
        if (open) for (int x : {-1,1}) for (int y : {-1,1}) b.lathe(c+V(x*0.17,y*0.17,0.54),{0,0,1},{{0,0.075},{0.2,0.075},{0.26,0.04},{0.26,0}},BRASS,14);
        // 번호판: 손때 묻은 바랜 판에 스텐실 숫자
        b.paint(c+V(0,1.52,0.06),{1.24,0.8,0.12},open?0xE3B43A:PLATE,{{0,0,open?-2.0:(i%2?1.0:-0.6)},0.03}); b.digit(i+1,c+V(0,1.52,0.13),0.34,0.52,INK); for (int k : {-1,1}) b.screw(c+V(k*0.49,1.52,0.1),{0,0,1},0.045);
        // 표시등 받침과 전구. 3번 전구는 따로 만든다
        b.lathe(c+V(0,2.34,-0.05),{0,0,1},{{0,0.3},{0.16,0.3},{0.22,0.26},{0.22,0.2},{0.1,0.2}},0x4A5058,24); if (!open) b.lathe(c+V(0,2.34,0.05),{0,0,1},{{0,0.19},{0.1,0.19},{0.19,0.15},{0.25,0.07},{0.26,0}},0x3BD67A,20,true);
    }
    // 단자대 아래: 휴즈 여섯 개와 접지선
    b.paint({3.1,-0.72,0.02},{3.4,0.62,0.18},0x30353C,{{},0.05}); for (int i=0;i<6;i++) { V p(1.75+i*0.54,-0.72,0.14); b.lathe(p+V(-0.2,0,0.06),{1,0,0},{{0,0},{0,0.09},{0.1,0.09},{0.1,0.075},{0.3,0.075},{0.3,0.09},{0.4,0.09},{0.4,0}},i==4?0xA85A3A:0xC9CDD2,14); }
    b.sweep({{-4.72,0.55,0.62},{-5.2,-0.2,0.9},{-5.1,-1.6,0.6},{-5.35,-2.6,0.3}},0.09,0x9AA24A);
    // 꽂혀 있는 네 줄과 바닥 고무 고리, 줄을 붙드는 쇠띠
    for (int i=0;i<5;i++) {
        const double x=slot(i), g=x*0.86; const V hole(g,-3.14,1.25);
        b.lathe(hole+V(0,-0.02,0),{0,1,0},{{0,0.46},{0.1,0.46},{0.17,0.38},{0.17,0.24},{0.02,0.24}},RUBBER,24); if (i==2) continue;
        b.plug({x,SOCKET_Y,FACE_Z},WIRES[i]);
        b.sweep({{x,SOCKET_Y,FACE_Z+1.25},{x+0.02*i,SOCKET_Y-0.12,FACE_Z+1.72},{x*0.985,SOCKET_Y-0.95,FACE_Z+1.95},{x*0.94,-1.15,FACE_Z+1.25},{x*0.9,-1.9,1.3},{g,-2.6,1.25},hole+V(0,-0.5,0)},0.17,WIRES[i],16,9);
        b.paint({x*0.9,-1.9,1.32},{0.62,0.2,0.46},STEEL,{{},0.05}); b.paint({x*0.9,-1.9,1.06},{0.2,0.2,2.2},0x4A5058,{{},0.02}); // 쇠띠와 받침
        b.paint({x*0.965,-0.28,FACE_Z+1.62},{0.4,0.26,0.4},0xD8DADD,{{10,0,0},0.04}); // 줄에 감은 흰 표식 띠
    }
    b.box({0,-1.9,0.1},{9.6,0.34,0.24},Iron,{{},0.04,2.4});
    // 열어젖힌 덮개. 안쪽에 배선 순서표가 붙어 있다
    {
        const double a=66; const V at(0,-3.95,2.78); M3 r=rotate(a,0,0); Fine d{{s,"WIR_Bay",at,r}}; // 아래 경첩을 축으로 앞으로 누웠다
        d.box({0,-2.9,0},{11.6,5.6,0.2},Pale,{{},0.08,2.8}); d.box({0,-2.9,0.13},{10.8,4.8,0.1},Slate,{{},0.04,2.4}); for (int k=0;k<5;k++) d.screw({-5.35+k*2.67,-0.32,0.1},{0,0,1},0.11);
        d.paint({-1.9,-2.7,0.2},{5.6,3.2,0.03},0xC9C2A6,{{0,0,0.7},0}); for (int k=0;k<5;k++) { double x=-4.0+k*1.05; d.digit(k+1,{x,-1.55,0.225},0.26,0.4,INK); d.paint({x,-2.75,0.225},{0.2,1.5,0.02},WIRES[k],{{},0}); d.paint({x,-3.75,0.225},{0.5,0.24,0.02},0x55585C,{{},0}); }
        d.mark({2.0,-4.6,0.19},{4.9,-4.6,0.19},{4.9,-1.7,0.19},{2.0,-1.7,0.19},3,0.95); for (int x : {-1,1}) d.rod({x*4.2,0.1,-0.05},{x*3.0,0.1,-0.05},0.16,STEEL);
    }
    // 좌석: 앞 방석, 봉제선, 밑의 용수철과 레일
    b.paint({0,6.75,2.9},{13.6,3.3,7.2},FABRIC,{{-3,0,0},0.75}); for (int x : {-1,1}) b.paint({x*7.6,6.95,2.7},{2.4,3.9,7.4},0x1C2026,{{-3,0,x*4.0},0.7});
    for (int i=0;i<34;i++) for (int y : {0,1}) b.paint({-6.3+i*0.382,6.0+y*1.4,6.46+(y?0.03:0)},{0.22,0.045,0.05},STITCH,{{},0}); b.sweep({{-6.5,5.35,6.2},{-3,5.28,6.42},{0,5.26,6.46},{3,5.28,6.42},{6.5,5.35,6.2}},0.11,0x3C444E);
    b.box({0,4.72,1.6},{15.4,0.5,5.2},Iron,{{},0.08,2.6}); for (int i=0;i<5;i++) { std::vector<V> coil; for (int k=0;k<=20;k++) { double g=k*0.9; coil.push_back({-5.4+i*2.7+0.34*std::cos(g),4.55-k*0.0,3.4+0.34*std::sin(g)+k*0.0}); } b.lathe({-5.4+i*2.7,4.46,3.5},{0,-1,0},{{0,0.4},{0.07,0.46},{0.14,0.4},{0.14,0.3},{0,0.3}},0x5A616A,20); }
    for (int x : {-1,1}) {
        b.box({x*8.3,3.55,2.6},{1.0,0.5,11},Dark,{{},0.08,2.6}); b.paint({x*8.3,3.24,2.6},{1.5,0.16,11},STEEL,{{},0.04}); for (int k=0;k<9;k++) b.paint({x*8.3-x*0.53,3.55,-1.8+k*1.15},{0.06,0.22,0.5},0x0E0F11,{{},0});
        b.box({x*8.5,0.2,1.0},{2.6,6.6,3.0},Panel,{{},0.18,3.2}); b.box({x*7.35,0.1,2.2},{0.7,5.4,0.4},Orange,{{},0.08}); for (int k : {-1,1}) b.screw({x*7.35,0.1+k*2.3,2.4},{0,0,1},0.14);
        b.box({x*13.0,0.4,-0.4},{6.6,9.6,2.0},Navy,{{},0.2,3.2}); b.path({{x*10.0,2.6,2.6},{x*11.2,1.4,2.2},{x*11.6,-1.6,2.0},{x*10.6,-4.6,2.4}},0.24,Dark,10); b.path({{x*10.5,2.9,2.4},{x*11.9,1.6,1.8},{x*12.3,-1.6,1.6},{x*11.4,-4.6,2.0}},0.16,Slate,10);
    }
    // 조종석 바닥과 페달 받침
    b.box({0,-4.9,6},{34,0.5,16},Grill,{{},0,2.8}); b.box({0,-4.35,1.0},{16.2,0.9,2.6},Iron,{{},0.12,2.6}); for (int x : {-1,1}) b.box({x*10.6,-4.3,7},{3.0,0.7,6},Slate,{{},0.15,2.6});
    b.box({0,3.5,-3.2},{34,16,1.2},Dark,{{},0,4}); b.box({0,10.6,3},{34,1,14},Dark,{{},0,4});
    // 떨어뜨린 나사 둘과 구겨진 헝겊 자리: 방금 누가 덮개를 연 흔적
    b.screw({-6.9,-4.02,3.0},{0.2,1,0.1},0.15); b.screw({-6.2,-4.02,2.7},{-0.7,0.6,0.2},0.15);
}
// 움직이는 부분. 자리는 Unity가 정한다
inline void moving(Scene& s) {
    { Fine b{{s,"WIR_Plug",{},{}}}; b.plug({0,0,0},WIRES[2]); b.paint({0,0.02,0.92},{0.1,0.1,0.1},RUBBER,{{},0}); }
    { Fine b{{s,"WIR_Lamp",{},{}}}; b.lathe({},{0,0,1},{{0,0.19},{0.1,0.19},{0.19,0.15},{0.25,0.07},{0.26,0}},0xFFFFFF,24,true); }
    { Fine b{{s,"WIR_Cable",{},{}}}; std::vector<V> p; for (int i=0;i<=12;i++) p.push_back({0,i*0.5,0}); b.sweep(p,0.17,WIRES[2],16,5); } // 길이 6의 곧은 줄. Unity가 곡선을 따라 휜다
    // 집게 한 짝. 집는 끝이 원점, 손잡이는 +Z. y>0 턱에서 y<0 손잡이로 넘어간다
    Fine b{{s,"WIR_Jaw",{},{}}}; const unsigned metal=0x3E444C, grip=0xC4561A;
    b.paint({0,0.60,0.12},{0.5,0.13,0.95},0x24272C,{{},0.03}); for (int k=0;k<6;k++) b.paint({0,0.535,-0.24+k*0.14},{0.46,0.05,0.05},0x15171A,{{},0});
    b.paint({0,0.78,0.3},{0.42,0.26,1.35},metal,{{-4,0,0},0.07},{1,1,1}); b.paint({0,0.62,1.35},{0.44,0.34,1.1},metal,{{20,0,0},0.08}); b.paint({0,0.18,2.15},{0.46,0.62,1.0},metal,{{24,0,0},0.1});
    b.sweep({{0,0.05,2.4},{0,-0.3,3.0},{0,-0.62,3.9},{0,-0.86,5.2},{0,-0.95,7.0},{0,-0.86,8.8}},0.17,metal,14,8); b.sweep({{0,-0.66,4.05},{0,-0.88,5.3},{0,-0.95,7.0},{0,-0.86,8.85}},0.27,grip,18,10); b.lathe({0,-0.65,4.0},{0,-0.2,1},{{0,0.17},{0.02,0.33},{0.14,0.33},{0.2,0.27}},grip,18);
    for (int k=0;k<9;k++) { double z=4.7+k*0.42; b.lathe({0,-0.84-0.012*k+(k>6?0.03*(k-6):0),z},{0,0,1},{{0,0.27},{0.03,0.295},{0.1,0.295},{0.13,0.27}},0xB9531A,18); }
    { Fine c{{s,"WIR_Pivot",{},{}}}; c.lathe({-0.36,0,2.25},{1,0,0},{{0,0},{0,0.3},{0.05,0.36},{0.67,0.36},{0.72,0.3},{0.72,0}},0x565D66,24); c.lathe({0.36,0,2.25},{1,0,0},{{0,0.18},{0.05,0.18},{0.05,0}},STEEL,6); }
}
} // namespace wiring
