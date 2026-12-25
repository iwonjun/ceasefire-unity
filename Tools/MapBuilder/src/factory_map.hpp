#pragma once
// 공장 지대 F-2 조립. Factory_v1/factory.py를 옮겼다. 충돌 배치표(data/maps/Factory.csv)를 읽어 메시와 배치를 만든다.
#include "factory_works.hpp"
#include "nature.hpp"

namespace factory {
using MM=vector<Mk>;
inline Mk wal(const string& n){return Mk(n,book(),"WALL");}
inline Mk atl(const string& n){return Mk(n,book(),"ATL");}
inline Mk gnd(const string& n){return Mk(n,book(),"GND");}
struct Item{string mesh;P3 p;double yaw;string tag;}; // tag는 묶음 이름. 상태마다 빼거나 바꿀 때 쓴다
struct Map{
    vector<Row> table;vector<Group> gs;std::map<string,Mk> meshes;vector<Item> items;
    explicit Map(const fs::path& csv):table(rows(csv)),gs(groups(table)){buildings();works();edge();bases();props();cables();ground();weeds();}
    const Group& by(const string& n)const{for(auto& g:gs)if(g.name==n)return g;throw std::runtime_error("No group "+n);}
    void put(const Mk& m,P3 p={},double yaw=0,const string& tag=""){if(m.empty())return;meshes.try_emplace(m.name,m);items.push_back({m.name,p,yaw,tag});}
    void put(const MM& ms,P3 p={},double yaw=0,const string& tag=""){for(auto& m:ms)put(m,p,yaw,tag);}
    void buildings(){ // 건물마다 종류. 정면은 원래 문이 있던 쪽
        static const char* K[]={"Mill","Maint","Maint","Mill","Office","Saw","Saw","Office","Storage","Power","Power","Storage"};std::map<string,Mk> dec;
        for(int i=1;i<=12;i++){string id=(i<10?"B0":"B")+std::to_string(i),kind=K[i-1];auto& g=by(id+"_Warehouse");const Row* q=nullptr;auto vol=[](const Row& r){return r.s.x*r.s.y*r.s.z;};for(auto& p:g.parts)if(!q||vol(p)>vol(*q))q=&p;
            double x=q->p.x,z=q->p.z;Bld b{x,z,q->s.y,q->s.x,q->s.z};int front=z<0?0:180;string key=string(z<0?"N":"S")+(x<0?"W":"E");auto& d=dec.try_emplace(key,atl("FAC_Signs_"+key)).first->second;Mk m=wal("FAC_"+id+"_"+kind);Rng r(i);
            (kind=="Mill"?mill:kind=="Maint"?maint:kind=="Saw"?saw:kind=="Office"?office:kind=="Power"?power:storage)(m,d,b,front,i-1,r);put(m,{x,0,z},0,g.name);}
        for(auto& [k,d]:dec)put(d,{},0,"Signs");
    }
    void works(){put(hall(),{0,0,-110},0,"Hall_A");MM f=furnace();put(f,{-22,0,-126},0,"Furnace_W");put(f,{22,0,-126},0,"Furnace_E");put(ladle(),{0,0,-133.5},0,"Hall_A");put(crane(),{},0,"Crane_B");put(dock(),{0,0,110},0,"Dock_C");put(pipes(),{0,0,110},0,"Pipes_C");}
    void edge(){
        Mk a=tank(0),b=tank(1),l=tanklink(),k=stack();for(int s:{-1,1}){string g=s<0?"Tanks_W":"Tanks_E";put(a,{s*120.,0,-160},0,g);put(b,{s*104.,0,-160},0,g);put(l,{s*112.,0,-160},0,g);put(k,{s*112.,0,160},0,g);}
        MM w,e;for(int j=0;j<3;j++){w.push_back(bwall(string("FAC_Wall_")+"ABC"[j],41.84,j));e.push_back(bwall(string("FAC_WallE_")+"ABC"[j],45.25,j));}
        for(int i=0;i<12;i++){double x=-251.04+41.84*(i+.5);put(w[i*2%3],{x,0,-181},0,"G_Boundary");put(w[(i*2+1)%3],{x,0,181},180,"G_Boundary");}
        for(int i=0;i<8;i++){double z=-181+45.25*(i+.5);put(e[(i+1)%3],{-251,0,z},90,"G_Boundary");put(e[(i+2)%3],{251,0,z},270,"G_Boundary");}
        Mk ap=atl("FAC_Apron");ap.floor(-560,-460,560,-187,-.5,"asphD");ap.floor(-560,187,560,460,-.5,"asphD");ap.floor(-560,-187,-257,187,-.5,"asphD");ap.floor(257,-187,560,187,-.5,"asphD");put(ap,{},0,"Far");
        Mk F[5]={far(0),far(1),far(2),far(3),far(4)};struct T{int k;double x,z,yaw;};
        for(auto& t:{T{0,-40,-262,0},T{2,74,-246,0},T{1,-190,-232,0},T{3,175,-240,0},T{4,262,-250,0},T{1,30,236,0},T{3,-110,238,0},T{4,140,236,180},T{2,225,250,0},T{0,-230,262,180},T{1,-300,-60,90},T{3,-296,70,90},T{2,-306,170,0},T{4,-290,-165,90},T{1,300,60,90},T{3,296,-70,90},T{2,306,-170,0},T{4,292,165,270}})put(F[t.k],{t.x,0,t.z},t.yaw,"Far");
    }
    void bases(){
        MM b=base();Mk pad=gnd("FAC_BasePad"),p=atl("FAC_BasePaint");pad.floor(-32,-62,32,62,.6,"floorp");P3 U{0,0,-1},W{-1,0,0};
        for(double z:{-37,0,37}){p.floor(-32,z-9.3,8,z-8.7,.66,"paintY");p.floor(-32,z+8.7,8,z+9.3,.66,"paintY");p.floor(7.4,z-8.7,8,z+8.7,.66,"paintY");Axes A{{7,.66,z+2.6},U,W};p.poly({{7,.66,z-2.6},{7,.66,z+2.6},{2,.66,z+2.6},{2,.66,z-2.6}},"arrow",{0,1,0},&A);}
        for(double z:{-62,61})p.floor(-6,z,32,z+1,.66,"stripe");for(auto q:{Mk::Q{-62,-36},Mk::Q{-16,16},Mk::Q{36,62}}){Axes A{{31,.66,q.y},U,W};p.poly({{31,.66,q.y},{32,.66,q.y},{32,.66,q.x},{31,.66,q.x}},"stripe",{0,1,0},&A,1024,1025);}
        b.push_back(pad);b.push_back(p);for(int s:{-1,1})put(b,{s*212.,0,0},s<0?0:180,s<0?"Base_Blue":"Base_Red");
    }
    void props(){
        std::map<string,int> C={{"Blue",0},{"Red",1},{"Green",2},{"Orange",3},{"Rust",1}};MM cs,bs={barrier(0),barrier(1)};for(int k=0;k<4;k++)cs.push_back(container(k));int n=0;
        for(auto& g:gs){auto u=g.name.rfind('_');string kind=g.name.substr(u+1);
            if(kind=="Container"){int j=0;for(auto& p:g.parts)if(p.s.y==12)put(cs[(C[p.mat]+(j++?2:0))%4],{p.p.x,p.p.y-6,p.p.z},p.yaw,g.name);}
            if(kind=="Barrier"){auto& p=g.parts[0];put(bs[n++%2],{p.p.x,0,p.p.z},p.yaw,g.name);}}
    }
    // 처진 전선. 고른 점마다 작업등을 단다
    static void cable(Mk& m,Mk* n,P3 a,P3 b,double sag,std::initializer_list<int> lamps={}){
        P3 P[9];for(int i=0;i<9;i++){double t=i/8.;P[i]=a+(b-a)*t-P3{0,4*sag*t*(1-t),0};}for(int i=0;i<8;i++)m.beam(P[i],P[i+1],.12,"black");
        for(int i:lamps){P3 c=P[i]-P3{0,1.1,0};m.beam(P[i],c,.1,"black");m.cyl(c-P3{0,.3,0},1.,.8,"dark",10,{.r2=.3,.caps=""});if(n)n->cyl(c-P3{0,.62,0},.7,.1,"warm",10,{.caps="-"});}
    }
    void cables(){Mk m=atl("FAC_Cables"),n=atl("FAC_Cables_Neon");for(int s:{-1,1}){for(double z:{-52,-36,34,52})cable(m,&n,{s*119.6,20.4,z},{s*95.,17.6,z+1.5},.9,{4});for(double x:{-160,-130})cable(m,&n,{s*-x,20,-25},{s*-x,20,25},1.6,{2,6});}put(m,{},0,"Street");put(n,{},0,"Street");} // 건물 사이 전선과 작업등(높이 15 위)
    // 벽 밑과 건물 둘레의 잡초
    void weeds(){Mk c=atl("FAC_Weeds_Cut");Rng r(61);auto put_=[&](double x,double z,double k){nature::tuft(c,{x,-.05,z},r.uniform(.6,1.7)*k,r.uniform(.35,.8),4,r.random()<.5?0x7D7A4E:0x687044,(uint32_t)r.below(1<<28));};
        for(int i=0;i<620;i++){double q=std::pow(r.random(),2)*5.5;if(nature::noise3({i*.31,0,2},5)<.4)continue;if(r.random()<.56)put_(r.uniform(-248,248),(r.random()<.5?-1:1)*(180.2-q),1);else put_((r.random()<.5?-1:1)*(250.2-q),r.uniform(-178,178),1);}
        for(int i=1;i<=12;i++){string id=(i<10?"B0":"B")+std::to_string(i);auto& g=by(id+"_Warehouse");const Row* b=nullptr;auto vol=[](const Row& q){return q.s.x*q.s.y*q.s.z;};for(auto& p:g.parts)if(!b||vol(p)>vol(*b))b=&p;for(int k=0;k<46;k++){double q=std::pow(r.random(),2)*2.2+.5,hx=b->s.x/2,hz=b->s.z/2;if(r.random()<hx/(hx+hz))put_(b->p.x+r.uniform(-hx,hx),b->p.z+(r.random()<.5?-1:1)*(hz+q),.7);else put_(b->p.x+(r.random()<.5?-1:1)*(hx+q),b->p.z+r.uniform(-hz,hz),.7);}}
        put(c,{},0,"G_Ground");}
    void ground(){
        Mk t=gnd("FAC_Floor");t.floor(-65,-47.5,65,47.5,0,"Slab 73746C w",0,0);for(int i=0;i<4;i++)for(int j=0;j<4;j++)put(t,{-195+130.*i,0,-142.5+95*j},180*((i+j)%2),"G_Ground");
        Mk f=gnd("FAC_FloorZones"),L=atl("FAC_Lines"),n=atl("FAC_Channel_Neon");
        auto fl=[](Mk& m,double x0,double z0,double x1,double z1,double y,const string& c){m.floor(std::min(x0,x1),std::min(z0,z1),std::max(x0,x1),std::max(z0,z1),y,c);};
        for(int s:{-1,1})fl(f,s*180,-13.6,s*48,13.6,.03,"asphalt");f.floor(-39,-139,39,-80,.03,"pave");for(int s:{-1,1}){fl(f,s*96,-178,s*134,-150,.03,"ballast");f.floor(s*112-9,150,s*112+9,178,.03,"ballast");} // 가운데 찻길, 홀 바닥, 탱크와 굴뚝 자리
        for(auto& p:by("G_Lines").parts)if(p.p.z>-100||std::abs(p.p.x)>41)L.floor(p.p.x-p.s.x/2,p.p.z-p.s.z/2,p.p.x+p.s.x/2,p.p.z+p.s.z/2,.07,p.mat=="LineY"?"paintY":"paint");
        for(double z:{-113.4,-106.6})for(auto q:{Mk::Q{-196,-41.4},Mk::Q{-38.6,38.6},Mk::Q{41.4,196}}){L.floor(q.x,z-.55,q.y,z+.55,.05,"dark");L.floor(q.x,z-.22,q.y,z+.22,.08,"steel");} // 바닥에 묻힌 철길(걸리지 않게 평평하다)
        for(int s:{-1,1})for(int k=0;k<14;k++){double x=s*(48+11*k);L.floor(x-.7,-112.8,x+.7,-111.2,.05,"concD");L.floor(x-.7,-108.8,x+.7,-107.2,.05,"concD");}
        for(int s:{-1,1}){double x=s*22;n.floor(x-.7,-114.6,x+.7,-101.4,.05,"molten");fl(n,x+s*.7,-102.8,s*7,-101.4,.05,"molten"); // 쇳물 홈: 출탕구 -> 가운데 웅덩이. 격자 덮개 밑으로 빛난다
            L.floor(x-1.2,-114.6,x-.7,-100.9,.09,"frame");L.floor(x+.7,-114.6,x+1.2,-100.9,.09,"frame");fl(L,s*7,-101.4,x,-100.9,.09,"frame");fl(L,s*7,-103.3,x-s*1.2,-102.8,.09,"frame");
            for(int k=0;k<11;k++){double z=-114+1.15*k,q=s*(8+1.2*k);L.floor(x-.7,z,x+.7,z+.42,.1,"dark");L.floor(q-.21,-102.8,q+.21,-101.4,.1,"dark");}}
        L.cyl({0,.04,-102.1},7.4,.06,"frame",32,{.caps="+"});L.cyl({0,.06,-102.1},6.9,.06,"slag",32,{.caps="+"});{Pts p;for(int k=0;k<32;k++){double a=2*PI*k/32;p.push_back({6.6*std::cos(a),.11,-102.1-6.6*std::sin(a)});}disc(L,p,"crust",128,96,94,{0,1,0});} // 웅덩이: 식은 껍질
        L.floor(-39,-81.6,39,-80.4,.07,"stripe");for(int s:{-1,1}){double x=s*40.6;Axes A{{x-.6,.07,-96},{0,0,-1},{-1,0,0}};L.poly({{x-.6,.07,-96},{x+.6,.07,-96},{x+.6,.07,-124},{x-.6,.07,-124}},"stripe",{0,1,0},&A,1024,1025.2);}
        struct T{double x,z,yaw;};for(auto& q:{T{-22,-26,90},T{22,26,90},T{-44,30,0},T{44,-30,0},T{22,-30,90},T{-22,32,90}})AT(L,{q.x,0,q.z},q.yaw){L.floor(-6.4,-14.4,6.4,-14,.07,"paint");L.floor(-6.4,14,6.4,14.4,.07,"paint");L.floor(-6.4,-14,-6,14,.07,"paint");L.floor(6,-14,6.4,14,.07,"paint");} // 적재 구획
        for(int s:{-1,1}){double x=s*52;for(double z:{-46,46}){L.floor(x-2.4,z-2.4,x+2.4,z-1.7,.07,"caution");L.floor(x-2.4,z+1.7,x+2.4,z+2.4,.07,"caution");L.floor(x-2.4,z-1.7,x-1.7,z+1.7,.07,"caution");L.floor(x+1.7,z-1.7,x+2.4,z+1.7,.07,"caution");}L.floor(x-.2,-43,x+.2,43,.06,"paintY");} // 크레인 다리 둘레와 레일 밑 선
        auto drain=[&](double x0,double z0,double x1,double z1){double a=std::min(x0,x1),b=std::max(x0,x1);L.floor(a,z0,b,z1,.05,"frame");L.floor(a+.15,z0+.15,b-.15,z1-.15,.06,"grating");}; // 배수로
        for(int s:{-1,1}){drain(s*170,-21.6,s*120,-20.4);drain(s*170,20.4,s*120,21.6);drain(s*95,-26.6,s*55,-25.4);drain(s*95,25.4,s*55,26.6);}
        for(auto q:{Mk::Q{-108,-40},Mk::Q{108,40},Mk::Q{-108,64},Mk::Q{108,-64},Mk::Q{-60,88},Mk::Q{60,88},Mk::Q{-205,-100},Mk::Q{205,100},Mk::Q{-90,-95},Mk::Q{90,-95},Mk::Q{0,44},Mk::Q{0,-56}}){L.cyl({q.x,.05,q.y},1.7,.06,"frame",18,{.caps="+"});L.cyl({q.x,.07,q.y},1.45,.06,"tread",18,{.caps="+"});}
        put(f,{},0,"G_Ground");put(L,{},0,"G_Lines");put(n,{},0,"G_Lines");
    }
};
} // namespace factory
