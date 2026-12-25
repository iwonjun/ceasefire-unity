#pragma once
// 시가지 C-7의 세 상태: M06 돌아온 도시(전쟁으로 무너진 낮), M07 10월의 밤(온전한 정전 밤), End 결말(며칠 뒤 어두운 밤).
// 길과 거점은 그대로 두고 소품과 건물 상태만 바꾼다. M07은 서쪽에서 동쪽으로, M06은 같은 길을 동쪽에서 서쪽으로 지난다.
#include "city_ruin.hpp"

namespace city {
// ------------------------------------------------------------ 이야기 소품
inline Mk sedan(int k){
    static const char* C[]={"Paint 56626D r.3","Paint BDBBB3 r.3","Paint 6B3532 r.3","Paint 303D49 r.3","Paint 7B8877 r.3"};Mk m=atl(string("CTY_Sedan_")+char('A'+k));const string c=C[k],gl="Glass 1B2429",dk="Paint 1A1C1E r0";
    carBody(m,{{-7.3,2.25,1.3,2.05,.03},{-7.12,2.62,1.05,2.42,.08},{-6.5,2.9,.92,2.78,.15},{-4.8,3.04,.86,3.08,.2},{-3.,3.06,.85,3.28,.14},{0,3.08,.85,3.34,.05},{3.6,3.06,.85,3.38,.1},{5.6,3.,.9,3.34,.17},{6.85,2.84,1.02,3.16,.12},{7.25,2.4,1.3,2.75,.04}},bodyProf(),4,[&](double,int,double){return c;});
    static const Prof2 F={{1.09,0},{1.05,.28},{.99,.62},{.95,.84},{.88,.955},{.76,1.},{.4,1.},{0,1.}};carBody(m,{{-3.5,2.52,3.1,3.3,.02},{-2.5,2.52,3.1,4.12,.08},{-1.3,2.46,3.1,4.98,.14},{-.4,2.42,3.1,5.2,.15},{1.5,2.42,3.1,5.2,.15},{2.8,2.45,3.1,4.88,.13},{4.,2.5,3.1,4.0,.08},{4.9,2.52,3.1,3.35,.02}},F,6,[&](double z,int q,double slope)->string{bool side=q<4;if(side){if(q==3||q==0)return c;if(z<-2.75||z>3.45)return c;if(z>.62&&z<.95)return c;if(z>2.55&&z<2.85)return c;return gl;}if(q==4)return c;return std::abs(slope)>.30&&z>-3.3&&z<4.6?gl:c;});
    for(int s:{-1,1}){for(double z:{-4.7,4.55}){arch(m,s*3.05,z,1.42,c);wheel(m,s*2.72,1.15,z,1.15,.8);}
        for(double z:{-2.35,.78,3.05}){Pts p;for(auto& q:{std::array<double,2>{.972,.12},{1.002,.36},{1.003,.6},{.978,.84}})p.push_back({s*(3.07*q[0]+.012),.85+2.48*q[1],z+(z>3?(q[1]-.5)*-.5:0)});m.hose(p,.022,dk,0,false,4);}m.hose({{s*3.075,1.12,-2.35},{s*3.075,1.12,3.0}},.022,dk,0,false,4);
        for(double z:{.35,2.7})m.box({s*3.09,2.72,z-.1},{.08,.13,.55},"Steel 9AA0A4",{.03});m.box({s*1.95,2.12,-7.02},{1.25,.42,.5},"Glass C9CCC4",{.12});m.box({s*1.95,2.12,-7.08},{1.37,.54,.34},dk,{.12});m.box({s*2.05,2.52,7.05},{1.15,.42,.42},"Paint 7E1F1B r0",{.1});m.box({s*1.95,1.3,-7.32},{.5,.2,.1},"Glass B9803A",{.03});
        parts::pillow(m,{s*3.42,3.62,-2.35},{.42,.42,.62},c,k*3+(s>0),.7,.0,12,8);m.beam({s*3.0,3.42,-2.3},{s*3.3,3.55,-2.35},.1,dk);m.hose({{s*.25,3.36,-3.3},{s*1.75,3.98,-2.62}},.025,dk,0,false,4);}
    m.box({0,1.95,-7.28},{2.5,.42,.16},dk,{.05});for(int i=0;i<4;i++)m.box({0,1.8+i*.1,-7.37},{2.4,.03,.04},"Steel 8C9196",{.bevel=-1});m.box({0,1.32,-7.22},{4.9,.55,.42},"Paint 2B2E30 r0",{.16});m.box({0,1.42,7.2},{4.9,.62,.36},"Paint 2B2E30 r0",{.16});m.box({0,1.35,-7.45},{1.5,.42,.05},"Paint C9C7BC r.2",{.02});m.box({0,2.2,7.2},{1.5,.42,.12},"Paint C9C7BC r.2",{.02});m.box({0,.82,0},{4.8,.24,13.2},dk,{.bevel=-1});m.cyl({1.7,.9,7.2},.11,.6,"Steel 7C8185",10,{.axis='z'});m.hose({{-1.9,3.4,5.2},{-1.95,5.6,5.9}},.02,dk,0,false,4);return m;
}
inline Mk van(){
    Mk m=atl("CTY_Van");const string c="Paint BFBAA8 r.35",gl="Glass 1B2429",dk="Paint 1A1C1E r0";static const Prof2 F={{.86,0},{.965,.04},{.995,.18},{1,.4},{.995,.62},{.975,.82},{.945,.93},{.87,.985},{.6,1.},{0,1.}};
    carBody(m,{{-7.45,2.7,1.2,2.9,.03},{-7.2,3.,1,3.35,.08},{-6.4,3.14,.92,3.72,.12},{-5.7,3.2,.9,4.25,.1},{-4.6,3.2,.9,6.1,.1},{-3.8,3.2,.9,6.8,.12},{-2.,3.2,.9,6.92,.12},{6.6,3.2,.9,6.92,.12},{7.25,3.1,.95,6.75,.08},{7.42,2.95,1.1,6.5,.03}},F,4,[&](double z,int q,double slope)->string{if(q>=6&&slope>1.&&z<-4.2)return gl;if(z>-4.4&&z<-1.9&&(q==4||q==5))return gl;return c;});
    for(int s:{-1,1}){for(double z:{-4.9,4.9}){arch(m,s*3.17,z,1.45,c);wheel(m,s*2.85,1.2,z,1.2,.8);}for(double z:{-1.6,-4.55,2.2}){m.hose({{s*3.12,1.1,z},{s*3.215,2.2,z},{s*3.215,4.6,z},{s*3.12,6.1,z}},.022,dk,0,false,4);}m.hose({{s*3.215,4.3,-1.5},{s*3.215,4.3,6.8}},.03,"Steel 8C9196",0,false,4);m.box({s*3.23,3.4,-2.2},{.1,.15,.6},"Steel 9AA0A4",{.03});m.box({s*2.35,2.72,-7.18},{1.,.55,.45},"Glass C9CCC4",{.12});m.box({s*2.75,4.2,7.36},{.34,1.7,.2},"Paint 7E1F1B r0",{.05});parts::pillow(m,{s*3.72,4.7,-4.7},{.4,.95,.3},dk,s+4,.7,0,12,8);m.beam({s*3.2,4.5,-4.5},{s*3.6,4.6,-4.65},.1,dk);m.hose({{s*.3,3.95,-6.1},{s*1.9,5.1,-5.25}},.03,dk,0,false,4);}
    m.box({0,2.62,-7.42},{2.9,.5,.16},dk,{.05});m.box({0,1.4,-7.36},{5.9,.75,.42},"Paint 2B2E30 r0",{.18});m.box({0,1.4,7.4},{5.9,.6,.36},"Paint 2B2E30 r0",{.16});m.box({0,1.5,-7.6},{1.5,.42,.05},"Paint C9C7BC r.2",{.02});m.box({0,3.9,7.44},{.05,5,.05},dk);for(int s:{-1,1})m.box({s*1.35,5.3,7.43},{1.9,1.3,.06},gl,{.02});for(double z:{0.,3.6}){m.box({0,7.16,z},{5.6,.12,.2},"Steel 7C8185",{.03});for(int s:{-1,1})m.box({s*2.7,7.05,z},{.14,.24,.2},"Steel 7C8185",{.03});}for(int s:{-1,1})m.poly(s>0?Pts{{3.222,2.0,6.6},{3.222,2.0,-1.4},{3.222,2.5,-1.4},{3.222,2.5,6.6}}:Pts{{-3.222,2.0,-1.4},{-3.222,2.0,6.6},{-3.222,2.5,6.6},{-3.222,2.5,-1.4}},"signB",{(double)s,0,0});return m;
}
// 불탄 차. 판마다 녹이나 그을음 색으로 바꾼다
inline Mk burnt(const Mk& src,const string& name,int seed){
    Mk m=atl(name);Rng r(seed);for(auto& q:polys(src)){P3 lo,hi;bounds(q,lo,hi);bool glass=isGlass(q);if(glass&&r.random()<.7){recolor(q,"black");emit(m,q);continue;}
        if(hi.y-lo.y>2.9&&hi.y-lo.y<3.8&&std::max(hi.x-lo.x,hi.z-lo.z)>7){recolor(q,lo.y>4.5?"black":"rustD");emit(m,q);continue;} // 버스 창 띠
        P3 e=(lo+hi)*.5;double a=nature::fbm3({e.x*.45,e.y*.6,e.z*.4},3,seed*7);recolor(q,a<.40?"black":a<.49?"dark":a<.6?"rustD":"rust");emit(m,q);}
    return m;
}
inline MM busStop(){
    Mk m=atl("CTY_BusStop"),n=atl("CTY_BusStop_Neon");
    for(double x:{-7.,-2.4,2.4,7.}){m.box({x,4.4,1.7},{.3,8.8,.3},"frame");m.box({x,.2,1.7},{.8,.4,.8},"dark");}for(double x:{-7.,7.})m.box({x,4.4,-1.6},{.3,8.8,.3},"frame");
    m.box({0,8.95,0},{15.4,.45,4.6},"frame",{.1});m.box({0,9.25,0},{14.6,.2,3.9},"slate",{.skip="-y"});m.box({0,8.6,-2.2},{15,.5,.3},"dark");
    for(int k=0;k<3;k++){double x=-4.7+4.7*k;m.box({x,4.6,1.7},{4.3,6.6,.1},"glassL",{.faces={{"+z","glass"}}});m.box({x,1.1,1.7},{4.4,.3,.24},"frame");}
    m.box({-1.6,1.9,.7},{8,.3,1.5},"wood",{.08});for(double x:{-4.8,1.6})m.box({x,.9,.7},{.3,1.8,1.2},"frame");m.box({-1.6,3.2,1.35},{8,1.1,.2},"wood",{.06});
    m.box({5,4.6,1.4},{3.6,5.4,.5},"dark",{.08});AT(m,{5,0,1.12},180)m.rect(-1.5,2.2,3,4.6,"ad2",.06);          // 광고판(꺼져 있다)
    m.beam({8.6,0,-1.4},{8.6,10.6,-1.4},.3,"frame");m.box({8.6,10.2,-1.4},{2.6,2.6,.3},"signB",{.08});for(int a:{0,180})AT(m,{8.6,10.2,-1.4},a){m.box({0,.1,.2},{1.6,1,.12},"white");m.box({0,-.5,.2},{1.7,.3,.12},"white");for(int s:{-1,1})m.box({s*.5,-.72,.2},{.35,.35,.12},"white");}
    m.box({8.6,6.2,-1.4},{1.9,2.8,.2},"offwhite",{.05});for(int k=0;k<5;k++)m.box({8.6,7.1-k*.45,-1.52},{1.4,.12,.05},"dark");m.box({-8.4,1.3,.2},{1.6,2.6,1.6},"sage",{.15});m.box({-8.4,2.7,.2},{1.7,.25,1.7},"dark",{.05}); // 휴지통
    n.box({0,8.66,-.2},{11,.1,.7},"warm",{.skip="+y"});AT(n,{5,0,1.1},180)n.rect(-1.5,7,3,.4,"warm",.08);return{m,n};
}
// 도로에 쓰러진 문형 표지판. 크레인 팔로 치우는 것이라 따로 움직일 수 있는 메시 하나다. 원점은 가로 가운데 바닥
inline Mk fallenSign(){
    Mk m=atl("CTY_FallenSign");m.push({0,0,0},rotZ(3));for(double z:{-15.,15.}){m.box({-1.4,1,z},{13.6,.9,.9},"frame",{.1});m.box({-8,1,z},{1.4,1.6,1.6},"rustD",{.1});for(int k=0;k<3;k++)m.beam({-8.6,.6+k*.4,z-.5+k*.5},{-10,1+k*.3,z-.7+k*.7},.14,"rust");}
    for(double x:{5.,6.6})for(double y:{1.,2.4})m.beam({x,y,-15.5},{x,y,15.5},.24,"frameL");for(int k=0;k<10;k++){double z=-15.5+3.1*k;m.beam({5,1,z},{6.6,1,z+3.1},.14,"frameL");m.beam({6.6,2.4,z},{5,2.4,z+3.1},.14,"frameL");m.beam({5,1,z},{5,2.4,z+3.1},.12,"frameL");}
    m.push({6.2,3.6,0},rotZ(62));for(int a:{90,270})AT(m,{},a)for(int k:{0,1}){double x=k?7:-7;m.box({x,0,.35},{9,6.6,.3},"frame",{.skip="+z"});m.rect(x-4.4,-3.1,8.8,6.2,k?"hwyA":"hwyB",.52);}m.pop();
    m.pop();return m;
}
// 변전소. 원점은 바닥판 가운데, 앞(도로 쪽)이 -X
inline Mk transformer(){
    Mk m=atl("CTY_Transformer");m.box({0,.5,0},{12,1,10},"cover",{.1,"-y"});m.box({0,5,0},{8.4,8,6},"sage",{.25});m.box({0,9.2,0},{8.8,.5,6.4},"dark",{.1});
    for(int s:{-1,1})for(int k=0;k<9;k++)m.box({-3.8+k*.95,4.8,s*3.9},{.28,6.4,1.7},"sage");for(int s:{-1,1}){m.box({0,8,s*3.9},{8.4,.4,.5},"frameL");m.box({0,1.8,s*3.9},{8.4,.4,.5},"frameL");}
    m.cyl({-1,11.4,-1.8},1.1,6.4,"sage",12,{.axis='x'});for(double x:{-3.,1.})m.box({x,10.1,-1.8},{.4,1.6,1.2},"frame");
    for(double x:{-2.6,0.,2.6}){for(int k=0;k<6;k++)m.cyl({x,9.9+k*.62,1.4},.55-.03*k,.3,"wine",10,{.r2=.36,.caps="+-"});m.cyl({x,11.5,1.4},.2,4.2,"offwhite",6);m.cyl({x,13.8,1.4},.28,.5,"copper",8);}
    m.box({4.6,4,0},{1,3.6,2.6},"frameL",{.08});m.box({5.14,4.3,0},{.08,1.2,1},"caution");m.rect(-1.2,3.4,2.4,2.4,"check",3.06);return m;
}
inline Mk busbar(){ // 철골 문형과 애자, 모선. x 폭 40
    Mk m=atl("CTY_Busbar");auto leg=[&](double x,double z){for(double a:{-.8,.8})for(double b:{-.8,.8})m.beam({x+a,0,z+b},{x+a*.6,22,z+b*.6},.24,"steel");for(int k=0;k<7;k++){double y=3.1*k,g=.8-.045*k;for(int s:{-1,1}){m.beam({x-g,y,z+s*g},{x+g,y+3.1,z+s*g},.13,"steel");m.beam({x+s*g,y,z+g},{x+s*g,y+3.1,z-g},.13,"steel");}}m.box({x,.4,z},{2.6,.8,2.6},"concD",{.1,"-y"});};
    for(double x:{-18.,18.})leg(x,0);for(double y:{20.6,22.2})for(double z:{-.6,.6})m.beam({-18,y,z},{18,y,z},.24,"steel");for(int k=0;k<12;k++){double x=-18+3*k;for(double z:{-.6,.6})m.beam({x,k%2?20.6:22.2,z},{x+3,k%2?22.2:20.6,z},.13,"steel");}
    for(double x:{-11.,0.,11.}){for(int k=0;k<7;k++)m.cyl({x,20.1-k*.5,0},.5,.22,"wine",8,{.r2=.32});m.cyl({x,18.4,0},.12,4,"offwhite",6);m.box({x,16.4,0},{.5,.4,3},"copper");m.beam({x,22.4,0},{x,25,0},.2,"steel");}return m;
}
inline MM controlBox(){ // 차단기 함. 레버는 따로 움직인다
    Mk m=atl("CTY_Breaker"),l=atl("CTY_Breaker_Lever"),n=atl("CTY_Breaker_Neon");m.box({0,.5,0},{9,1,5},"cover",{.1,"-y"});m.box({0,5.4,.6},{7.6,8.8,3},"offwhite",{.15});m.box({0,10.1,.2},{8.4,.5,4.4},"frame",{.1});m.box({0,5.2,-1},{6.6,7,.2},"frameL");
    for(double x:{-2.1,0.,2.1})m.box({x,7.6,-1.14},{1.7,1.3,.1},"dark");m.box({0,4.4,-1.16},{2,3.4,.12},"caution");m.box({0,4.4,-1.26},{1.4,2.8,.1},"black");for(double x:{-2.4,2.4})for(int k=0;k<3;k++)m.box({x,5.6-k*.9,-1.14},{1.4,.5,.1},k?"steel":"red");
    l.cyl({0,0,0},.4,1.2,"steel",10,{.axis='x'});l.beam({0,0,0},{0,2.1,-.9},.34,"red");l.box({0,2.2,-.95},{1.5,.5,.5},"red",{.1});n.box({-2.1,7.6,-1.22},{1.2,.3,.05},"amber");n.box({0,8.7,-1.2},{4.4,.2,.05},"warm");return{m,l,n};
}
inline Mk fence(const string& name,double w){Mk m=atl(name);int k=std::max(1,R0(w/6));for(int i=0;i<=k;i++)m.box({-w/2+w*i/k,4.2,0},{.26,8.4,.26},"frameL",{.skip="-y"});for(double y:{.5,4.2,8.2})m.box({0,y,0},{w,.16,.16},"frameL");for(double x=-w/2;x<w/2-.1;x+=1.4){double e=std::min(w/2,x+3.85);m.beam({x,.5,0},{e,.5+(e-x)*2,0},.05,"steel");m.beam({x,8.2,0},{e,8.2-(e-x)*2,0},.05,"steel");}for(int i=0;i<k;i++)if(i%2==0){double x=-w/2+w*(i+.5)/k;for(int a:{0,180})AT(m,{x,5.6,0},a)m.rect(-1,-1,2,2,"noentry",.12);}return m;}
// 금이 간 콘크리트 벽. 가운데 틈으로 빛이 들어온다
inline Mk slitWall(){Mk m=wall("CTY_SlitWall");auto pc=[&](double x0,double x1,double h){m.box({(x0+x1)/2,h/2,0},{x1-x0,h,2.4},"panel",{.12,"-y","concL"});};pc(-9,-.9,13);pc(.5,9,12.4);m.box({-.2,1.2,0},{1.6,2.4,2.2},"concD",{.1,"-y"});m.box({0,.5,0},{20,1,3.6},"concD",{.1,"-y"});Rng r(8);for(int k=0;k<7;k++)chunk(m,{r.uniform(-8,8),.3,r.uniform(1.6,4)},r.uniform(.6,1.4),r,"concL");for(int k=0;k<5;k++)rebar(m,{-.9,2.6+k*2.1,r.uniform(-.7,.7)},{1,0,0},r);return m;}
inline Mk brokenLamp(){Mk m=atl("CTY_Lamp_Broken");m.cyl({0,.7,0},.55,1.4,"dark",8,{.r2=.42});m.beam({0,1.4,0},{.5,6.4,-.2},.46,"frame");m.beam({.5,6.4,-.2},{4.2,8.6,-2.4},.4,"frame");m.beam({4.2,8.6,-2.4},{8.4,4,-4.8},.34,"frame");m.beam({8.4,4,-4.8},{10,.9,-6},.28,"frame");m.push({10.4,.5,-6.6},rotY(40)*rotZ(18));m.box({},{1.2,.35,2.4},"dark",{.1});m.pop();return m;}
inline Mk sandbags(const string& name,double w,int rows_){Mk m=atl(name);nature::sandbags(m,w,std::max(2,(int)std::lround(rows_*.86/.68)),2,int(w)*7+rows_);return m;}
// 피난 흔적: 여행 가방, 손수레, 담요. 총알을 막을 크기가 아니므로 충돌이 없다
inline Mk luggage(int k){Mk m=atl(k?"CTY_Luggage_B":"CTY_Luggage_A");Rng r(60+k);static const char* c[]={"wine","navy","tan","sage","copper","slate"};for(int i=0;i<5;i++){double w=r.uniform(1,1.7),h=r.uniform(.8,1.5);P3 p{r.uniform(-2.6,2.6),h/2+.02,r.uniform(-1.6,1.6)};m.push(p,rotY(r.uniform(0,180))*rotZ(i==3?84:0));m.box({},{w,h,.55},c[(i+k*3)%6],{.1});m.box({0,h/2+.12,0},{.5,.16,.12},"dark");for(double x:{-.3,.3})m.box({x*w,0,.29},{.1,h*.96,.04},"dark");m.pop();}
    if(k){m.box({2.2,1.1,2.6},{3,.2,2},"wood");for(double x:{1.1,3.3})m.cyl({x,.5,2.6},.5,2.3,"tire",10,{.axis='z'});m.beam({.7,1.2,2.6},{-.8,2.4,2.6},.14,"frame");m.box({2.2,1.6,2.6},{2.2,.8,1.6},"tarp",{.25});}else m.box({-1.6,.14,2.4},{2.8,.16,1.8},"plum",{.05});return m;}
// 이름을 적은 종이가 붙은 게시판과 초. 결말에서만 쓴다
inline MM nameBoard(){Mk m=atl("CTY_NameBoard"),n=atl("CTY_NameBoard_Neon"),f=atl("CTY_NameBoard_Cut");Rng r(212);for(double x:{-6.,0.,6.})m.box({x,3.6,.4},{.4,7.2,.4},"woodD",{.skip="-y"});m.box({0,4.3,.1},{13,4.8,.25},"wood",{.05});m.box({0,6.9,.05},{13.6,.3,.7},"woodD");int k=0;for(int j=0;j<7;j++)for(int i=0;i<16;i++){if(r.random()<.12)continue;double x=-6+.8*i+r.uniform(-.1,.1),y=6.3-.62*j+r.uniform(-.08,.08);m.push({x,y,-.05-.004*(k++%5)},rotZ(r.uniform(-9,9)));m.box({},{.62,.46,.03},k%7==0?"cream":k%5==0?"offwhite":"white");m.box({0,.08,-.03},{.42,.06,.02},"dark");m.box({-.05,-.06,-.03},{.32,.05,.02},"dark");m.pop();}
    for(int i=0;i<15;i++){double x=r.uniform(-6,6),z=r.uniform(-2.6,-.9),h=r.uniform(.3,.8);m.cyl({x,h/2,z},.17,h,"cream",7,{.caps="+"});n.cyl({x,h+.14,z},.08,.28,"amber",5,{.r2=.01,.caps=""});}for(int i=0;i<4;i++){double x=-5+3.2*i;m.cyl({x,.35,-3.1},.3,.7,"dark",8,{.caps="+"});nature::crown(f,{x,1.,-3.1},{.45,.4,.45},16,.24,i%2?0x5F6E3C:0x4F6336,i+5);for(int q=0;q<7;q++){double b=q*.9+i;parts::pillow(m,{x+.33*std::cos(b),1.18+.12*(q%3),-3.1+.33*std::sin(b)},{.2,.13,.2},i%2?"Paint D8D3C4 r0":"Paint C9A548 r0",q+i*9,.8,.2,8,5);}}return{m,n,f};}
inline Mk fallenCables(){Mk m=atl("CTY_FallenCables");Rng r(77);for(int s=0;s<3;s++){P3 p{-14.,.12,(s-1)*3.};for(int i=0;i<16;i++){P3 q{-14+1.9*i,.1+.12*r.random(),(s-1)*3+2.4*std::sin(i*.7+s*2.)+r.uniform(-.3,.3)};m.beam(p,q,.16,"black");p=q;}}return m;}

// ------------------------------------------------------------ 피해 표
inline Damage damage(const Map::Bld& b){
    static const std::map<int,Damage> T={
        {1,{{{.9,.9,1,1,.5}},{{3,-.2,40,6},{2,.3,62,5}}}},{2,{{{.4,1.1,.9,.9,.3}},{{3,0,22,4.5}}}},{3,{{{.5,.4,.8,1.3,.16}},{}}},{4,{{},{{2,-.4,14,3.6}}}},{5,{{{.9,.9,1.1,1.3,.2}},{{2,-.5,24,4.6}}}},{6,{{{-.4,-.9,1.1,1.1,.42}},{}}},{7,{{{0,1,.9,1,.24}},{}}},{8,{{{.1,.7,1.3,1.1,.12}},{}}},
        {9,{{{-.7,-.8,.8,1,.3}},{{0,.5,12,3.4}}}},{10,{{{.8,-.7,1,1.1,.24}},{}}},{12,{{{.5,.9,.9,.8,.5}},{{3,.2,20,5}}}},{13,{{{.8,-.8,1.6,1.4,.2}},{{1,.1,44,6}}}},{14,{{{-.2,-.6,.7,.7,.25}},{}}},{15,{{{.3,0,1.6,1.7,.18}},{}}},{16,{{{.8,-.6,1,1,.3}},{}}},
        {21,{{{.3,.8,.9,1,.6}},{{2,-.4,52,7}}}},{22,{{{-.8,.6,.7,.9,.62}},{{2,.3,40,6}}}},{23,{{{-.2,.9,1.1,.9,.42}},{}}},{24,{{{-.9,.8,.9,1,.55}},{{2,.4,34,6},{1,-.2,70,5}}}},{25,{{{-.8,.8,1.1,1,.25}},{}}},{26,{{{.3,.9,.5,1,.22}},{{2,-.6,12,3.8}}}},{27,{{{.1,.4,1.5,1.4,.16}},{}}},{28,{{{-.6,.8,1.2,1.2,.16}},{}}},{29,{{{.7,-.4,.8,.9,.4}},{{2,-.5,16,4}}}},{30,{{{-.5,.8,.8,1,.26}},{}}},{31,{{},{{2,0,11,3}}}},
        {32,{{{-.6,-.7,.9,1,.22}},{}}},{33,{{{.2,-1,.9,1,.28}},{{1,0,18,4.6}}}},{35,{{{-.9,-.5,.8,1,.35}},{}}},{36,{{{-.9,-.6,1,1.2,.4}},{{0,.5,30,6},{1,.3,20,5}}}},{37,{{{0,-.7,1.4,.9,.2}},{}}},{38,{{{.4,-.8,1,1.1,.2}},{}}},{39,{{},{{0,0,9,2.6}}}},
        {44,{{{.7,.6,.9,.9,.5}},{{2,-.3,60,6}}}},{45,{{},{{2,.1,50,8},{2,-.6,28,5}}}},{46,{{{-.7,.8,1.2,1,.32}},{}}},{47,{{{.78,.1,.6,1.4,.26}},{{2,-.55,44,6.5},{2,0,97,5}}}},
        {18,{{{-.3,.3,.9,.9,.1}},{}}},{19,{{{.4,-.5,.7,.8,.14}},{}}},{34,{{{.2,.2,.9,1,.12}},{}}},{41,{{{.5,.2,.7,1,.16}},{}}},{42,{{{-.5,-.6,.8,.9,.2}},{}}}};
    auto i=T.find(b.i);Damage d=i==T.end()?Damage{}:i->second;d.seed=b.i;d.broken=b.kind=="Tower"?.34:.45;return d;
}

// ------------------------------------------------------------ 상태
// 이 파일의 자리 방향은 방위(90 동)로 적고 배치 규칙(270 동)으로 바꿔 넣는다
struct CityLayout:Layout{using Layout::Layout;void point(const string& n,P3 p,double compass=0){Layout::point(n,p,std::fmod(720-compass,360));}};
struct State{
    Map& map;Library& lib;CityLayout L;bool war;std::set<string> gone;
    State(Map& m,Library& l,bool w):map(m),lib(l),L(l),war(w){}
    static string kind(const Row& r){auto& n=r.name;if(n=="Boundary")return"player";if(n=="G_Ground"||n=="G_Walks"||n=="C_Ground")return"floor";if(n.rfind("H",0)==0&&(r.shape=="W"||r.s.y<=4&&r.p.y>20&&r.s.z>8))return"deck";if(r.shape=="W")return"deck";if(r.p.y-r.s.y/2<.6&&r.p.y+r.s.y/2<=1)return"floor";if(r.p.y+r.s.y/2<=8&&r.p.y-r.s.y/2<2)return"low";return"wall";}
    bool dropped(const string& tag){for(auto& g:gone)if(tag==g||(g.back()=='*'&&tag.rfind(g.substr(0,g.size()-1),0)==0))return true;return false;}
    void build(const std::map<string,Ruin>* ruins,const std::map<string,Mk>* signs){
        for(auto& i:map.items){if(dropped(i.tag)||i.m->name.find("_Neon")!=string::npos)continue; /* 정전이라 상시 등은 모두 뺀다 */ if(ruins){auto r=ruins->find(i.tag);if(r!=ruins->end()){L.put(r->second.mesh,i.p,i.yaw,i.tag);continue;}if(i.tag=="Signs"){L.put(signs->at(i.m->name),i.p,i.yaw,i.tag);continue;}}L.put(*i.m,i.p,i.yaw,i.tag);}
        std::map<string,const Row*> body;if(ruins)for(auto& b:map.blds)body[b.tag]=&b.parts[shellAt(b.parts)];
        for(auto& r:map.table){if(!r.solid||r.name.rfind("Team",0)==0||dropped(r.name))continue;
            if(ruins){auto k=ruins->find(r.name);if(k!=ruins->end()){auto* b=body[r.name];if(r.p.x==b->p.x&&r.p.y==b->p.y&&r.p.z==b->p.z&&r.s.y==b->s.y){for(auto& q:k->second.blocks)L.solid(r.name,{b->p.x+q.c.x,q.c.y,b->p.z+q.c.z},q.s,0,"wall");continue;}
                if(r.p.y-r.s.y/2>8.5&&k->second.cut.height(r.p.x-b->p.x,r.p.z-b->p.z)<r.p.y)continue;}}
            L.solid(r,kind(r));}
    }
    void prop(const Mk& m,P3 p,double yaw,const string& tag){L.put(m,p,yaw,tag);}
    void sp(const MM& ms,P3 p,double yaw,const string& tag){L.put(ms,p,yaw,tag);}
    void substation(bool wreck){ // 동쪽 끝 바닥판. 가운데로 들어오는 길과 스위치 앞을 비운다
        Mk t=transformer(),b=busbar();MM c=controlBox();Mk f=fence("CTY_Fence_A",30);Mk tb=burnt(t,"CTY_Transformer_Burnt",5);
        for(int k=0;k<3;k++){double z=-40+40*k;P3 p{278,.6,z};bool bad=wreck&&k!=2;L.put(bad?tb:t,p,90,"substation");L.solid("substation",{278,6,z},{10,11.6,12},0,"wall");}
        for(double z:{-40.,40.}){L.put(b,{262,.6,z},90,"substation");for(int s:{-1,1})L.solid("substation",{262,11,z+s*18.},{2.6,21,2.6},0,"wall");}
        for(double z:{-46.,46.}){L.put(f,{232,.6,z},90,"substation");L.solid("substation",{232,4.8,z},{.8,8.4,30},0,"fence");}
        L.put(c[0],{270,.6,18},90,"switch");L.solid("switch",{270,5.6,18},{5,10,9},0,"wall");L.node(lib.scene.meshes.count(c[1].name)?c[1].name:(lib.add(c[1]),c[1].name),{270-1.3,4.2,18},90,"lever");L.point("switch",{261,.6,18},90);
        Mk w=atl("CTY_StationWires");for(double u:{-11.,0.,11.})for(double z:{-40.,40.}){Map::cable(w,nullptr,{262,17,z+u},{279.4,14.6,z+(u>0?2.6:u<0?-2.6:0)},wreck&&u>0?5:1.4,.14);}for(double u:{-11.,0.,11.})Map::cable(w,nullptr,{262,17,-40-u},{262,17,40+u},4,.14);L.put(w,{},0,"substation");
    }
    void busStops(bool lit){ // 보도가 좁아 차도 쪽으로 넓힌 승강장 위에 세운다
        MM s=busStop();Mk f=gnd("CTY_BusBay"),e=atl("CTY_BusBay_Curb");f.floor(-10.6,-3,10.6,3.2,.5,"walk");e.box({0,.25,-3.2},{22,.5,.5},"curb",{.08,"-y"});for(double x:{-10.8,10.8})e.box({x,.25,0},{.5,.5,6.4},"curb",{.08,"-y"});e.floor(-10.4,-2.9,10.4,-2.2,.53,"paintY");
        for(auto q:{std::array<double,3>{-166,-23.6,180},{80,23.6,0}}){P3 o{q[0],0,q[1]};L.put(f,o,q[2],"busstop");L.put(e,o,q[2],"busstop");L.solid("busbay",{q[0],.25,q[1]},{22,.5,6.6},0,"floor");double k=q[2]>90?-1:1;L.put(s[0],{q[0],.5,q[1]+k*.8},q[2],"busstop");L.solid("busstop",{q[0],5,q[1]+k*2.5},{14.6,9,.5},0,"fence");if(lit)L.put(s[1],{q[0],.5,q[1]+k*.8},q[2],"busstop");else lib.add(s[1]);L.point("busstop",{q[0],.5,q[1]-k*8},q[2]);}
    }
};

inline Json col3(const char* a,const char* b,const char* c){return Json::array({a,b,c});}
inline void view(Layout& L,const string& n,P3 a,P3 b,double fov=68){if(!L.look.contains("views"))L.look["views"]=Json::array();L.look["views"].push_back({{"name",n},{"from",V(a).json()},{"to",V(b).json()},{"fov",fov}});}

inline void generate(const fs::path& data,const fs::path& out){
    blackout=true;Map map(data/"maps"/"City.csv");Library lib;
    for(string s:{"WALL","ATL","GND"})for(string k:{"Color","Normal","Rough","Metal"}){Bytes b=read_file(data/"city"/(s+"_"+k+".png"));write_file(out/"Field"/"Textures"/("CTY_"+s+"_"+k+".png"),b);if(k=="Color")lib.image("CTY_"+s,b);if(k=="Normal")lib.image("CTY_"+s+"_Normal",b);}
    std::map<string,Ruin> ruins;std::map<string,Mk> signs;{vector<std::pair<P3,const Cut*>> cs;for(auto& b:map.blds)ruins.emplace(b.tag,ruin(map.meshes.at("CTY_"+b.tag),b,damage(b)));for(auto& b:map.blds)cs.push_back({b.c,&ruins.at(b.tag).cut});for(auto& [n,m]:map.meshes)if(n.rfind("CTY_Signs_",0)==0)signs.emplace(n,ruinSigns(m,cs));}
    Mk sd[5]={sedan(0),sedan(1),sedan(2),sedan(3),sedan(4)},vn=van();Mk sb[2]={burnt(sd[0],"CTY_Sedan_Burnt",3),burnt(vn,"CTY_Van_Burnt",4)},bb=burnt(bus(0),"CTY_Bus_Burnt",9);for(int s:{-1,1}){for(int k=0;k<8;k++)bb.box({s*4.32,6.8,-15.2+30.4*k/7},{.16,3.7,.55},"rust");bb.box({s*4.32,5,0},{.16,.3,30.8},"rust");}
    MM lampM=lamp();lib.add(lampM[1]);Mk lb=brokenLamp();vector<const Row*> lampRows;for(auto& g:map.gs)if(numbered(g.name,'P',3)&&g.name.substr(5)=="Lamp")for(auto& p:g.parts)if(p.shape=="C"){lampRows.push_back(&p);break;}
    auto lampAt=[&](State& S,const string& group,int order,bool on,double x,double z,double yaw,double power){P3 d=rotY(yaw)*P3{0,0,-4.3};P3 at{x+d.x,14.4,z+d.z};S.L.lamp(group,order,on,"CTY_Lamp_Neon",{x,0,z},yaw,at,at+P3{d.x*.12,-10,d.z*.12},"#FFD39A",power,46,118);};
    vector<Item> cars;for(auto& i:map.items)if(numbered(i.tag,'P',3)&&i.tag.substr(5)=="Car")cars.push_back(i);

    // ---------------- M07 10월의 밤: 온전하지만 불이 모두 꺼진 도시
    {
        State S(map,lib,false);CityLayout& L=S.L;for(auto& c:cars)S.gone.insert(c.tag);S.gone.insert("Base_Red");for(auto& r:lampRows)S.gone.insert(r->name);S.gone.insert("P062_Barrier");S.gone.insert("P061_Barrier");S.build(nullptr,nullptr);
        // 동쪽 거점 자리를 변전소로 쓴다. 뒷벽과 바닥판은 그대로 둔다
        for(auto& i:map.items)if(i.tag=="Base_Red"&&i.m->name.find("Paint")==string::npos&&i.m->name.find("_Neon")==string::npos)L.put(*i.m,i.p,i.yaw,i.tag);for(auto& r:map.table)if(r.name=="Base_Red"&&r.solid)L.solid(r,State::kind(r));S.substation(false);S.busStops(false);
        int k=0;for(auto& c:cars){L.put(k%4==3?vn:sd[k%5],{c.p.x,c.p.y,c.p.z},c.yaw,c.tag);k++;}for(auto& r:map.table)if(r.solid&&r.name.size()>5&&r.name.substr(5)=="Car")L.solid(r,"low");
        struct C{double x,z,yaw;int k;};for(auto& c:{C{-196,18.5,90,1},C{-204,-19,272,2},C{-130.5,19,88,4},C{-88,-19.5,268,0},C{54,19,92,3},C{170,-19.5,266,1},C{196,19.5,91,5},C{-124,64,3,2},C{124,-62,181,0},C{-109.5,-88,2,3}}){L.put(c.k==5?vn:sd[c.k],{c.x,0,c.z},c.yaw,"car");double a=std::abs(std::sin(rad(c.yaw)))>.7;L.solid("car",{c.x,2.6,c.z},a?P3{14.6,5.2,6.4}:P3{6.4,5.2,14.6},0,"low");}
        Mk bA=bus(0),bB=bus(1);L.put(bA,{-138,0,-13},84,"bus");L.solid("bus",{-138,5,-13},{8.5,9.6,32},84,"wall");L.point("bus",{-138,0,-13},84);
        Mk fs=fallenSign();L.put(fs,{-78,0,0},4,"sign");L.solid("sign",{-76,3,0},{15,6,32},4,"wall");L.point("sign",{-94,0,0},90);
        for(size_t i=0;i<lampRows.size();i++){auto& r=*lampRows[i];L.put(lampM[0],{r.p.x,0,r.p.z},r.yaw,r.name);L.solid(r.name,r.p,r.s,r.yaw,"low");int ord=R0((220-r.p.x)/40);lampAt(S,"street",ord,false,r.p.x,r.p.z,r.yaw,140);}
        for(auto q:{std::array<double,3>{-131,64,270},{-131,-64,270},{131,-64,90},{131,64,90}}){L.put(lampM[0],{q[0],0,q[1]},q[2],"lampside");L.solid("lampside",{q[0],7,q[1]},{1.2,14,1.2},0,"low");lampAt(S,"street",q[0]>0?3:9,false,q[0],q[1],q[2],130);}
        Mk sw=slitWall();L.put(sw,{243,.6,-20},90,"slitwall");L.solid("slitwall",{243,6.9,-25},{2.4,12.6,8.2},0,"wall");L.solid("slitwall",{243,6.7,-15.2},{2.4,12.2,8.6},0,"wall");L.point("wall",{250,.6,-20},270);L.point("flash",{200,30,-20},90);
        Mk lg[2]={luggage(0),luggage(1)};int q=0;for(auto p:{P3{-161,.5,-22.6},P3{-172.5,.5,-22.8},P3{-122,.1,-20},P3{-66,.1,14},P3{74,.5,22.8},P3{86.5,.5,22.4},P3{-44,.1,-22}})L.put(lg[q%2],p,37*q,"luggage"),q++;
        Mk sbg=sandbags("CTY_Sandbags_A",12,3);for(auto p:{P3{-226,0,8},P3{118,0,34},P3{118,0,-36}}){L.put(sbg,p,p.x<0?90:0,"sandbags");L.solid("sandbags",{p.x,1.4,p.z},p.x<0?P3{3,2.8,12}:P3{12,2.8,3},0,"low");}
        L.point("start",{-216,0,0},90);for(auto p:{P3{-216,0,0},P3{-170,0,0},P3{-120,0,2},P3{-96,0,0},P3{-52,0,22},P3{0,0,30},P3{52,0,8},P3{96,0,0},P3{140,0,2},P3{200,0,0},P3{240,.6,0},P3{261,.6,18}})L.point("route",p,90);
        for(auto p:{P3{-138,0,-13},P3{-117,0,-40},P3{-117,0,-104},P3{-240,0,-104}})L.point("busroute",p,0);L.point("pasu",{126,0,-20},250);L.point("warning",{222,0,0},90);L.point("dome",{126,16,-20},250);
        L.spot({-137,3,-29},{-150,0,-60},"#FFE9C4",0.01,2,30); // 자리만 잡는 등이 남지 않도록 아래에서 지운다
        L.lights.clear();L.bulb({-30,88,196},"#FF3B2E",90,60);for(double x:{-218.,-206.})L.bulb({x,5,12},"#FF9A4A",11,34);L.spot({-122,3,-12},{-80,0,-4},"#FFE9C4",900,120,58,true);L.bulb({-146,8,-13},"#FFD9A8",30,30);L.bulb({268,9,16},"#FFB040",24,30);L.bulb({-94,5,10},"#FF6A3C",15,40);L.bulb({100,5,-14},"#FF6A3C",13,38);L.bulb({0,8,30},"#9DB8E0",26,60);
        L.look={{"sky",{{"high","#111722"},{"low","#303A48"},{"ground","#161A20"},{"glow","#2B3A55"},{"glowYaw",250},{"glowPower",.25},{"clouds",.35},{"cloudColor","#232B37"},{"stars",.6},{"sunSize",.6}}},{"sun",{{"color","#B3C2DA"},{"power",.95},{"pitch",46},{"yaw",222},{"shadow",.8}}},{"ambient",col3("#3A4658","#2C3541","#1B2026")},{"fog",{{"color","#232C38"},{"density",.0040}}},{"exposure",1.45},{"contrast",10},{"saturation",-22},{"tint","#EFF5FF"},{"bloom",.6},{"wet",.12},{"snow",0},{"weather","none"}};
        view(L,"start",{-216,10,2},{-120,9,-4});view(L,"busstop",{-186,9,2},{-156,6,-30});view(L,"sign",{-122,10,8},{-74,4,0});view(L,"plaza",{-46,10,24},{40,16,-20});view(L,"corner",{92,10,6},{130,12,-26});view(L,"station",{214,10,-4},{272,8,14});view(L,"wall",{254,9,-20},{200,12,-20},60);view(L,"over",{-250,150,190},{0,0,-10},58);
        L.save(out/"Field"/"City_M07.json","City_M07");
    }
    // ---------------- 폐허 공통
    auto war=[&](State& S,bool night){
        CityLayout& L=S.L;for(auto& c:cars)S.gone.insert(c.tag);for(auto& r:lampRows)S.gone.insert(r->name);S.gone.insert("Street");S.gone.insert("Base_Red");for(auto t:{"P007_Tree","P008_Tree","P009_Tree","P010_Tree","P030_Tree","P031_Tree","P044_Tree","P045_Tree","P062_Barrier","P061_Barrier","C_Scaffold"})S.gone.insert(t);S.build(&ruins,&signs);
        for(auto& i:map.items)if(i.tag=="Base_Red"&&i.m->name.find("Paint")==string::npos&&i.m->name.find("_Neon")==string::npos)L.put(*i.m,i.p,i.yaw,i.tag);for(auto& r:map.table)if(r.name=="Base_Red"&&r.solid)L.solid(r,State::kind(r));S.substation(true);S.busStops(false);
        MM bt[3]={tree(0,true),tree(1,true),tree(2,true)};int k=0;for(auto& i:map.items)if(numbered(i.tag,'P',3)&&i.tag.substr(5)=="Tree"){if(k%3!=2)L.put(bt[k%3],i.p,i.yaw,i.tag);for(auto& r:map.table)if(r.name==i.tag&&r.solid&&k%3!=2)L.solid(r,"low");k++;}
        k=0;for(auto& c:cars){string t=c.m->name;L.put(k%3==0?sb[0]:k%3==1?sb[1]:*c.m,{c.p.x,c.p.y,c.p.z},c.yaw,c.tag);k++;}for(auto& r:map.table)if(r.solid&&r.name.size()>5&&r.name.substr(5)=="Car")L.solid(r,"low");
        for(size_t i=0;i<lampRows.size();i++){auto& r=*lampRows[i];bool bad=(i*7)%5<2;L.put(bad?lb:lampM[0],{r.p.x,0,r.p.z},r.yaw+(bad?(int(i)*47)%60-30:0),r.name);L.solid(r.name,r.p,bad?P3{r.s.x,6,r.s.z}:r.s,r.yaw,"low");}
        // 잔해. 큰길은 폭 24 이상을 남긴다
        Mk R[4]={rubble("CTY_Rubble_A",7,5,3,1),rubble("CTY_Rubble_B",12,8,6,2),rubble("CTY_Rubble_C",9,14,7.5,3,"offwhite"),rubble("CTY_Rubble_D",5,4,2.2,4)};static const double hs[4][3]={{7,5,3},{12,8,6},{9,14,7.5},{5,4,2.2}};
        struct Q{int t;double x,z,yaw;};for(auto& q:{Q{1,-58,-22,8},Q{0,-92,20,30},Q{3,-70,18,0},Q{1,-140,-101,4},Q{0,-196,-20,12},Q{3,-184,17,60},Q{1,54,18,-10},Q{0,96,-21,20},Q{2,-46,58,0},Q{2,18,62,0},Q{1,160,21,6},Q{0,206,-19,0},Q{3,186,18,0},Q{2,-128,56,0},Q{2,128,-50,0},Q{1,142,104,3},Q{0,-104,-60,90},Q{0,104,58,90},Q{1,30,-158,0},Q{0,-30,-160,0},Q{2,-200,112,90},Q{0,60,124,0},Q{3,-20,-90,0},Q{0,12,-62,0},Q{1,64,-104,0}}){
            L.put(R[q.t],{q.x,0,q.z},q.yaw,"rubble");auto* h=hs[q.t];L.solid("rubble",{q.x,h[2]*.24,q.z},{h[0]*1.5,h[2]*.48,h[1]*1.5},q.yaw,"low");if(h[2]>4)L.solid("rubble",{q.x,h[2]*.42,q.z},{h[0]*.85,h[2]*.84,h[1]*.85},q.yaw,"low");}
        Mk cr[2]={crater("CTY_Crater_A",7,1),crater("CTY_Crater_B",4.6,2)};int c=0;for(auto p:{P3{-164,0,6},P3{-108,0,-6},P3{-78,0,0},P3{74,0,6},P3{118,0,8},P3{176,0,-6},P3{-118,0,-74},P3{118,0,-86},P3{-10,0,-104},P3{-60,0,112},P3{90,0,112},P3{-20,.5,28}}){const Mk& m=cr[c%2];c++;L.put(m,p,51*c,"crater");}
        L.put(bb,{-84,0,-15},112,"wreck");L.solid("wreck",{-84,5,-15},{8.5,9.6,32},112,"wall");Mk fc=fallenCables();for(auto p:{P3{-120,.1,-12},P3{112,.1,14},P3{-40,.6,-34}})L.put(fc,p,p.x<0?20:75,"cables");
        Mk fs=fallenSign();L.put(fs,{104,0,56},84,"wreck");L.solid("wreck",{104,2.6,57},{15,5.2,31},84,"wall");
        Mk sbg=sandbags("CTY_Sandbags_A",12,3),fe=fence("CTY_Fence_A",30);(void)fe;for(auto p:{P3{-60,0,6},P3{44,0,-10},P3{140,0,-8},P3{-150,0,-10},P3{206,0,10}}){L.put(sbg,p,90,"sandbags");L.solid("sandbags",{p.x,1.4,p.z},{3,2.8,12},0,"low");}
        (void)night;
    };
    { // ---------------- M06 돌아온 도시: 연기 낀 낮. 동쪽 변전소에서 서쪽 집결소까지 버스 두 대를 지킨다
        State S(map,lib,true);CityLayout& L=S.L;war(S,false);Mk bA=bus(0),bB=bus(1);
        L.point("start",{206,0,-4},270);int n=0;for(double z:{-6.,12.}){string t=n?"bus2":"bus";L.put(n++?bB:bA,{236,.6,z},90,t);L.solid(t,{236,5.6,z},{8.5,9.6,32},90,"wall");L.point("bus",{236,.6,z},270);}for(auto p:{P3{216,0,2},P3{176,0,8},P3{132,0,-4},P3{98,0,-4},P3{58,0,8},P3{31,.5,16},P3{0,.5,30},P3{-32,.5,24},P3{-52,0,14},P3{-94,0,6},P3{-126,0,4},P3{-164,0,-8},P3{-200,0,4},P3{-234,.6,0}})L.point("route",p,270);
        L.point("goal",{-240,.6,0},270);for(auto p:{P3{-10,.5,-30},P3{10,.5,30}})L.point("hold",p,270);for(auto p:{P3{118,0,-96},P3{118,0,100},P3{0,0,-96}})L.point("wave1",p,0);for(auto p:{P3{-118,0,-96},P3{-118,0,100},P3{-40,0,112},P3{-60,26,-135}})L.point("wave2",p,0);L.point("kaya",{-20,.5,-26},120);for(auto p:{P3{-92,70,72},P3{84,30,-80},P3{-140,4,-94},P3{150,8,40},P3{62,20,150}})L.point("smoke",p,0);for(auto p:{P3{-84,3,-15},P3{104,2,56},P3{278,8,-40},P3{52,9,42}})L.point("fire",p,0);
        L.bulb({-84,6,-15},"#FF7A33",60,40);L.bulb({278,10,-40},"#FF7A33",70,46);
        L.look={{"sky",{{"high","#74869A"},{"low","#C2B9A6"},{"ground","#7C776D"},{"glow","#FFE2B4"},{"glowYaw",128},{"glowPower",.55},{"clouds",.62},{"cloudColor","#A7A49C"},{"stars",0},{"sunSize",1.2}}},{"sun",{{"color","#FFE3BC"},{"power",2.5},{"pitch",34},{"yaw",128},{"shadow",.85}}},{"ambient",col3("#8492A3","#77766F","#4B4742")},{"fog",{{"color","#ABA699"},{"density",.0036}}},{"exposure",.5},{"contrast",10},{"saturation",-12},{"tint","#FBFAF6"},{"bloom",.35},{"wet",0},{"snow",0},{"weather","none"}};
        view(L,"start",{212,10,4},{120,12,-4});view(L,"corner",{128,10,2},{70,16,-14});view(L,"plaza",{44,10,22},{-60,22,-8});view(L,"kaya",{4,10,24},{-24,8,-30});view(L,"west",{-60,10,10},{-160,12,-8});view(L,"highway",{-118,10,-60},{-40,34,-150});view(L,"tower",{-20,10,30},{-86,50,70},74);view(L,"over",{250,150,190},{0,0,-10},58);
        L.save(out/"Field"/"City_M06.json","City_M06");
    }
    { // ---------------- 결말: 며칠 뒤의 어두운 밤. 남북 골목의 가로등을 하나씩 켠다
        State S(map,lib,true);CityLayout& L=S.L;war(S,true);int k=0;for(double z:{92.,74.,56.,38.,-34.,-52.,-70.,-88.}){int s=k%2?1:-1;double x=-117+s*13.8;L.put(lampM[0],{x,0,z},s<0?270:90,"alley");L.solid("alley",{x,7,z},{1.2,14,1.2},0,"low");lampAt(S,"alley",k,false,x,z,s<0?270:90,150);L.point("lamps",{x-s*5.,0,z},s<0?90:270);k++;}
        for(auto* r:lampRows)if(std::abs(r->p.x+120)<30&&(std::find(lampRows.begin(),lampRows.end(),r)-lampRows.begin())*7%5>=2)lampAt(S,"alley",k++,false,r->p.x,r->p.z,r->yaw,140);
        MM nb=nameBoard();L.put(nb,{-147.5,.5,-29.2},180,"names");L.solid("names",{-147.5,4,-29.4},{13,7,.8},0,"fence");L.point("names",{-143,0,-17},0);L.point("start",{-117,0,108},0);for(double z:{108.,60.,10.,-40.,-92.})L.point("route",{-117,0,z},0);
        L.bulb({-147.5,2.6,-25.4},"#FFB066",26,26);L.bulb({-222,6,-10},"#FF9A4A",40,44);L.bulb({-117,6,110},"#C8D8F0",22,40);
        L.look={{"sky",{{"high","#0E131D"},{"low","#28313E"},{"ground","#13161B"},{"glow","#24304A"},{"glowYaw",80},{"glowPower",.2},{"clouds",.2},{"cloudColor","#1D242F"},{"stars",.9},{"sunSize",.6}}},{"sun",{{"color","#AAB9D2"},{"power",.85},{"pitch",40},{"yaw",205},{"shadow",.8}}},{"ambient",col3("#333E4F","#272F3A","#181C22")},{"fog",{{"color","#1E2630"},{"density",.0042}}},{"exposure",1.65},{"contrast",10},{"saturation",-22},{"tint","#EFF5FF"},{"bloom",.7},{"wet",.05},{"snow",0},{"weather","none"}};
        view(L,"start",{-117,10,112},{-117,10,0});view(L,"names",{-139,8,-10},{-152,4,-30},60);view(L,"cross",{-117,10,20},{-117,14,-90});view(L,"back",{-112,24,-100},{-118,2,40});view(L,"over",{-230,90,150},{-100,0,-10},56);
        L.save(out/"Field"/"City_End.json","City_End");
    }
    lib.scene.save(out/"Field"/"City.glb");
}
} // namespace city
