#pragma once
// 전장용 배경 모듈. 좌표는 CampCpp와 같다: 1단위 = 1스터드, +Y 위, -Z 앞(북쪽).
// 훈련장과 같은 TRM 텍스처(4x4 칸)를 써서 이어 붙인 티가 나지 않게 한다.
#include "kit.hpp"
#include <functional>
#include <random>

namespace modules {
using std::string;

// TRM.png 칸 번호 (왼쪽 위부터 오른쪽으로)
enum Cell { Navy, White, Orange, Panel, Slate, Dark, Tile, Blue, Concrete, Iron, Cream, Amber, Moss, WornTile, Pale, Grill };

struct M3 {
    double m[3][3] = {{1,0,0},{0,1,0},{0,0,1}};
    V operator*(V p) const {
        return V(m[0][0]*p.x+m[0][1]*p.y+m[0][2]*p.z, m[1][0]*p.x+m[1][1]*p.y+m[1][2]*p.z, m[2][0]*p.x+m[2][1]*p.y+m[2][2]*p.z);
    }
    M3 operator*(const M3& b) const {
        M3 r;
        for (int i=0;i<3;i++) for (int j=0;j<3;j++) { r.m[i][j]=0; for (int k=0;k<3;k++) r.m[i][j]+=m[i][k]*b.m[k][j]; }
        return r;
    }
};
constexpr double rad = 3.14159265358979323846/180;
inline M3 rotate(double rx, double ry, double rz) { // CFrame.Angles와 같은 Rx * Ry * Rz (도)
    auto c=[](double a){return std::cos(a*rad);}; auto s=[](double a){return std::sin(a*rad);};
    M3 x,y,z;
    x.m[1][1]=c(rx); x.m[1][2]=-s(rx); x.m[2][1]=s(rx); x.m[2][2]=c(rx);
    y.m[0][0]=c(ry); y.m[0][2]=s(ry); y.m[2][0]=-s(ry); y.m[2][2]=c(ry);
    z.m[0][0]=c(rz); z.m[0][1]=-s(rz); z.m[1][0]=s(rz); z.m[1][1]=c(rz);
    return x*y*z;
}
inline double dot(V a, V b) { return a.x*b.x+a.y*b.y+a.z*b.z; }
inline V cross(V a, V b) { return V(a.y*b.z-a.z*b.y, a.z*b.x-a.x*b.z, a.x*b.y-a.y*b.x); }
inline double length(V a) { return std::sqrt(dot(a,a)); }
inline V unit(V a) { double l=length(a); return l>1e-12 ? a*(1/l) : V(0,1,0); }

struct Opt {
    V rot;              // 도
    double bevel = -1;  // 음수면 크기에 맞춰 정한다
    double tile = 0;    // 0보다 크면 이 간격으로 면을 나눠 칸 무늬를 반복한다
};

// 캠프 모듈이 쓰는 그림 장(ATL)과 색 이름
inline const kit::Book& book(){static const kit::Book b=[]{kit::Book k;kit::Cells a;for(int i=0;i<16;i++)a["m"+std::to_string(i)]=kit::cell(i%4*256+4,i/4*256+4,248,248,4,4);k.sheets={{"ATL",a}};const char* n[]={"Navy","White","Orange","Panel","Slate","Dark","Tile","Blue","Concrete","Iron","Cream","Amber","Moss","WornTile","Pale","Grill"};for(int i=0;i<16;i++)k.skin[n[i]]=kit::campSkin(i);return k;}();return b;}
inline const string& cellName(int c){static const string n[]={"Navy","White","Orange","Panel","Slate","Dark","Tile","Blue","Concrete","Iron","Cream","Amber","Moss","WornTile","Pale","Grill"};return n[c];}
inline string hexSkin(unsigned rgb,const char* layer="Paint"){char t[40];std::snprintf(t,40,"%s %06X",layer,rgb);return t;}
inline kit::P3 K(V a){return{a.x,a.y,a.z};}

// 모듈 하나를 만드는 붓. 실제 형상은 kit::Mk가 만들고, 여기서는 자리와 이름(_Neon, _Mark 등)만 맡는다
struct Brush {
    Scene& scene;
    string name;
    V origin;
    M3 basis;
    double wear=.12;

