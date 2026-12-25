#pragma once
// 임무 상태에서만 쓰는 새 소품. 모양과 충돌체를 한곳에 적어 서로 어긋나지 않게 한다. 원점은 바닥 가운데, 사람 키는 약 3.5 스터드다.
#include "factory_map.hpp"
#include "nature.hpp"

namespace factory {
struct Block{P3 c,s;double yaw=0;const char* kind="low";const char* shape="B";};
struct Prop{MM m;vector<Block> b;};
inline double jit(Rng& r,double a){return r.uniform(-a,a);}
inline void bag(Mk& m,P3 c,P3 s,double yaw,const string& t,double b=.2){AT(m,c,yaw)parts::pillow(m,{},s,t,(uint32_t)(std::abs(c.x*7+c.z*13+s.x*31)*10),std::clamp(.62-b*.6,.3,.6),.16,20,12);}

// ------------------------------------------------------------ 보급로
// 마대 벽. 길이 10, 높이 3.5, 두께 2
inline Prop sandbags(int k){
    Mk m=atl(string("FAC_Sandbags_")+"AB"[k]);nature::sandbags(m,10,k?4:5,2,41+k*7);if(k)m.push({-2.4,2.72,0}),nature::sandbags(m,5,1,1,77),m.pop();return{{m},{{{0,1.75,.15},{10,3.5,2.1}}}};
}
// 검문소 초소. 5.4x8x5.4
inline Prop booth(){
    Mk m=wal("FAC_Booth"),n=wal("FAC_Booth_Neon"),s=atl("FAC_BoothSign");m.box({0,.25,0},{6.2,.5,6.2},"concD",{.05,"-y"});m.box({0,3.9,0},{5,6.9,5},"plate",{.1,"-y,+y"});m.box({0,7.6,0},{6,.7,6},"frameL",{.12,"","roofing"});
    for(int a=0;a<360;a+=90)FRAME(m,0,0,a,2.5){for(int e:{-1,1})m.box({e*2.35,3.9,.06},{.4,6.9,.16},"frame",{.skip="-z,-y"});if(a==180){m.rect(-1.1,.5,2.2,5,"door",.05);m.rect(1.25,3.4,.9,2.4,"off0",.05);}else{m.box({0,4.7,.05},{4.2,2.9,.12},"frame",{.skip="-z,+z"});m.rect(-1.95,3.4,1.95,2.6,"win1",.09);m.rect(0,3.4,1.95,2.6,"win2",.09);m.box({0,3.1,.2},{4.2,.18,.5},"frameL",{.skip="-z"});}m.box({0,1.35,.08},{4.4,1.1,.12},"caution",{.skip="-z"});}
    FRAME(s,0,0,0,2.5)s.rect(-2.2,.85,4.4,1,"stripe",.16);FRAME(s,0,0,0,3){s.box({0,8.9,-.3},{4.6,1.7,.3},"dark",{.skip="-y"});s.rect(-2.2,8.15,4.4,1.5,"f2",-.14);}
    m.box({0,7.1,2.9},{2.6,.22,.4},"dark",{.skip="-z"});n.box({0,6.95,2.9},{2.2,.1,.3},"warm",{.skip="+y"});return{{m,n,s},{{{0,4,0},{5.6,8,5.6},0,"wall"}}};
}
// 올라간 차단봉. 받침은 원점, 봉은 +X 쪽으로 68도 들려 있다
inline Prop boom(){
    Mk m=atl("FAC_Boom");m.box({0,.2,0},{2.2,.4,2.2},"concD",{.05,"-y"});m.box({0,1.9,0},{1.3,3.2,1.3},"caution",{.12,"-y"});m.box({0,1.7,0},{1.36,.5,1.36},"black",{.skip="-y,+y"});m.cyl({0,3.3,0},.42,1.8,"frame",12,{.axis='z'});
    double c=std::cos(rad(68)),s=std::sin(rad(68));P3 d{c,s,0},o{0,3.3,.85};for(int i=0;i<9;i++)m.beam(o+d*(1.6*i-.2),o+d*(1.6*i+1.4),.42,i%2?"white":"red",.3);m.beam(o-d*2.2,o-d*.2,.5,"frame",.4);m.box(o-d*2.4,{1.2,1.1,.8},"dark",{.1});m.cyl({0,4.2,0},.28,.5,"red",10);
    return{{m},{{{0,1.8,0},{2,3.6,2}}}};
}
// 길 표지. dir 0 위, 90 왼쪽, 270 오른쪽(화살표가 앞(+Z)에서 볼 때). mark는 아틀라스 칸
inline Prop roadsign(const string& id,const string& mark,double dir,const string& bg="signG"){
    Mk m=atl("FAC_RoadSign_"+id);for(int s:{-1,1}){m.box({s*2.6,5.1,0},{.4,10.2,.4},"frameL",{.skip="-y"});m.box({s*2.6,.3,0},{1.3,.6,1.3},"concD",{.05,"-y"});}
    m.box({0,8.6,.3},{7.4,3.7,.24},bg,{.06});m.box({0,8.6,.12},{7.6,3.9,.16},"white",{.skip="+z"});m.rect(-3.4,7.05,3.1,3.1,mark,.44);
    double c=std::cos(rad(dir)),s=std::sin(rad(dir));auto q=[&](double x,double y){return P3{1.75+x*c-y*s,8.6+x*s+y*c,.44};};m.poly({q(-.35,-1.35),q(.35,-1.35),q(.35,.2),q(-.35,.2)},"white",{0,0,1});m.poly({q(-1.1,.15),q(1.1,.15),q(0,1.4)},"white",{0,0,1});
    return{{m},{{{0,8.6,.2},{7.6,3.9,.6},0,"wall"},{{-2.6,3.3,0},{.8,6.6,.8},0,"wall"},{{2.6,3.3,0},{.8,6.6,.8},0,"wall"}}};
}
inline Mk cone(){Mk m=atl("FAC_Cone");m.box({0,.08,0},{1.1,.16,1.1},"black",{.skip="-y"});m.cyl({0,.85,0},.4,1.4,"orange",10,{.r2=.1,.caps="+"});m.cyl({0,.9,0},.33,.34,"white",10,{.r2=.25,.caps=""});return m;} // 허리 아래 높이라 충돌은 없다
inline void wcrate(Mk& m,P3 c,P3 s,double yaw,const string& t="crate"){AT(m,c,yaw){m.box({},s,t);for(int a:{-1,1})for(int b:{-1,1})m.box({a*(s.x/2-.12),0,b*(s.z/2-.12)},{.34,s.y+.06,.34},t=="crate"?"woodD":"dark",{.skip="-y"});}}
// 보급 상자 더미. 0 큰 나무 상자, 1 강철 상자와 천을 덮은 더미
inline Prop crates(int k){
    Mk m=atl(string("FAC_Supply_")+"AB"[k]);Prop p;
    if(k==0){for(double x:{-2.3,2.3})m.box({x,.25,0},{4.4,.5,4.6},"planks",{.skip="-y",.side="woodD"});wcrate(m,{-2.3,2.6,0},{4.1,4.2,4.2},0);wcrate(m,{2.4,2.6,.1},{4.1,4.2,4.1},0);wcrate(m,{-.6,6.4,0},{3.8,3.4,3.9},7);p.b={{{0,2.35,0},{9,4.7,4.6},0,"wall"},{{-.6,6.4,0},{4,3.5,4.1},7,"wall"}};}
    else{m.box({0,.25,0},{6.4,.5,5},"planks",{.skip="-y",.side="woodD"});for(int i=0;i<3;i++)for(int j=0;j<2;j++){double x=-2.05+2.05*i,y=1.2+1.4*j;if(i==2&&j==1)continue;m.box({x,y,0},{1.95,1.3,4.4},"greenD",{.08,"-y"});for(int s:{-1,1})m.box({x,y+.1,s*2.22},{.7,.3,.1},"steel");m.box({x,y+.36,0},{2.,.1,4.46},"green",{.skip="+y,-y"});}
        m.box({2.05,2.5,0},{1.7,1.1,3.2},"crate",{.05,"-y"});m.box({-1.,3.5,0},{3.9,.5,4.5},"tarpc",{.bevel=.18,.skip="-y",.side="tarp"});m.beam({-2.9,3.3,-1.2},{.95,3.3,-1.2},.12,"black");p.b={{{0,1.9,0},{6.4,3.8,5}}};}
    p.m={m};return p;
}
inline Prop drums(){ // 연료통 넷
    Mk m=atl("FAC_Drums");m.box({0,.2,0},{4.4,.4,4.4},"planks",{.skip="-y",.side="woodD"});static const char* C[]={"blueD","redD","blueD","greenD"};int i=0;
    for(int a:{-1,1})for(int b:{-1,1}){const char* c=C[i++];P3 o{a*1.05,2.,b*1.05};m.cyl(o,.98,3.2,c,14,{.caps="+"});for(double y:{-.55,.55,1.55})m.cyl(o+P3{0,y,0},1.03,.14,"frame",14,{.caps=""});m.cyl(o+P3{.45,1.62,.3},.18,.12,"steel",8,{.caps="+"});}
    return{{m},{{{0,1.8,0},{4.4,3.6,4.4}}}};
}
// 짐받이 트레일러. 길이 24, 폭 8. 옆 판이 바닥 가까이까지 내려와 밑으로 총알이 새지 않는다. k: 0 천을 덮은 짐, 1 상자와 코일
inline Prop flatbed(int k){
    Mk m=atl(string("FAC_Flatbed_")+"AB"[k]);m.box({0,4.1,0},{8,.7,24},"planks",{.skip="-y",.side="frame"});for(int s:{-1,1}){m.box({s*3.2,3.4,0},{.7,.8,23.4},"dark",{.skip="+y"});m.box({s*3.75,2.4,-3.4},{.3,3.,9},"frameL",{.05});}
    for(double z:{5.4,8.6})for(int s:{-1,1})parts::tyre(m,{s*3.05,1.65,z},1.65,1.5,'x',"Paint 4C5048 r.5");
    for(int s:{-1,1}){m.box({s*2.2,1.7,-9.6},{.6,3.4,.6},"frameL",{.skip="+y"});m.box({s*2.2,.15,-9.6},{1.5,.3,1.5},"steel",{.skip="-y"});m.box({s*3.6,2.3,7},{.5,.3,7.2},"dark");m.box({s*3.2,3.4,12.05},{.9,.5,.2},"red");}
    m.box({0,2.1,3.2},{6,2.6,.5},"dark");m.box({0,2.1,-7.9},{6.6,3.4,.4},"frameL");m.box({0,6.2,-11.7},{7.8,3.6,.4},"frame",{.05,"-y"});for(double x:{-2.6,0.,2.6}){m.box({x,6.2,-11.45},{.4,3.5,.2},"frameL",{.skip="-z,-y"});m.box({x*1.3,6.2,-11.95},{.5,3.6,.14},"frameL",{.skip="+z,-y"});}m.box({0,4.7,-11.95},{7.8,.6,.16},"hazard",{.skip="+z"});m.box({0,3.6,12.1},{7.6,.9,.3},"hazard");
    craft::trailerFit(m);Prop p;if(k==0){parts::pillow(m,{0,7.1,.6},{7.1,5.5,20.2},"tarpc",19,.16,.05,64,26);for(int i=0;i<6;i++){double z=-7.4+3.2*i;for(int s:{-1,1})m.beam({s*3.56,4.5,z},{s*3.56,9.3,z},.12,"black");m.beam({-3.1,9.8,z},{3.1,9.8,z},.12,"black");}p.b={{{0,2.25,0},{8,4.5,24},0,"wall"},{{0,7.1,.6},{7.1,5.3,20.1},0,"wall"},{{0,6.2,-11.7},{7.8,3.6,.5},0,"wall"}};}
    else{wcrate(m,{-1.7,6.5,-8},{3.4,4,4.6},0);wcrate(m,{1.9,6.2,-8.2},{3.3,3.4,4.2},4);wcrate(m,{0,6.6,-2.8},{5.6,4.2,4.8},0);AT(m,{0,4.45,6},90)goods(m,0,0,0);p.b={{{0,2.25,0},{8,4.5,24},0,"wall"},{{0,6.4,-5.6},{7.2,4.4,10.6},0,"wall"},{{0,7.4,6},{6,6,8},0,"wall"},{{0,6.2,-11.7},{7.8,3.6,.5},0,"wall"}};}
    p.m={m};return p;
}
// 큰 천막. 14x9x18, 앞뒤가 닫혀 있다
inline Prop tent(){
    Mk m=atl("FAC_Tent");const double w=7,h=5.5,t=9,l=9;for(int s:{-1,1}){P3 n=unit({t-h,w,0});n.x*=s;auto rib=[](double z){return std::abs(std::sin(PI*(z+9)/6));};auto wr=[&](double a,double b){return .16*(nature::noise3({a*1.1,b*.7,s*5.},9)-.5);};parts::drape(m,[&](double u,double v){double z=-l+2*l*u;return P3{s*(w-.16*rib(z)*std::sin(PI*v)+wr(z*1.4,v*3)*std::sin(PI*v)),h*v,z};},48,8,{(double)s,0,0},"tarpc","tarp");parts::drape(m,[&](double u,double v){double z=-(l+.4)+2*(l+.4)*u;return P3{s*(w+.5)*(1-v),h-.25+(t+.3-h)*v,z}-n*(.34*rib(z)*std::sin(PI*std::min(1.,v*1.02))+wr(z,v*8)*(1-v*.8));},54,14,n,"tarpc","tarp");
        parts::drape(m,[&](double u,double v){double x=-w+2*w*u,top=h+(t-h)*(1-std::abs(x)/w);return P3{x,v*top,s*(l+.10*std::sin(PI*v)*(nature::noise3({x*.6,v*4,s*3.},4)-.5)*3)};},36,12,{0,0,(double)s},"tarpc","tarp");parts::drape(m,[&](double u,double v){double x=-2.2+4.4*u;return P3{x,.05+6.35*v,s*(l+.22+.10*std::sin(x*7.5+v*.8)*(1-v*.6))};},44,6,{0,0,(double)s},"Canvas 565C45","tarp");m.box({0,3.2,s*(l+.13)},{.16,6.4,.1},"black",{.skip="-y"});m.beam({0,t+.1,s*(l+.45)},{0,t-.9,s*(l+.3)},.24,"woodD");
        for(double z:{-9.,-3.,3.,9.}){m.beam({s*(w+.02),0,z},{s*(w+.02),h,z},.2,"woodD");m.beam({s*(w+.4),h-.2,z},{s*(w+2.4),.1,z},.07,"stone");m.box({s*(w+2.4),.2,z},{.2,.5,.2},"woodD",{.skip="-y"});}}
    m.beam({0,t+.12,-l-.5},{0,t+.12,l+.5},.2,"tarp");return{{m},{{{0,2.75,0},{14,5.5,18},0,"wall"},{{-3.5,7.25,0},{18,3.5,7},90,"wall","W"},{{3.5,7.25,0},{18,3.5,7},270,"wall","W"}}};
}
// 이동 조명탑. 앞(+Z)을 비춘다. 불이 들어온 면은 따로 있는 _Neon 메시
inline Prop mast(){
    Mk m=atl("FAC_LightMast");m.box({0,2.1,-1},{3.4,2.4,5},"craneD",{.15,"-y"});m.box({0,2.2,-1},{3.5,.4,5.1},"dark",{.skip="+y,-y"});m.rect(-1.2,1.3,2.4,1.5,"grating",1.53);m.box({0,3.4,-1.6},{1.2,.3,2},"dark");
    for(int s:{-1,1}){parts::tyre(m,{s*1.75,.9,-1.6},.9,.6,'x',"Paint 4C5048 r.5");for(int e:{-1,1}){m.beam({s*1.5,1.2,-1+e*2.2},{s*2.9,.3,-1+e*3.},.3,"frame");m.box({s*2.9,.12,-1+e*3.},{.9,.24,.9},"steel",{.skip="-y"});}}
    m.cyl({0,9.6,0},.34,13,"frameL",10,{.caps=""});m.cyl({0,16.8,0},.24,6,"steel",10);m.cyl({0,3.6,0},.6,1.2,"frame",10);m.box({0,19.4,0},{6.4,.3,.4},"frame",{.05});
    for(int i=0;i<4;i++){double x=-2.4+1.6*i;m.push({x,19.4,.2},rotX(28));m.box({0,.1,.35},{1.4,1.3,.8},"dark",{.12,"+z"});m.box({0,.1,.72},{1.46,1.36,.1},"frame",{.skip="+z,-z"});m.rect(-.62,-.45,1.24,1.1,"glass",.72);m.pop();}
    return{{m},{{{0,1.7,-1},{4,3.4,5.4}},{{0,10,0},{.9,20,.9},0,"wall"}}}; // 불 켜진 면은 mastlight()
}
inline Mk mastlight(){Mk n=atl("FAC_LightMast_Neon");for(int i=0;i<4;i++){n.push({-2.4+1.6*i,19.4,.2},rotX(28));n.rect(-.62,-.45,1.24,1.1,"warm",.8);n.pop();}return n;}
// 발전기. 8x7x14
inline Prop generator(){
    Mk m=wal("FAC_Generator");m.box({0,.5,0},{8,1,14},"concD",{.1,"-y"});m.box({0,4,0},{7.2,6,13},"plate",{.15,"-y","roofing","frameL"});
    for(int a:{90,270})FRAME(m,0,0,a,3.6){for(double x:{-4.2,-.6}){m.box({x,4.1,.06},{3.3,3.9,.12},"frame",{.skip="-z,+z"});m.rect(x-1.5,2.3,3,3.6,"louver",.08);}m.rect(1.9,1.4,1.8,3.4,"ebox",.06);m.rect(3.9,1.2,2.2,4.4,"door",.06);m.box({0,6.4,.06},{12.6,.5,.12},"caution",{.skip="-z"});}
    for(double z:{-4.,-1.4}){m.cyl({1.6,8.2,z},.5,2.6,"soot",10,{.caps=""});m.cyl({1.6,9.4,z},.6,.3,"black",10);}for(int a:{0,180})FRAME(m,0,0,a,6.5){m.rect(-2.4,1.6,4.8,4.4,"grate",.05);m.box({0,1.2,.05},{7,.4,.1},"caution",{.skip="-z"});}
    craft::gensetFit(m,3.6,6.5,1.,7.);
    return{{m},{{{0,3.6,0},{8,7.2,14},0,"wall"}}};
}

// 지게차. 앞(갈퀴)이 +Z, 충돌 3.4x5.6x7
inline Prop forklift(){Mk m=atl("FAC_Forklift");craft::forklift(m,.35,"Paint C08A2A r.5","F2");return{{m},{{{0,2.8,-.9},{3.4,5.6,7},0,"low"}}};}
// ------------------------------------------------------------ 피란 흔적
// 천을 걸친 낮은 천막. 7x4.6x8. 앞(+Z)이 열려 속의 이부자리가 보인다
inline Prop shelter(int k){
    static const char* T[]={"tarp","blue","lag"};static const char* D[]={"sootD","blueD","lagD"};Mk m=atl(string("FAC_Shelter_")+"ABC"[k]);const double w=3.5,h=4.6,l=4;Rng r(60+k);
    for(int s:{-1,1}){P3 n=unit({h,w,0});n.x*=s;double e=s*(w+.25);parts::drape(m,[&](double u,double v){double z=-l-.15+2*(l+.15)*u;double c=.5+.5*std::cos(2*PI*(u*2));return P3{e*(1-v),.05+(h-.02)*v,z}-n*(.26*std::sin(PI*v)*(1-.55*c)+.16*(nature::noise3({z*.9,v*5,k*3.+s},7)-.5)*std::sin(PI*std::min(1.,v+.08)));},28,12,n,T[k],D[k]); // 겉과 속
        m.beam({s*w,.1,s>0?l:-l},{0,h,s>0?l:-l},.2,"woodD");m.beam({-s*w,.1,s>0?l:-l},{0,h,s>0?l:-l},.2,"woodD");m.beam({0,h,s*l},{0,.1,s*(l+2.)},.06,"stone");for(double z:{-3.6,0.,3.6})m.box({s*(w+.25),.2,z},{.7,.4,.7},"stone",{.1,"-y"});}
    m.beam({0,h+.05,-l-.2},{0,h+.05,l+.2},.22,"woodD");m.poly({{-w,0,-l+.1},{w,0,-l+.1},{0,h-.1,-l+.1}},D[k],{0,0,1});m.poly({{-w,0,-l+.05},{w,0,-l+.05},{0,h-.1,-l+.05}},T[k],{0,0,-1});
    m.box({-1.2,.12,.2},{1.9,.24,6},k==1?"redD":"greenD",{.08,"-y"});m.box({1.2,.12,-.2},{1.9,.24,6},k==2?"blueD":"brick",{.08,"-y"});bag(m,{-1.2,.42,-2.3},{1.5,.4,.9},jit(r,10),"offwhite",.14);bag(m,{1.2,.42,-2.5},{1.5,.4,.9},jit(r,10),"lag",.14);bag(m,{1.1,.4,1.},{2.,.34,2.6},jit(r,12),"tarp",.12);
    return{{m},{{{-1.75,2.3,0},{8,4.6,3.6},90,"wall","W"},{{1.75,2.3,0},{8,4.6,3.6},270,"wall","W"}}};
}
// 짐수레. 3.6x3.6x6.6
inline Prop cart(int k){
    Mk m=atl(string("FAC_Handcart_")+"AB"[k]);Rng r(70+k);m.box({0,1.55,0},{2.8,.2,5},"planks",{.side="woodD"});for(int s:{-1,1}){m.cyl({s*1.6,1.1,.2},1.1,.24,"woodD",14,{.axis='x'});m.cyl({s*1.6,1.1,.2},.85,.28,k?"tire":"wood",14,{.axis='x'});m.cyl({s*1.6,1.1,.2},.22,.4,"steel",8,{.axis='x'});m.box({s*1.32,2.05,0},{.12,.8,4.9},"wood");m.beam({s*1.2,1.55,2.4},{s*1.1,2.3,4.4},.18,"woodD");m.beam({s*1.1,1.5,-2.2},{s*1.1,.05,-2.3},.16,"woodD");}
    m.beam({-1.1,2.3,4.4},{1.1,2.3,4.4},.18,"woodD");m.cyl({0,1.1,.2},.12,3.2,"frame",8,{.axis='x'});m.box({0,2.05,-2.45},{2.7,.8,.12},"wood");
    if(k==0){bag(m,{-.5,2.35,-1.3},{1.5,1.3,1.7},jit(r,8),"brick",.2);bag(m,{.65,2.2,-.9},{1.1,1.,2.2},jit(r,8),"blueD",.15);m.cyl({0,2.3,1.1},.55,2.4,"offwhite",10,{.axis='x'});m.cyl({.1,3.1,-.4},.5,2.3,"greenD",10,{.axis='x'});bag(m,{0,2.1,2.},{2.2,.8,.7},0,"wood",.08);}
    else{wcrate(m,{0,2.5,-1.2},{2.2,1.7,1.9},5);bag(m,{.2,2.25,.8},{2.1,1.1,1.6},jit(r,10),"tarp",.25);bag(m,{-.2,3.1,.6},{1.6,.7,1.4},jit(r,20),"red",.22);}
    return{{m},{{{0,1.75,.7},{3.7,3.5,7.6}}}};
}
// 짐 더미. 여행 가방, 보따리, 물통
inline Prop luggage(int k){
    Mk m=atl(string("FAC_Luggage_")+"AB"[k]);Rng r(80+k);auto kase=[&](P3 c,P3 s,double yaw,const string& t){AT(m,c,yaw){m.box({},s,t,{.1});m.box({0,s.y/2+.12,0},{.6,.16,.12},"dark");for(int e:{-1,1})m.box({e*s.x*.28,0,0},{.12,s.y+.05,s.z+.05},"woodD");}};
    if(k==0){kase({-1.3,.75,0},{2.,1.5,.8},12,"brick");kase({-.9,.6,1.1},{1.8,1.2,.7},-8,"blueD");kase({.9,.35,.2},{2.2,.7,1.5},20,"wood");kase({.8,1.,.3},{1.8,.6,1.3},-4,"greenD");bag(m,{1.2,.55,-1.2},{1.6,1.1,1.3},30,"tarp",.3);bag(m,{-.4,.45,-1.3},{1.4,.9,1.2},-15,"redD",.28);}
    else{bag(m,{-1.,.6,-.4},{1.8,1.2,1.5},15,"lagD",.32);bag(m,{.8,.55,-.7},{1.6,1.1,1.4},-20,"brick",.3);m.cyl({-.6,.35,1.1},.35,2.2,"offwhite",10,{.axis='x'});m.cyl({-.6,1.,.9},.32,2.,"greenD",10,{.axis='x'});for(double x:{1.,1.75}){m.box({x,.65,.8},{.6,1.3,1.},"blue",{.1,"-y"});m.cyl({x,1.4,1.},.14,.2,"black",8);}kase({1.9,.5,-.3},{.6,1.,1.6},10,"redD");}
    return{{m},{{{0,.8,0},{4.8,1.7,3.8}}}};
}
inline Mk bedding(){ // 바닥에 펼친 담요. 낮아서 밟고 지나간다
    Mk m=atl("FAC_Bedding");Rng r(90);static const char* T[]={"blueD","brick","greenD","lag"};for(int i=0;i<4;i++){double x=-4.2+2.8*i;m.push({x,.1,jit(r,.5)},jit(r,7));m.box({},{2.1,.2,5.4},T[i],{.07,"-y"});m.box({0,.16,-2.1},{1.6,.3,.9},"offwhite",{.1,"-y"});m.box({.1,.14,.8},{2.2,.18,2.6},T[(i+1)%4],{.06,"-y"});m.pop();}return m;
}
// 드럼통 화톳불
inline Prop firebarrel(){
    Mk m=atl("FAC_FireBarrel"),n=atl("FAC_FireBarrel_Neon");m.cyl({0,1.45,0},.95,2.9,"rust",14,{.caps=""});for(double y:{.9,1.9,2.85})m.cyl({0,y,0},1.,.14,"oxideD",14,{.caps=""});n.cyl({0,2.55,0},.86,.1,"molten",14,{.caps="+"});
    for(int i=0;i<7;i++)FRAME(m,0,0,51.4*i+10,.93)FRAME(n,0,0,51.4*i+10,.93){double y=i%2?.55:1.3;n.rect(-.16,y,.32,.42,"molten",.03);} // 옆구리의 바람구멍
    {Rng r(12);for(int i=0;i<15;i++){double a=r.uniform(0,2*PI),q=r.uniform(.05,.6),h=(1.05-q*.9)*r.uniform(1.5,2.5),w=r.uniform(.12,.24),ph=r.uniform(0,6),f=r.uniform(0,PI);P3 S{std::cos(f),0,std::sin(f)},N=P3{-S.z,0,S.x},b{q*std::cos(a),2.55,q*std::sin(a)};auto P=[&](int k,double e){double t=k/8.;double wd=w*std::sin(PI*std::pow(t*.86+.14,.62))*(1-t*.55);if(k==8)wd=0;P3 lean{.24*std::sin(ph+t*3.4)*t-b.x*t*.55,0,.24*std::cos(ph*1.7+t*3.1)*t-b.z*t*.55};return b+P3{0,h*t,0}+lean+S*(wd*e);};
        for(int k=0;k<8;k++)for(int e:{1,-1}){string t=k<5?"amber":"molten";if(k<7)n.poly({P(k,-1),P(k,1),P(k+1,1),P(k+1,-1)},t,N*(double)e);else n.poly({P(k,-1),P(k,1),P(8,0)},t,N*(double)e);}}} // 불꽃: 가늘게 휘어 오르는 혀
    for(int i=0;i<4;i++){P3 a=pol(.5,90*i+20,2.4),b=pol(.8,90*i+200,3.3);m.beam(a,b,.22,"woodD");}return{{m,n},{{{0,1.5,0},{2,3,2},0,"low","C"}}};
}
// 벽에 다는 비상등(등 뒤가 벽). 늘 켜져 있다
inline MM emlight(){Mk m=atl("FAC_EmLight"),n=atl("FAC_EmLight_Neon");m.box({0,0,.1},{2.2,1.2,.2},"frameL",{.skip="-z"});m.box({0,.55,.4},{2.2,.14,.6},"dark",{.skip="-z"});for(double x:{-.95,0.,.95})m.beam({x,-.5,.62},{x,.5,.62},.07,"dark");for(double y:{-.45,0.})m.beam({-1.,y,.62},{1.,y,.62},.07,"dark");n.box({0,0,.35},{1.7,.7,.4},"amber",{.1,"-z"});return{m,n};}
inline Mk beacon(){Mk n=atl("FAC_Beacon_Neon");n.cyl({0,.5,0},.7,1.,"red",12);return n;}
} // namespace factory
