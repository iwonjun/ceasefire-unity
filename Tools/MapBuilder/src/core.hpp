#pragma once
#include <algorithm>
#include <array>
#include <cmath>
#include <cstdint>
#include <cstring>
#include <filesystem>
#include <fstream>
#include <iomanip>
#include <iostream>
#include <limits>
#include <map>
#include <set>
#include <sstream>
#include <stdexcept>
#include <string>
#include <vector>
#include "../third_party/json.hpp"

namespace fs=std::filesystem;
using Json=nlohmann::json;
using Bytes=std::vector<unsigned char>;
inline void require(bool ok,const std::string& why){if(!ok) throw std::runtime_error(why);}
inline Bytes read_file(const fs::path &p){
    std::ifstream f(p,std::ios::binary);
    require(bool(f),"Cannot read "+p.string());
    return Bytes(std::istreambuf_iterator<char>(f),{});
}
inline void write_file(const fs::path &p,const Bytes& bytes){
    fs::create_directories(p.parent_path());
    std::ofstream f(p,std::ios::binary);f.write((const char*)bytes.data(),bytes.size()); f.close();
    require(bool(f),"Cannot write "+p.string());
}
struct V{
    float x,y,z;
    V(double x=0,double y=0,double z=0):x(float(x)),y(float(y)),z(float(z)){}
    V operator+(V p)const{return V(x+p.x,y+p.y,z+p.z);}
    V operator-(V p)const{return V(x-p.x,y-p.y,z-p.z);}
    V operator*(double k)const{return V(x*k,y*k,z*k);}
    Json json()const{return Json::array({x,y,z});}
};
// u, v: 그림 장 좌표. s, t: 재질 되풀이 좌표. col: 바탕색(R, G, B)과 모서리 닳음(A). ex: 재질 층, 방식(0 재질, 1 그림, 2 세 방향 투영), 그늘, 녹
struct Vertex {V p,n; float u=0,v=0; float s=0,t=0; uint32_t col=0xffffffffu; float ex[4]={0,0,1,0};};
static_assert(sizeof(Vertex)==60);
struct Mesh{
    std::vector<Vertex> vertices;
    std::vector<unsigned> indices,paints;
    std::string texture;
    bool surf=false; // 표면 재질(surfaces.hpp)을 쓰는 메시. texture에는 그림 장 이름만 남는다
    void tri(V a,V b,V c,unsigned rgb){
        V u=b-a,v=c-a,n(u.y*v.z-u.z*v.y,u.z*v.x-u.x*v.z,u.x*v.y-u.y*v.x);
        double m=std::sqrt(n.x*n.x+n.y*n.y+n.z*n.z);
        if(m<1e-12)return;
        for(V p:{a,b,c}){
            indices.push_back(unsigned(vertices.size()));
            vertices.push_back({p,n*(1./m),0,0});
        }
        paints.push_back(rgb);
    }
    void quad(V a,V b,V c,V d,unsigned rgb){tri(a,b,c,rgb);tri(a,c,d,rgb);}
};
namespace binary {
inline void word(Bytes& b,unsigned x){ for(int i=0;i<4;i++) b.push_back((x>>(8*i))&255); }
inline void big(Bytes& b,unsigned x){ for(int i=3;i>=0;i--) b.push_back((x>>(8*i))&255); }
inline void align(Bytes& b,char c=0){while(b.size()%4)b.push_back(c);}
inline void chunk(Bytes& b,std::string tag,const Bytes& data){
    big(b,(unsigned)data.size());auto off=b.size();
    b.insert(b.end(),tag.begin(),tag.end());b.insert(b.end(),data.begin(),data.end());
    uint32_t crc=~0u;
    for(size_t i=off;i<b.size();i++){
        crc^=b[i];for(int j=0;j<8;j++)crc=(crc>>1)^(0xedb88320u&-(crc&1));
    }
    big(b,~crc);
}
// PNG with a stored DEFLATE block. Each material samples the center of its color patch.
inline Bytes palette(const std::map<unsigned,unsigned>& ids){
    require(ids.size()<=256,"Palette exceeds 256 colors");
    Bytes b{137,80,78,71,13,10,26,10},head;
    big(head,128);big(head,128);head.insert(head.end(),{8,3,0,0,0});chunk(b,"IHDR",head);
    Bytes pl(256*3);
    for(auto [rgb,k]:ids)for(int i=0;i<3;i++)pl[k*3+i]=(rgb>>(16-i*8))&255;
    chunk(b,"PLTE",pl);
    const uint16_t len=129*128;
    Bytes z{120,1,1,(unsigned char)(len&255),(unsigned char)(len>>8),(unsigned char)(255-(len&255)),(unsigned char)(255-(len>>8))};
    unsigned a=1,s=0;
    for(int y=0;y<128;y++)for(int x=-1;x<128;x++){
        int t=x<0?0:(y/8)*16+x/8;
        z.push_back(t);a=(a+t)%65521;s=(s+a)%65521;
    }
    big(z,(s<<16)|a);chunk(b,"IDAT",z);chunk(b,"IEND",{});return b;
}
}
// Build a tangent frame for each UV island. Split UVs/normals are already separate vertices.
template<class I> inline std::vector<std::array<float,4>> frames(const std::vector<Vertex>& vertices,const std::vector<I>& ix){
    auto dot=[](V a,V b){return a.x*b.x+a.y*b.y+a.z*b.z;};
    auto cross=[](V a,V b){return V(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);};
    std::vector<V> s(vertices.size()),t(vertices.size());
    for(size_t j=0;j<ix.size();j+=3){
        auto a=vertices[ix[j]], b=vertices[ix[j+1]], c=vertices[ix[j+2]];
        V p=b.p-a.p, q=c.p-a.p;
        double u=b.u-a.u,v=b.v-a.v,w=c.u-a.u,h=c.v-a.v,det=u*h-v*w;
        if(std::abs(det)<1e-12)continue;
        V right=(p*h-q*v)*(1./det), up=(q*u-p*w)*(1./det);
        for(size_t k=j;k<j+3;k++){s[ix[k]]=s[ix[k]]+right;t[ix[k]]=t[ix[k]]+up;}
    }
    std::vector<std::array<float,4>> res;
    for(size_t j=0;j<vertices.size();++j){
        V n=vertices[j].n,a=s[j]-n*(dot(s[j],n)/dot(n,n));
        if(dot(a,a)<1e-10)a=cross(n,std::abs(n.x)>.8?V(0,1,0):V(1,0,0));
        a=a*(1./std::sqrt(dot(a,a)));
        res.push_back({a.x,a.y,a.z,dot(cross(n,a),t[j])<0?-1.f:1.f});
    }
    return res;
}
struct Instance{std::string key,name;V pos;double yaw;};
struct Scene{
    std::map<std::string,Mesh> meshes;
    std::map<std::string,Bytes> images;
    std::vector<Instance> nodes;
    Mesh& mesh(const std::string& key){return meshes[key];}
    void add(std::string key,std::string name,V pos={},double yaw=0){nodes.push_back({key,name,pos,yaw});}
    void save(fs::path path) const;
};
inline void Scene::save(fs::path path)const{
    using namespace binary;
    Json g={{"asset",{{"version","2.0"},{"generator","CAMP 07 C++17"}}},{"scene",0}};
    Bytes bin;
    auto view=[&](const void* src,size_t n,unsigned target=0,unsigned stride=0){
        align(bin);Json v={{"buffer",0},{"byteOffset",bin.size()},{"byteLength",n}};
        if(target)v["target"]=target;
        if(stride)v["byteStride"]=stride;
        const auto p=(const unsigned char*)src;bin.insert(bin.end(),p,p+n);
        g["bufferViews"].push_back(v);return int(g["bufferViews"].size()-1);
    };
    auto push=[&](const char* key,Json j){g[key].push_back(j);return int(g[key].size()-1);};
    std::map<unsigned,unsigned> ids;
    for(auto& [key,m]:meshes)for(auto c:m.paints)if(!ids.count(c))ids.emplace(c,unsigned(ids.size()));
    std::map<std::string,int> tex,mats;
    auto texture=[&](std::string id){
        if(!tex.count(id)){
            auto png=id=="Palette"?palette(ids):images.at(id);
            int i=push("images",{{"name",id},{"mimeType","image/png"},{"bufferView",view(png.data(),png.size())}});
            const bool tile=id.find("_T")!=std::string::npos&&(id.size()==id.find("_T")+2||id.substr(id.find("_T"))=="_T_Normal"); // 되풀이하는 장(_T)만 감아 돈다
            if(tile&&g["samplers"].size()<2)g["samplers"].push_back({{"magFilter",9729},{"minFilter",9729},{"wrapS",10497},{"wrapT",10497}});
            tex[id]=push("textures",{{"source",i},{"sampler",tile?1:0}});
        }
        return tex.at(id);
    };
    g["samplers"]=Json::array({{{"magFilter",9729},{"minFilter",9729},{"wrapS",33071},{"wrapT",33071}}});
    auto material=[&](std::string key,const Mesh& m){
        bool glow=key.find("_Neon")!=std::string::npos,glass=key.find("_Glass")!=std::string::npos;
        if(m.surf){ // 그림은 따로 넣지 않는다. Unity가 Field/Textures와 Surfaces에서 읽는다
            std::string name="Srf"+(m.texture.empty()?"":"_"+m.texture)+(glow?"_Neon":glass?"_Glass":key.find("_Cut")!=std::string::npos?"_Cut":"");
            if(!mats.count(name))mats[name]=push("materials",{{"name",name}});
            return mats.at(name);
        }
        std::string id=m.texture.empty()?"Palette":m.texture;
        std::string name=id+(glow?"_Neon":glass?"_Glass":"");
        if(mats.count(name))return mats.at(name);
        Json color={{"index",texture(id)}};
        Json pbr={{"baseColorTexture",color},{"metallicFactor",0.0},{"roughnessFactor",glass?.19:.69}};
        Json mat={{"name",name},{"doubleSided",true}};
        if(images.count(id+"_Normal"))mat["normalTexture"]={{"index",texture(id+"_Normal")}};
        if(images.count(id+"_MR")){
            pbr["metallicRoughnessTexture"]={{"index",texture(id+"_MR")}};
            pbr["metallicFactor"]=1;pbr["roughnessFactor"]=1;
        }
        mat["pbrMetallicRoughness"]=pbr;
        if(glow){mat["emissiveTexture"]=color;mat["emissiveFactor"]={1.,1.,1.};}
        return mats[name]=push("materials",mat);
    };
    std::map<std::string,std::vector<int>> parts;
    size_t unique=0,placed=0;
    for(auto& [key,m]:meshes){
        require(!m.indices.empty() && m.indices.size()%3==0,"Invalid mesh "+key);
        int mat=material(key,m);
        if(m.surf){
            std::vector<Vertex> verts;std::vector<unsigned> ix;std::map<std::array<uint32_t,15>,unsigned> seen;float big=std::numeric_limits<float>::max();V lo(big,big,big),hi=lo*(-1);
            for(unsigned k:m.indices){const Vertex& v=m.vertices.at(k);std::array<uint32_t,15> id;std::memcpy(id.data(),&v,60);auto pair=seen.emplace(id,(unsigned)verts.size());ix.push_back(pair.first->second);if(!pair.second)continue;V p=v.p;require(std::isfinite(p.x+p.y+p.z+v.n.x+v.n.y+v.n.z+v.u+v.v+v.s+v.t),"Invalid vertex "+key);lo={std::min(lo.x,p.x),std::min(lo.y,p.y),std::min(lo.z,p.z)};hi={std::max(hi.x,p.x),std::max(hi.y,p.y),std::max(hi.z,p.z)};verts.push_back(v);}
            int bv=view(verts.data(),verts.size()*60,34962,60);auto attr=[&](int offset,const char* type,int comp=5126){Json j={{"bufferView",bv},{"byteOffset",offset},{"componentType",comp},{"count",verts.size()},{"type",type}};if(!offset){j["min"]=lo.json();j["max"]=hi.json();}if(comp==5121)j["normalized"]=true;return push("accessors",j);};
            Json at={{"POSITION",attr(0,"VEC3")},{"NORMAL",attr(12,"VEC3")},{"TEXCOORD_0",attr(24,"VEC2")},{"TEXCOORD_1",attr(32,"VEC2")},{"COLOR_0",attr(40,"VEC4",5121)},{"TEXCOORD_2",attr(44,"VEC4")}};
            int ib=view(ix.data(),ix.size()*4,34963),idx=push("accessors",{{"bufferView",ib},{"componentType",5125},{"count",ix.size()},{"type","SCALAR"}});
            parts[key].push_back(push("meshes",{{"name",key},{"primitives",Json::array({{{"attributes",at},{"indices",idx},{"material",mat}}})}}));unique+=ix.size()/3;continue;
        }
        for(size_t off=0;off<m.indices.size();off+=36000){
            size_t end=std::min(off+36000,m.indices.size());
            std::vector<Vertex> verts;
            std::vector<uint16_t> ix;
            std::map<unsigned,uint16_t> seen;
            float maxf=std::numeric_limits<float>::max();
            V lo(maxf,maxf,maxf),hi=lo*(-1);
            for(size_t i=off;i<end;i++){
                unsigned k=m.indices[i];
                auto pair=seen.emplace(k,(uint16_t)verts.size());
                ix.push_back(pair.first->second);
                if(!pair.second)continue;
                Vertex v=m.vertices.at(k);
                if(!m.paints.empty()){
                    auto id=ids.at(m.paints.at(i/3));
                    v.u=float((id%16+.5)/16);v.v=float((id/16+.5)/16);
                }
                V p=v.p;
                require(std::isfinite(p.x+p.y+p.z+v.n.x+v.n.y+v.n.z+v.u+v.v+v.s+v.t+v.ex[0]+v.ex[1]+v.ex[2]+v.ex[3]),"Invalid vertex "+key);
                lo={std::min(lo.x,p.x),std::min(lo.y,p.y),std::min(lo.z,p.z)};
                hi={std::max(hi.x,p.x),std::max(hi.y,p.y),std::max(hi.z,p.z)};
                verts.push_back(v);
            }
            std::vector<std::array<float,8>> slim;for(auto& v:verts)slim.push_back({v.p.x,v.p.y,v.p.z,v.n.x,v.n.y,v.n.z,v.u,v.v});int bv=view(slim.data(),slim.size()*32,34962,32);
            auto attr=[&](int offset,const char* type){
                Json j={{"bufferView",bv},{"byteOffset",offset},{"componentType",5126},{"count",verts.size()},{"type",type}};
                if(!offset){j["min"]=lo.json();j["max"]=hi.json();}
                return push("accessors",j);
            };
            Json attributes={{"POSITION",attr(0,"VEC3")},{"NORMAL",attr(12,"VEC3")},{"TEXCOORD_0",attr(24,"VEC2")}};
            if(images.count(m.texture+"_Normal")){
                auto tan=frames(verts,ix);
                auto tb=view(tan.data(),tan.size()*16,34962);
                attributes["TANGENT"]=push("accessors",{{"bufferView",tb},{"componentType",5126},{"count",tan.size()},{"type","VEC4"}});
            }
            int ib=view(ix.data(),ix.size()*2,34963);
            int idx=push("accessors",{{"bufferView",ib},{"componentType",5123},{"count",ix.size()},{"type","SCALAR"}});
            std::string name=key+(off?"_part"+std::to_string(1+off/36000):"");
            Json primitive={{"attributes",attributes},{"indices",idx},{"material",mat}};
            parts[key].push_back(push("meshes",{{"name",name},{"primitives",Json::array({primitive})}}));
            unique+=ix.size()/3;
        }
    }
    Json roots=Json::array();
    auto instance=[&](const Instance& n){
        double a=n.yaw*3.141592653589793/360.;
        int i=0;
        for(int id:parts.at(n.key)){
            std::string label=n.name;if(i++)label+="_part"+std::to_string(i);
            Json node={{"name",label},{"mesh",id},{"translation",n.pos.json()},{"rotation",{0.,std::sin(a),0.,std::cos(a)}}};
            roots.push_back(push("nodes",node));
        }
        placed+=meshes.at(n.key).indices.size()/3;
    };
    if(nodes.empty()){for(auto& [k,m]:meshes)instance({k,k,{},0});}else for(auto& n:nodes)instance(n);
    require(!roots.empty(),"No meshes in "+path.string());
    g["scenes"]=Json::array({{{"name",path.stem().string()},{"nodes",roots}}});
    g["buffers"]=Json::array({{{"byteLength",bin.size()}}});
    auto text=g.dump();Bytes json(text.begin(),text.end());align(json,' ');align(bin);
    Bytes out;word(out,0x46546c67);word(out,2);word(out,unsigned(28+json.size()+bin.size()));
    word(out,unsigned(json.size()));word(out,0x4e4f534a);out.insert(out.end(),json.begin(),json.end());
    word(out,unsigned(bin.size()));word(out,0x004e4942);out.insert(out.end(),bin.begin(),bin.end());
    write_file(path,out);
    std::cout<<path.parent_path().filename().string()<<"/"<<path.filename().string()<<","<<g["meshes"].size()<<","<<roots.size()<<","<<unique<<","<<placed<<"\n";
}

