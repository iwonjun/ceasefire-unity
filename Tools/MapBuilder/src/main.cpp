#include "core.hpp"
#include "maps.hpp"
#include "armory.hpp"
// 맵은 파일을 나눠 따로 컴파일한다(build.sh). 하나만 고치면 하나만 다시 만든다
namespace city{void run(const fs::path&,const fs::path&);} namespace factory{void run(const fs::path&,const fs::path&);} namespace ridge{void run(const fs::path&,const fs::path&);} namespace plant{void run(const fs::path&,const fs::path&);}
namespace mission05{void run(const fs::path&,const fs::path&);} namespace campfield{void run(const fs::path&,const fs::path&);}

// Editable source geometry uses Roblox axes. No DCC runtime or plugin is needed.
namespace camp {
using std::string;
inline bool id(const string& x){
    return !x.empty()&&x.find_first_not_of("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_")==string::npos;
}
template<class F> void table(const fs::path& p,F fn){
    std::ifstream f(p);string row;
    require(bool(std::getline(f,row)),"Cannot read "+p.string());size_t n=1;
    while(std::getline(f,row)){
        n++;
        if(row.empty()||row=="\r"||row[0]=='#')continue;
        std::replace(row.begin(),row.end(),',',' ');
        std::istringstream is(row);
        string extra;
        require(fn(is)&&!(is>>extra),"Invalid row "+std::to_string(n)+" of "+p.string());
    }
}
Mesh loadMesh(const fs::path& file,string texture,V scale={1,1,1}){
    require(scale.x>0&&scale.y>0&&scale.z>0,"Scale must be positive");
    Mesh m;m.texture=texture;
    std::ifstream f(file);require(bool(f),"Cannot read "+file.string());
    char op;
    while(f>>op){
        if(op=='v'){
            Vertex a;
            f>>a.p.x>>a.p.y>>a.p.z>>a.n.x>>a.n.y>>a.n.z>>a.u>>a.v;
            require(bool(f),"Bad vertex in "+file.string());
            a.p={a.p.x*scale.x,a.p.y*scale.y,a.p.z*scale.z};
            a.n={a.n.x/scale.x,a.n.y/scale.y,a.n.z/scale.z};
            const auto n=a.n;
            const double len=std::sqrt(n.x*n.x+n.y*n.y+n.z*n.z);
            require(len>1e-9,"Zero normal in "+file.string());
            a.n=n*(1./len);
            m.vertices.push_back(a);
        }else if(op=='f'){
            unsigned a,b,c;
            require(bool(f>>a>>b>>c),"Bad face in "+file.string());
            m.indices.insert(m.indices.end(),{a,b,c});
        }else throw std::runtime_error("Unknown mesh record in "+file.string());
    }
    return m;
}
void mechs(const fs::path& data,const fs::path& out){
    std::map<string,Scene> all;
    table(data/"assemblies.csv",[&](std::istream& f){
        string group,asset,k,pal;V pos,scale;double yaw;
        if(!(f>>group>>asset>>k>>pal>>pos.x>>pos.y>>pos.z>>yaw>>scale.x>>scale.y>>scale.z)
           ||!id(group)||!id(asset)||!id(k)||!id(pal))return false;
        Scene& scene=all[group+"/"+asset];
        if(!scene.images.count(pal))scene.images[pal]=read_file(data/(pal+".png"));
        require(!scene.meshes.count(k),"Duplicate part "+k);
        scene.mesh(k)=loadMesh(data/group/(k+".mesh"),pal,scale);
        scene.add(k,k,pos,yaw);
        return true;
    });
    for(auto& [k,s]:all)s.save(out/(k+".glb"));
}
void training(const fs::path& data,const fs::path& out){
    fs::create_directories(out);
    Scene s;
    std::ostringstream meta,rows,colliders;
    std::ofstream info(out/"ModuleInfo.csv");info.exceptions(std::ios::badbit|std::ios::failbit);
    info<<"module,sizeX,sizeY,sizeZ,centerX,centerY,centerZ,triangles\n"<<std::setprecision(9);
    std::map<string,size_t> ids;
    table(data/"modules.csv",[&](std::istream& f){
        string key,tex;V scale;
        if(!(f>>key>>tex>>scale.x>>scale.y>>scale.z)||!id(key)||!id(tex)||ids.count(key))return false;
        if(!s.images.count(tex))for(string ext:{"","_Normal","_MR"}){
            auto p=data/(tex+ext+".png");
            if(fs::exists(p))s.images[tex+ext]=read_file(p);
        }
        Mesh& m=s.mesh(key);m=loadMesh(data/(key+".mesh"),tex,scale);
        V lo(1e9,1e9,1e9),hi(-1e9,-1e9,-1e9);
        for(auto& v:m.vertices){
            auto p=v.p;
            lo={std::min(lo.x,p.x),std::min(lo.y,p.y),std::min(lo.z,p.z)};
            hi={std::max(hi.x,p.x),std::max(hi.y,p.y),std::max(hi.z,p.z)};
        }
        V size=hi-lo,c=(hi+lo)*.5;
        require(m.indices.size()<=36000&&std::max({size.x,size.y,size.z})<=128,"Training module exceeds budget "+key);
        ids.emplace(key,ids.size()+1);
        std::ostringstream values;
        values<<std::setprecision(9)<<size.x<<","<<size.y<<","<<size.z<<","<<c.x<<","<<c.y<<","<<c.z;
        info<<key<<","<<values.str()<<","<<m.indices.size()/3<<"\n";
        meta<<"{\""<<key<<"\","<<values.str()<<"},\n";
        return true;
    });
    s.save(out/"Modules.glb");
    size_t tris=0;
    table(data/"Placement.csv",[&](std::istream& f){
        string k;V p;double yaw;
        if(!(f>>k>>p.x>>p.y>>p.z>>yaw)||!ids.count(k))return false;
        s.add(k,"P_"+std::to_string(s.nodes.size()+1)+"_"+k,p,yaw);
        tris+=s.mesh(k).indices.size()/3;
        rows<<std::setprecision(9)<<"{"<<ids.at(k)<<","<<p.x<<","<<p.y<<","<<p.z<<","<<yaw<<"},\n";
        return true;
    });
    require(tris<=130000&&!s.nodes.empty(),"Training scene is empty or exceeds triangle budget");
    s.save(out/"Training.glb");
    std::ofstream xml(out/"Collision.rbxmx");xml.exceptions(std::ios::badbit|std::ios::failbit);
    xml<<std::boolalpha<<std::setprecision(9)<<"<roblox version=\"4\"><Item class=\"Model\" referent=\"RBX0\"><Properties><string name=\"Name\">TRN_Collision</string></Properties>\n";
    int count=0;
    for(string name:{"COL.csv","COL_NEW.csv"}){
        table(data/name,[&](std::istream& f){
            V p,sz;string k,shape;double yaw;
            if(!(f>>k>>shape>>p.x>>p.y>>p.z>>sz.x>>sz.y>>sz.z>>yaw)||!id(k)||shape!="B"||yaw!=0||std::min({sz.x,sz.y,sz.z})<=0)return false;
            // Explicit CanQuery is required even though the collider is transparent.
            maps::studio(xml,{k,"B",p,sz,0,{0x909090,256,1},true},++count,true);
            colliders<<std::setprecision(9)<<"{\""<<k<<"\","<<p.x<<","<<p.y<<","<<p.z<<","<<sz.x<<","<<sz.y<<","<<sz.z<<"},\n";
            return true;
        });
    }
    xml<<"</Item></roblox>\n";xml.close();
    auto bytes=read_file(data/"Build.template.luau");
    string code(bytes.begin(),bytes.end());
    auto replace=[&](string a,string b){
        auto ix=code.find(a);require(ix!=string::npos,"Missing template slot "+a);
        code.replace(ix,a.size(),b);
    };
    replace("@META@",meta.str());replace("@ROWS@",rows.str());replace("@COL@",colliders.str());replace("@COUNT@",std::to_string(s.nodes.size()));
    write_file(out/"Build_Modules.luau",Bytes(code.begin(),code.end()));
}
}
// Keep double-click previews usable offline, including on file:// URLs.
void update_viewer(const fs::path& generated,const fs::path& viewer){
    if(!fs::exists(viewer/"index.html")) return;
    static const char alphabet[]="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";
    fs::create_directories(viewer/"models");
    std::set<fs::path> files;
    for(const auto& e:fs::recursive_directory_iterator(generated))
        if(e.is_regular_file()&&e.path().extension()==".glb"&&e.path().filename()!="Modules.glb")files.insert(e.path());
    Json catalog=Json::array();
    for(const auto& file:files){
        auto bytes=read_file(file);
        auto rel=file.lexically_relative(generated).generic_string();
        uint64_t hash=14695981039346656037ULL;
        for(unsigned char c:rel){hash^=c;hash*=1099511628211ULL;}
        std::string key=std::to_string(hash);
        std::ofstream out(viewer/"models"/(key+".js"),std::ios::binary);
        out.exceptions(std::ios::badbit|std::ios::failbit);
        out<<"window.campLoad(\""<<key<<"\",\"";
        for(size_t i=0;i<bytes.size();i+=3){
            uint32_t code=bytes[i]<<16;
            if(i+1<bytes.size())code|=bytes[i+1]<<8;
            if(i+2<bytes.size())code|=bytes[i+2];
            out<<alphabet[(code>>18)&63]<<alphabet[(code>>12)&63]
               <<(i+1<bytes.size()?alphabet[(code>>6)&63]:'=')<<(i+2<bytes.size()?alphabet[code&63]:'=');
        }
        out<<"\");";out.close();
        catalog.push_back({{"path",rel},{"id",key}});
    }
    std::string js="window.campCatalog="+catalog.dump()+";";
    write_file(viewer/"catalog.js",Bytes(js.begin(),js.end()));
}
int main(int argc,char** argv){
    try{
        auto root=fs::absolute(fs::path(argv[0])).parent_path();
        fs::path data=argc>1?fs::path(argv[1]):root/"data",out=argc>2?fs::path(argv[2]):root/"generated";
        require(fs::weakly_canonical(data)!=fs::weakly_canonical(out),"Separate data and output folders required");
        const std::string mode=argc>3?argv[3]:"all";
        require(mode=="all"||mode=="training"||mode=="maps"||mode=="mechs"||mode=="armory"||mode=="mission05"||mode=="fields"||mode=="city"||mode=="factory"||mode=="ridge"||mode=="plant"||mode=="camp","Expected all, training, maps, mechs, armory, mission05, fields, city, factory, ridge, plant or camp");
        auto field=[&](const char* k){return mode==k||mode=="fields"||mode=="all";}; // 전장 맵. out/Field에 상태별 배치와 메시 모음을 낸다
        std::cout<<"file,meshes,nodes,unique_triangles,placed_triangles\n";
        if(mode=="training"||mode=="all")camp::training(data/"training",out/"Training");
        if(mode=="armory"||mode=="all")armory::generate(data/"armory",out);
        if(mode=="maps"||mode=="all")maps::generate(data/"maps",out/"Maps");
        if(mode=="mechs"||mode=="all")camp::mechs(data/"mechs",out);
        if(mode=="mission05"||mode=="all")mission05::run(data,out/"Mission05");
        if(field("city"))city::run(data,out);
        if(field("factory"))factory::run(data,out);
        if(field("ridge"))ridge::run(data,out);
        if(field("plant"))plant::run(data,out);
        if(field("camp"))campfield::run(data,out);
        if(argc==1)update_viewer(out,root/"viewer");
        return 0;
    }catch(const std::exception& e){std::cerr<<"Build failed: "<<e.what()<<"\n";return 1;}
}

