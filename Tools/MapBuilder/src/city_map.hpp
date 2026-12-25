#pragma once
// 시가지 C-7 조립. City_v1/city.py를 옮겼다. 충돌 배치표(data/maps/City.csv)를 읽어 메시와 배치를 만든다.
#include "city_props.hpp"

namespace city {
inline string swapName(string s,const string& a,const string& b){auto i=s.find(a);return i==string::npos?s:s.replace(i,a.size(),b);}
inline void ring(Mk& m,double r0,double r1,double y,const string& t,int seg=40,double a0=0,double arc=360){
    Axes A{{0,0,0},{1,0,0},{0,0,-1}};for(int k=0;k<seg;k++){double a=rad(a0+arc*k/seg),b=rad(a0+arc*(k+1)/seg);m.poly({{r0*std::cos(a),y,-r0*std::sin(a)},{r1*std::cos(a),y,-r1*std::sin(a)},{r1*std::cos(b),y,-r1*std::sin(b)},{r0*std::cos(b),y,-r0*std::sin(b)}},t,{0,1,0},&A,1024,1024);}
}
inline string sector(double x,double z){return string(x<0?"W":"E")+(z<-110?"N":z<0?"A":z<115?"B":"S");}
inline bool numbered(const string& g,char c,int n){if(g[0]!=c||(int)g.size()<n+2)return false;for(int i=1;i<=n;i++)if(!isdigit((unsigned char)g[i]))return false;return g[n+1]=='_';}

// 배치 하나: 묶음 이름을 tag로 남겨 상태마다 빼거나 바꾼다
struct Item{Mk* m;P3 p;double yaw;string tag;};
struct Map{
    vector<Row> table;vector<Group> gs;std::map<string,Mk> meshes;vector<Item> items;std::map<string,MM> shared;Mk* lines=nullptr;
    struct Bld{string tag,kind;int i;P3 c;vector<Row> parts;}; vector<Bld> blds;
    explicit Map(const fs::path& csv):table(rows(csv)),gs(groups(table)){buildings();ground();highway();plaza();site();props();edge();street();}
    const Group& by(const string& n)const{for(auto& g:gs)if(g.name==n)return g;throw std::runtime_error("No group "+n);}
    Mk& mesh(Mk m){string n=m.name;return meshes.try_emplace(n,std::move(m)).first->second;}
    void put(const Mk& m,P3 p={},double yaw=0,const string& tag=""){if(m.empty())return;items.push_back({&mesh(m),p,yaw,tag});}
    void put(const MM& ms,P3 p={},double yaw=0,const string& tag=""){for(auto& m:ms)put(m,p,yaw,tag);}
    const MM& lib(const string& k,const std::function<MM()>& f){auto i=shared.find(k);if(i==shared.end())i=shared.emplace(k,f()).first;return i->second;}
    void buildings(){
        std::map<string,Mk> dec;std::map<string,int> num;
        for(auto& g:gs){if(!numbered(g.name,'B',2))continue;int i=std::stoi(g.name.substr(1,2));string kind=g.name.substr(4);vector<Row> S;for(auto& p:g.parts)if(p.solid||p.shape=="C"||(p.mat=="Frame"&&p.s.x<1&&p.s.y>1))S.push_back(p);
            auto& b=S[shellAt(S)];Mk m("CTY_"+g.name,book(),"WALL");Rng r(i);string k=sector(b.p.x,b.p.z);auto& d=dec.try_emplace(k,"CTY_Signs_"+k,book(),"ATL").first->second;int n=++num[kind];
            if(i==47)cityhall(m,d,S,r);else if(kind=="Tower")tower(m,d,S,i,r,b.p.z>-150?-1:180);else if(kind=="Office")office(m,d,S,n,r);else if(kind=="Apartment")apartment(m,d,S,n,r);else if(kind=="Shop")shop(m,d,S,n,r);else warehouse(m,d,S,n,r);
            put(m,{b.p.x,0,b.p.z},0,g.name);blds.push_back({g.name,kind,i,{b.p.x,0,b.p.z},S});}
        for(auto& [k,m]:dec)put(m,{},0,"Signs");
    }
    void ground(){
        Mk road=gnd("CTY_Road");road.floor(-64,-57.5,64,57.5,0,"asphalt",0,0);for(int i=0;i<5;i++)for(int j=0;j<4;j++)put(road,{-256+128.*i,0,-172.5+115*j},(i+j)%2?0:180,"G_Ground");
        lines=&mesh(atl("CTY_Lines"));Mk& L=*lines;for(auto& p:by("G_Lines").parts)L.floor(p.p.x-p.s.x/2,p.p.z-p.s.z/2,p.p.x+p.s.x/2,p.p.z+p.s.z/2,.1,p.mat=="LineY"?"paintY":"paint");
        auto arrow=[&](double x,double z,double yaw){AT(L,{x,.1,z},yaw){L.floor(-.35,-1,.35,5,0,"paint");L.poly({{-1.3,0,-1},{1.3,0,-1},{0,0,-4}},"paint");}};
        for(int sg:{-1,1}){for(double z:{-17.,-5.5})arrow(sg*88,z,90);for(double z:{17.,5.5})arrow(sg*88+4,z,270);
            double z0=-22.5,z1=-.9;L.floor(sg*98-.7,sg<0?z0:1.2,sg*98+.7,sg<0?z1:22.5,.1,"paint");L.floor(sg*136-.7,sg<0?1.2:z0,sg*136+.7,sg<0?22.5:z1,.1,"paint");
            for(int k=0;k<8;k++){double x=sg*(147+11*k);L.floor(x-.2,-23.4,x+.2,-17,.1,"paint");L.floor(x-.2,17,x+.2,23.4,.1,"paint");}}
        for(auto q:{std::array<double,2>{-70,7},{52,-8},{-160,5},{165,-6},{-117,-70},{117,60},{-117,45},{117,-90},{-60,114},{70,112},{0,-100},{3,96},{-30,-128},{110,-132}})L.cyl({q[0],.06,q[1]},1.5,.08,"tread",14,{.caps="+"});
        Mk curb=atl("CTY_Curbs");std::map<string,Mk> G;auto& W=by("G_Walks").parts;
        auto inside=[&](double x,double z,size_t skip){for(size_t k=0;k<W.size();k++)if(k!=skip&&std::abs(x-W[k].p.x)<W[k].s.x/2+.01&&std::abs(z-W[k].p.z)<W[k].s.z/2+.01)return true;return false;};
        for(size_t k=0;k<W.size();k++){P3 c=W[k].p,z=W[k].s;double x0=c.x-z.x/2,x1=c.x+z.x/2,z0=c.z-z.z/2,z1=c.z+z.z/2,e=.9;bool pl=z.x==90,hall=z.x==108,south=c.z>130;string key=pl?"Plaza":hall?"Hall":sector(c.x,c.z);
            Mk& m=G.try_emplace(key,"CTY_Walk_"+key,book(),"GND").first->second;
            if(pl){m.floor(x0+e,z0+e,x1-e,z1-e,.5,"slab");m.floor(-38,-38,38,38,.53,"plaza");ring(m,12.5,16,.56,"slab",36);ring(m,16,23.4,.55,"walk",36);m.floor(-38,-2,-23,2,.57,"slab");m.floor(23,-2,38,2,.57,"slab");m.floor(-2,-38,2,-23,.57,"slab");m.floor(-2,23,2,38,.57,"slab");}
            else m.floor(x0+e,z0+e,x1-e,z1-e,.5,hall?"plaza":south?"slab":"walk");
            struct S{double ax,az,bx,bz,nx,nz;};
            for(auto& s:{S{x0,z1,x1,z1,0,1},S{x1,z0,x0,z0,0,-1},S{x1,z1,x1,z0,1,0},S{x0,z0,x0,z1,-1,0}}){ // 연석과 도랑. 다른 보도와 붙은 쪽은 생략
                double L_=std::hypot(s.bx-s.ax,s.bz-s.az),tx=(s.bx-s.ax)/L_,tz=(s.bz-s.az)/L_;int cnt=std::max(1,R0(L_/6));P3 n{s.nx,0,s.nz};
                for(int q=0;q<cnt;q++){double u0=L_*q/cnt,u1=L_*(q+1)/cnt,u=(u0+u1)/2,j=.06;auto pt=[&](double u,double o,double y){return P3{s.ax+tx*u+s.nx*o,y,s.az+tz*u+s.nz*o};};
                    if(inside(s.ax+tx*u+s.nx*.5,s.az+tz*u+s.nz*.5,k)){m.poly({pt(u0,-e,.5),pt(u1,-e,.5),pt(u1,0,.5),pt(u0,0,.5)},"walk",{0,1,0});continue;}
                    curb.poly({pt(u0+j,-e,.5),pt(u1-j,-e,.5),pt(u1-j,-.12,.5),pt(u0+j,-.12,.5)},"curb",{0,1,0});curb.poly({pt(u0+j,-.12,.5),pt(u1-j,-.12,.5),pt(u1-j,0,.38),pt(u0+j,0,.38)},"curb",P3{s.nx,1,s.nz}*(1/std::sqrt(2.)));
                    curb.poly({pt(u0,0,0),pt(u1,0,0),pt(u1,0,.38),pt(u0,0,.38)},"stoneD",n);curb.poly({pt(u0-j,-e,.47),pt(u0+j,-e,.47),pt(u0+j,-.05,.47),pt(u0-j,-.05,.47)},"dark",{0,1,0});curb.poly({pt(u0,0,.05),pt(u0,1.3,.05),pt(u1,1.3,.05),pt(u1,0,.05)},"asphD",{0,1,0});
                    if(q%6==3){curb.poly({pt(u0+1,.15,.08),pt(u0+1,1.15,.08),pt(u0+4,1.15,.08),pt(u0+4,.15,.08)},"dark",{0,1,0});for(int v=0;v<5;v++)curb.poly({pt(u0+1.3+v*.6,.2,.1),pt(u0+1.3+v*.6,1.1,.1),pt(u0+1.6+v*.6,1.1,.1),pt(u0+1.6+v*.6,.2,.1)},"frameL",{0,1,0});}}}
        }
        for(auto& [k,m]:G)put(m,{},0,"G_Walks");put(curb,{},0,"G_Walks");
    }
    void highway(){
        Mk road=gnd("CTY_DeckRoad");road.floor(-40,-15.8,40,15.8,0,"asphalt",0,0);Mk& L=*lines;vector<double> pr={-20,20};
        MM a=deck("CTY_Deck_A",{{0,80,-16.4},{0,80,16.4}},pr),b=deck("CTY_Deck_B",{{0,80,-16.4},{-3,74,16.4}},pr),c=deck("CTY_Deck_C",{{0,80,-16.4},{0,56,16.4}},pr),d;for(auto& m:b)d.push_back(m.mirrored(swapName(m.name,"_B","_D")));
        const MM* o[]={&a,&b,&c,&d,&a};for(int k=0;k<5;k++){double x=-160+80*k;string t="H"+std::to_string(k)+"_Deck";put(*o[k],{x,0,-135},0,t);put(road,{x,26.05,-135},0,t);}
        for(int x=-200;x<201;x+=80)L.floor(x-.3,-150.8,x+.3,-119.2,26.12,"dark");for(int x=-192;x<200;x+=16)L.floor(x-4,-135.25,x+4,-134.75,26.13,"paint");for(double z:{-149.6,-120.4})L.floor(-200,z-.2,200,z+.2,26.12,z<-130?"paintY":"paint");
        Mk rp=ramp();put(rp,{-235,0,-135},0,"H_RampW");put(rp,{235,0,-135},180,"H_RampE");MM on=onramp();put(on,{-67,0,-110},0,"H_OnRampW");for(auto& m:on)put(m.mirrored(swapName(m.name,"OnRamp","OnRampE")),{67,0,-110},0,"H_OnRampE");
        Mk top=gnd("CTY_RampRoad"),L2=atl("CTY_RampLines");auto fwd=[](Pts p,bool rev){if(rev)std::reverse(p.begin(),p.end());return p;};
        auto slope=[&](Mk& m,double x0,double x1,double h,double z0,double z1,const string& t,double y){m.poly(fwd({{x0,y,z1},{x1,h+y,z1},{x1,h+y,z0},{x0,y,z0}},x1<=x0),t);};
        for(int sg:{-1,1}){slope(top,sg*270,sg*200,26,-152,-118,"asphalt",.02);slope(top,sg*104,sg*44,26,-118,-102,"asphalt",.02);top.floor(std::min(sg*44,sg*30),-118,std::max(sg*44,sg*30),-102,26.02,"slab");
            for(int k=0;k<6;k++){double a=262-11*k,b=257-11*k;auto f=[](double x){return 26*(270-x)/70+.08;};L2.poly(fwd({{sg*a,f(a),-134.75},{sg*b,f(b),-134.75},{sg*b,f(b),-135.25},{sg*a,f(a),-135.25}},sg>0),"paint");}
            for(double z:{-116.8,-103.2}){double a=103.5,b=44.5;auto f=[](double x){return 26*(104-x)/60+.08;};L2.poly(fwd({{sg*a,f(a),z+.2},{sg*b,f(b),z+.2},{sg*b,f(b),z-.2},{sg*a,f(a),z-.2}},sg>0),"paintY");}
            L2.floor(sg*44.5-.5,-118,sg*44.5+.5,-102,26.1,"hazard");}
        L2.poly({{22,14.03,181},{56,.03,181},{56,.03,171},{22,14.03,171}},"tread");for(double z:{171.6,180.4})L2.poly({{22,14.06,z+.4},{56,.06,z+.4},{56,.06,z-.4},{22,14.06,z-.4}},"caution");
        put(top,{},0,"H_Ramp");put(L2,{},0,"H_Ramp");Mk g=gantry();put(g,{-150,26,-135},0,"H_SignW");put(g,{150,26,-135},180,"H_SignE");
    }
    void plaza(){
        put(monument(),{},0,"S_Monument");MM pl=planter();Mk ki=kiosk();
        for(auto& g:gs){if(g.name.rfind("S_Planter",0)==0)put(pl,{g.c.x,0,g.c.z},90*(int(g.c.x>0)+2*int(g.c.z>0)),g.name);if(g.name.rfind("S_Kiosk",0)==0)put(ki,{g.c.x,0,g.c.z},g.c.x<0?0:180,g.name);}
    }
    void site(){Mk d=gnd("CTY_SiteGround");d.floor(-52,128,52,200,.2,"dirtg");d.floor(-22,161,22,191,.24,"slab");put(d,{},0,"C_Ground");put(siteframe(),{0,0,176},0,"C_Frame");put(scaffold(),{0,0,160},0,"C_Scaffold");put(crane(),{-30,0,196},0,"C_Crane");}
    void props(){
        std::map<string,int> n;MM bs=base();Mk pad=gnd("CTY_BasePad"),bp=atl("CTY_BasePaint");pad.floor(-32,-62,32,62,.6,"slab");
        for(double z:{-37.,0.,37.}){bp.floor(-31,z-9,8,z-8.4,.65,"paintY");bp.floor(-31,z+8.4,8,z+9,.65,"paintY");bp.floor(7.4,z-8.4,8,z+8.4,.65,"paintY");for(int k=0;k<4;k++)bp.floor(12+5*k,z-.3,15+5*k,z+.3,.65,"paint");
            Axes A{{6.4,.66,z+3},{0,0,-1},{-1,0,0}};bp.poly({{6.4,.66,z-3},{6.4,.66,z+3},{3,.66,z+3},{3,.66,z-3}},"c7",{0,1,0},&A);}
        for(double z:{-62.,60.4})bp.floor(-6,z,32,z+1.6,.65,"hazard");for(auto q:{std::array<double,2>{-60,-36},{-16,16},{36,60}})bp.floor(30.4,q[0],32,q[1],.65,"hazard");
        for(int sg:{-1,1}){string t=sg<0?"Base_Blue":"Base_Red";double y=sg<0?0:180;put(bs,{sg*262.,0,0},y,t);put(pad,{sg*262.,0,0},y,t);put(bp,{sg*262.,0,0},y,t);}
        for(auto& g:gs){if(!numbered(g.name,'P',3))continue;string kind=g.name.substr(5);auto& L=g.parts;bool any=false;for(auto& p:L)any|=p.solid;const Row* q=nullptr;for(auto& p:L)if((p.solid||!any)&&(!q||vol(p)>vol(*q)))q=&p;
            double yaw=q->yaw,x=q->p.x,z=q->p.z;int k=n[kind]++;string t=std::to_string(k%2);
            if(kind=="Car")put(lib("car"+std::to_string(k%3),[&]{return MM{k%3==0?jeep():k%3==1?apc():trailer()};}),{x,q->p.y-2.3,z},yaw,g.name);
            else if(kind=="Bus")put(lib("bus"+t,[&]{return MM{bus(k%2)};}),{x,q->p.y-5,z},yaw,g.name);
            else if(kind=="Barrier")put(lib("bar"+t,[&]{return MM{barrier(k%2)};}),{x,q->p.y-1.7,z},yaw,g.name);
            else if(kind=="Container"){int j=0;for(auto& p:L)if(p.s.y==12){int c=(k+j++)%2;put(lib("cont"+std::to_string(c),[&]{return MM{container(c)};}),{p.p.x,p.p.y-6,p.p.z},p.yaw,g.name);}}
            else if(kind=="Tree"){int c=g.s.y<14?2:k%2;put(lib("tree"+std::to_string(c),[&]{return tree(c);}),{x,0,z},yaw+90*k,g.name);}
            else if(kind=="Lamp"||kind=="Signal"){const Row* c=nullptr;for(auto& p:L)if(p.shape=="C"){c=&p;break;}put(lib(kind,[&]{return kind=="Lamp"?lamp():signal();}),{c->p.x,0,c->p.z},c->yaw+(kind=="Signal"?90:0),g.name);}
            else throw std::runtime_error("Unknown prop "+kind);}
    }
    void edge(){
        Mk a=bwall("CTY_Wall_N",43,40),b=bwall("CTY_Wall_S",43,30),c=bwall("CTY_Wall_E",42.2,40);for(int k=0;k<14;k++){double x=-301+43*(k+.5);put(a,{x,0,-211},0,"G_Boundary");put(b,{x,0,211},180,"G_Boundary");}for(int k=0;k<10;k++){double z=-211+42.2*(k+.5);put(c,{-301,0,z},90,"G_Boundary");put(c,{301,0,z},270,"G_Boundary");}
        Mk ap=atl("CTY_Apron");ap.floor(-560,-460,560,-217,-.5,"asphD");ap.floor(-560,217,560,460,-.5,"asphD");ap.floor(-560,-217,-307,217,-.5,"asphD");ap.floor(307,-217,560,217,-.5,"asphD");put(ap,{},0,"Far");
        Mk far[4]={skyline(0),skyline(1),skyline(2),skyline(3)};Rng r(12);
        for(int k=0;k<11;k++){double x=-330+66*k,u=x+r.uniform(-8,8),v=262+r.uniform(0,40);put(far[(k*3+1)%4],{u,0,v},0,"Far");u=x+r.uniform(-8,8);v=-268-r.uniform(0,40);put(far[(k*2+k%3)%4],{u,0,v},180,"Far");}
        for(int k=0;k<6;k++){double z=-170+68*k,u=-352-r.uniform(0,30),v=z+r.uniform(-6,6);put(far[(k+2)%4],{u,0,v},90,"Far");u=352+r.uniform(0,30);v=z+r.uniform(-6,6);put(far[k*3%4],{u,0,v},90,"Far");}
    }
    static void cable(Mk& m,Mk* n,P3 a,P3 b,double sag,double t=.12){P3 pts[9];for(int i=0;i<9;i++){double k=i/8.;pts[i]=a+(b-a)*k-P3{0,4*sag*k*(1-k),0};}for(int i=0;i<8;i++)m.beam(pts[i],pts[i+1],t,"black");if(n)for(int i=1;i<8;i++)n->box(pts[i]-P3{0,.35,0},{.45,.5,.45},"warm");}
    void street(){
        Mk m=atl("CTY_Cables"),n=atl("CTY_Cables_Neon");Rng r(4);
        for(int sg:{-1,1}){for(auto q:{std::array<double,2>{-84,34},{-70,30},{62,22},{84,30}})cable(m,nullptr,{sg*130.,q[1],q[0]},{sg*104.,q[1]-2,q[0]+r.uniform(-4,4)},2.2);for(auto q:{std::array<double,2>{-34,18.6},{-44,18.4}})cable(m,&n,{sg*133.,q[1],q[0]},{sg*101.,q[1]-1,q[0]},1.6);}
        put(m,{},0,"Street");put(n,{},0,"Street");put(*lines,{},0,"G_Lines");
    }
};
} // namespace city