    V at(V p) const { return origin + basis*p; }
    kit::M3 frame(const M3& r) const { M3 m=basis*r; return {{m.m[0][0],m.m[1][0],m.m[2][0]},{m.m[0][1],m.m[1][1],m.m[2][1]},{m.m[0][2],m.m[1][2],m.m[2][2]}}; }
    // Mk로 그린 것을 장면에 보탠다. 표면은 이 모듈의 자리와 방향을 따른다
    template<class F> void draw(const string& suffix, F f) {
        kit::Mk m(name+suffix,book(),"ATL"); m.wear=wear; m.push(K(origin),frame({})); f(m); m.pop();
        Mesh& t=scene.mesh(name+suffix); t.surf=true; if (m.pictures) t.texture="ATL";
        const unsigned b=(unsigned)t.vertices.size(); t.vertices.insert(t.vertices.end(),m.v.begin(),m.v.end()); for (unsigned i : m.f) t.indices.push_back(b+i);
    }
    void shape(const string& suffix, V c, V size, const string& mat, Opt o, V top) {
        draw(suffix,[&](kit::Mk& m){
            const size_t from=m.v.size(); const double small=std::min({size.x,size.y,size.z}); const bool taper=top.x!=1||top.z!=1;
            if (taper) { // 위로 갈수록 좁아지는 상자: 똑바로 만든 뒤 옆을 눌러 준다
                m.box({},K(size),mat,{.bevel=o.bevel}); const double h=size.y/2, sx=(1-top.x)*size.x/2/size.y, sz=(1-top.z)*size.z/2/size.y; auto r=frame(rotate(o.rot.x,o.rot.y,o.rot.z)); kit::P3 q=K(c); auto back=m.st.back();
                for (size_t i=from;i<m.v.size();i++) { auto& a=m.v[i]; kit::P3 p=K(a.p-V(back.second)), n=K(a.n); auto inv=[&](kit::P3 v){ return kit::P3{kit::dot(v,back.first.a),kit::dot(v,back.first.b),kit::dot(v,back.first.c)}; }; p=inv(p); n=inv(n);
                    const double t=(p.y+h)/(2*h); p.x*=1+(top.x-1)*t; p.z*=1+(top.z-1)*t; n=kit::unit({n.x,n.y+std::abs(n.x)*sx+std::abs(n.z)*sz,n.z}); a.p=V(back.first*q)+V(r*p)+V(back.second); a.n=V(r*n); }
                return;
            }
            M3 r=rotate(o.rot.x,o.rot.y,o.rot.z); m.push(K(c),kit::M3{{r.m[0][0],r.m[1][0],r.m[2][0]},{r.m[0][1],r.m[1][1],r.m[2][1]},{r.m[0][2],r.m[1][2],r.m[2][2]}}); m.box({},K(size),mat,{.bevel=o.bevel==0||small<.1?0:o.bevel}); m.pop();
        });
    }
    void box(V c, V size, int cell, Opt o={}, V top={1,1,1}) { shape("",c,size,cellName(cell),o,top); }
    void glow(V c, V size, int cell, Opt o={}) { shape("_Neon",c,size,cellName(cell),o,{1,1,1}); } // Cream 또는 Amber
    void paint(V c, V size, unsigned rgb, Opt o={}, V top={1,1,1}) { shape("_Pal",c,size,hexSkin(rgb),o,top); }
    void light(V c, V size, unsigned rgb, Opt o={}) { shape("_Pal_Neon",c,size,hexSkin(rgb),o,{1,1,1}); }
    // ATL.png 표식. 칸 번호는 TRM과 같은 방식 (3 = 사선 경고 무늬)
    void mark(V a, V b, V c, V d, int cell, double tile=0) {
        draw("_Mark",[&](kit::Mk& m){ int nx=1,ny=1; if (tile>0) { nx=std::clamp((int)std::lround(length(b-a)/tile),1,64); ny=std::clamp((int)std::lround(length(d-a)/tile),1,64); }
            auto lerp=[&](double s,double t){ return a*((1-s)*(1-t))+b*(s*(1-t))+c*(s*t)+d*((1-s)*t); }; V n=unit(cross(b-a,c-a)); auto cc=book().sheets.at("ATL").at("m"+std::to_string(cell)); auto X=[&](double k){return(cc.x+cc.w*k)/1024;}; auto Y=[&](double k){return(cc.y+cc.h*(1-k))/1024;};
            for (int i=0;i<nx;i++) for (int j=0;j<ny;j++) m.put({K(lerp(double(i)/nx,double(j)/ny)),K(lerp(double(i+1)/nx,double(j)/ny)),K(lerp(double(i+1)/nx,double(j+1)/ny)),K(lerp(double(i)/nx,double(j+1)/ny))},{K(n)},nullptr,&picture(X(0),Y(0),X(1),Y(1)),nullptr,nullptr); });
    }
    static const std::vector<std::array<double,2>>& picture(double u0,double v0,double u1,double v1) { static std::vector<std::array<double,2>> t; t={{u0,v0},{u1,v0},{u1,v1},{u0,v1}}; return t; }
    void tube(V a, V b, double r, int cell, int seg=10) { rod(a,b,r,cellName(cell),seg); }
    void rod(V a, V b, double r, const string& mat, int seg=10) { draw("",[&](kit::Mk& m){ m.push(K((a+b)*.5),m.along(K(b-a),std::abs(unit(b-a).y)>.9?kit::P3{1,0,0}:kit::P3{0,1,0})); m.cyl({},r,length(b-a),mat,seg,{.axis='z'}); m.pop(); }); }
    void path(const std::vector<V>& pts, double r, int cell, int seg=7) { (void)seg; draw("",[&](kit::Mk& m){ kit::Pts p; for (V q : pts) p.push_back(K(q)); m.hose(p,r,cellName(cell)); }); }
    void bolts(V a, V b, int n, double s, int cell=Iron) { (void)cell; draw("",[&](kit::Mk& m){ V d=b-a; kit::P3 c=K((a+b)*.5); kit::P3 out=std::abs(c.z)>std::abs(c.x)*.2?kit::P3{0,0,c.z>0?1.:-1.}:kit::P3{c.x>0?1.:-1.,0,0}; (void)d; m.bolts(K(a),K(b),n,out,s*.42); }); }
};

// ------------------------------------------------------------------ 바깥 전장
} // namespace modules
