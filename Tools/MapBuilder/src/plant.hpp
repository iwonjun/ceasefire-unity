#pragma once
// 냉각탑 단지 P-6. 한 도서관에서 두 임무의 상태를 만든다.
//   Plant_M09 냉각탑: 안개 낀 새벽, 가운데 탑 안의 일대일 대결
//   Plant_M12 정전: 눈 오는 밤, 남쪽으로 넓힌 마당에서 R-7과 결전. 전등은 grid 순서로 꺼진다
// 충돌체는 data/maps/Plant.csv의 줄을 그대로 쓴다. 경사로에 파묻힌 펌프 두 개(±60, 4, -48)만 뺐다.
#include "plant_parts.hpp"

namespace plant {
struct At{double x,z,yaw;};
struct Zone{double x0,z0,x1,z1;int t;};
// 바닥을 겹치지 않는 네모로 나눈다. 뒤에 적은 구역이 앞의 것을 덮는다
inline Ms ground(const string& n,const vector<Zone>& zs){
    static const char* T[]={"PLT_Floor_T","PLT_Road_T","PLT_Gravel_T"};static const double S[]={32,24,10};vector<Mk> r;for(int i=0;i<3;i++)r.emplace_back(n+"_"+string(1,'A'+i),T[i],S[i]);
    vector<double> X,Z;for(auto& a:zs){X.insert(X.end(),{a.x0,a.x1});Z.insert(Z.end(),{a.z0,a.z1});}for(auto* v:{&X,&Z}){std::sort(v->begin(),v->end());v->erase(std::unique(v->begin(),v->end()),v->end());}
    size_t w=X.size()-1,h=Z.size()-1;vector<int> g(w*h,-1);for(size_t j=0;j<h;j++)for(size_t i=0;i<w;i++){double x=(X[i]+X[i+1])/2,z=(Z[j]+Z[j+1])/2;for(auto& a:zs)if(x>a.x0&&x<a.x1&&z>a.z0&&z<a.z1)g[j*w+i]=a.t;}
    for(size_t j=0;j<h;j++)for(size_t i=0;i<w;i++){int t=g[j*w+i];if(t<0)continue;size_t a=i,b=j;while(a+1<w&&g[j*w+a+1]==t)a++;for(;b+1<h;b++){bool ok=true;for(size_t k=i;k<=a;k++)ok=ok&&g[(b+1)*w+k]==t;if(!ok)break;}for(size_t y=j;y<=b;y++)for(size_t k=i;k<=a;k++)g[y*w+k]=-1;r[t].floor(X[i],Z[j],X[a+1],Z[b+1],0,"",X[i]+1024,2048-Z[b+1]);}
    return r;
}
inline vector<Zone> zones(bool south){
    vector<Zone> z={{-250,-180,250,180,0},{-241,-171,241,-158,2},{-241,158,241,171,2}};
    for(int s:{-1,1}){auto add=[&](double a,double b,double c,double d,int t){z.push_back(s<0?Zone{-c,b,-a,d,t}:Zone{a,b,c,d,t});};add(196,-158,241,-66,2);add(196,66,241,158,2);add(73,-134,136,-90,2);add(80,-19,180,19,1);add(174,-138,196,-62,1);add(174,62,196,138,1);add(70,138,196,158,1);add(20,-158,196,-138,1);}
    z.push_back({-20,-158,20,-138,1});z.push_back({-12,41,12,72,1});z.push_back({-62,72,62,148,2});z.push_back({-6,72,6,128,0});z.push_back({-62,115,62,129,0});
    if(south){z.push_back({-121,158,121,336,0});z.push_back({-115,171,-100,330,2});z.push_back({100,171,115,330,2});z.push_back({-18,214,18,336,1});z.push_back({-54,336,54,430,1});z.push_back({-62,148,-30,171,0});z.push_back({30,148,62,171,0});}
    return z;
}
inline Ms lines(bool south){
    Mk a=A(south?"PLT_LinesS":"PLT_Lines");auto R=[&](double x0,double z0,double x1,double z1,const char* t){a.floor(x0,z0,x1,z1,.05,t);};
    for(int s:{-1,1}){for(int i=0;i<6;i++){double x=s*(90+i*16.);R(x-4,-.35,x+4,.35,"paintY");}for(int e:{-1,1}){double x0=s*82.,x1=s*178.;R(std::min(x0,x1),e*17.8-.25,std::max(x0,x1),e*17.8+.25,"paint");}
        for(int i=0;i<4;i++)for(int e:{-1,1}){double z=e*(74+i*18.);R(s*185.-.3,z-4,s*185.+.3,z+4,"paintY");}for(int i=0;i<9;i++){double x=s*(34+i*17.);R(x-4,-148.3,x+4,-147.7,"paintY");}for(int i=0;i<7;i++){double x=s*(82+i*16.);R(x-4,147.7,x+4,148.3,"paintY");}
        // 방폭벽과 탑 문 앞의 주의 구역
        R(s*80.-3.4,-17,s*80.+3.4,-15.4,"stripe");R(s*80.-3.4,15.4,s*80.+3.4,17,"stripe");for(int k=0;k<5;k++)R(s*(43+k*2.4)-.45,-9,s*(43+k*2.4)+.45,9,"paint");}
    // 배관 도랑과 전선 도랑의 덮개
    for(int s:{-1,1})for(int e:{-1,1}){R(s<0?-114:42,e*33.-.8,s<0?-42:114,e*33.+.8,"grating");if(e>0)R(s*36.-1,75,s*36.+1,146,"cover");}for(double z:{98.,137.})for(int s:{-1,1})R(s<0?-60:8,z-1,s<0?-8:60,z+1,"cover");for(int s:{-1,1})R(s*66.-.8,-155,s*66.+.8,-119,"grating");
    for(int e:{-1,1})for(int k=0;k<5;k++)R(-9,e*(43+k*2.4)-.45,9,e*(43+k*2.4)+.45,"paint");for(int s:{-1,1}){R(s*11.4-.2,43,s*11.4+.2,71,"paint");R(s*6.4-.25,74,s*6.4+.25,114,"caution");}R(-6.6,73,6.6,74,"stripe");
    if(south){for(int s:{-1,1}){R(s*17-.4,216,s*17+.4,330,"caution");R(s*48-.3,196,s*48+.3,304,"paint");}R(-18,328,18,330.4,"stripe");for(int i=0;i<6;i++)R(-.4,222+i*18,.4,232+i*18,"paintY");R(-48,195.7,48,196.3,"paint");R(-48,303.7,48,304.3,"paint");R(-9,168,9,169,"stripe");
        for(int i=0;i<2;i++)a.poly({{-3+i*0.,.06,206},{3,.06,206},{0,.06,200}},"paintY",{0,1,0});}
    return{a};
}
// 담 밑과 자갈밭에 돋은 마른 풀
inline Mk weeds(){Mk c=A("PLT_Weeds_Cut");Rng r(88);auto put=[&](double x,double z,double k){nature::tuft(c,{x,-.05,z},r.uniform(.7,1.9)*k,r.uniform(.4,.9),4,r.random()<.5?0x8A8154:0x74784A,(uint32_t)(r.below(1<<28)));};
    for(int i=0;i<520;i++){double t=r.random();if(t<.6){int s=r.random()<.5?-1:1;double near=std::pow(r.random(),2)*7;if(r.random()<.55)put(r.uniform(-236,236),s*(170.4-near),1);else put(s*(240.4-near),r.uniform(-166,166),1);}else{int s=r.random()<.5?-1:1;double z=r.uniform(66,158)*(r.random()<.5?-1:1);put(s*r.uniform(197,239),z,.9);}}for(int i=0;i<70;i++)put(r.uniform(-60,60),(r.random()<.5?74:146)+r.uniform(-1,1),.8);return c;}
// 쌓인 눈. 바람을 등진 벽 밑은 깊고, 차가 다닌 자리와 탑 안은 바닥이 드러난다
inline Mk snowfield(const vector<At>& lee){Mk m=A("PLT_SnowField");using namespace nature;auto deep=[&](double x,double z){
        if(std::hypot(x,z)<37)return -.6;double d=.52*(fbm3({x/26,0,z/26},4,3)-.40)+.10*(fbm3({x/5,1,z/5},2,4)-.5);auto wall=[&](double q,double k,double w){if(q>-1)d+=k*std::exp(-std::max(0.,q)/w)*(.55+.9*noise3({x/9,2,z/9},6));};
        if(z>171){wall(115-std::abs(x),1.1,3.6);wall(330-z,std::abs(x)>27?1.:0,3.4);}else{wall(241-std::abs(x),1.,3.4);wall(171-std::abs(z),1.,3.4);}wall(std::abs(z-159)<10?1e9:0*x+std::hypot(std::max(0.,std::abs(x)-32),std::max(0.,std::abs(z-159)-9)),.55,2.6);
        for(auto& a:lee){double c=std::cos(rad(a.yaw)),s=std::sin(rad(a.yaw)),px=x-a.x-1.6,pz=z-a.z-1.6,u=px*s+pz*c,v=px*c-pz*s;d+=.85*std::exp(-(u*u/60+v*v/5.5));}
        auto rut=[&](double q){return std::exp(-q*q/1.6);};double lane=0;if(z>150&&z<440){double q=x-3*std::sin(z/34.);lane=std::max({lane,rut(q-3.1),rut(q+3.1),rut(q-13),rut(q-19.2)});}if(std::abs(x)>40&&z<60&&z>-60){lane=std::max({lane,rut(z-3.4),rut(z+3.4)});}{double q=std::hypot(x-4,z-250)-38;if(z>205&&z<300)lane=std::max({lane,rut(q-3),rut(q+3)});}return d*(1-.8*lane)-.34*lane-.02;};
    auto y=[&](double x,double z){if(std::hypot(x,z)<37)return -.5;double d=(deep(x,z)-.1)/.12;return std::min(.1+.12*(d>30?d:std::log1p(std::exp(d))),1.5);}; // 바닥 판을 뚫고 내려가면 그 자리에 등고선 같은 금이 생긴다. 얇게라도 늘 덮는다
    sheet(m,"Slab 8C8C86 w",-241,-171,241,171,2.6,y,[](double,double){return 1.;},5);sheet(m,"Slab 8C8C86 w",-115,171,115,330,1.7,y,[](double,double){return 1.;},5);sheet(m,"Asphalt 5C5F61 w",-50,330,50,415,2.4,y,[](double,double){return 1.;},5);return m;}
// 흩어 놓는 상자 더미. 충돌체와 같은 크기 6 x 5 x 6
inline Ms crates(){Mk a=A("PLT_Crates");a.box({-1.5,1.5,1.5},{2.9,3,2.9},"crate");a.box({1.55,1.35,1.5},{2.8,2.7,2.8},"crate");a.box({-1.5,1.4,-1.5},{2.8,2.8,2.8},"crate");a.box({-1.4,4,.2},{2.6,2.2,2.6},"crate");for(double z:{-2.2,-.6})for(double x:{.8,2.3})a.cyl({x,1.3,z},.72,2.6,x>1?"blue":"oxide",10);a.cyl({1.5,3.9,-1.4},.72,2.4,"blue",10);return{a};}

// 배치표의 충돌 상자. south면 남쪽 벽을 옮긴다
inline void colliders(Layout& L,const vector<Row>& rs,bool south){
    for(auto& r:rs){if(!r.solid)continue;
        if(r.name.rfind("Pumps",0)==0&&r.p.z==-48)continue;                                     // 경사로를 막는 파묻힌 펌프
        if(south&&(r.name=="G_Boundary"||r.name=="Boundary")&&r.p.z>100)continue;               // 남쪽 벽은 아래에서 새로 놓는다
        if(south&&r.name.size()==16&&r.name.substr(4)=="_Transformer"&&(r.name<"P003"||r.name.substr(0,4)=="P009"))continue; // 타 버린 변압기는 낮은 상자로 바꾼다
        string k=r.s.y<5?"low":"wall";if(r.name=="G_Ground"||(r.name.rfind("Base_",0)==0&&r.s.y<1))k="floor";else if(r.name=="Boundary")k="player";else if(r.shape=="W"||(r.name=="Bridge_A"&&r.s.x>150)||(r.s.x>50&&r.s.y==1))k="deck";
        L.solid(r,k);}
}
// 임무 지점. bearing은 바라보는 방위(0 북, 90 동, 180 남, 270 서). 배치표의 yaw는 메시와 같은 방향이라 부호를 뒤집어 적는다
inline void mark(Layout& L,const char* n,double x,double z,double bearing,double y=0){L.point(n,{x,y,z},std::fmod(720-bearing,360));}
inline void common(Layout& L,const vector<Row>& rs,bool south){
    L.put(ground(south?"PLT_GroundS":"PLT_Ground",zones(south)));L.put(lines(south));L.put(hills());L.put(woods(south));if(!south)L.put(weeds());
    // 냉각탑 셋, 탑 안의 배관과 충전재
    L.put(centre());L.put(spray());L.put(basin());for(int x:{-1,1})for(int z:{-1,1})L.put(fillBlock(),{x*17.,0,z*17.},45);L.put(sideTower(),{-104,0,-105},0);L.put(sideTower(),{104,0,-105},90);
    // 배관 다리와 경사로
    L.put(bridge(),{0,0,-105});for(int s:{-1,1}){L.put(ramp("PLT_RampL",18,24,72),{s*64.,0,-59},180);L.put(ramp("PLT_RampS",16,24,40),{s*16.,0,-135},0);L.put(blast(s<0?1:2),{s*80.,0,0});}
    // 변전소
    auto P=pylon();for(int x:{-1,1})for(int z:{98,122}){L.put(P,{x*36.,0,(double)z});for(int i:{-1,1})for(int j:{-1,1})L.solid("PylonLeg",{x*36.+i*(PX-.25),6.5,z+j*(PZ-.25)},{1.1,13,1.1});}
    int i=0;for(double x:{-48.,-24.,24.,48.})for(double z:{86.,110.,134.}){bool burnt=south&&((x==-48&&z<120)||(x==24&&z==134));if(burnt){L.put(trafoWreck(),{x,0,z},(i*90)%180?180:0);L.solid("TrafoWreck",{x,3,z},{10,6,8},0,"wall");}else L.put(transformer(i%2),{x,0,z},x<0?0:180);i++;}
    {   vector<std::array<P3,2>> s;auto span=[&](P3 a,P3 b){s.push_back({a,b});};
        for(int e:{-1,1}){for(double q:{-7.8,7.8,-4.4,4.4})span({e*36+q,27.1,98},{e*36+q,27.1,122});for(double q:{-5.8,5.8})span({e*36+q,21.2,98},{e*36+q,21.2,122});}
        for(double z:{98.,122.}){span({-28.2,27.1,z},{28.2,27.1,z});span({-31.6,27.1,z},{31.6,27.1,z});span({-30.2,21.2,z},{30.2,21.2,z});}L.put(wire("PLT_Wires",s,.05));s.clear();
        for(double x:{-48.,-24.,24.,48.})for(double z:{86.,110.,134.}){if(south&&((x==-48&&z<120)||(x==24&&z==134)))continue;double c=x<0?-36:36,zz=z<110?98:122,b=x<c?-1:1;for(int k=-1;k<=1;k++)span({c+b*(k==0?5.8:k<0?7.8:4.4),k==0?21.2:27.1,zz},{x+k*3.,12.2,z-(x<0?.8:-.8)});}L.put(wire(south?"PLT_WireDropsS":"PLT_WireDrops",s,.02,.12));s.clear();
        for(int e:{-1,1}){span({e*43.8,27.1,98},{e*330.,52.4,122});span({e*43.8,27.1,122},{e*330.,52.4,158});span({e*41.8,21.2,122},{e*330.,42.4,155});P3 far[4]={{e*330.,0,140},{e*520.,0,176},{e*710.,0,212},{e*900.,0,248}};for(int k=0;k<3;k++)for(int q:{-1,1})span(far[k]+P3{0,52.4,q*18.},far[k+1]+P3{0,52.4,q*18.});for(int k=0;k<3;k++)L.put(farPylon(),far[k],90);}
        for(int k=-3;k<3;k++)for(int q:{-1,1})span({k*190.,62.4,-330+q*13.},{k*190.+190,62.4,-330+q*13.});for(int k=-3;k<=3;k++)L.put(farPylon(),{k*190.,0,-330},90);L.put(wire("PLT_FarWires",s,.035,.3));}
    for(int e:{-1,1}){auto F=[&](const char* n,double len,P3 p,double yaw){L.put(fence(n,len),p,yaw);P3 q=rotY(yaw)*P3{len,0,0};L.solid("Fence",p+P3{0,3.1,0},{std::max(.6,std::abs(q.x)),6.2,std::max(.6,std::abs(q.z))},0,"fence");};
        F("PLT_Fence54",54,{e*35.,0,72},180);F("PLT_Fence40",40,{e*62.,0,92},e*90);F("PLT_Fence20",20,{e*62.,0,138},e*90);F("PLT_Fence36",36,{e*18.,0,148},0);if(!south)F("PLT_Fence26",26,{e*49.,0,148},0);}
    L.put(office(),{0,0,159});
    // 터빈 건물 네 채. 셔터는 가운데 도로를 본다
    int h=1;for(double z:{-57.,59.})for(double x:{-140.,140.}){bool n=z<0;L.put(hall(h),{x,0,z},n?0:180);double s=n?1:-1;for(double q:{10.,-14.})L.solid("RoofVent",{x,25.3,z+s*q},{41,4.6,6.8});L.solid("Duct",{x+s*8,19,z-s*27.6},{4.4,38,4.4},0,"wall","C");for(double q:{-18.,18.})L.solid("RoofFan",{x+s*q,25.5,z-s*21.5},{4,5,4},0,"wall","C");h++;}
    // 펌프, 탱크, 굴뚝, 컨테이너, 머리 위 배관
    Ms rackS=rack(true),rackN=rack(false),mS,mN;for(auto& m:rackS)mS.push_back(m.mirrored(m.name+"_M"));for(auto& m:rackN)mN.push_back(m.mirrored(m.name+"_M"));L.put(rackS);L.put(mS);L.put(rackN,{},180);L.put(mN,{},180);
    for(int e:{-1,1}){L.put(pumpA(),{e*60.,0,48},0);L.solid("Riser",{e*60.,16.5,48},{3.2,17,3.2},0,"wall","C");L.put(pumpB(),{e*100.,0,110},e<0?0:180);for(int z:{-1,1}){L.put(tank(),{e*140.,0,z*115.});L.put(exchanger(),{e*190.,0,z*130.});L.put(container(z>0),{e*200.,0,z*110.},z<0?0:180);for(double x:{92.,105.})for(double q:{57.6,64.4})L.solid("RackLeg",{e*x,12.5,z*q},{1.2,25,1.2});}L.put(stack(),{e*214.,0,-150},e<0?0:-90);}
    L.put(base(),{-202,0,0},0);L.put(base(),{202,0,0},180);
    // 경계벽(안쪽 면 z ±171, x ±241)
    Ms w40=bwall("PLT_Bound40",40),w38=bwall("PLT_Bound38",38);for(int k=0;k<12;k++){double x=-220+k*40.;L.put(w40,{x,0,-171},0);if(!south)L.put(w40,{x,0,171},180);}for(int k=0;k<9;k++){double z=-152+k*38.;L.put(w38,{-241,0,z},90);L.put(w38,{241,0,z},-90);}
    for(At a:{At{-152,-97,0},{152,-97,90},{-100,-164,0},{104,-164,90},{-116,162,180},{120,162,0},{-104,-40,90},{104,40,0}}){L.put(crates(),{a.x,0,a.z},a.yaw);L.solid("Crates",{a.x,2.6,a.z},{6,5.2,6});}
    for(At a:{At{-112,-66,90},{112,-66,-90},{-112,70,90},{112,70,-90},{-222,69.6,0},{222,-69.6,180},{-60,-164,0},{60,-164,0}}){L.put(cabinet(),{a.x,0,a.z},a.yaw);L.solid("Cabinet",{a.x,3.2,a.z},{9.4,6.4,3.4},a.yaw);}
    // 먼 배경
    L.put(farTower(),{-300,0,-470});L.put(farTower(),{410,0,-430});L.put(farTower(),{560,0,330});L.put(stack(),{-120,0,-400});L.put(stack(),{-520,0,-260});L.put(stack(),{300,0,-300});L.put(farTower(),{-330,0,560});L.put(farTower(),{300,0,640});L.put(stack(),{176,0,410});
    L.put(boiler(),{150,0,240},-90);L.put(silos(),{-146,0,246},90); // 남쪽 마당 담 너머의 높은 윤곽
    // 김이 나오는 자리(입자는 유니티가 만든다)
    for(P3 p:{P3{0,HC+2,0},P3{-104,HS+2,-105},P3{104,HS+2,-105}})L.point("steam",p);
    colliders(L,rs,south);
}
// 가로등 자리. 도로 양쪽
inline const vector<At>& posts(){static const vector<At> v={{-154,-23,0},{-100,-23,0},{-126,23,180},{154,-23,0},{100,-23,0},{126,23,180},{-70,104,90},{70,104,-90},{-16,64,90},{16,64,-90}};return v;}
inline P3 out(P3 p,double yaw,double d,double y){P3 q=rotY(yaw)*P3{0,0,d};return{p.x+q.x,y,p.z+q.z};}

// ------------------------------------------------------------ 9임무: 안개 낀 새벽
inline Json view(const char* n,V a,V b,double fov=60){return{{"name",n},{"from",a.json()},{"to",b.json()},{"fov",fov}};}
inline void m09(Library& lib,const vector<Row>& rs,const fs::path& out_){
    Layout L(lib);common(L,rs,false);
    for(auto& a:posts()){L.put(lampPost(),{a.x,0,a.z},a.yaw);L.solid("LampPost",{a.x,9,a.z},{1.2,18,1.2});}
    lib.add(lampGlow());for(int i:{1,2,8,9}){auto& a=posts()[i];P3 p{a.x,0,a.z};L.node("PLT_Lamp_Glow_Neon",p,a.yaw);L.spot(out(p,a.yaw,4.5,18.2),out(p,a.yaw,6,0),"#FFE0B4",110,42,100);}
    // 탑 안: 꼭대기에서 떨어지는 빛 기둥과 벽등
    L.spot({22,112,-14},{-3,0,3},"#FFE9CC",9500,175,21,true);L.spot({-6,88,10},{0,0,0},"#DCE6EE",1100,130,58);for(double a:{59.4,149.4,239.4,329.4}){P3 d=dir(a);L.bulb({d.x*30,16.4,d.z*30},"#FFE6C2",34,50);}
    for(auto& g:GATES){P3 d=rotY(g.yaw)*P3{0,0,1};L.bulb({d.x*37.5,18.6,d.z*37.5},"#FFE6C2",15,30);}
    mark(L,"start",-150,0,90);double route[5][3]={{-112,0,90},{-92,-24,70},{-70,-19,120},{-52,-2,90},{-38,0,90}};for(auto& r:route)mark(L,"approach",r[0],r[1],r[2]);
    mark(L,"duel",-27,0,90);mark(L,"rival",27,0,270);for(At a:{At{-24.5,-9.5,135},{9.5,-24.5,225},{24.5,9.5,315},{-9.5,24.5,45}})mark(L,"cover",a.x,a.z,a.yaw);
    L.look={{"sky",{{"high","#8CA3B6"},{"low","#E3D0BC"},{"ground","#6F6B64"},{"glow","#FFC58C"},{"glowYaw",102},{"glowPower",.9},{"clouds",.55},{"cloudColor","#D8D2CB"},{"stars",0},{"sunSize",1.5}}},{"sun",{{"color","#FFD3A0"},{"power",1.25},{"pitch",14},{"yaw",102},{"shadow",.75}}},{"ambient",{"#8D9195","#787976","#4E4B47"}},{"fog",{{"color","#C6C3BC"},{"density",.0062}}},{"exposure",0.50},{"contrast",6},{"saturation",-4},{"tint","#FFF6EA"},{"bloom",.55},{"wet",.35},{"snow",0},{"weather","none"}};
    L.look["views"]={view("eye_approach",{-126,9,3},{0,30,0}),view("eye_duel",{-31,9,2},{22,10,-1},66),view("eye_duel_side",{6,9,31},{-8,9,-20},66),view("eye_light",{-20,9,2},{10,52,-4},70),view("eye_bridge",{-64,33,-100},{0,29,-105}),view("eye_under",{-36,9,-80},{0,11,-128}),view("eye_switch",{-9,9,68},{2,12,134}),view("overview",{-196,120,176},{4,8,-14},52)};
    L.save(out_/"Field/Plant_M09.json","냉각탑");
}

// ------------------------------------------------------------ 12임무: 눈 오는 밤의 결전
inline void m12(Library& lib,const vector<Row>& rs,const fs::path& out_){
    Layout L(lib);common(L,rs,true);const double Z=330; // 마당 남쪽 안벽
    // 옮긴 경계: 옛 남쪽 벽은 |x|>115만 남기고, 마당 양옆과 끝을 새로 막는다
    Ms w40=bwall("PLT_Bound40",40),wy=bwall("PLT_BoundY",39.75),ws=bwall("PLT_BoundS",44),wh=bwall("PLT_BoundH",42);
    for(int s:{-1,1}){for(int k=0;k<3;k++)L.put(wh,{s*(136+k*42.),0,171},180);L.solid("G_Boundary",{s*179.5,15,174},{129,30,6});L.solid("Boundary",{s*179.5,120,174},{129,240,6},0,"player");
        for(int k=0;k<4;k++){L.put(wy,{s*115.,0,171+39.75*(k+.5)},s*-90);L.put(yardPipe(),{s*115.,0,171+39.75*(k+.5)},s*-90);for(int j:{-1,1})if((k+j+s)%3)L.put(berm(),{s*114.7,0,171+39.75*(k+.5)+j*9.6},s*-90);}L.solid("YardWall",{s*118.,15,253.5},{6,30,165});L.solid("Boundary",{s*118.,120,255},{6,240,170},0,"player");
        for(int k=0;k<2;k++){L.put(ws,{s*(49+k*44.),0,Z},180);L.put(berm(),{s*(46+k*38.),0,Z-.3},180);}L.solid("YardWall",{s*74.,15,Z+3},{94,30,6});L.solid("GatePier",{s*22.5,25,Z+3},{9,50,10});L.put(gateLeaf(),{s*37.5,0,Z+9.6},0,"gate");L.solid("GateLeaf",{s*37.5,22.5,Z+9.6},{20,44,2.4});
        for(int k=0;k<2;k++)L.put(w40,{s*48.,0,Z+26+k*40},s*-90);L.solid("RoadWall",{s*51.,15,378},{6,30,92});}
    L.solid("GateBeam",{0,49.6,Z+3},{54,7,6.4});L.solid("Boundary",{0,120,Z+3},{236,240,6},0,"player");L.solid("G_GroundS",{0,-1,305},{240,2,250},0,"floor");L.put(bigGate(),{0,0,Z},180);
    for(int k:{-1,1})L.put(w40,{k*20.,0,416},180);L.solid("RoadWall",{0,15,419},{108,30,6});
    // 강한 엄폐: 거인이 양옆으로 지나갈 수 있는 자리. 가운데 폭 88은 낮은 벽만 둔다
    for(int s:{-1,1}){L.put(stator(),{s*68.,0,250},s<0?0:180);L.solid("Stator",{s*68.,5.5,250},{10,11,26});for(double z:{208.,292.}){L.put(blast(z<250?1:2),{s*65.,0,z},90);L.solid("BlastWalls",{s*65.,7,z},{4,14,30},90);}}
    L.put(container(0),{-97,0,268},0);L.solid("Container",{-97,6,268},{10,12,26});L.put(container(1),{97,0,226},180);L.solid("Container",{97,6,226},{10,12,26});
    const vector<At> low{{-16,234,0},{16,234,0},{-16,268,0},{16,268,0},{-53,230,90},{53,230,90},{-53,272,90},{53,272,90},{-24,184,90},{24,184,90},{-86,196,0},{88,300,0}};L.put(snowfield(low));for(const At& a:low){L.put(barrier(),{a.x,0,a.z},a.yaw);L.solid("Barrier",{a.x,2.3,a.z},{2.6,4.6,14},a.yaw,"low");}
    for(At a:{At{-84,226,10},{84,276,-15},{-50,314,90},{50,314,80},{-92,300,40}}){L.put(drum(),{a.x,0,a.z},a.yaw);L.solid("Drum",{a.x,3.4,a.z},{4.8,6.8,6.6},a.yaw);}
    for(At a:{At{-88,246,12},{90,252,-16}}){L.put(trafoWreck(),{a.x,0,a.z},a.yaw);L.solid("TrafoWreck",{a.x,3,a.z},{10,6,8},a.yaw);L.bulb({a.x,3.4,a.z+6},"#FF8A3C",14,28);}L.point("fire",{90,1.6,254});L.point("fire",{-47,1.6,88});L.point("smoke",{-47,4,88});
    L.put(fallen(),{88,0,188},8);L.solid("Fallen",{88,2,188},{26,4,3.6},8,"low");L.bulb({-44,3.6,94},"#FF8A3C",16,30);
    // 전력이 살아 있는 등. 남쪽 문에서 시작해 탑까지 순서대로 꺼진다(order 0 → 9)
    Ms M=mast();for(auto& m:{mastGlow(),lampGlow(),officeGlow(),hallGlow(),gateGlow(),boilerGlow()})lib.add(m);auto lamp=[&](int o,const char* m,P3 p,double yaw,P3 at,P3 aim,double power,double range,double ang,const char* col="#FFE6C2"){L.lamp("grid",o,true,m,p,yaw,at,aim,col,power,range,ang);};
    lamp(0,"PLT_BigGate_Glow_Neon",{0,0,Z},180,{0,44.6,Z+3},{0,0,Z-6},850,90,96);
    auto pole=[&](int o,P3 p,double yaw,double reach){L.put(M,p,yaw);L.solid("Mast",{p.x,16,p.z},{2.8,32,2.8});lamp(o,"PLT_Mast_Glow_Neon",p,yaw,out(p,yaw,1.6,34.4),out(p,yaw,reach,0),900,150,112,"#EAF1FF");};
    int o=1;for(double z:{312.,274.,236.,198.}){for(int s:{-1,1})pole(o,{s*108.,0,z},s*-90,46);o++;}for(int s:{-1,1})pole(5,{s*66.,0,168},0,34);
    lamp(6,"PLT_OfficeGlow_Neon",{0,0,159},0,{0,7,176},{},40,50,0);
    for(auto& a:posts()){P3 p{a.x,0,a.z};L.put(lampPost(),p,a.yaw);L.solid("LampPost",{a.x,9,a.z},{1.2,18,1.2});}for(int i:{6,7,8,9}){auto& a=posts()[i];P3 p{a.x,0,a.z};lamp(7,"PLT_Lamp_Glow_Neon",p,a.yaw,out(p,a.yaw,4.5,18.2),out(p,a.yaw,7,0),170,50,104);}
    for(int s:{-1,1}){lamp(8,"PLT_HallGlow_Neon",{s*140.,0,59},180,{s*140.,12,24},{},45,56,0);lamp(9,"PLT_HallGlow_Neon",{s*140.,0,-57},0,{s*140.,12,-22},{},45,56,0);}
    lamp(8,"PLT_BoilerGlow_Neon",{150,0,240},-90,{118,38,240},{},60,64,0);
    // 정전 뒤에도 남는 빛: 제어실 비상 전원, 문 위 경광등, 문 뒤 역광
    L.put(doorGlow(),{0,0,159});L.spot({0,13.5,168.4},{0,0,176},"#FFE6C2",120,42,110);L.bulb({0,6.5,171.5},"#FFE6C2",12,28);for(int s:{-1,1})L.bulb({s*22.5,27,Z-6},"#FFB04A",24,48);L.bulb({0,14,16},"#9FB6D8",36,60);
    mark(L,"start",0,60,180);double route[7][3]={{0,84,180},{0,112,180},{-36,122,250},{-36,142,190},{-46,151,190},{-46,174,180},{-26,196,150}};for(auto& r:route)mark(L,"approach",r[0],r[1],r[2]);
    for(At a:{At{-58,190,0},{58,190,0},{-34,252,0},{34,252,0},{0,290,0}})mark(L,"wave1",a.x,a.z,a.yaw);
    mark(L,"boss",0,378,0);double path[10][3]={{0,346,0},{0,304,0},{0,250,0},{0,206,0},{-32,206,270},{-32,294,180},{32,294,90},{32,206,0},{0,206,270},{0,250,180}};for(auto& r:path)mark(L,"bossPath",r[0],r[1],r[2]);
    // 엄폐 뒤에 서는 자리. 문(남쪽)에서 가려지는 쪽
    for(At a:{At{-65,200,180},{65,200,180},{-65,284,180},{65,284,180},{-68,231,180},{68,231,180},{-53,224,180},{53,224,180},{-24,178,180},{24,178,180},{-97,250,180},{97,208,180}})mark(L,"cover",a.x,a.z,a.yaw);
    mark(L,"goal",0,172,0);
    L.look={{"sky",{{"high","#121A28"},{"low","#3A4658"},{"ground","#1B212B"},{"glow","#4E5F7C"},{"glowYaw",205},{"glowPower",.35},{"clouds",.85},{"cloudColor","#2C3545"},{"stars",.08},{"sunSize",.7}}},{"sun",{{"color","#B4C4E0"},{"power",.55},{"pitch",46},{"yaw",222},{"shadow",.6}}},{"ambient",{"#4C5B74","#3B475A","#272F3B"}},{"fog",{{"color","#2B3543"},{"density",.0050}}},{"exposure",0.66},{"contrast",6},{"saturation",-24},{"tint","#EAF1FF"},{"bloom",.9},{"wet",.25},{"snow",.62},{"weather","snow"}};
    L.look["views"]={view("eye_start",{0,9,52},{0,11,112}),view("eye_yard",{-30,9,190},{10,18,300},66),view("eye_boss",{10,9,240},{0,24,333}),view("eye_goal",{4,9,214},{0,9,166}),view("eye_side",{-78,9,316},{40,12,210},66),view("yard_over",{-104,74,186},{14,0,268}),view("gate_out",{0,30,300},{0,18,170}),view("overview",{190,150,-70},{0,0,150},56)};
    L.save(out_/"Field/Plant_M12.json","정전");
}
inline void generate(const fs::path& data,const fs::path& out){
    Library lib;for(const char* s:{"WALL","ATL"})for(const char* k:{"","_Normal"})lib.image(string("FAC_")+s+k,read_file(data/"factory"/(string(s)+(*k?k:"_Color")+".png")));
    auto rs=rows(data/"maps/Plant.csv");m09(lib,rs,out);m12(lib,rs,out);lib.scene.save(out/"Field/Plant.glb");
}
} // namespace plant
