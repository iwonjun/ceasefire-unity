#pragma once
// R04 parts are specified directly in Roblox-local studs. The muzzle points down -Z.
#include <algorithm>
#include <array>
#include <cmath>
#include <filesystem>
#include <fstream>
#include <map>
#include <sstream>
#include <stdexcept>
#include <string>
#include <utility>
#include <vector>

namespace armory {
using std::string;
struct Paint { unsigned rgb; bool neon; };
struct Part {
    string group, asset, shape;
    V center, size, radians;
    Paint paint;
};
inline double dp(V a,V b) { return a.x*b.x + a.y*b.y + a.z*b.z; }
inline V cp(V a,V b) { return V(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x); }
inline V unit(V a) { return a*(1/std::sqrt(dp(a,a))); }
inline V turn(V p,V r) {
    // CFrame.Angles = Rx * Ry * Rz, acting on column vectors.
    auto step=[](float& u,float& v,double angle) {
        double c=std::cos(angle),s=std::sin(angle),t=u*c-v*s;
        v=float(u*s+v*c); u=float(t);
    };
    step(p.x,p.y,r.z); step(p.z,p.x,r.y); step(p.y,p.z,r.x);
    return p;
}

struct Solid {
    Mesh& mesh;
    const Part& p;
    V world(V a) const { return p.center + turn(a,p.radians); }
    // Every primitive encloses its own local origin, so the normal has positive support.
    void tri(V a,V b,V c) {
        if (dp(cp(b-a,c-a),a)<0) std::swap(b,c);
        mesh.tri(world(a),world(b),world(c),p.paint.rgb);
    }
    void quad(V a,V b,V c,V d) {
        if (dp(cp(b-a,c-a),a)<0) std::swap(b,d);
        mesh.quad(world(a),world(b),world(c),world(d),p.paint.rgb);
    }
    void cylinder(int axis,int segments) {
        std::array<V,12> bot,top;
        for(int i=0;i<segments;++i) {
            double angle=i*6.283185307179586/segments;
            double q[3]={0,0,0};
            q[(axis+1)%3]=std::sin(angle); q[(axis+2)%3]=std::cos(angle);
            auto end=[&](double sign) {
                q[axis]=sign;
                return V(q[0]*p.size.x*.5,q[1]*p.size.y*.5,q[2]*p.size.z*.5);
            };
            bot[i]=end(-1);top[i]=end(1);
        }
        for(int i=0;i<segments;++i) {
            int j=(i+1)%segments;
            quad(bot[i],top[i],top[j],bot[j]);
            if(i>0 && j>0) {
                tri(bot[0],bot[i],bot[j]); tri(top[0],top[i],top[j]);
            }
        }
    }
    void casing(double bevel) {
        static constexpr int sides[6][4]={{0,3,2,1},{4,5,6,7},{0,4,7,3},
            {1,2,6,5},{0,1,5,4},{3,7,6,2}};
        V vertex[8];
        for(int i=0;i<8;++i) {
            V a=p.size*.5;
            if((i&3)==0 || (i&3)==3) a.x=-a.x;
            if(!(i&2)) a.y=-a.y;
            if(!(i&4)) a.z=-a.z;
            if(p.shape=="T" && a.y>0) { a.x*=.73f; a.z*=.82f; }
            if(p.shape=="S" && a.z<0) { a.x*=.8f; a.y*=.66f; }
            vertex[i]=a;
        }
        // Inset each plane by a constant edge offset, including tapered plates.
        // Stitch the 12 edge strips and 8 triangular mitres to get a closed solid.
        V corners[8][3];
        int degree[8]={};
        std::map<std::pair<int,int>,std::pair<V,V>> edges;
        for(auto& side:sides) {
            V face[4];
            for(int j=0;j<4;++j) {
                int id=side[j]; V a=vertex[id];
                if(bevel>0) {
                    V l=unit(vertex[side[(j+3)%4]]-a),r=unit(vertex[side[(j+1)%4]]-a);
                    V n=cp(l,r);
                    a=a+(l+r)*(bevel/std::sqrt(dp(n,n)));
                    corners[id][degree[id]++]=a;
                }
                face[j]=a;
            }
            quad(face[0],face[1],face[2],face[3]);
            if(bevel==0) continue;
            for(int j=0;j<4;++j) {
                int k=(j+1)%4;
                auto found=edges.find({side[k],side[j]});
                if(found==edges.end()) edges[{side[j],side[k]}]={face[j],face[k]};
                else quad(face[j],face[k],found->second.first,found->second.second);
            }
        }
        if(bevel>0) for(auto& c:corners) tri(c[0],c[1],c[2]);
    }
    void build() {
        double t=(std::min)({p.size.x,p.size.y,p.size.z});
        bool mg=p.asset=="MachineGun", b1=p.group=="Weapons_B1";
        if(p.shape=="B" || p.shape=="S" || p.shape=="T")
            casing(b1 ? (t>.145 ? (std::min)(.139,t*.182) : 0) : (t>(mg?.245:.165) ? (std::min)(.17,t*.218) : 0));
        else if(p.shape=="CX" || p.shape=="CY" || p.shape=="CZ")
            cylinder(p.shape[1]-'X',b1 ? 12 : (mg && t<.30 ? 6:8));
        else throw std::runtime_error("Unknown part shape: "+p.shape);
    }
};

template<class Fn> inline void readTable(const std::filesystem::path& path,Fn fn) {
    std::ifstream in(path);
    string line;
    if(!std::getline(in,line)) throw std::runtime_error("No table: "+path.string());
    int row=1;
    while(std::getline(in,line)) {
        ++row;
        if(line.empty() || line=="\r" || line[0]=='#') continue;
        std::replace(line.begin(),line.end(),',',' ');
        std::istringstream stream(line);
        if(!fn(stream)) throw std::runtime_error(path.filename().string()+" invalid row "+std::to_string(row));
    }
}
inline void generate(const std::filesystem::path& data,const std::filesystem::path& out) {
    std::map<string,Paint> palette;
    readTable(data/"palette.csv",[&](std::istream& in) {
        string name,hex; int glow;
        if(!(in>>name>>hex>>glow) || hex.size()!=6 || hex.find_first_not_of("0123456789abcdefABCDEF")!=string::npos || (glow!=0 && glow!=1)) return false;
        return palette.emplace(name,Paint{unsigned(std::stoul(hex,nullptr,16)),glow==1}).second;
    });
    std::map<string,std::vector<Part>> table;
    readTable(data/"components.csv",[&](std::istream& in) {
        Part p{}; string paint;
        if(!(in>>p.group>>p.asset>>p.shape>>p.center.x>>p.center.y>>p.center.z
             >>p.size.x>>p.size.y>>p.size.z>>p.radians.x>>p.radians.y>>p.radians.z>>paint)) return false;
        if((p.group!="Weapons" && p.group!="Armor" && p.group!="Weapons_B1") || p.asset.find_first_not_of("abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789_")!=string::npos ||
            p.size.x<=0 || p.size.y<=0 || p.size.z<=0 || palette.count(paint)==0) return false;
        p.radians=p.radians*(3.141592653589793/180.0); p.paint=palette.at(paint);
        table[p.group+"/"+p.asset].push_back(p);
        return true;
    });
    if(table.empty()) throw std::runtime_error("No equipment");
    for(auto& item:table) {
        Scene scene;
        for(const Part& p:item.second) {
            Solid{scene.mesh(p.asset+(p.paint.neon?"_Neon":"")),p}.build();
        }
        auto file=out/(item.first+".glb");
        std::filesystem::create_directories(file.parent_path());
        scene.save(file);
    }
}
} // namespace armory

