#pragma once
#include "../../MapBuilder/src/core.hpp"
using namespace std;
using Color=unsigned;
constexpr Color black=0x181d25, steel=0x8c939a, iron=0x414952, brass=0xb78949, yellow=0xffb510, pale=0xf6f3e8;
inline V unit(V a){return a*(1/sqrt(a.x*a.x+a.y*a.y+a.z*a.z));}
inline V cross(V a,V b){return {a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x};}

// Coordinates in studs, Y up, front -Z. Parts are authored in bind space.
struct Shapes {
    Scene scene;
    map<string,V> pivots;
    Mesh *m=nullptr;
    int sides=16;
    void part(string name,V p) {
        require(!pivots.count(name),"Duplicate part "+name);
        pivots[name]=p;
        scene.add(name,name,p);
        m=&scene.mesh(name);
    }
    // Four octagonal cross sections, tapered with independent top offset.
    void plate(V c,V size,Color color,double taper=1,V shift={},double cut=.18) {
        double w=size.x,h=size.y,d=size.z;
        double bevel=min({w,h,d})*.075;
        V ring[4][8];
        for(int k=0;k<4;k++){
            double t=k==0?0:k==1?bevel/h:k==2?1-bevel/h:1;
            double b=k==0||k==3?bevel:0;
            double x=w*.5*(1+(taper-1)*t)-b,z=d*.5-b,a=min(x,z)*cut*2;
            V off=c+V(0,h*(t-.5),0)+shift*(t-.5);
            V p[]={{-x+a,0,-z},{x-a,0,-z},{x,0,-z+a},{x,0,z-a},{x-a,0,z},{-x+a,0,z},{-x,0,z-a},{-x,0,-z+a}};
            for(int j=0;j<8;j++)ring[k][j]=p[j]+off;
        }
        for(int j=0;j<8;j++){
            int n=(j+1)%8;
            for(int k=0;k<3;k++)m->quad(ring[k][j],ring[k+1][j],ring[k+1][n],ring[k][n],color);
            if(j>0&&j<7){
                m->tri(ring[0][0],ring[0][j],ring[0][n],color);
                m->tri(ring[3][0],ring[3][n],ring[3][j],color);
            }
        }
    }
    void rod(V a,V b,double r,Color col,double tip=0,int count=0){
        V dir=unit(b-a),x=unit(cross(dir,abs(dir.x)<.8?V(1,0,0):V(0,1,0))),y=cross(dir,x);
        int N=count?count:sides;
        auto normal=[&](int j){double t=6.28318530718*(j%N)/N;return x*cos(t)+y*sin(t);};
        if(!tip)tip=r;
        for(int j=0;j<N;j++){
            V u=normal(j),v=normal(j+1);
            m->quad(a+u*r,a+v*r,b+v*tip,b+u*tip,col);
            m->tri(a,a+v*r,a+u*r,col);m->tri(b,b+u*tip,b+v*tip,col);
        }
    }
    void piston(V a,V b,double r){
        V d=b-a;
        rod(a,b,r*.65,steel);
        rod(a,a+d*.56,r,iron);
        rod(a+d*.49,a+d*.57,r*1.1,brass);
        rod(b-d*.1,b,r,black);
    }
    void jet(V a,V axis,double r){
        V d=unit(axis)*r;
        rod(a,a+d,r*.7,iron,r);
        rod(a+d*.90,a+d*1.03,r*1.03,steel);
        rod(a+d*1.03,a+d*1.06,r*.88,black);
        rod(a+d*1.06,a+d*1.08,r*.54,brass);
        rod(a+d*1.08,a+d*1.1,r*.38,black);
    }
    // Temporary raised stencil for proportion review.
    void mark07(V c,double k){
        auto stroke=[&](double x,double y,double w,double h,double dx=0){
            plate(c+V(x*k,y*k,0),{w*k,h*k,.04},pale,1,{dx*k,0,0});
        };
        for(int s:{-1,1}){
            stroke(.163+s*.103,0,.052,.36);
            stroke(.163,.18*s,.213,.048);
        }
        stroke(-.157,.18,.24,.05); stroke(-.16,0,.056,.37,-.164);
    }
    void grille(V c,double w,double h){
        plate(c,{w,h,.12},black);
        for(int j=-2;j<=2;j++)plate(c+V(0,j*h*.17,-.07),{w*.84,h*.085,.07},steel);
    }
    void save(fs::path path,double height){
        double top=0,bottom=100;size_t tris=0;
        for(auto& [name,mesh]:scene.meshes){
            require(mesh.indices.size()<=36000,"Part would split: "+name);
            for(auto& v:mesh.vertices){
                top=max(top,double(v.p.y));bottom=min(bottom,double(v.p.y));
                v.p=v.p-pivots.at(name);
            }
            tris+=mesh.indices.size()/3;
        }
        cout<<path.filename()<<" : "<<tris<<" tris, "<<pivots.size()<<" parts, y=["<<bottom<<","<<top<<"]\n";
        require(abs(top-height)<.001&&abs(bottom)<.001,"Height out of range");
        scene.save(path);
    }
};
