#pragma once
// Static battlefields use Roblox coordinates directly (+Y up, north -Z).
// The GLB is grouped for rendering. The Studio model preserves primitive collisions.
#include <algorithm>
#include <cmath>
#include <filesystem>
#include <fstream>
#include <iomanip>
#include <map>
#include <sstream>
#include <stdexcept>
#include <string>
#include <vector>

namespace maps {
using std::string;
using std::filesystem::path;
constexpr double pi=3.14159265358979323846;
struct Paint {unsigned rgb; int material; double opacityLoss;};
struct Row {
    string name,shape;
    V pos,size;
    double yaw;
    Paint paint;
    bool collide;
};
inline double number(const string& s){
    size_t n=0; double x=std::stod(s,&n);
    if(n!=s.size()||!std::isfinite(x)) throw std::runtime_error("Invalid number: "+s);
    return x;
}
template<class F> inline void read(const path& file, size_t count,F f){
    std::ifstream stream(file); string line;
    if(!std::getline(stream,line)) throw std::runtime_error("Cannot read "+file.string());
    size_t row=1;
    while(std::getline(stream,line)){
        ++row;
        if(!line.empty() && line.back()=='\r') line.pop_back();
        if(line.empty()) continue;
        std::istringstream in(line); std::vector<string> tokens;
        for(string item;std::getline(in,item,',');) tokens.push_back(item);
        try{
            if(tokens.size()!=count||tokens[0].empty()||tokens[0].find_first_not_of("abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789_-")!=string::npos)
                throw std::runtime_error("Invalid CSV fields");
            f(tokens);
        }catch(const std::exception& e){
            throw std::runtime_error(file.string()+" line "+std::to_string(row)+" "+e.what());
        }
    }
}
inline std::map<string,Paint> palette(const path& file){
    // https://create.roblox.com/docs/reference/engine/enums/Material
    const std::map<string,int> ids={{"SmoothPlastic",272},{"Neon",288},{"Wood",512},{"Slate",800},
      {"Concrete",816},{"Pavement",836},{"Brick",848},{"CorrodedMetal",1040},{"DiamondPlate",1056},
      {"Metal",1088},{"Grass",1280},{"Sand",1296},{"Ground",1360},{"Asphalt",1376},{"Glass",1568}};
    std::map<string,Paint> table;
    read(file,4,[&](const auto& r){
        double t=number(r[3]);
        if(t<0||t>1||r[1].size()!=6||r[1].find_first_not_of("0123456789abcdefABCDEF")!=string::npos||table.count(r[0]))
            throw std::runtime_error("Invalid palette key, RGB or transparency");
        table[r[0]]=Paint{static_cast<unsigned>(std::stoul(r[1],nullptr,16)),ids.at(r[2]),t};
    });
    return table;
}
inline void geometry(Mesh& m,const Row& r) {
    auto half=r.size*0.5;
    const double c=std::cos(r.yaw),s=std::sin(r.yaw);
    auto point=[&](double x,double y,double z){
        x*=half.x;y*=half.y;z*=half.z;
        return r.pos + V(c*x+s*z,y,c*z-s*x);
    };
    const auto col=r.paint.rgb;
    if(r.shape=="B"||r.shape=="W"){
        const V a=point(-1,-1,-1),b=point(1,-1,-1),d=point(1,-1,1),e=point(-1,-1,1);
        const V f=point(-1,1,-1),g=point(1,1,-1),h=point(1,1,1),i=point(-1,1,1);
        m.quad(a,b,d,e,col); m.quad(d,h,i,e,col);
        if(r.shape=="W"){ // +Z is the high end of the Roblox wedge.
            m.quad(a,i,h,b,col); m.tri(b,h,d,col); m.tri(e,i,a,col);
        }else{
            m.quad(i,h,g,f,col); m.quad(a,f,g,b,col);
            m.quad(b,g,h,d,col); m.quad(e,i,f,a,col);
        }
        return;
    }
    const bool horizontal=r.shape=="CX";
    auto pole=[&](double v){return horizontal?point(v,0,0):point(0,v,0);};
    auto rim=[&](double v,double a){return horizontal?point(v,-std::cos(a),std::sin(a)):point(std::cos(a),v,std::sin(a));};
    const double radius=horizontal?half.y:half.x;
    const int segments=radius>48?96:radius>8?48:radius>2?24:16;
    const V lo=pole(-1),hi=pole(1);
    for(int j=0;j<segments;++j){
        double a=j*2*pi/segments,b=((j+1)%segments)*2*pi/segments;
        V p=rim(-1,a),q=rim(-1,b),u=rim(1,a),v=rim(1,b);
        m.quad(p,u,v,q,col); m.tri(lo,p,q,col); m.tri(hi,v,u,col);
    }
}
inline void studio(std::ostream& o,const Row& r,size_t index,bool collisionOnly=false){
    const bool wedge=r.shape=="W",up=r.shape=="C";
    const bool shadow=r.paint.material!=288&&r.paint.material!=1568&&r.paint.opacityLoss<1;
    double c=std::cos(r.yaw),s=std::sin(r.yaw);
    V dim=r.size;
    // Roblox cylinder axis is local X. Vertical cylinders use yaw * Rz(90).
    if(up) std::swap(dim.x,dim.y);
    double rot[]={up?0:c,up?-c:0,s,up?1.:0.,up?0.:1.,0,up?0:-s,up?s:0,c};
    o<<"<Item class=\""<<(wedge?"WedgePart":"Part")<<"\" referent=\"RBX"<<index<<"\"><Properties>"
     <<"<string name=\"Name\">"<<r.name<<"</string><bool name=\"Anchored\">true</bool>"
     <<"<bool name=\"CanCollide\">"<<r.collide<<"</bool><bool name=\"CanQuery\">"<<(r.collide&&(collisionOnly||r.paint.opacityLoss<1))
     <<"</bool><bool name=\"CanTouch\">"<<(r.collide&&!collisionOnly)<<"</bool><bool name=\"CastShadow\">"<<shadow
     <<"</bool><float name=\"Transparency\">"<<r.paint.opacityLoss<<"</float>"
     <<"<Color3uint8 name=\"Color3uint8\">"<<(0xff000000u|r.paint.rgb)<<"</Color3uint8>"
     <<"<token name=\"Material\">"<<r.paint.material<<"</token>";
    if(!wedge)o<<"<token name=\"shape\">"<<(r.shape=="B"?1:2)<<"</token>";
    o<<"<Vector3 name=\"size\"><X>"<<dim.x<<"</X><Y>"<<dim.y<<"</Y><Z>"<<dim.z<<"</Z></Vector3>"
     <<"<CoordinateFrame name=\"CFrame\"><X>"<<r.pos.x<<"</X><Y>"<<r.pos.y<<"</Y><Z>"<<r.pos.z<<"</Z>";
    for(int k=0;k<9;++k)o<<"<R"<<k/3<<k%3<<">"<<rot[k]<<"</R"<<k/3<<k%3<<">";
    o<<"</CoordinateFrame></Properties></Item>\n";
}
inline void generate(const path& data,const path& out){
    std::filesystem::create_directories(out/"Studio");
    const auto colors=palette(data/"Palette.csv");
    for(const string id:{"City","Factory","Ridge","Plant","Raid","Proto"}){
        Scene scene;
        std::ofstream xml(out/"Studio"/(id+".rbxmx"));
        xml.exceptions(std::ios::failbit|std::ios::badbit);
        xml<<std::boolalpha<<std::setprecision(9)<<"<roblox version=\"4\"><Item class=\"Model\" referent=\"RBX0\"><Properties><string name=\"Name\">"<<id<<"</string></Properties>\n";
        size_t count=0;
        read(data/(id+".csv"),11,[&](const auto& v){
            Row r{v[0],v[1],{number(v[2]),number(v[3]),number(v[4])},{number(v[5]),number(v[6]),number(v[7])},
                 number(v[8])*pi/180,colors.at(v[9]),v[10]=="1"};
            if((v[10]!="0"&&v[10]!="1")||(r.shape!="B"&&r.shape!="W"&&r.shape!="C"&&r.shape!="CX")||
               !(r.size.x>0&&r.size.y>0&&r.size.z>0))throw std::runtime_error("Invalid shape, collision flag or dimensions");
            if(r.paint.opacityLoss<1) geometry(scene.mesh(r.name),r);
            studio(xml,r,++count);
        });
        if(!count)throw std::runtime_error("Empty map: "+id);
        xml<<"</Item></roblox>\n";xml.close();
        scene.save(out/(id+".glb"));
    }
}
} // namespace maps

