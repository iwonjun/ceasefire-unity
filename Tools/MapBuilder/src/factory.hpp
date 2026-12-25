#pragma once
// 공장 지대 F-2의 두 임무 상태. M02 보급로(흐린 낮)와 M08 파수(정전된 밤). 충돌체는 data/maps/Factory.csv의 값을 그대로 쓰고 새 소품의 것만 더한다.
#include "factory_props.hpp"

namespace factory {
inline double facing(P3 from,P3 to){return std::atan2(from.x-to.x,from.z-to.z)*180/PI;} // 그쪽을 보는 yaw(0이 -Z)
inline double shine(P3 from,P3 to){return facing(from,to)+180;}                           // 앞이 +Z인 소품이 그쪽을 보는 yaw
struct State{
    Library& lib;const Map& M;Layout L;
    State(Library& l,const Map& m):lib(l),M(m),L(l){}
    void base(bool power){ // 지형과 건물, 원래 충돌체
        static const std::set<string> lit={"FAC_Hall_Neon","FAC_Base_Neon","FAC_Cables_Neon"};for(auto& i:M.items)if(power||!lit.count(i.mesh))L.put(M.meshes.at(i.mesh),i.p,i.yaw,i.tag);
        for(auto& r:M.table){if(!r.solid||r.name.rfind("Team",0)==0)continue;double lo=r.p.y-r.s.y/2;bool dock=r.name=="Dock_C";
            L.solid(r,r.name=="Boundary"?"player":r.name=="G_Ground"||r.mat=="Plate"?"floor":dock&&r.s.y==16?"deck":r.s.y<5&&(lo<.1||dock)?"low":"wall");}
    }
    void prop(const Prop& p,P3 at,double yaw,const string& tag){L.put(p.m,at,yaw,tag);for(auto& b:p.b)L.solid(tag,at+rotY(yaw)*b.c,b.s,yaw+b.yaw,b.kind,b.shape);}
    void view(const string& n,P3 from,P3 to,double fov=62){L.look["views"].push_back({{"name",n},{"from",V(from).json()},{"to",V(to).json()},{"fov",fov}});}
    void path(const string& n,const Pts& P){for(size_t i=0;i<P.size();i++){size_t k=std::min(i,P.size()-2);L.point(n,P[i],facing(P[k],P[k+1]));}}
};
// 모퉁이를 둥글린 길
inline Pts smooth(const Pts& P,double r=11){
    Pts o={P[0]};for(size_t i=1;i+1<P.size();i++){P3 a=P[i]+unit(P[i-1]-P[i])*std::min(r,len(P[i-1]-P[i])*.5),b=P[i]+unit(P[i+1]-P[i])*std::min(r,len(P[i+1]-P[i])*.5);for(int k=0;k<=6;k++){double t=k/6.;o.push_back(mix(mix(a,P[i],t),mix(P[i],b,t),t));}}
    o.push_back(P.back());return o;
}
// 길을 따라 난 바퀴 자국. 군데군데 끊긴다
inline Mk tracks(const string& name,const Pts& route){
    Mk m=atl(name);Rng r(202);Pts P;{Pts q=smooth(route);for(size_t i=0;i+1<q.size();i++){double l=len(q[i+1]-q[i]);int n=std::max(1,R0(l/3));for(int k=0;k<n;k++)P.push_back(mix(q[i],q[i+1],double(k)/n));}P.push_back(q.back());}
    for(double off:{-3.05,2.95,-2.2,3.7}){int skip=0;double w=std::abs(off)<2.9||off>3?.35:.8;for(size_t i=1;i+2<P.size();i++){if(skip>0){skip--;continue;}if(r.random()<(w<.5?.3:.12))skip=1+r.below(w<.5?5:3);
        auto side=[&](size_t k){P3 d=unit(P[k+1]-P[k-1]);return P3{-d.z,0,d.x};};P3 a=side(i),b=side(i+1),p=P[i],q=P[i+1];double y=.058+(w<.5?.004:0);auto at=[&](P3 c,P3 n,double k){P3 v=c+n*k;v.y=(std::abs(c.x)>180&&std::abs(c.z)<62?.68:0)+y;return v;};
        if((std::abs(p.x)>180&&std::abs(p.z)<62)!=(std::abs(q.x)>180&&std::abs(q.z)<62))continue;m.poly({at(p,a,off-w/2),at(p,a,off+w/2),at(q,b,off+w/2),at(q,b,off-w/2)},"asphD",{0,1,0});}}
    return m;
}
// 바닥에 늘어놓은 굵은 전선
inline Mk groundcable(const string& name,const vector<Pts>& runs){
    Mk m=atl(name);Rng r(303);for(auto& P:runs)for(double off:{-.35,.3}){Pts q=smooth(P,6),o;for(size_t i=0;i+1<q.size();i++){int n=std::max(1,R0(len(q[i+1]-q[i])/7));for(int k=0;k<n;k++)o.push_back(mix(q[i],q[i+1],double(k)/n)+P3{off+jit(r,.35),.14,off+jit(r,.35)});}o.push_back(q.back()+P3{0,.14,0});for(size_t i=0;i+1<o.size();i++)m.beam(o[i],o[i+1],.26,"black");}
    return m;
}

// ------------------------------------------------------------ M02 보급로
inline void m02(Library& lib,const Map& M,const fs::path& out){
    State S(lib,M);auto& L=S.L;S.base(true);
    // 수송차 세 대: 서쪽 본진 -> 가운데 찻길 -> 적재장 -> 막힌 길을 피해 북쪽 철길 -> 동쪽 본진
    const Pts route={{-120,0,3},{-60,0,2},{-20,0,0},{24,0,0},{60,0,-1},{94,0,-2},{108,0,-14},{108,0,-60},{108,0,-98},{120,0,-110},{160,0,-110},{194,0,-110},{206,0,-98},{206,0,-62},{206,0.6,-30}};const P3 goal{206,.6,14};
    for(double x:{-160.,-192.,-224.})L.point("truck",{x,x<-180?.6:0,3},270);S.path("route",route);L.point("goal",goal,180);L.point("start",{-136,0,14},270);
    for(P3 p:{P3{34,0,-50},P3{70,0,20},P3{108,0,34}})L.point("enemy",p,facing(p,{-60,0,0}));
    for(P3 p:{P3{-20,0,62},P3{20,0,64},P3{56,0,74},P3{-60,0,86}})L.point("wave1",p,facing(p,{0,0,0}));
    for(P3 p:{P3{60,0,-112},P3{91,0,-133},P3{146,0,-130},P3{222,0,-122},P3{20,0,-92}})L.point("wave2",p,facing(p,{108,0,-100}));
    for(P3 p:{P3{-30,0,-6},P3{96,0,-18},P3{118,0,-100},P3{196,0,-74}})L.point("hold",p,facing(p,{0,0,0}));
    {Pts r={{-190,0,3}};r.insert(r.end(),route.begin(),route.end());r.push_back(goal);L.put(tracks("FAC_Tracks_M02",r),{},0,"Route");}

    Prop sa=sandbags(0),sb=sandbags(1),bo=booth(),bm=boom(),ca=crates(0),cb=crates(1),dr=drums(),fa=flatbed(0),fb=flatbed(1),te=tent(),lm=mast(),ge=generator();Mk co=cone();Prop bar{{barrier(0)},{{{0,1.7,0},{2.2,3.4,10}}}};
    // 적재장 들머리의 검문소
    S.prop(bo,{-63,0,-20.5},270,"Post_W");S.prop(bm,{-57,0,-14.5},270,"Post_BoomN");S.prop(bm,{-57,0,14.5},90,"Post_BoomS");S.prop(sa,{-54,0,-21},90,"Post_BagsN");S.prop(sb,{-54,0,21},90,"Post_BagsS");S.prop(sa,{-61,0,27},0,"Post_BagsS2");
    S.prop(cb,{-74,0,-24.5},0,"Post_Supply1");S.prop(dr,{-82,0,-25},0,"Post_Drums");S.prop(ca,{-78,0,24},0,"Post_Supply2");S.prop(lm,{-68,0,21.5},shine({-68,0,21.5},{-50,0,2}),"Post_Mast");
    // 길 안내판
    S.prop(roadsign("Ahead","zoneB",0),{-134,0,-19.5},270,"Sign_1");S.prop(roadsign("Left","f2",90,"signB"),{87,0,-20},270,"Sign_2");S.prop(roadsign("Right","f2",270,"signB"),{94,0,-96},0,"Sign_3");S.prop(roadsign("Right2","zoneC",270,"signB"),{221,0,-112},270,"Sign_4");
    // 동쪽 찻길을 막은 고장 난 트레일러. 기체는 양옆으로 지나갈 수 있다
    S.prop(fa,{138,0,-2},62,"Block_Trailer");for(double z:{-9.,2.})S.prop(bar,{123,0,z},0,"Block_Barrier");for(auto q:{Mk::Q{121,-15.5},Mk::Q{119.8,-6},Mk::Q{119.6,0},Mk::Q{119.8,5},Mk::Q{121,9},Mk::Q{126,13},Mk::Q{127,-15},Mk::Q{98,-22},Mk::Q{101,18},Mk::Q{112,20}})L.put(co,{q.x,0,q.y},0,"Block_Cone");
    // 철길 모퉁이 방어 진지
    S.prop(sa,{124,0,-122.5},0,"Rail_Bags1");S.prop(sb,{134.5,0,-122.5},0,"Rail_Bags2");S.prop(sa,{118.6,0,-128.6},90,"Rail_Bags3");S.prop(cb,{126,0,-129},0,"Rail_Supply");S.prop(dr,{135,0,-130},0,"Rail_Drums");S.prop(te,{72,0,-140},90,"Rail_Tent");S.prop(ca,{86,0,-150},20,"Rail_Supply2");S.prop(lm,{92,0,-120},shine({92,0,-120},{108,0,-104}),"Rail_Mast");
    // 양쪽 본진의 보급품
    S.prop(te,{228,.6,-20},0,"Depot_Tent1");S.prop(te,{228,.6,20},0,"Depot_Tent2");S.prop(ca,{190,.6,-50},90,"Depot_Supply1");S.prop(cb,{190,.6,-40},90,"Depot_Supply2");S.prop(dr,{190,.6,40},0,"Depot_Drums");S.prop(ca,{190,.6,49},90,"Depot_Supply3");S.prop(sa,{190,0,-68},0,"Depot_Bags");S.prop(lm,{224,.6,-52},shine({224,0,-52},{206,0,-36}),"Depot_Mast");
    S.prop(ca,{-190,.6,46},90,"Start_Supply1");S.prop(cb,{-190,.6,36},90,"Start_Supply2");S.prop(dr,{-190,.6,-40},0,"Start_Drums");S.prop(ca,{-190,.6,-50},90,"Start_Supply3");S.prop(fb,{-206,0,84},90,"Start_Trailer1");S.prop(ge,{-206,0,-78},90,"Start_Generator");
    // 하역장 뒤에 댄 트레일러
    S.prop(fa,{-22,0,139.6},180,"Dock_Trailer1");S.prop(fb,{22,0,139.6},180,"Dock_Trailer2");S.prop(cb,{0,0,133},0,"Dock_Supply");
    // 지게차. 길과 적이 나오는 자리에서 떨어진 곳에만 세운다
    {Prop fk=forklift();S.prop(fk,{40,0,128},205,"Dock_Forklift");S.prop(fk,{199,.6,50},250,"Depot_Forklift");S.prop(fk,{31,0,-105},290,"Hall_Forklift");}

    const string warm="#FFD9A6",hot="#FF7A2E";for(int s:{-1,1})L.bulb({s*22.,5,-112},hot,150,40);L.bulb({0,4,-102},hot,90,34);for(double x:{-26,26})L.spot({x,25.6,-108},{x*.9,0,-106},warm,420,60,115);for(int s:{-1,1})L.spot({s*238.,18.6,0},{s*230.,0,0},warm,300,50,120);
    L.look={{"sky",{{"high","#7C8288"},{"low","#BBBCBA"},{"ground","#55554F"},{"glow","#C9C3B4"},{"glowYaw",225},{"glowPower",.25},{"clouds",.95},{"cloudColor","#8F979D"},{"stars",0},{"sunSize",0}}},{"sun",{{"color","#E9E4D8"},{"power",.75},{"pitch",48},{"yaw",215},{"shadow",.5}}},
        {"ambient",{"#A4A7A8","#8E908F","#5C5A54"}},{"fog",{{"color","#9DA5AA"},{"density",.0046}}},{"exposure",1.15},{"contrast",8},{"saturation",-8},{"tint","#EEF2F2"},{"bloom",.25},{"wet",.45},{"snow",0},{"weather","none"},{"views",Json::array()}};
    S.view("convoy",{-138,9.5,14},{-60,8,0});S.view("checkpoint",{-92,9.5,6},{-40,8,-8});S.view("detour",{66,9.5,4},{130,8,-10});S.view("rail",{103,9.5,-90},{127,6,-126});S.view("depot",{200,9.5,-88},{216,7,-10});S.view("yard",{-6,9.5,44},{10,14,-80});S.view("overview",{-190,120,120},{60,0,-50},58);
    L.save(out/"Field"/"Factory_M02.json","공장 지대 F-2 · 보급로");
}

// ------------------------------------------------------------ M08 파수
inline void m08(Library& lib,const Map& M,const fs::path& out){
    State S(lib,M);auto& L=S.L;S.base(false);
    // 피란길: 서남쪽 노숙 터 -> 서쪽 골목 -> 가운데 찻길 -> 적재장 -> 용광로 홀
    const Pts route={{-184,0,108},{-150,0,108},{-118,0,108},{-108,0,98},{-108,0,60},{-108,0,18},{-98,0,3},{-60,0,2},{-24,0,0},{-6,0,-4},{0,0,-18},{0,0,-50},{-2,0,-74},{-8,0,-86}};const P3 goal{-14,0,-90};
    for(P3 p:{P3{-199,0,106},P3{-202,0,111},P3{-198,0,115},P3{-206,0,104},P3{-207,0,115},P3{-203,0,119},P3{-211,0,109},P3{-196,0,101}})L.point("refugee",p,270);S.path("refuge",route);L.point("goal",goal,0);L.point("start",{-172,0,96},270);L.point("power",{-140,0,134},180);
    for(P3 p:{P3{-108,0,80},P3{-78,0,2},P3{-16,0,-6},P3{0,0,-66}})L.point("hold",p,facing(p,{120,0,-20}));
    for(P3 p:{P3{160,0,-3},P3{134,0,6},P3{108,0,-34},P3{108,0,36},P3{186,0,4}})L.point("wave1",p,facing(p,{-40,0,0}));
    for(P3 p:{P3{150,0,-110},P3{172,0,-104},P3{84,0,-104},P3{60,0,80},P3{108,0,92},P3{40,0,64}})L.point("wave2",p,facing(p,{0,0,-60}));

    Prop sa=sandbags(0),sb=sandbags(1),cb=crates(1),dr=drums(),te=tent(),lm=mast(),ge=generator(),ha=cart(0),hb=cart(1),la=luggage(0),lb=luggage(1),fi=firebarrel(),sh[3]={shelter(0),shelter(1),shelter(2)};Mk bd=bedding(),ml=mastlight(),bc=beacon();MM em=emlight();Prop bar{{barrier(0)},{{{0,1.7,0},{2.2,3.4,10}}}};
    const string warm="#FFE0B4",cool="#FFEFD6",hot="#FF7A2E",amber="#FFA640",fire="#FF9440";
    {Prop fk=forklift();S.prop(fk,{40,0,128},205,"Dock_Forklift");S.prop(fk,{31,0,-105},290,"Hall_Forklift");}
    // 노숙 터(서남쪽 벽 밑)
    S.prop(sh[0],{-232,0,92},90,"Camp_Shelter1");S.prop(sh[1],{-232,0,104},84,"Camp_Shelter2");S.prop(sh[2],{-231,0,117},96,"Camp_Shelter3");S.prop(sh[0],{-222,0,131},150,"Camp_Shelter4");S.prop(te,{-238,0,150},0,"Camp_Tent");S.prop(fi,{-218,0,106},0,"Camp_Fire");
    S.prop(la,{-222,0,97},40,"Camp_Bags1");S.prop(lb,{-220,0,118},-30,"Camp_Bags2");S.prop(ha,{-214,0,86},60,"Camp_Cart1");S.prop(hb,{-210,0,130},200,"Camp_Cart2");S.prop(cb,{-222,0,146},90,"Camp_Supply");S.prop(dr,{-222,0,156},0,"Camp_Drums");L.put(bd,{-240,0,79},8,"Camp_Bedding");
    // 길에 남은 짐
    S.prop(la,{-116.4,0,64},80,"Trail_Bags1");S.prop(hb,{-99.4,0,38},4,"Trail_Cart");S.prop(lb,{-66,0,-22},10,"Trail_Bags2");S.prop(ha,{-40,0,-14.5},70,"Trail_Cart2");
    // 용광로 홀 안쪽 구석: 먼저 온 사람들이 쉬던 자리
    L.put(bd,{-32.5,0,-88.5},90,"Hall_Bedding1");L.put(bd,{32.5,0,-88.5},270,"Hall_Bedding2");S.prop(la,{-33.8,0,-97.6},100,"Hall_Bags1");S.prop(lb,{34,0,-97.6},-80,"Hall_Bags2");S.prop(hb,{24,0,-86},100,"Hall_Cart");S.prop(cb,{16,0,-92},15,"Hall_Supply");
    // 막는 자리
    S.prop(sa,{34,0,-15},90,"Line_Bags1");S.prop(sb,{34,0,13},90,"Line_Bags2");S.prop(bar,{56,0,-10},8,"Line_Barrier1");S.prop(bar,{56,0,11},-6,"Line_Barrier2");S.prop(sa,{24,0,-68},0,"Line_Bags3");S.prop(sb,{-26,0,-68},0,"Line_Bags4");S.prop(cb,{29,0,-62},0,"Line_Supply");S.prop(sa,{-90,0,-20},0,"Line_Bags5");S.prop(sb,{-85.5,0,18.5},90,"Line_Bags6");
    // 발전기와 바닥 전선
    S.prop(ge,{-139,0,150},0,"Power_Generator");S.prop(dr,{-130.5,0,146},0,"Power_Drums");
    L.put(groundcable("FAC_GroundCable_M08",{{{-139,0,142},{-138,0,128},{-168,0,126.5}},{{-139,0,142},{-128,0,124},{-121,0,121}},{{-121,0,121},{-98,0,116},{-97.6,0,80},{-97.6,0,58}},{{-97.6,0,58},{-97.2,0,26},{-70,0,25},{-34,0,18},{-31,0,17}},{{-31,0,17},{-34,0,-14},{-6.8,0,-36},{14,0,-36}},{{14,0,-36},{12,0,-60},{-16,0,-72}}}),{},0,"Power");

    // 차례로 켜지는 작업등. 피란길을 앞서 비춘다
    int o=0;auto tower=[&](P3 p,P3 aim){double y=shine(p,aim);S.prop(lm,p,y,"Lamp_"+std::to_string(o));lib.add(ml);P3 f=rotY(y)*P3{0,0,1};L.lamp("power",o++,false,ml.name,p,y,p+P3{0,18.8,0}+f*1.4,aim,cool,1500,105,78);};
    Mk off=atl("FAC_CableLamps_Off");std::map<string,Mk> cl;auto lamps=[&](const string& id,P3 a,P3 b,double sag,std::initializer_list<int> at){auto& m=cl.try_emplace(id,atl("FAC_CableLamps_"+id+"_Neon")).first->second;for(int i:at){double t=i/8.;P3 c=a+(b-a)*t-P3{0,4*sag*t*(1-t)+1.1,0};m.cyl(c-P3{0,.62,0},.7,.1,"warm",10,{.caps="-"});off.cyl(c-P3{0,.5,0},.62,.1,"glass",10,{.caps="-"});}};
    for(int s:{-1,1}){string k=s<0?"W":"E";for(double z:{34,52})lamps(k+"S",{s*119.6,20.4,z},{s*95.,17.6,z+1.5},.9,{4});for(double z:{-52,-36})lamps(k+"N",{s*119.6,20.4,z},{s*95.,17.6,z+1.5},.9,{4});for(double x:{160,130})lamps(k+"R",{s*x,20,-25},{s*x,20,25},1.6,{2,6});}
    L.put(off,{},0,"Street");for(auto& [k,m]:cl)lib.add(m);auto overhead=[&](const string& id,P3 at,double power,double range){L.lamp("power",o++,false,"FAC_CableLamps_"+id+"_Neon",{},0,at,{},warm,power,range,0);};
    Mk hl=wal("FAC_HallLamps_Neon");for(double z:{-16,5,20})hl.box({0,26.06,z},{1.1,.1,2.8},"warm",{.skip="+y"});lib.add(hl);
    auto bay=[&](double x){L.lamp("power",o++,false,hl.name,{x,0,-110},0,{x,25.4,-107},{x*.96,0,-105},warm,900,62,118);};auto depot=[&](int s){L.lamp("power",o++,false,"FAC_Base_Neon",{s*212.,0,0},s<0?0:180,{s*238.,18.4,0},{s*226.,0,0},warm,700,70,125);};
    lib.add(M.meshes.at("FAC_Base_Neon"));
    tower({-170,0,127},{-166,0,104});tower({-121,0,122},{-110,0,98});tower({-98.6,0,58},{-109,0,36});overhead("WS",{-107,16,43},190,46);overhead("WR",{-145,15.5,0},240,62);tower({-31,0,17.5},{-14,0,-4});tower({14,0,-36},{0,0,-50});tower({-16,0,-72},{2,0,-60});bay(-26);bay(0);bay(26);overhead("WN",{-107,16,-43},190,46);overhead("ES",{107,16,43},190,46);overhead("ER",{145,15.5,0},240,62);overhead("EN",{107,16,-43},190,46);depot(-1);depot(1);

    // 늘 켜져 있는 비상등과 쇳물, 화톳불
    struct E{P3 p;double yaw;};for(auto& e:{E{{-171,12.5,139.5},180},E{{-119.5,13.4,49},90},E{{-95.5,13.6,34},270},E{{-138,12.8,-24.5},0},E{{-75,12.6,29.5},180},E{{-54.5,12.8,-41},90},E{{54.5,12.8,41},270},E{{119.5,13.4,-49},270},E{{-24,27.7,-79.4},0},E{{24,27.7,-79.4},0}}){L.put(em,e.p,e.yaw,"Emergency");P3 f=rotY(e.yaw)*P3{0,0,1};L.bulb(e.p+f*2.2-P3{0,.6,0},amber,64,34);}
    for(int s:{-1,1}){L.bulb({s*22.,5,-112},hot,260,56);L.put(bc,{s*112.,80.6,160},0,"Emergency");}L.bulb({0,4,-102},hot,190,46);L.bulb({-218,4.8,106},fire,150,44);S.prop(fi,{-24,0,-78},0,"Hall_Fire");L.bulb({-24,4.8,-78},fire,120,38);

    L.look={{"sky",{{"high","#10161F"},{"low","#28313C"},{"ground","#0D0E10"},{"glow","#6A3A1E"},{"glowYaw",340},{"glowPower",.45},{"clouds",.55},{"cloudColor","#1B212A"},{"stars",.35},{"sunSize",.6}}},{"sun",{{"color","#9DB4D6"},{"power",.62},{"pitch",42},{"yaw",150},{"shadow",.65}}},
        {"ambient",{"#343F4E","#28303B","#181B20"}},{"fog",{{"color","#1C242E"},{"density",.0042}}},{"exposure",1.62},{"contrast",8},{"saturation",-16},{"tint","#EAF0FA"},{"bloom",.6},{"wet",.15},{"snow",0},{"weather","none"},{"views",Json::array()}};
    S.view("camp",{-196,9.5,96},{-232,4,112});S.view("alley",{-109,9.5,96},{-106,7,10});S.view("road",{-112,9.5,8},{-10,9,-10});S.view("line",{-22,9.5,8},{70,7,-6});S.view("hall",{6,9.5,-52},{-6,11,-120});S.view("refuge",{12,9.5,-104},{-30,4,-84});S.view("overview",{-200,110,150},{10,0,-40},58);
    L.save(out/"Field"/"Factory_M08.json","공장 지대 F-2 · 파수");
}
inline void generate(const fs::path& data,const fs::path& out){
    Map M(data/"maps"/"Factory.csv");Library lib;m02(lib,M,out);m08(lib,M,out);
    for(string s:{"WALL","ATL","GND"})for(string k:{"Color","Normal","Rough","Metal"}){Bytes b=read_file(data/"factory"/(s+"_"+k+".png"));write_file(out/"Field"/"Textures"/("FAC_"+s+"_"+k+".png"),b);if(k=="Color")lib.image("FAC_"+s,b);if(k=="Normal")lib.image("FAC_"+s+"_Normal",b);}
    lib.scene.save(out/"Field"/"Factory.glb");
}
} // namespace factory
