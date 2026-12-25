#pragma once
// 공장 지대 F-2 구조물: 용광로 홀, 용광로, 문형 크레인, 하역장, 배관, 탱크, 본진, 벽, 컨테이너, 배경. Factory_v1/works.py를 옮겼다.
#include "landmarks.hpp"
#include "factory_buildings.hpp"
#include "parts.hpp"

namespace factory {
inline P3 pol(double r,double deg,double y){return{r*std::cos(rad(deg)),y,r*std::sin(rad(deg))};}
// 두 점 사이 평행현 트러스. p, q는 아래현
inline void truss(Mk& m,P3 p,P3 q,double h,int n,double t=.5,double web=.28,const string& c="frame"){
    P3 up{0,h,0};m.beam(p,q,t,c);m.beam(p+up,q+up,t,c);
    for(int i=0;i<n;i++){P3 a=p+(q-p)*(double(i)/n),b=p+(q-p)*(double(i+1)/n);if(i)m.beam(a,a+up,web,c);m.beam(i%2?a:a+up,i%2?b+up:b,web,c);}
}
// 굵은 강철 기둥(충돌 상자와 같은 크기): 앞뒤 플랜지, 옆면의 홈, 바닥판
inline void bolted(Mk& m,double x,double z,double y0,double y1,double w,const string& t="frame",const string& fl="frameL"){
    double h=y1-y0;m.box({x,y0+h/2,z},{w,h,w},t,{.08,"-y,+y"});
    for(int a=0;a<360;a+=90)FRAME(m,x,z,a,w/2){
        m.rect(-w*.28,y0+4.4,w*.56,h-6.4,"dark",.02);for(double y:arange(y0+4.2,y1-1,6.4))m.box({0,y,.06},{w*.96,.5,.12},fl,{.skip="-z"});
        m.box({0,y0+1.9,.07},{w*1.02,3.2,.14},"caution",{.skip="-z"});for(double k:{1.,2.2,3.2})m.box({0,y0+k,.08},{w*1.03,.55,.14},"black",{.skip="-z"});}
}
// A. 원점은 홀 가운데 바닥. 충돌: 뒷벽 80x30x2(z=-30), 옆벽(x=±40, z -30~-15, 15~30), 기둥 2.4, 지붕 84x1.2x64(y 30)
inline vector<Mk> hall(){
    Mk m("FAC_Hall",book(),"WALL"),u("FAC_HallRoof",book(),"WALL"),n("FAC_Hall_Neon",book(),"WALL"),s("FAC_HallSigns",book(),"ATL");
    FRAME(m,0,-30,0,1){ // 뒷벽 안쪽: 내화 벽돌, 그을린 철판, 창
        m.rect(-39,0,78,7,"fire_");m.rect(-39,7,78,15,"plate");m.rect(-39,22,78,8,"corrB");m.box({0,7.,.15},{78,.7,.3},"frame",{.skip="-z"});
        for(double x:{-31,-11,11,31})ibeam(m,x,0,30,1.2,.3);
        for(double x:{-21,0,21}){m.box({x,25.,.1},{17.6,4.6,.2},"frame",{.skip="-z,+z"});m.rect(x-8.5,23.,17,4.,"sashB",.14,1024,0);}
        struct T{double x;const char* t;};for(auto& q:{T{-35,"gauge"},T{-32.4,"ebox"},T{35,"ebox"},T{-3.4,"gauge"},T{.2,"gauge"},T{3.8,"ebox"}})m.rect(q.x-1.7,1.2,3.4,5.1,q.t,.08);
        pipe_run(m,77,19.4,1.4,1.1,"lag",10);pipe_run(m,77,16.6,1.,.6,"pipe");for(double x:{-15.4,15.4})riser(m,x,7,19.4,.5,"pipe");}
    FRAME(m,0,-30,180,1){ // 뒷벽 바깥
        m.rect(-41,0,82,5,"panel");m.rect(-41,5,82,25,"corrB");m.box({0,5.1,.14},{82,.5,.28},"concL",{.skip="-z"});
        for(double x:linspace(-40,40,9))ibeam(m,cl(x,82,.7),0,30,1.2,.3);
        for(int i=0;i<8;i++){double x=-35+10*i;m.box({x,24.6,.1},{8.2,4.6,.2},"frame",{.skip="-z,+z"});m.rect(x-3.9,22.6,7.8,4.,"sashB",.14,1024+4*i,0);if(i%3==1)vent(m,x,8,5,4);else if(i%3==0)fan(m,x,11);}
        pipe_run(m,78,16.4,1.3,.9,"pipe");}
    for(int sx:{-1,1}){ // 옆벽 네 조각
        for(double z0:{-22.5,22.5})for(int a:{90,270}){double o=(a==90)==(sx>0)?41:-39;FRAME(m,0,0,a,o){
            bool in=o<0;double x=a==90?-z0:z0;m.rect(x-7.5,0,15,5,in?"fire_":"panel");m.rect(x-7.5,5,15,25,in?"plate":"corrB");m.box({x,5.1,.14},{15,.5,.28},in?"frame":"concL",{.skip="-z"});m.box({x,25,.1},{11.4,4.4,.2},"frame",{.skip="-z,+z"});m.rect(x-5.5,23.,11,4.,"sashB",.14,1024,0);
            for(int q:{-1,1})m.beam({x-6.2*q,6.4,.12},{x+6.2*q,21.4,.12},.5,"frame",.2);m.rect(x-2,.4,4,6,in?"ebox":"door",.06);}}
        for(double z:{-30,-15,15,30})bolted(m,sx*40,z,0,31,2.4);
        for(int k:{0,1})m.beam({sx*40.,26.4+3*k,-15},{sx*40.,26.4+3*k,15},.8,"frame"); // 트인 곳 위 들보
        for(int i=0;i<6;i++){double z=-15+5*i;m.beam({sx*40.,i%2?26.4:29.4,z},{sx*40.,i%2?29.4:26.4,z+5},.4,"frame");}
    }
    m.beam({-39,26.,30},{39,26.,30},.9,"frame");m.beam({-39,29.4,30},{39,29.4,30},.9,"frame"); // 남쪽 큰 들보
    for(int i=0;i<12;i++){double x=-39+6.5*i;m.beam({x,i%2?26.:29.4,30},{x+6.5,i%2?29.4:26.,30},.4,"frame");}
    for(double z:{-22,-11,0,11,22})truss(u,{-39,27.,z},{39,27.,z},2.6,12,.5,.26);for(double x:{-33,-22,-11,0,11,22,33})u.box({x,29.7,0},{.5,.6,60},"frame",{.skip="+y,+z,-z"});
    u.poly({{-42,30,-32},{42,30,-32},{42,30,32},{-42,30,32}},"plate",{0,-1,0});u.floor(-41.4,-31.4,41.4,31.4,31.2,"roofing");
    for(int a=0;a<360;a+=90){double w=a%180?64:84,d=a%180?42:32;FRAME(u,0,0,a,d){u.box({0,30.6,-.3},{w,1.24,.6},"frame",{.skip="-z,+x,-x"});u.box({0,30.2,.1},{w,.25,.2},a==0?"caution":"frameL",{.skip="-z"});}}
    for(double x:{-30,-10,10,30}){u.box({x,31.28,2},{9,.2,38},"frame",{.skip="-y"});for(double z:{-13,-7,-1,5,11,17})u.box({x,31.36,z},{8.2,.18,5.4},"glassL",{.skip="-y"});} // 채광창(낮게)
    for(double x:{-26,0,26})for(double z:{-16,5,20}){u.box({x,26.5,z},{1.6,.8,3.4},"dark",{.1});n.box({x,26.06,z},{1.1,.1,2.8},"warm",{.skip="+y"});for(int k:{-1,1})u.beam({x,26.8,z+k},{x,28,z+k},.1,"black");}
    FRAME(s,0,0,0,30.5){s.box({0,27.8,.1},{17,4.4,.3},"dark",{.skip="-z,+z"});s.rect(-8.2,25.8,16.4,4.,"sign7",.27);for(int q:{-1,1}){s.box({q*14.,27.8,.1},{4.4,4.4,.3},"dark",{.skip="-z,+z"});s.rect(q*14-2,25.8,4,4,"zoneA",.27);}}
    for(int a:{90,270})FRAME(s,0,0,a,40.5){s.box({0,27.9,.1},{4.4,4.4,.3},"dark",{.skip="-z,+z"});s.rect(-2,25.9,4,4,"zoneA",.27);for(int q:{-1,1})s.rect(q*22.5+3.2-1.5,8,3.,3.,"hot",.64);}
    FRAME(s,0,-30,0,1.){struct T{double x;const char* t;};for(auto& q:{T{-26,"hot"},T{-7,"overhead"},T{7,"hot"},T{26,"nosmoke"}})s.rect(q.x-1.6,9.4,3.2,3.2,q.t,.06);s.rect(-8,11.2,.01,.01,"dark");}
    Mk q("FAC_HallFit",book(),"WALL");craft::millFit(q);return{m,u,n,s,q};
}
// 용광로. 원점은 원기둥 바닥 중심. 충돌: 반지름 6 높이 24, 위 반지름 4.5 높이 2, 앞(+Z 9) 받침 6x2x4. 굴뚝은 (0, 30~60, -6)
inline vector<Mk> furnace(){
    Mk m("FAC_Furnace",book(),"WALL"),n("FAC_Furnace_Neon",book(),"WALL");const int S=28;
    m.cyl({0,4.3,0},6,8.6,"fire_",S,{.caps=""});m.cyl({0,.7,0},6.25,1.4,"concD",S,{.caps="+"});m.cyl({0,8.9,0},6.22,.7,"frame",S);m.cyl({0,14.,0},6,9.6,"plate",S,{.caps=""});m.cyl({0,21.2,0},6.,4.8,"plate",S,{.r2=5.3,.caps=""});m.cyl({0,23.8,0},5.6,.5,"frame",S);
    m.cyl({0,25,0},4.4,2,"fire_",S,{.caps="+"});m.cyl({0,25.8,0},4.65,.4,"frame",S);m.cyl({0,27.6,0},3.6,3.4,"soot",20,{.r2=1.9,.caps=""}); // 위 고깔에서 굴뚝으로
    m.beam({0,28.8,0},{0,30.2,-6},3.,"soot");m.cyl({0,45.4,-6},2.,29.2,"soot",20,{.r2=1.8,.caps="+"});m.cyl({0,31.6,-6},2.7,.8,"frame",20,{.caps="+"});m.cyl({0,58.6,-6},2.05,1.6,"black",20,{.caps="+"});
    for(double y:{36,41,46,51,56})m.cyl({0,y,-6},2.08,.35,"frame",20);m.cyl({0,54,-6},1.96,2.2,"red",20);m.cyl({0,49,-6},1.99,2.2,"offwhite",20);
    for(double y:{11.2,12.7,17.2,18.7})m.cyl({0,y,0},6.2,.5,"pipe",S); // 냉각 고리
    for(int i=0;i<10;i++){int a=36*i+18;if(std::abs((a+180)%360-180)<40)continue;
        FRAME(m,0,0,a,5.9){m.box({0,14.5,.2},{.6,9.6,.22},"frame",{.skip="-z"});m.box({0,5.,.2},{.7,6.4,.2},"frame",{.skip="-z"});}
        if(i%2)FRAME(m,0,0,a+18,5.94)FRAME(n,0,0,a+18,5.94){m.box({0,5.2,.1},{1.3,1.8,.3},"frame",{.skip="-z,+z"});n.rect(-.45,4.55,.9,1.3,"molten",.2);}} // 들여다보는 구멍
    const int P=18;for(int i=0;i<P;i++){ // 점검 발판(높이 15 위)
        double a0=-60+300.*i/P+90+30-180,a1=-60+300.*(i+1)/P+90+30-180;auto q=[](double a,double r,double y){return pol(r,a,y);};
        m.poly({q(a0,6,15.6),q(a1,6,15.6),q(a1,8.2,15.6),q(a0,8.2,15.6)},"frameL",{0,1,0});m.poly({q(a0,6,15.4),q(a1,6,15.4),q(a1,8.2,15.4),q(a0,8.2,15.4)},"dark",{0,-1,0});m.poly({q(a0,8.2,15.4),q(a1,8.2,15.4),q(a1,8.2,15.6),q(a0,8.2,15.6)},"caution",pol(1,(a0+a1)/2,0));
        for(double y:{16.7,17.7})m.beam(q(a0,8.1,y),q(a1,8.1,y),.13,"caution");m.beam(q(a0,8.1,15.6),q(a0,8.1,17.7),.15,"caution");if(i%3==0)m.beam(q(a0,6.,13.9),q(a0,8.,15.4),.2,"frame");}
    FRAME(m,0,0,0,6)FRAME(n,0,0,0,6){ // 출탕구
        m.box({0,4.2,.0},{5.2,5.4,.6},"frame",{.1,"-z"});m.box({0,4.,.22},{3.6,4.,.3},"fireD",{.skip="-z"});n.poly({{-1.1,2.2,.4},{1.1,2.2,.4},{1.1,4.4,.4},{.6,5.1,.4},{-.6,5.1,.4},{-1.1,4.4,.4}},"molten",{0,0,1});m.box({0,7.3,.1},{4.6,.8,.5},"caution",{.skip="-z"});
        m.box({0,.75,3},{6,1.5,4},"fire_",{0,"-y,-z","slag"});for(int s:{-1,1})m.box({s*2.1,1.75,3},{1.8,.5,4},"frame",{.06,"-y"});n.box({0,1.56,2.6},{2.2,.1,4.8},"molten",{.skip="-y"});m.box({0,1.72,4.8},{2.4,.5,.3},"slag");}
    Mk q("FAC_FurnaceFit",book(),"WALL");craft::furnaceFit(q);return{m,n,q};
}
// 두 용광로 사이 뒤쪽에 매달린 쇳물 통(높이 16 위). 원점은 바닥
inline vector<Mk> ladle(){
    Mk m("FAC_Ladle",book(),"WALL"),n("FAC_Ladle_Neon",book(),"WALL");m.cyl({0,19.2,0},2.4,4.6,"plate",20,{.r2=3.,.caps="-"});m.cyl({0,21.4,0},3.15,.5,"frame",20,{.caps="-"});m.cyl({0,18.,0},2.7,.4,"frame",20);n.cyl({0,21.3,0},2.7,.1,"molten",20,{.caps="+"});
    for(int s:{-1,1}){m.box({s*3.3,20.4,0},{.8,1.2,1.2},"frame",{.1});m.beam({s*3.5,20.4,0},{s*3.5,25.4,0},.5,"steel");}
    m.box({0,25.7,0},{8.4,1.,1.4},"crane",{.1});m.box({0,26.9,0},{2.6,1.4,2},"crane",{.1});for(double x:{-.8,.8})m.beam({x,26,0},{x,29.6,0},.16,"black");m.box({0,29.2,0},{4,.8,3},"frame");craft::ladleFit(m);return{m,n};
}
// B. 문형 크레인. 충돌: 다리 2x32x2 (±52, ±46). 레일 y 33, 거더 z 8 y 34.5, 호이스트 (0, 30, 8)
inline Mk crane(){
    Mk m("FAC_Crane",book(),"ATL");const string c="crane";
    for(int sx:{-1,1}){
        for(int sz:{-1,1}){double x=sx*52,z=sz*46;m.box({x,16,z},{2,32,2},c,{.12,"-y,+y"});
            for(int a=0;a<360;a+=90)FRAME(m,x,z,a,1){m.rect(-.55,5,1.1,24,"craneD",.02);for(double y:{10,16,22,28})m.box({0,y,.05},{1.9,.35,.1},"craneD",{.skip="-z"});m.rect(-1.02,.3,2.04,4,"hazard",.06);m.box({0,.5,.1},{2.05,1,.2},"dark",{.skip="-z,-y"});}
            m.beam({x,24.5,z},{x,32,z-sz*8},.7,c);m.box({x,32.2,z},{2.8,.8,2.8},"frame",{.1});}
        m.box({sx*52.,32.6,0},{1.5,1.6,96},c,{.1});m.box({sx*52.,33.6,0},{2.2,.4,96},"craneD");m.box({sx*52.,33.95,0},{.4,.35,96},"steel",{.skip="-y"});
        for(double z:arange(-44,45,8))m.box({sx*52.,32.6,z},{1.8,1.7,.3},"craneD");for(double z:{6.,10.})m.cyl({sx*52.,34.4,z},.55,.7,"dark",12,{.axis='x'});
        m.box({sx*52.,35.,8},{2.6,1.2,9},"dark",{.15});m.beam({sx*53.3,33.8,-46},{sx*53.3,33.8,46},.12,"black");
    }
    for(double z:{6.4,9.6}){m.box({0,36.6,z},{105,2.4,1.1},c,{.1});for(double x:arange(-50,51,10))m.box({x,36.6,z},{.35,2.5,1.3},"craneD");} // 두 줄 거더
    for(int a:{0,180})FRAME(m,0,0,a,(a?-6.4:9.6)+.56)for(double x:{-24,24}){m.rect(x-5,35.55,10,2.1,"board",.1);m.rect(x+6.4,35.65,4.2,1.9,"craneb",.1);}
    for(double z:{5.6,10.4}){for(double y:{.8,1.6})m.beam({-52,37.8+y,z},{52,37.8+y,z},.12,"caution");for(double x:arange(-52,53,8))m.beam({x,37.8,z},{x,39.4,z},.14,"caution");}
    m.box({0,38.3,8},{6.4,1.4,5.4},"frame",{.15});m.cyl({0,39.4,8},.9,4,"steel",12,{.axis='x'});m.box({2.2,39.6,8.4},{1.4,1.4,2},"red",{.1}); // 대차와 감는 통
    for(double x:{-1.4,1.4})for(double z:{7.2,8.8})m.beam({x,38,z},{x*.5,27.4,8},.13,"black");m.box({0,26.6,8},{3,1.8,1.6},"caution",{.15});m.cyl({0,26.8,8},.75,1.8,"dark",12,{.axis='z'});m.beam({0,25.7,8},{0,24.3,8},.5,"dark");
    m.box({0,23.9,8},{11,.8,1.4},c,{.1});for(int s:{-1,1}){m.beam({s*4.6,23.6,8},{s*4.6,21.2,8},.35,"dark");m.box({s*4.6,21.,8},{1.6,.6,1.6},"steel",{.08});} // 집게 보
    m.box({-34,32.6,8},{5,5,5},c,{.2});for(double a:{-2,2})for(double b:{-1.6,1.6})m.beam({-34+a,35,8+b},{-34+a,36.2,8+b},.4,"frame");for(int a=0;a<360;a+=90)FRAME(m,-34,8,a,2.52)m.rect(-2.2,31.6,4.4,2.8,"cabwin",.02); // 조종실
    craft::craneFit(m);return m;
}
// 아틀라스 칸을 둥근 면에 붙인다. 칸 가운데에서 반지름 pr 화소
inline void disc(Mk& m,const Pts& p,const string& t,double px,double py,double pr,P3 n){Cell c=m.tex(t).first;int k=(int)p.size();vector<std::array<double,2>> uv;for(int i=0;i<k;i++){double a=2*PI*i/k;uv.push_back({(c.x+px+pr*std::cos(a))/1024,(c.y+py-pr*std::sin(a))/1024});}m.add(p,uv,{n});}
// 하역장 화물(8 x 6 x 6): 받침 위 강판 코일
inline void goods(Mk& m,double x,double y,double z){
    AT(m,{x,y,z}){
        m.box({0,.45,0},{8,.9,6},"planks",{.skip="-y",.side="woodD"});m.cyl({0,3.5,0},2.5,5.4,"coilw",24,{.axis='z',.caps=""});
        for(int s:{1,-1}){Pts p;for(int k=0;k<24;k++){double a=2*PI*k/24;p.push_back({2.5*std::cos(a),3.5+2.5*std::sin(a),s*2.7});}disc(m,p,"coils",64,64,62,{0,0,(double)s});}
        for(double zz:{-1.6,1.6})m.cyl({0,3.5,zz},2.54,.35,"dark",24,{.axis='z'});
        for(int s:{-1,1}){for(int e:{-1,1})m.poly({{s*3.9,.9,e*2.7},{s*1.6,.9,e*2.7},{s*2.6,2.4,e*2.7}},"woodD",{0,0,(double)e});m.poly({{s*3.9,.9,-2.7},{s*3.9,.9,2.7},{s*2.6,2.4,2.7},{s*2.6,2.4,-2.7}},"wood",{s*.75,.66,0});}
        m.box({0,6.0,0},{1.2,.1,5.6},"caution");}
}
// C. 원점은 플랫폼 가운데 바닥(맵 z 110). 충돌: 플랫폼 60x16x32, 동서 경사로 60x16x16, 북쪽 경사로 14x16x34(z -50~-16), 낮은 벽 8x3x1.2 (±15, z -10), 화물 (±22, z 12)
inline vector<Mk> dock(){
    Mk m("FAC_Dock",book(),"WALL"),g("FAC_DockGoods",book(),"ATL"),top("FAC_DockTop",book(),"GND");const double H=16;top.floor(-30,-16,30,16,H+.02,"floorp");
    auto side=[&](int a,double W,double d,const Holes& L){FRAME(m,0,0,a,d)FRAME(g,0,0,a,d){
        opened(m,-W/2,W,0,H,L,"panel");
        for(auto& q:L){double x=q.x,y=q.y,w=q.w,h=q.h;hole(m,x,y,w,h,.9);for(int i=0;i<2;i++)for(int j=0;j<2;j++)m.rect(x+w/2*i,y+h/2*j,w/2,h/2,"dock",-.9);m.box({x+w/2,y+h+.4,.15},{w+1.6,.8,.3},"frame",{.skip="-z"}); // 하역문과 완충재
            for(int s:{-1,1})m.box({x+w/2+s*(w/2+.4),y+h/2,.14},{.8,h,.28},"concD",{.skip="-z"});for(int s:{-1,1})m.box({x+w/2+s*(w/2-1.2),y-1.1,.15},{1.4,1.6,.3},"black",{.06,"-z"});m.box({x+w/2,y-.12,.14},{w,.24,.28},"caution",{.skip="-z"});}
        m.box({0,H-.5,.15},{W,1.,.3},"concL",{.skip="-z"});g.rect(-W/2,H-.95,W,.9,"stripe",.32);m.box({0,.7,.13},{W,1.4,.26},"concD",{.skip="-z,-y"});}};
    side(0,60,16,{{-24,3.2,8,8},{-10,3.2,8,8},{4,3.2,8,8},{18,3.2,8,8}});side(180,60,16,{{-26,3.2,8,8},{18,3.2,8,8}});side(90,32,30,{});side(270,32,30,{});
    FRAME(m,0,0,0,16)FRAME(g,0,0,0,16){
        for(double x:{-28,-13,1,15,28})m.box({x,7.4,.14},{1.4,13.4,.28},"concL",{.skip="-z,-y,+y"});for(double x:{-6,8,22,-20})m.box({x,13.2,.14},{1.2,.5,.28},"dark",{.skip="-z"});
        g.rect(-14.,6.,.01,.01,"dark");g.rect(-27.5,5.4,2.6,2.6,"f2",.06);g.rect(12.4,5.4,2.6,2.6,"nosmoke",.06);}
    FRAME(m,0,0,180,16)FRAME(g,0,0,180,16){for(double x:{-28.6,-15.4,-8.4,8.4,15.4,28.6})m.box({x,7.4,.14},{1.4,13.4,.28},"concL",{.skip="-z,-y,+y"});for(int s:{-1,1})g.rect(s*11.9-2.4,6.4,4.8,4.8,"zoneC",.06);}
    auto ramp=[&](double L,double w){ // 로컬: +Z 쪽이 높다. 옆면은 콘크리트 판과 비스듬한 띠
        auto f=[&](double z){return H*(z+L/2)/L;};
        for(int s:{-1,1}){P3 n{(double)s,0,0};Axes A{{0,0,0},{0,0,(double)-s},{0,1,0}};m.poly({{s*w/2,0,-L/2},{s*w/2,0,L/2},{s*w/2,H,L/2}},"panel",n,&A,1024,0);int k=R0(L/9);
            for(int i=1;i<k;i++){double z=-L/2+L*i/k,h=H*i/k;m.box({s*(w/2+.12),h/2,z},{.24,h,1.},"concL",{.skip=s>0?"-x,-y,+y":"+x,-y,+y"});}
            P3 a{s*w/2,.1,-L/2},b{s*w/2,H+.1,L/2},lo{0,-2.6,0};m.beam(a,b,.6,"concL",.5);double q=s*(w/2+.03);g.poly({{q,0,-L/2+2.8*L/H},P3{q,H,L/2}+lo*.2,P3{q,H,L/2}+lo,{q,.3,-L/2+3.4*L/H}},"signG",n);
            if(L>40)AT(g,{0,0,0},90*s){g.box({-s*(L/2-8),7.2,w/2+.14},{5.4,5.4,.3},"dark",{.skip="-z,+z"});g.rect(-s*(L/2-8)-2.5,4.7,5,5,"zoneC",w/2+.3);P3 e{0,1.9,0};m.beam(a+e,b+e,.14,"caution");m.beam(a+e*.55,b+e*.55,.1,"caution");for(int i=0;i<=k*2;i++){P3 p=a+(b-a)*(double(i)/(k*2));m.beam(p,p+e,.16,"caution");}}}
        top.poly({{w/2,.02,-L/2},{-w/2,.02,-L/2},{-w/2,H+.02,L/2},{w/2,H+.02,L/2}},"slab");
        for(int i=0;i<int(L/4);i++){double z=-L/2+4*i+2;g.poly({{w/2-.8,f(z)+.06,z},{-w/2+.8,f(z)+.06,z},{-w/2+.8,f(z+.5)+.06,z+.5},{w/2-.8,f(z+.5)+.06,z+.5}},"dark");}
        for(int s:{-1,1}){double x=s*(w/2-.5);g.poly({{x+.2,.08,-L/2},{x-.2,.08,-L/2},{x-.2,H+.08,L/2},{x+.2,H+.08,L/2}},"paintY");}};
    struct Rp{P3 p;double yaw,L,w;};for(auto& r:{Rp{{-60,0,0},90,60,16},Rp{{60,0,0},270,60,16},Rp{{0,0,-33},0,34,14}})AT(m,r.p,r.yaw)AT(top,r.p,r.yaw)AT(g,r.p,r.yaw)ramp(r.L,r.w);
    for(int s:{-1,1}){
        m.box({s*15.,H+1.5,-10},{8,3,1.2},"frameL",{.12,"-y"}); // 낮은 엄폐 벽
        for(int a:{0,180})FRAME(m,s*15,-10,a,.6)FRAME(g,s*15,-10,a,.6){g.rect(-3.6,H+.5,7.2,.9,"stripe",.02);for(double x:{-3.7,0.,3.7})m.box({x,H+1.5,.06},{.4,2.8,.12},"frame",{.skip="-z"});}
        goods(g,s*22,H,12);
        for(double z0:{-15.6,8.6}){double z1=z0+7;for(double y:{1.1,2.})m.beam({s*29.6,H+y,z0},{s*29.6,H+y,z1},.14,"caution");for(double z:linspace(z0,z1,4))m.beam({s*29.6,H,z},{s*29.6,H+2.,z},.16,"caution");} // 경사로 양옆 난간(경사로 자리는 비운다)
    }
    for(double y:{1.1,2.})m.beam({-29.6,H+y,15.6},{29.6,H+y,15.6},.14,"caution");for(double x:linspace(-29.6,29.6,13))m.beam({x,H,15.6},{x,H+2.,15.6},.16,"caution");
    auto P=[&](double x0,double z0,double x1,double z1,const string& t){g.floor(x0,z0,x1,z1,H+.07,t);};P(-30,-16,30,-15,"stripe");P(-30,15,30,16,"stripe");
    for(int s:{-1,1}){P(s*29-1,-16,s*29+1,-8,"hazard");P(s*29-1,8,s*29+1,16,"hazard");P(s*22-5,8,s*22+5,8.4,"paintY");P(s*22-5,8,s*22-4.6,15,"paintY");P(s*22+4.6,8,s*22+5,15,"paintY");}
    return{m,g,top};
}
inline void valve(Mk& m,double x,double y,double z,double r){m.cyl({x,y,z},r*1.35,1.8,"frame",12,{.axis='x'});m.cyl({x,y+r+1.,z},.35,2.,"steel",8);m.cyl({x,y+r+2.,z},1.1,.18,"red",14);for(int s:{-1,1})m.cyl({x+s*1.1,y,z},r*1.5,.3,"steel",14,{.axis='x'});}
// C 위 배관 두 줄(y 32, z -10과 10, x -100~100). 원점은 맵 (0, 0, 110). x ±100에서 남쪽 벽으로 꺾인다
inline Mk pipes(){
    Mk m("FAC_Pipes",book(),"ATL");const int S=14;
    for(int z:{-10,10}){vector<string> cs=z<0?vector<string>{"pipe","lagw","pipe","sage","pipe"}:vector<string>{"lagw","sage","sage","pipe","lagw"};
        for(int i=0;i<5;i++){bool w=cs[i]=="lagw";m.cyl({-79.2+39.6*i,32,(double)z},w?1.4:1.2,39.6,cs[i],S,{.axis='x',.caps=w?"+-":""});}
        for(double x:arange(-99,100,9.9))if(std::abs(std::fmod(x+99,39.6)-19.8)>1||z<0)m.cyl({x,32,(double)z},1.55,.4,"frame",S,{.axis='x'});
        for(double x:z<0?vector<double>{-34,58}:vector<double>{-58,34})valve(m,x,32,z,1.2);
        for(int s:{-1,1}){if(z>0)m.cyl({s*100.2,32,(double)z},1.9,2.4,"frame",S,{.axis='x'});else{m.cyl({s*100.,32,30.5},1.2,81,"pipe",S,{.axis='z',.caps=""});m.cyl({s*100.,32,-10},1.6,3.,"frame",S,{.axis='z'});for(double q:{0,20,30,40,50,60,70})m.cyl({s*100.,32,q},1.55,.4,"frame",S,{.axis='z'});}}} // 꺾임과 남쪽으로 가는 관
    for(int s:{-1,1}){
        for(double z:{-10,10}){m.cyl({s*80.,15.4,z},.8,30.8,"frame",12,{.r2=.62,.caps=""});m.cyl({s*80.,.6,z},1.2,1.2,"concD",12,{.caps="+"});m.cyl({s*80.,3.2,z},.84,2.,"caution",12);m.cyl({s*80.,3.2,z},.86,.7,"black",12);}
        m.box({s*80.,30.3,0},{1.4,1.,24},"frame",{.08});m.box({s*80.,22,0},{.8,.8,19},"frame",{.skip="+z,-z"});m.beam({s*80.,22.2,-9.4},{s*80.,30,9.4},.35,"frame");m.beam({s*80.,22.2,9.4},{s*80.,30,-9.4},.35,"frame");
        for(int e:{1,-1})FRAME(m,s*80,0,90*s*e,.72){m.rect(-2.2,23.6,4.4,4.4,"zoneC",.1);m.box({0,25.8,.02},{4.8,4.8,.12},"dark",{.skip="-z,+z"});}}
    return m;
}
// 저장 탱크: 충돌 반지름 7 높이 18 + 뚜껑 7.2 두께 1.2
inline Mk tank(int k){
    Mk m(k?"FAC_Tank_B":"FAC_Tank_A",book(),"WALL");const string c=k?"offwhite":"sage",d=k?"lagD":"sageD";const int S=28;m.cyl({0,.7,0},7.25,1.4,"concD",S,{.caps="+"});m.cyl({0,9.6,0},7,16.8,c,S,{.caps=""});m.cyl({0,18.6,0},7.2,1.2,"frameL",S);
    for(double y:{4.8,9.,13.2})m.cyl({0,y,0},7.1,.3,d,S);m.cyl({0,15.6,0},7.04,1.4,k?"red":"caution",S);
    for(int a=0;a<360;a+=45)m.box(pol(7.02,a,9.6),{.24,16.6,.24},d,{.skip="-y,+y"});
    FRAME(m,0,0,0,7.02){for(int s:{-1,1})m.box({s*.8,10,.2},{.16,18,.16},"caution",{.skip="-y"});for(double y:arange(1.6,19,1.2))m.box({0,y,.2},{1.6,.14,.14},"caution");for(int s:{-1,1})m.box({s*.8,20,-.4},{.16,2.4,.16},"caution",{.skip="-y"});}
    FRAME(m,0,0,30,7.02)m.rect(-1.5,2.2,3,4.4,"gauge",.1);
    m.cyl({2.4,19.35,1.6},1.3,.3,"frame",12,{.caps="+"});m.cyl({-3,19.35,-2},.8,.3,"frame",12,{.caps="+"});
    for(int a=0;a<360;a+=20){P3 p=pol(6.9,a,19.2),q=pol(6.9,a+20,19.2);m.beam(p,p+P3{0,1.8,0},.14,"caution");for(double y:{1.,1.8})m.beam(p+P3{0,y,0},q+P3{0,y,0},.11,"caution");}
    return m;
}
// 두 탱크 사이 배관(높이 15 위)
inline Mk tanklink(){Mk m("FAC_TankLink",book(),"WALL");m.cyl({0,16.6,0},.7,4.2,"pipe",10,{.axis='x',.caps=""});for(int s:{-1,1})m.cyl({s*1.3,16.6,0},.95,.3,"frame",10,{.axis='x'});m.cyl({0,16.6,0},1.,.9,"red",10,{.axis='x'});m.beam({0,17,0},{0,18.6,0},.24,"steel");m.cyl({0,18.6,0},.8,.16,"red",12);return m;}
// 남쪽 굴뚝(충돌 없음). 땅에서 몸을 숨길 수 있어 보이지 않게, 높이 17까지는 뒤가 보이는 다리로 띄운다
inline Mk stack(){
    Mk m("FAC_Stack",book(),"WALL");const double L=3.4;const int S=22;
    for(int sx:{-1,1})for(int sz:{-1,1}){m.beam({sx*L,0,sz*L},{sx*2.5,17,sz*2.5},.55,"frame");m.box({sx*L,.4,sz*L},{1.5,.8,1.5},"concD",{.skip="-y"});}
    struct T{double y0,y1,a0,a1;};for(int a=0;a<360;a+=90)AT(m,{0,0,0},a)for(auto& t:{T{1,9,3.35,2.93},T{9,17,2.93,2.5}}){m.beam({-t.a0,t.y0,t.a0},{t.a1,t.y1,t.a1},.22,"frame");m.beam({t.a0,t.y0,t.a0},{-t.a1,t.y1,t.a1},.22,"frame");m.beam({-t.a1,t.y1,t.a1},{t.a1,t.y1,t.a1},.32,"frame");}
    m.cyl({0,17.4,0},3.9,.8,"frame",S);m.cyl({0,19.4,0},2.,3.2,"soot",S,{.r2=3.4,.caps="-"});m.cyl({0,48.4,0},3.4,55,"brick_",S,{.r2=2.6,.caps=""});auto f=[](double y){return 3.4-.8*(y-21)/55;};
    for(double y:{23,33,43,53})m.cyl({0,y,0},f(y)+.1,.6,"frame",S);for(int i=0;i<4;i++){double y=60+4*i;m.cyl({0,y,0},f(y)+.04,4,i%2?"offwhite":"red",S,{.r2=f(y),.caps=""});}
    m.cyl({0,76.6,0},2.75,1.4,"frame",S);m.cyl({0,79,0},2.4,3.6,"soot",S,{.caps="+"});for(int i=0;i<16;i++){P3 a=pol(3.8,22.5*i,78.4),b=pol(3.8,22.5*(i+1),78.4);m.beam(a,b,.12,"caution");m.beam(a-P3{0,1.4,0},a,.12,"caution");}
    m.cyl({0,77.1,0},3.9,.25,"frameL",S);for(int s:{-1,1})m.box({s*.7,49,3.15},{.14,56,.14},"frameL",{.skip="-y"});for(double y:arange(22,77,2))m.box({0,y,3.15},{1.4,.1,.1},"frameL");return m;
}
// 10 x 12 x 26: 5 x 6 x 26 네 개를 2열 2단으로. k는 주된 색(0 파랑, 1 빨강, 2 초록, 3 주황)
inline Mk container(int k){
    Mk m(string("FAC_Container_")+"ABCD"[k],book(),"ATL");static const char* H[]={"3F5F7E","8A3C32","4C6448","A9612F"};static const char* T[]={"FSW 2041","KTL 0818","FSW 0376","ORE 5527"};static const int C[4][4]={{0,3,2,0},{1,0,3,1},{2,1,0,2},{3,2,1,3}};
    for(int j=0;j<4;j++){int c=C[k][j];double x=j%2?2.5:-2.5;parts::freight(m,{x,j/2?9.:3.,0},H[c],T[c],x>0?1:-1,j/2,k*4+j);}return m;
}
inline const vector<std::array<double,2>>& jersey(){static const vector<std::array<double,2>> P={{0,0},{1.1,0},{1.1,.75},{.62,1.5},{.45,3.2},{.3,3.4},{-.3,3.4},{-.45,3.2},{-.62,1.5},{-1.1,.75},{-1.1,0}};return P;}
inline Mk barrier(int k){
    Mk m(k?"FAC_Barrier_B":"FAC_Barrier_A",book(),"ATL");
    if(k==0)AT(m,{0,0,0},90){ // 콘크리트
        for(int s:{-1,1})AT(m,{s*2.52,0,0})m.prism(jersey(),4.94,"cover",true,"concD");for(int s:{-1,1})m.box({s*2.5,3.42,0},{.5,.3,.4},"frame",{.skip="-y"});
        for(int a:{0,180})AT(m,{0,0,0},a)m.poly({{-4.6,1.62,.66},{4.6,1.62,.66},{4.6,2.5,.57},{-4.6,2.5,.57}},"stripe");}
    else AT(m,{0,0,0},90){ // 강철 보 더미
        for(auto& q:{Mk::Q{.55,-.55},Mk::Q{.55,.55},Mk::Q{1.65,-.55},Mk::Q{1.65,.55},Mk::Q{2.75,0}}){for(double e:{-.5,.5})m.box({0,q.x+e*.9,q.y},{10,.2,1.06},q.x>1?"rust":"oxide");m.box({0,q.x,q.y},{9.96,.9,.22},"oxideD",{.skip="+y,-y"});}
        for(double x:{-3.4,3.4}){m.box({x,1.68,0},{.5,3.4,2.24},"caution",{.skip="-y"});m.box({x,.14,0},{.9,.28,2.2},"woodD",{.skip="-y"});}}
    return m;
}
// 본진(서쪽, 적이 +X). 원점은 본진 중심. 동쪽은 180도 돌려 쓴다
inline vector<Mk> base(){
    Mk m("FAC_Base",book(),"WALL"),n("FAC_Base_Neon",book(),"WALL"),s_("FAC_BaseSigns",book(),"ATL");
    for(int a=0;a<360;a+=90){double w=a%180?124:64;FRAME(m,0,0,a,a%180?32:62)m.rect(-w/2,0,w,.6,"concL");}
    FRAME(m,-36,0,90,3)FRAME(s_,-36,0,90,3){ // 뒷벽 안쪽: 격납문 셋
        const double W=130,H=34;Holes L;for(int c:{-37,0,37})L.push_back({c-9.,0,18,15.6});opened(m,-65,W,0,5,cut(L,0,5),"panel");opened(m,-65,W,5,H-5,cut(L,5,10.6),"corrC");
        for(int j=0;j<3;j++){double a=L[j].x,c=18,e=15.6;hole(m,a,0,c,e,.9);for(int i=0;i<4;i++){m.rect(a+4.5*i,0,4.5,8,"fold1",-.9);m.rect(a+4.5*i,8,4.5,e-8,"fold0",-.9);}m.box({a+9,e+.5,.15},{19.6,1.,.3},"frame",{.skip="-z"});s_.rect(a-.4,e+.1,18.8,.8,"stripe",.32);
            for(int s:{-1,1}){m.box({a+9+s*9.5,e/2,.14},{1.,e,.28},"concD",{.skip="-z,-y"});m.box({a+9+s*9.5,1.8,.15},{1.02,3.6,.3},"caution",{.skip="-z,-y"});}
            if(j!=1)s_.rect(a+1.7,22.6,14.6,10.4,"bigF2",.06);else{m.box({a+9,27.2,.1},{15.2,6.,.2},"frame",{.skip="-z,+z"});m.rect(a+1.6,24.5,14.8,5.4,"sashA",.14,1024,0);}}
        for(double x:{-64.2,-50.,-23.5,-13.5,13.5,23.5,50.,64.2})ibeam(m,x,0,H,1.3,.3);
        m.box({0,H-.6,.3},{W,1.2,.6},"frame",{.skip="-z"});m.box({0,17.8,.15},{W,.5,.3},"frame",{.skip="-z"});
        for(double x:{-57.,-18.5,18.5,57.}){m.box({x,25.8,.1},{6.6,5.,.2},"frame",{.skip="-z,+z"});for(int k=0;k<2;k++)m.rect(x-3.1+3.1*k,23.6,3.1,4.4,num("win",k),.14);vent(m,x,8.6,4,4);m.rect(x-1.8,.8,3.6,5.4,std::abs(x)>40?"ebox":"gauge",.06);}}
    m.box({-36,34.2,0},{6.4,.4,130},"frameL",{.skip="-y"});for(double z:{-65,65})m.poly({{-39,0,z},{-33,0,z},{-33,34,z},{-39,34,z}},"panel",{0,0,z>0?1.:-1.});
    for(int s:{-1,1}){ // 옆벽
        for(int a:{0,180})FRAME(m,-21,s*64,a,3){m.rect(-15,0,30,4,"panel");m.rect(-15,4,30,18,"corrC");m.box({0,4.1,.14},{30,.5,.28},"concL",{.skip="-z"});for(double x:{-14.4,-7.2,0.,7.2,14.4})ibeam(m,x,0,22,.9,.28);vent(m,-10.8,8,4,4);m.rect(1.8,.3,3.6,6,"door",.06);m.box({0,21.6,.15},{30,.8,.3},"frame",{.skip="-z"});fan(m,10.8,10.4,1.8);}
        FRAME(m,-21,s*64,90,15){m.rect(-3,0,6,22,"panel");m.box({0,2.2,.13},{6.04,4.4,.26},"caution",{.skip="-z,-y"});for(double y:{.9,2.3,3.7})m.box({0,y,.14},{6.06,.7,.27},"black",{.skip="-z"});m.box({0,13.,.12},{3,18,.24},"concL",{.skip="-z"});}
        m.box({-21,22.2,s*64.},{30.4,.5,6.4},"frameL",{.1});
        const double cx=40,cz=s*26;m.box({cx,6,cz},{8,12,18},"panel",{.3,"-y","","concL"}); // 앞 엄폐: 강판을 댄 콘크리트 덩이
        for(int a=0;a<360;a+=90){double w=a%180?18:8,d=a%180?4:9;FRAME(m,cx,cz,a,d)FRAME(s_,cx,cz,a,d){m.box({0,1.,.14},{w,2,.28},"concD",{.skip="-z,-y"});m.rect(-w/2+.9,3.,w-1.8,6.4,"plate",.16);m.box({0,6.2,.07},{w-1.6,6.6,.14},"frame",{.skip="-z,+z"});s_.rect(-w/2+.3,10.2,w-.6,1.1,"stripe",.06);for(double x:w>9?vector<double>{-8,-2.7,2.7,8}:vector<double>{-3,3})m.box({x,6.2,.2},{.4,6.4,.12},"frame",{.skip="-z"});if(w>9)s_.rect(-1.7,4.4,3.4,3.4,"f2",.2);}}}
    for(double z:{-40,40}){m.box({-22,10,z},{1.2,20,1.2},"frame",{.1,"-y,+y"});m.box({-22,1.,z},{1.5,2.,1.5},"caution");for(int s:{-1,1})m.beam({-22,15,z},{-22,19.8,z+s*6},.5,"frame");}
    m.box({-28,20.7,0},{16,.6,96},"frameL",{.1,"","roofing","frame"}); // 지붕과 트러스
    for(int z=-45;z<46;z+=9){double Z=z;m.box({-28,20.1,Z},{16,.6,.5},"frame",{.skip="+y"});m.beam({-20.4,20.,Z},{-26,17.6,Z},.25,"frame");m.beam({-26,17.6,Z},{-33,17.6,Z},.25,"frame");}
    m.box({-20.4,20.1,0},{.5,1.2,95},"frame",{.skip="+y"});for(double z:{-24,-8,8,24}){m.box({-26,19.3,z},{1.2,.5,8},"dark");n.box({-26,19.,z},{.8,.1,7.4},"warm",{.skip="+y"});}
    return{m,n,s_};
}
// 경계 벽 조각(높이 34). 안쪽이 +Z, 벽면이 z = 0. k: 0 배관, 1 창과 환풍기, 2 덕트와 문
inline Mk bwall(const string& name,double W,int k){
    Mk m(name,book(),"WALL");const double H=34;m.rect(-W/2,0,W,10,"panel");m.rect(-W/2,10,W,24,k==1?"corrC":"corrA");m.box({0,1.3,.14},{W,2.6,.28},"concD",{.skip="-z,-y,+x,-x"});m.box({0,10.1,.15},{W,.6,.3},"concL",{.skip="-z,+x,-x"});const int n=4;double bw=W/n;
    for(int i=0;i<n;i++){double x=-W/2+bw*(i+.5);ibeam(m,x,0,H,1.4,.3,"frame");m.box({x,.9,.2},{2.,1.8,.3},"concL",{.skip="-z,-y"});}
    m.box({0,H-.5,.25},{W,1.,.5},"frame",{.skip="-z,+x,-x"});m.box({0,21.6,.13},{W,.5,.26},"frame",{.skip="-z,+x,-x"});m.poly({{-W/2,H,.5},{W/2,H,.5},{W/2,H,-6},{-W/2,H,-6}},"frameL",{0,1,0});
    double mid[3];for(int i=0;i<3;i++)mid[i]=-W/2+bw*(i+1);
    if(k==0){
        struct T{double y,z,r;const char* t;};static const T ts[]={{17,1.6,1.2,"lag"},{19.8,1.2,.8,"pipe"},{15.1,.9,.55,"sage"}};for(auto& t:ts)m.cyl({0,t.y,t.z},t.r,W,t.t,10,{.axis='x',.caps=""});
        for(int i=0;i<n;i++){double x=-W/2+bw*(i+.5);m.box({x,17.4,1.5},{.7,7.,3.},"frame",{.skip="-z"});for(int j=0;j<2;j++)m.cyl({x+bw/2,ts[j].y,ts[j].z},ts[j].r+.16,.35,"frameL",10,{.axis='x'});}
        for(double x:mid){m.box({x,27.6,.1},{8,6.,.2},"frame",{.skip="-z,+z"});m.rect(x-3.8,24.9,7.6,5.4,"sashA",.14,1024,0);}
        m.rect(mid[1]-2,.2,4,6.4,"door",.06);vent(m,mid[0],3.4,5,4.4);m.rect(mid[2]-1.8,2.8,3.6,5.,"ebox",.06);
    }else if(k==1){
        for(double x:mid){m.box({x,16.2,.1},{8.4,8.4,.2},"frame",{.skip="-z,+z"});for(int a=0;a<2;a++)for(int b=0;b<2;b++)m.rect(x-4+4*a,12.2+4*b,4,4,num("win",(a+b)%4),.14);fan(m,x,27.6,2.4);m.box({x,5.6,.1},{7.6,5.,.2},"concL",{.skip="-z"});vent(m,x,3.8,5,3.4);}
    }else{
        m.box({0,24.8,1.6},{W,4.,3.2},"steel",{.skip="-z,+x,-x"});for(double x:arange(-W/2+2.5,W/2,5))m.box({x,24.8,1.65},{.4,4.3,3.4},"frame",{.skip="-z"});for(int i=0;i<n;i++)m.box({-W/2+bw*(i+.5),22.2,1.4},{.5,.5,2.8},"frame",{.skip="-z"});
        for(double x:{mid[0],mid[2]}){m.box({x,18.4,.6},{3.,8.8,1.2},"steel",{.skip="-z"});m.rect(x-1.3,14.4,2.6,2.6,"grate",1.24);m.rect(x-1.8,2.8,3.6,5.,"gauge",.06);}
        double x=mid[1];m.box({x,5.5,.1},{9.6,9,.2},"frame",{.skip="-z,+z"});for(int a=0;a<2;a++)for(int b=0;b<2;b++)m.rect(x-4.4+4.4*a,.2+4.6*b,4.4,4.6,"shutter",.14);for(int s:{-1,1})m.box({x+s*4.9,1.6,.2},{.6,3.2,.36},"caution",{.skip="-z,-y"});
    }
    return m;
}
// 벽 밖 배경. 원점은 바닥 가운데
inline Mk far(int k){
    Mk m(string("FAC_Far_")+"ABCDE"[k],book(),"WALL");
    if(k==0){ // 고로: 배가 부른 탑, 경사 운반로
        m.cyl({0,8,0},13,16,"fire_",20,{.caps="+"});m.cyl({0,26,0},11,20,"plate",20,{.r2=12,.caps=""});m.cyl({0,46,0},12,20,"plate",20,{.r2=8,.caps=""});m.cyl({0,60,0},8,8,"soot",20,{.r2=5.4,.caps="+"});for(double y:{16,36,56})m.cyl({0,y,0},14,1,"frame",20);
        for(int a=45;a<360;a+=90){m.beam(pol(19,a,0),pol(13,a,74),1.4,"frame");m.beam(pol(6,a,62),pol(4,a,84),2.6,"pipe");}
        for(double y:{20,38,56,74})for(int a=45;a<360;a+=90){double r=19-6*y/74;P3 p=pol(r,a,y),q=pol(r,a+90,y);m.beam(p,q,.9,"frame");if(y<60)m.beam(p,q+P3{0,18,0},.5,"frame");}
        m.box({0,85,0},{12,3,12},"frame");m.cyl({0,91,0},2.4,10,"pipe",12);m.beam({13,56,0},{66,4,0},6.,"corrB",5.);for(double t:{.25,.5,.75})m.beam({13+53*t,56-52*t,0},{13+53*t,0,0},1.2,"frame");
        m.beam({0,88,0},{-34,60,0},4,"pipe");m.cyl({-34,34,0},7,40,"steel",16,{.caps="+"});m.cyl({-34,57,0},7,6,"steel",16,{.r2=2,.caps=""});m.cyl({-34,8,0},3,14,"steel",16,{.r2=7,.caps=""});
    }else if(k==1){ // 긴 압연 공장: 톱니 지붕
        m.box({0,20,0},{120,40,40},"corrA",{.skip="-y,+y"});
        for(int i=0;i<8;i++){double x=-60+15*i;m.poly({{x,40,20},{x+15,40,20},{x+15,51,20}},"corrA",{0,0,1});m.poly({{x,40,-20},{x+15,40,-20},{x+15,51,-20}},"corrA",{0,0,-1});m.poly({{x,40,20},{x+15,51,20},{x+15,51,-20},{x,40,-20}},"roofing",{-.59,.81,0});m.poly({{x+15,40,20},{x+15,40,-20},{x+15,51,-20},{x+15,51,20}},"sashA",{1,0,0});}
        for(int a:{0,180})FRAME(m,0,0,a,20){for(double x:linspace(-59,59,9))m.box({x,20,.4},{1.4,40,.8},"frame",{.skip="-z,-y"});m.rect(-56,28,112,6,"sashA",.2);}
    }else if(k==2){ // 가스 탱크(기둥 틀 속 원통)
        m.cyl({0,26,0},22,52,"sage",32,{.caps=""});m.cyl({0,54,0},22,5,"sageD",32,{.r2=8,.caps="+"});for(double y:{10,26,42})m.cyl({0,y,0},22.4,1,"sageD",32);
        for(int i=0;i<12;i++){P3 p=pol(25,30*i,0),q=pol(25,30*(i+1),0);m.beam(p,p+P3{0,64,0},1.1,"frame");for(double y:{21,42,63})m.beam(p+P3{0,y,0},q+P3{0,y,0},.7,"frame");m.beam(p+P3{0,42,0},q+P3{0,63,0},.4,"frame");}
    }else if(k==3){ // 굴뚝 셋과 벽돌 건물
        m.box({0,17,0},{58,34,26},"brick_",{0,"-y","roofing"});for(int a:{0,180})FRAME(m,0,0,a,13){for(double x:linspace(-24,24,7))m.rect(x-2.4,8,4.8,18,"sashB",.1,1024,0);m.box({0,33.4,.4},{59,1.4,.8},"concL",{.skip="-z"});}
        for(auto& q:{Mk::Q{-20,118},Mk::Q{0,134},Mk::Q{20,106}}){double x=q.x,h=q.y;m.cyl({x,34+(h-34)/2,0},3.8,h-34,"brick_",18,{.r2=2.8,.caps="+"});m.cyl({x,36,0},5,5,"concD",18,{.caps="+"});for(int j=0;j<3;j++)m.cyl({x,h-4-9*j,0},3.0+.11*j,4.4,"red",18);}
    }else{ // 컨베이어 탑과 저장고
        for(int i=0;i<3;i++){double x=-26+17*i;m.cyl({x,26,0},8,44,i%2?"offwhite":"conc",20,{.caps="+"});m.cyl({x,2,0},8.4,4,"concD",20,{.caps="+"});m.cyl({x,50,0},8,5,"frameL",20,{.r2=2,.caps="+"});}
        m.box({-9,56,0},{52,6,6},"corrB");m.box({26,38,0},{12,76,14},"corrC",{0,"-y","roofing"});for(double y:{18,38,58,75})m.box({26,y,0},{12.6,1,14.6},"frame");for(int a:{0,180})FRAME(m,26,0,a,7)for(double y:{24,44,64})m.rect(-3,y,6,6,"win1",.1);
    }
    return m;
}
} // namespace factory
