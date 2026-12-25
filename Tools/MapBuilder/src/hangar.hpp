#pragma once
// 정비고 실내. 철골 골조, 골강판 벽, 2층 통로, 천장 크레인, 정비 받침대와 살림살이를 실물 치수로 짠다.
// 원점은 바닥 가운데, 대화 카메라는 +Z 쪽에서 -Z를 본다. 단위는 스터드(0.5m).
#include "modules.hpp"
#include "parts.hpp"

namespace hangar {
using namespace parts;
constexpr double W=96,D=84,H=44;
struct Kit{ // 한 모듈의 본체, 빛나는 면, 뚫린 면
    Scene& s;Mk m,g,c;
    Kit(Scene& s_,const string& n):s(s_),m(n,modules::book(),"ATL"),g(n+"_Neon",modules::book(),"ATL"),c(n+"_Cut",modules::book(),"ATL"){}
    ~Kit(){for(Mk* k:{&m,&g,&c})if(!k->empty()){Mesh& t=s.mesh(k->name);t.surf=true;if(k->pictures)t.texture="ATL";unsigned b=(unsigned)t.vertices.size();t.vertices.insert(t.vertices.end(),k->v.begin(),k->v.end());for(unsigned i:k->f)t.indices.push_back(b+i);}}
    void push(P3 p,double yaw=0){m.push(p,yaw);g.push(p,yaw);c.push(p,yaw);} void push(P3 p,const kit::M3& r){m.push(p,r);g.push(p,r);c.push(p,r);} void pop(){m.pop();g.pop();c.pop();}
};
#define IN(k,...) for(int q_=((k).push(__VA_ARGS__),1);q_;q_=((k).pop(),0))
inline const S FRAME="Paint 48545A r.55",FRAME2="Paint 5D6A6C r.5",CLAD="Corrug 76827F r.45",CLADD="Corrug 5D6867 r.55",WAIN="Form 8B8B84";

inline void plate(Mk& m,P3 c,P3 s,const S& t,double in=.3,double r=.09){m.box(c,s,t,{.bevel=.02});for(int x:{-1,1})for(int z:{-1,1})m.bolt(c+P3{x*(s.x/2-in),s.y/2,z*(s.z/2-in)},{0,1,0},r);}
inline void column(Mk& m,P3 p,double h,bool guard=true){ // 벽 기둥. +Z가 실내 쪽
    m.ibeam(p+P3{0,.2,0},p+P3{0,h,0},1.5,1.15,.12,FRAME,{0,0,1});plate(m,p+P3{0,.1,0},{2.1,.2,2.5},FRAME2);for(int e:{1,-1})m.box(p+P3{e*.32,.8,0},{.5,1.2,.09},FRAME,{.bevel=-1});
    for(double y:{12.,20.,30.})for(int e:{1,-1}){m.box(p+P3{e*.3,y,0},{.52,.1,1.3},FRAME,{.bevel=-1});for(int z:{-1,1})m.bolt(p+P3{e*.36,y+.55,z*.68-(z>0?.02:-.02)},{0,0,(double)z},.07);}
    if(guard){hazard(m,p+P3{-.57,.3,.765},{1,0,0},{0,1,0},1.14,4.2,"Paint C98A22 r.5","Paint 1D1F21 r.5",.9,.01);}
}
inline void window(Mk& m,P3 c,double w,double h,int nx,int ny){m.box(c+P3{0,0,-.18},{w,h,.06},"Glass 22323E",{.bevel=-1});for(int e:{1,-1}){m.box(c+P3{0,e*(h/2),0},{w+.3,.26,.42},FRAME2);m.box(c+P3{e*(w/2),0,0},{.26,h,.42},FRAME2);}for(int i=1;i<nx;i++)m.box(c+P3{-w/2+w*i/nx,0,-.08},{.12,h,.2},FRAME2,{.bevel=-1});for(int i=1;i<ny;i++)m.box(c+P3{0,-h/2+h*i/ny,-.08},{w,.1,.2},FRAME2,{.bevel=-1});m.box(c+P3{0,-h/2-.2,.2},{w+.5,.12,.7},GALV,{.bevel=.02});}
// 벽 한 면. 원점은 벽 가운데 바닥, X가 벽을 따라가고 +Z가 실내. open은 비워 둘 칸(문 자리)
inline void wall(Mk& m,double L,uint32_t seed,const std::set<int>& open={},bool glassy=true){
    Rng g(seed);int n=(int)std::lround(L/8);double w=L/n;
    for(int i=0;i<=n;i++)column(m,{-L/2+w*i+(i==0?.6:i==n?-.6:0),0,.85},H);
    for(int i=0;i<n;i++){double x=-L/2+w*(i+.5);bool door=open.count(i);if(!door){m.box({x,3.5,-.35},{w-.04,7,.9},WAIN,{.bevel=.035});m.box({x,7.08,-.2},{w,.18,1.2},CONC,{.bevel=.03});m.poly({{x-w/2+.02,.02,.105},{x+w/2-.02,.02,.105},{x+w/2-.02,4.3,.105},{x-w/2+.02,4.3,.105}},"Lane 46564F r1",{0,0,1});m.poly({{x-w/2+.02,4.34,.106},{x+w/2-.02,4.34,.106},{x+w/2-.02,4.56,.106},{x-w/2+.02,4.56,.106}},"Lane C2BFB2 r1",{0,0,1});
            for(int e:{-1,1})for(double y:{1.6,5.4})m.cyl({x+e*w*.3,y,.1},.07,.03,"Conc 6E6E69",10,{.axis='z'});}
        double y0=door?25:7.1,cut0=26,cut1=33.6;bool win=glassy&&i%3!=1;S clad=g.random()<.22?CLADD:CLAD;auto sheet=[&](double a,double b){if(b-a>.1)m.box({x,(a+b)/2,-.62},{w-.03,b-a,.12},clad,{.bevel=-1});};if(win){sheet(y0,cut0);sheet(cut1,H);window(m,{x,(cut0+cut1)/2,-.4},w-1.5,cut1-cut0-.5,4,3);for(int e:{1,-1})m.box({x+e*(w/2-.38),(cut0+cut1)/2,-.62},{.76,cut1-cut0,.12},clad,{.bevel=-1});}else sheet(y0,H);
        for(double y:{12.,18.,25.4,34.2,39.}){if(y<y0)continue;m.channel({x-w/2+.55,y,-.2},{x+w/2-.55,y,-.2},.62,.4,.06,FRAME2);for(int e:{1,-1})m.box({x+e*(w/2-.75),y-.02,.25},{.36,.7,.05},FRAME2,{.bevel=-1});}
        if(!win&&!door&&g.random()<.7)for(int e:{1,-1})m.hose({{x-e*(w/2-.7),12.4,.18+.05*e},{x+e*(w/2-.7),24.8,.18+.05*e}},.055,STEEL,0,false,8);
    }
}
inline void shutter(Kit& k,double w,double h,const S& no){Mk& m=k.m;for(int i=0;i<(int)(h/.42);i++)m.box({0,.21+i*.42,-.3},{w,.39,.16},"Paint 6C7673 r.6",{.bevel=.035});m.box({0,.18,-.12},{w,.36,.34},BLACK);for(int e:{1,-1}){m.channel({e*(w/2+.2),0,-.1},{e*(w/2+.2),h+.4,-.1},.8,.7,.1,FRAME2,{(double)e,0,0});hazard(m,{e*(w/2+.75)-.45,.05,.34},{1,0,0},{0,1,0},.9,h,"Paint C98A22 r.5","Paint 1D1F21 r.5",1.1,.01);m.box({e*(w/2+.75),h/2,.16},{.95,h,.34},FRAME);}m.box({0,h+1.1,.3},{w+3,2.2,1.9},"Panel 7C8583 r.6");label(m,no,{0,h*.62,-.2},{1,0,0},{0,1,0},3.4,"Lane C9C6B8 r0",.16);m.box({w/2+2.1,4.6,.3},{.7,1.1,.4},"Paint C8922B r.4");for(int i=0;i<3;i++)m.cyl({w/2+2.1,4.95-i*.32,.52},.09,.09,i==2?RED:i?BLACK:GREEN,12,{.axis='z'});m.hose({{w/2+2.1,5.1,.3},{w/2+2.1,h+1,.3}},.06,GALV,0,false,8);}

inline void room(Scene& s){
    {Kit k(s,"HGR_Room_Floor");k.m.poly({{-W/2,0,D/2},{W/2,0,D/2},{W/2,0,-D/2},{-W/2,0,-D/2}},"Slab 7F807B r1.34 w",{0,1,0});}
    Kit k(s,"HGR_Room");Mk& m=k.m;Rng g(701);
    // 벽 네 면
    IN(k,{0,0,-D/2}){wall(m,W,11);} IN(k,{-W/2,0,0},90){wall(m,D,12,{8,9});IN(k,{29.4,0,.1})shutter(k,15.4,22,"2");} IN(k,{W/2,0,0},-90)wall(m,D,13); IN(k,{0,0,D/2},180){wall(m,W,14,{3,4,5,6,7,8});
        for(int e:{1,-1}){double x=e*12;m.box({x,12.4,.5},{23.6,24.6,.5},"Corrug 66726E r.5",{.bevel=.03});for(int i=0;i<=4;i++)m.box({x-11.6+i*5.8,12.4,.95},{.5,24.6,.5},FRAME2);for(double y:{.6,8.6,16.6,24.4})m.box({x,y,.95},{23.6,.6,.5},FRAME2);hazard(m,{x-11.7,1.,1.22},{1,0,0},{0,1,0},23.4,1.4);}m.ibeam({-26,25.6,.9},{26,25.6,.9},1.6,1.2,.12,FRAME);}
    // 바닥 선, 배수로, 매입 레일, 기름때
    for(double x:{-30.,0.,30.}){double z=x==0?-20:-22,a=9.6;P3 q[4]={{x-a,0,z-9},{x+a,0,z-9},{x+a,0,z+a},{x-a,0,z+a}};for(int i=0;i<4;i++)line(m,q[i]+unit(q[(i+3)%4]-q[i])*-.0,q[(i+1)%4],.42,LANEY);for(int i=0;i<9;i++)line(m,{x-a+.6+i*2.15,0,z+a+.5},{x-a+2.0+i*2.15,0,z+a+2.6},.45,LANEY);label(m,x<0?"BAY 1":x>0?"BAY 3":"BAY 2",{x+a-3.4,.013,z+a-1.3},{1,0,0},{0,0,-1},1.5,LANEW,.17);}
    line(m,{-W/2+7,0,40},{-W/2+7,0,-32},.36,LANEW);line(m,{W/2-7,0,40},{W/2-7,0,-32},.36,LANEW);for(double x:{-6.,6.})line(m,{x,0,42},{x,0,-9.4},.3,LANEY);
    for(double x:{-3.6,3.6}){for(int e:{1,-1})m.box({x+e*.26,.02,16.4},{.2,.05,51.2},STEEL,{.bevel=-1});m.box({x,-.0,16.4},{.32,.02,51.2},BLACK,{.bevel=-1});}
    m.box({0,.0,-8.2},{86,.03,1.5},"Paint 1A1C1D",{.bevel=-1});for(int e:{1,-1})m.box({0,.03,-8.2+e*.78},{86,.07,.12},STEEL,{.bevel=-1});for(int i=0;i<43;i++){double x=-42+i*2;m.box({x-.98,.03,-8.2},{.05,.06,1.46},STEEL,{.bevel=-1});for(int j=0;j<7;j++)m.box({x,.035,-8.2-.62+j*.207},{1.9,.05,.05},"Steel 5E6468 r.5",{.bevel=-1});}
    for(int i=0;i<34;i++){P3 c{g.uniform(-40,40),.006+i*.0002,g.uniform(-34,34)};double r=g.uniform(.5,2.6);Pts p;int n=16;double a0=g.uniform(0,6);for(int j=0;j<n;j++){double a=2*PI*j/n,q=r*(.55+.6*tex::value(std::cos(a)*1.3+i*3+9,std::sin(a)*1.3+7,1<<16,1<<16,i+5));p.push_back(c+P3{std::cos(-a+a0)*q,0,std::sin(-a+a0)*q*.7});}Skin sk;sk.layer=surf::Lane;sk.tint=i%3?0x1E1D1B:0x37322B;sk.rust=1;P3 mid=c;for(int j=0;j<n;j++){vector<double> w={0,1,1};m.put({mid,p[j],p[(j+1)%n]},{{0,1,0}},&sk,nullptr,nullptr,&w);}}
    // 지붕: 골강판, 도리, 트러스
    m.box({0,H+.2,0},{W,.3,D},"Corrug 4F5856 r.6",{.bevel=-1});for(int i=0;i<=16;i++)m.channel({-W/2+i*6,H-.4,-D/2},{-W/2+i*6,H-.4,D/2},.7,.4,.06,FRAME);for(int i=0;i<7;i++){double z=-D/2+6+i*12;truss(m,{-W/2+.8,H-1,z},{W/2-.8,H-1,z},5,16,FRAME);}
    // 천장 덕트와 벽 배관
    duct(m,{-46,38.6,-37.4},{46,38.6,-37.4},3.4,2.6);for(double x:{-34.,-10.,14.,36.}){duct(m,{x,37.3,-37.4},{x,33.6,-37.4},1.8,1.8);for(int i=0;i<4;i++)m.box({x,33.5,-38.1+i*.46},{1.7,.06,.3},DARK,{.bevel=-1});}
    const P3 hw{0,0,-1.6};pipe(m,{{-47,31.4,-39.6},{47,31.4,-39.6}},.46,"Galv B1AEA3",9,hw);pipe(m,{{-47,29.8,-39.8},{40,29.8,-39.8},{40,8,-39.8}},.3,RED,10,hw);pipe(m,{{-47,28.7,-39.8},{-22.6,28.7,-39.8},{-22.6,14,-39.8}},.22,"Paint 5E7480 r.4",10,hw);valve(m,{40,15,-39.8},{0,1,0},{0,0,1},.3,RED);valve(m,{-22.6,16,-39.8},{0,1,0},{0,0,1},.22,"Paint 5E7480 r.4");gauge(m,{40,18.4,-39.45},{0,0,1},.42);
    m.hose({{40,8,-39.8},{40,7.4,-39.8},{40,7.4,-39.2}},.3,RED,.4);turn(m,{40,7.4,-39.3},{{.3,0},{.42,.05},{.42,.3},{.2,.36}},BRASS,'z');
    // 2층 통로
    double y=20,z0=-40.9,z1=-34.9;mesh(k.c,{0,y,(z0+z1)/2},W-1,z1-z0);for(double z:{z0,z1})m.channel({-W/2+.6,y-.42,z},{W/2-.6,y-.42,z},.85,.42,.07,YEL,{0,1,0});for(int i=0;i<=24;i++)m.angle({-W/2+.7+i*(W-1.4)/24,y-.1,z0},{-W/2+.7+i*(W-1.4)/24,y-.1,z1},.36,.05,FRAME2);
    for(int i=0;i<=12;i++){double x=-W/2+i*8+(i==0?.6:i==12?-.6:0);m.angle({x,14.6,-40.5},{x,y-.8,z1+.3},.5,.07,FRAME2);m.box({x,14.6,-40.4},{.12,1.1,.5},FRAME2,{.bevel=-1});m.box({x,y-.9,z1+.2},{.12,1.,.9},FRAME2,{.bevel=-1});}
    m.rail({{-W/2+.8,y,z1},{39.8,y,z1}},YEL,2.25,3);
    // 통로 밑 전선 트레이와 등
    m.tray({-W/2+1,18.3,-39.2},{W/2-1,18.3,-39.2},1.5,13,31);m.tray({-W/2+1,17.3,-39.7},{W/2-1,17.3,-39.7},.9,7,32);for(int i=0;i<=16;i++){double x=-W/2+3+i*5.6;m.hose({{x,y-.5,-39.2},{x,18.1,-39.2}},.03,STEEL,0,false,5);m.box({x,18.08,-39.2},{.1,.06,1.7},GALV,{.bevel=-1});}
    for(int i=0;i<12;i++){if(i==3||i==8)continue;double x=-W/2+4+i*8;m.box({x,19.05,-36.6},{4.2,.22,.6},"Paint C9C7BC r.2",{.bevel=.03});for(int e:{1,-1})m.box({x+e*2.05,18.86,-36.6},{.16,.3,.5},"Paint C9C7BC r.2",{.bevel=.02});if(i!=6)k.g.cyl({x,18.8,-36.6},.075,3.9,"Paint FFE2B4",10,{.axis='x'});else m.cyl({x,18.8,-36.6},.075,3.9,"Paint D8D8D2 r0",10,{.axis='x'});}
    // 벽 글씨
    for(int i=0;i<6;i++)label(m,string(1,"CAMP07"[i]),{-20.+i*8+(i>3?8:0),11.1,-42.5},{1,0,0},{0,1,0},4.6,"Lane C9C6B8 r0",.17);
    for(int i=0;i<3;i++){double x=-30+i*30.;IN(k,{x,21.5,z1+.25}){m.box({0,0,0},{8.4,2.3,.12},"Paint 2C363A r.4",{.bevel=.02});for(int e:{1,-1}){m.box({0,e*1.12,.03},{8.5,.12,.16},YEL,{.bevel=.015});for(int f:{1,-1})m.bolt({e*3.95,f*.8,.06},{0,0,1},.07);}label(m,"BAY "+std::to_string(i+1),{0,0,.07},{1,0,0},{0,1,0},1.35,"Paint D3CFC0 r.5",.18);}}
    // 계단: 동쪽 벽을 따라 통로로 오른다
    {double x=44.4,za=-10,zb=-34.9;int n=26;for(int e:{1,-1}){m.channel({x+e*1.7,.3,za},{x+e*1.7,y-.2,zb},1.,.3,.07,YEL,{0,1,0});for(int i=0;i<=5;i++){P3 p=mix(P3{x+e*1.7,.5,za},P3{x+e*1.7,y,zb},i/5.);m.hose({p,p+P3{0,2.3,0}},.05,YEL,0,false,8);}for(double h:{1.2,2.3})m.hose({P3{x+e*1.7,.5+h,za},P3{x+e*1.7,y+h,zb}},.055,YEL,0,true,9);}for(int i=0;i<n;i++){P3 p=mix(P3{x,.7,za-.4},P3{x,y,zb+.2},(double)i/(n-1));m.box(p,{3.3,.09,.95},"Tread 6F767B r.4",{.bevel=-1});m.box(p+P3{0,-.02,.46},{3.3,.16,.05},YEL,{.bevel=-1});}for(double t:{.35,.7}){P3 p=mix(P3{x,.3,za},P3{x,y,zb},t);for(int e:{1,-1})m.ibeam(P3{x+e*1.7,0,p.z},P3{x+e*1.7,p.y-.4,p.z},.7,.6,.08,FRAME2,{0,0,1});}}
}
inline void crane(Scene& s){ // 천장 크레인. 동서로 걸친 거더와 갈고리
    Kit k(s,"HGR_Crane");Mk& m=k.m;double y=35,z=-5;for(double e:{1,-1}){m.ibeam({e*45.2,32.4,-D/2+1},{e*45.2,32.4,D/2-1},2.4,1.3,.14,FRAME);m.box({e*45.2,33.7,0},{.36,.3,D-3},STEEL,{.bevel=.03});for(int i=0;i<=5;i++){double q=-D/2+1+i*(D-2)/5;m.box({e*46.3,31,q},{2,.5,1.1},FRAME);m.angle({e*47,28.6,q},{e*45,30.8,q},.6,.08,FRAME);}
        m.box({e*45.2,34.4,z},{1.3,1.3,9},YEL);for(int q:{1,-1})m.cyl({e*45.2,34.1,z+q*3.6},.5,.4,STEEL,24,{.axis='x'});m.box({e*43.7,35.6,z+3.6},{1.6,1.1,1.1},"Paint 5E6B70 r.4");}
    for(double e:{1.,-1.}){m.box({0,y,z+e*2.2},{90,2.7,1.0},YEL,{.bevel=.05});for(double f:{1.,-1.})m.box({0,y+f*1.36,z+e*2.2},{90,.12,1.4},YEL,{.bevel=.02});m.box({0,y+1.5,z+e*2.2},{88,.18,.24},STEEL,{.bevel=.02});for(int i=0;i<=18;i++)m.box({-45+i*5.,y,z+e*2.2},{.1,2.6,1.3},YEL,{.bevel=-1});}
    label(m,"SWL 20 T",{14,y,z+2.72},{1,0,0},{0,1,0},1.7,"Paint 191A1B r.3",.18);hazard(m,{-44.6,y-1.2,z+2.71},{1,0,0},{0,1,0},6,2.4);hazard(m,{38.6,y-1.2,z+2.71},{1,0,0},{0,1,0},6,2.4);
    double x=-15;m.box({x,y+2.4,z},{5,.7,5.6},"Paint 5E6B70 r.4");m.cyl({x-.4,y+3.6,z},.95,3.2,"Paint 3A4348 r.3",28,{.axis='x'});for(int i=0;i<12;i++)ring(m,{x-1.6+i*.24,y+3.6,z},.97,.06,STEEL,'x',24);m.box({x+2,y+3.4,z-.4},{1.4,1.5,1.6},"Paint 5E7480 r.4");m.cyl({x+1.9,y+3.4,z+1.1},.6,1.4,"Paint 5E7480 r.4",24,{.axis='z'});
    double hy=23;for(int i=0;i<4;i++)m.hose({{x-.55+i*.36,y+2.7,z+(i%2?.3:-.3)},{x-.45+i*.3,hy+1.4,z+(i%2?.25:-.25)}},.035,STEEL,0,false,7);m.box({x,hy+.9,z},{1.5,1.5,.9},YEL,{.bevel=.12});for(int e:{1,-1})m.cyl({x,hy+1.1,z+e*.3},.62,.2,STEEL,28,{.axis='z'});hazard(m,{x-.72,hy+.3,z+.455},{1,0,0},{0,1,0},1.44,.42);m.cyl({x,hy-.1,z},.2,.6,STEEL,16);m.hose({{x,hy-.4,z},{x,hy-.8,z},{x+.55,hy-1.15,z},{x+.5,hy-1.85,z},{x-.1,hy-2.05,z},{x-.55,hy-1.7,z},{x-.5,hy-1.35,z}},.17,STEEL,.35,true,12);
    m.cable({x-6,y+.9,z+2.9},{-44,y+.9,z+2.9},1.2,.09,BLACK,18);
}

// 정비 받침대. 원점은 기체 발밑, 기체 앞이 +Z
inline void cradle(Scene& s){
    Kit k(s,"HGR_Cradle");Mk& m=k.m;const S TW="Paint 58676A r.5",ARM="Paint C08A2A r.55";
    // 받침판: 무늬 강판 네 장과 테
    m.box({0,.27,0},{13,.54,13},"Paint 32393C r.5",{.bevel=.05});for(int x:{-1,1})for(int z:{-1,1}){m.box({x*2.72,.56,z*2.72},{5.36,.1,5.36},"Tread 737A7E r.3",{.bevel=.02});for(int a:{-1,1})for(int b:{-1,1})m.bolt({x*2.72+a*2.4,.6,z*2.72+b*2.4},{0,1,0},.07);}
    for(int e:{1,-1}){hazard(m,{-6.4,.545,e*6.05+.42},{1,0,0},{0,0,-1},12.8,.84,"Paint C98A22 r.5","Paint 1D1F21 r.5",.9,.004);m.box({e*6.05,.57,0},{.7,.06,11.2},"Paint C08A2A r.7",{.bevel=.01});}hazard(m,{-6.45,.06,6.5},{1,0,0},{0,1,0},12.9,.42,"Paint C98A22 r.5","Paint 1D1F21 r.5",.9,.006);
    for(int e:{1,-1})for(int f:{1,-1}){m.box({e*3.3,.75,f*2.1-.2},{.5,.36,1.1},ARM,{.bevel=.05});m.cyl({e*3.3,.75,f*2.1-.2},.12,.9,STEEL,14,{.axis='x'});} // 발 고정 쐐기
    // 격자 기둥 둘
    for(int e:{1,-1}){double x=e*7.6,z=-3.6,a=.95,b=1.05,y0=1.1,y1=17;m.box({x,.45,z},{3.3,.9,4},"Conc 8A8A84",{.bevel=.07});plate(m,{x,.98,z},{2.6,.16,2.9},TW);for(int p:{1,-1})for(int q:{1,-1}){P3 o{x+p*a,0,z+q*b};m.push({},kit::M3{});m.box(o+P3{0,(y0+y1)/2,-q*.15},{.09,y1-y0,.4},TW,{.bevel=-1});m.box(o+P3{-p*.15,(y0+y1)/2,0},{.4,y1-y0,.09},TW,{.bevel=-1});m.pop();}
        int n=8;for(int i=0;i<n;i++){double ya=y0+(y1-y0)*i/n,yb=y0+(y1-y0)*(i+1)/n;for(int q:{1,-1}){P3 A{x-a,i%2?yb:ya,z+q*b},B{x+a,i%2?ya:yb,z+q*b};m.push((A+B)*.5,m.along(B-A,{0,0,1}));m.box({},{.26,.05,len(B-A)},TW,{.bevel=-1});m.pop();P3 C{x+q*a,i%2?ya:yb,z-b},E{x+q*a,i%2?yb:ya,z+b};m.push((C+E)*.5,m.along(E-C,{1,0,0}));m.box({},{.26,.05,len(E-C)},TW,{.bevel=-1});m.pop();}if(i%2)for(int q:{1,-1}){m.box({x,yb,z+q*b},{2*a,.24,.07},TW,{.bevel=-1});m.box({x+q*a,yb,z},{.07,.24,2*b},TW,{.bevel=-1});}}
        plate(m,{x,17.1,z},{2.5,.2,2.7},TW);m.ladder({x+e*1.35,1,z},17.6,{(double)e,0,0},GALV);
        // 어깨를 잡는 팔: 받침, 상자 거더, 유압 실린더, 고무 패드
        m.box({x-e*1.2,10.8,-3.3},{.7,2,1.7},ARM,{.bevel=.05});for(int q:{1,-1})for(int r:{1,-1})m.bolt({x-e*1.2,10.8+q*.75,-3.3+.86},{0,0,1},.1);P3 A{x-e*1.4,10.95,-3.2},B{e*4.55,10.9,-2.35};m.push((A+B)*.5,m.along(B-A,{0,1,0}));double L=len(B-A);m.box({0,0,0},{.62,.85,L},ARM,{.bevel=.05});for(int i=0;i<3;i++)for(int q:{1,-1})m.cyl({q*.32,0,-L*.3+i*L*.3},.2,.05,DARK,16,{.axis='x'});m.pop();
        P3 c0{x-e*1.5,9.4,-3.1},c1{e*4.75,10.35,-2.45},cm=mix(c0,c1,.55);m.hose({c0,cm},.2,"Paint 3A4348 r.3",0,true,16);m.hose({cm,c1},.1,"Steel B9BEC2",0,true,14);for(P3 p:{c0,c1})m.cyl(p,.2,.5,STEEL,16,{.axis='z'});m.hose({c0+P3{0,.2,.1},c0+P3{-e*.1,.55,.4},cm+P3{0,.35,.2},cm+P3{0,.18,0}},.045,BLACK,.2);
        m.box({e*4.22,10.8,-2.2},{.34,2.0,1.7},ARM,{.bevel=.05});m.box({e*3.94,10.8,-2.2},{.24,1.8,1.5},"Rubber 27292B",{.bevel=.07});for(int q:{1,-1})for(int r:{1,-1})m.bolt({e*4.4,10.8+q*.78,-2.2+r*.62},{(double)e,0,0},.07);
        // 전원과 냉각수 관: 머리보에서 등으로 늘어진다
        for(int i=0;i<3;i++){double q=i*.24;m.hose({{e*(6.1-i*.6),16.3,-4.7-q},{e*(5.4-i*.4),14.6-i*.4,-5.2-q},{e*(3.2-i*.2),12.0-i*.5,-4.6-q},{e*(1.5-i*.1),10.2-i*.35,-3.2},{e*(1.0-i*.2),8.5-i*.22,-1.75}},.17-.035*i,i==1?"Rubber 5A3A22":BLACK,1.4);m.push({e*(1.0-i*.2),8.55-i*.22,-1.8},m.along({0,-.55,.85},{0,1,0}));m.cyl({},.21-.03*i,.42,BRASS,16,{.axis='z'});m.pop();}
        // 조작함, 압력계, 상태등
        m.box({x+e*.1,5.4,z+1.45},{1.4,2.2,.6},"Paint 6E7A7A r.35",{.bevel=.05});gauge(m,{x-.3,6.0,z+1.76},{0,0,1},.2);gauge(m,{x+.34,6.0,z+1.76},{0,0,1},.2);for(int i=0;i<4;i++)m.cyl({x-.4+i*.27,5.3,z+1.8},.075,.09,i==3?RED:i==2?YEL:BLACK,12,{.axis='z'});m.box({x,4.75,z+1.77},{.9,.3,.02},"Paint C6C2B2 r.1",{.bevel=-1});k.g.box({x+e*.1,6.75,z+1.45},{.34,.24,.34},e>0?"Paint FF7A1E":"Paint 4BD06A",{.bevel=.03});for(int i=0;i<3;i++)m.hose({{x-.3+i*.3,4.3,z+1.45},{x-.3+i*.3,2.4,z+1.45},{x-.3+i*.3,1.4,z+1.2}},.05,GALV,.3);
        wheel(m,{x-e*.95,3.4,z+1.35},{0,0,1},.42,RED);m.hose({{x-e*.95,3.4,z+1.2},{x-e*.95,3.4,z+.6},{x-e*.95,1.1,z+.6}},.12,"Paint 5E7480 r.4",.3);
    }
    // 머리보, 호이스트, 등
    for(int q:{1,-1})m.ibeam({-8.8,17.65,-3.6+q*.8},{8.8,17.65,-3.6+q*.8},.95,.6,.08,TW);for(int i=0;i<7;i++)m.box({-6+i*2.,17.65,-3.6},{.1,.8,1.1},TW,{.bevel=-1});m.box({0,17.0,-4.75},{13.2,.16,.9},GALV,{.bevel=-1});for(int i=0;i<6;i++)m.hose({{-6.4,17.16+.02*i,-5.05+i*.11},{6.4,17.16+.02*i,-5.05+i*.11}},.05+.01*(i%2),i%3?BLACK:"Rubber 5A3A22",0,false,7);
    m.box({0,16.7,-3.6},{1.3,.9,1.2},YEL,{.bevel=.08});m.cyl({.95,16.7,-3.6},.36,.8,"Paint 3A4348 r.3",20,{.axis='x'});m.hose({{0,16.3,-3.6},{0,14.4,-3.6}},.045,STEEL,0,false,7);m.box({0,14.2,-3.6},{.4,.5,.3},YEL);m.hose({{0,14,-3.6},{0,13.75,-3.6},{.2,13.6,-3.6},{.16,13.35,-3.6},{-.08,13.32,-3.6},{-.18,13.5,-3.6}},.06,STEEL,.1);
    for(int e:{1,-1}){AT(m,{e*3.4,16.9,-2.65},rotX(-30)){m.box({0,0,0},{1.7,.55,.3},DARK,{.bevel=.05});for(int i=0;i<7;i++)m.box({-.7+i*.233,0,-.2},{.05,.5,.16},DARK,{.bevel=-1});}AT(k.g,{e*3.4,16.9,-2.65},rotX(-30))k.g.box({0,0,.155},{1.5,.4,.01},"Paint FFE9C8",{.bevel=-1});}
    // 뒤쪽 작업 발판: 오른쪽은 허리, 왼쪽은 어깨 높이
    for(int e:{1,-1}){double y=e>0?4.2:7.4,x0=e*4.4,x1=e*8.9,z0=-9,z1=-5;mesh(k.c,{(x0+x1)/2,y,(z0+z1)/2},std::abs(x1-x0),z1-z0);for(double z:{z0,z1})m.channel({x0,y-.3,z},{x1,y-.3,z},.6,.3,.06,YEL);for(double x:{x0,(x0+x1)/2,x1})m.channel({x,y-.3,z0},{x,y-.3,z1},.6,.3,.06,YEL);m.rail({{x0,y,z0},{x1,y,z0},{x1,y,z1}},YEL,2.2,2.2);for(double x:{x0+e*.2,x1-e*.2}){m.ibeam({x,.1,z0+.2},{x,y-.6,z0+.2},.55,.5,.07,TW,{0,0,1});plate(m,{x,.06,z0+.2},{1.1,.12,1.1},TW,.18,.06);}m.angle({x0+e*.2,y*.35,z0+.2},{x1-e*.2,y-.8,z0+.2},.3,.05,TW);if(e<0)m.ladder({(x0+x1)/2,.1,z0-.25},y+1.6,{0,0,-1},GALV);else for(int i=0;i<6;i++){m.box({x0-1.3+.0,.7+i*.7,z1-.9-i*.0},{.01,.01,.01},TW,{.bevel=-1});}}
    // 벽 쪽 전선 받침
    for(int e:{1,-1}){m.tray({e*7.6,18.4,-4.9},{e*7.6,18.4,-20},1.2,9,40+e);for(double z:{-8.,-14.})m.hose({{e*7.6,18.3,z},{e*7.6,18.3,z}},.03,STEEL,0,false,5);}
}
inline void bench(Scene& s){ // 작업대. 앞이 +Z
    Kit k(s,"HGR_Bench");Mk& m=k.m;m.box({0,3.35,0},{12,.32,4.2},WOOD,{.bevel=.04});m.box({0,3.3,2.12},{12.06,.42,.08},STEEL,{.bevel=.015});m.box({-3.4,3.53,0},{5,.04,3.9},"Steel 80868A r.4",{.bevel=-1});
    for(int e:{1,-1}){for(int z:{1,-1}){m.box({e*5.7,1.6,z*1.75},{.32,3.2,.32},NAVY,{.bevel=.03});m.box({e*5.7,.05,z*1.75},{.6,.1,.6},NAVY,{.bevel=.015});}m.box({e*5.7,.9,0},{.2,.3,3.3},NAVY,{.bevel=.02});}m.box({0,.95,-1.75},{11.2,.3,.2},NAVY,{.bevel=.02});m.box({-1.6,.8,0},{7,.1,3.4},"Tread 6A7176 r.4",{.bevel=-1});
    m.box({3.9,1.75,.1},{3,2.9,3.7},NAVY,{.bevel=.04});double y=.42;for(double h:{.95,.75,.55,.45}){m.box({3.9,y+h/2,1.98},{2.8,h-.05,.07},NAVY,{.bevel=.02});m.hose({{3.2,y+h*.68,2.0},{3.2,y+h*.68,2.12},{4.6,y+h*.68,2.12},{4.6,y+h*.68,2.0}},.035,STEEL,.04);m.box({3.9,y+h*.3,2.025},{.6,.16,.01},"Paint C6C2B2 r.1",{.bevel=-1});y+=h;}
    // 공구판: 렌치, 망치, 톱이 걸린다
    m.box({0,6.3,-1.95},{12,5.2,.12},"Paint 3F4B50 r.4",{.bevel=.02});for(int e:{1,-1}){m.box({e*5.95,5.6,-1.95},{.2,6.8,.24},NAVY);}m.box({0,8.95,-1.95},{12.1,.2,.24},NAVY);Rng g(77);for(int i=0;i<15;i++)for(int j=0;j<6;j++)m.cyl({-5.4+i*.77,4.2+j*.84,-1.885},.03,.02,"Paint 15181A r0",6,{.axis='z',.caps="+"});
    auto wrench=[&](double x,double yy,double L){m.box({x,yy,-1.82},{.13,L,.06},STEEL,{.bevel=.015});for(int e:{1,-1}){m.cyl({x,yy+e*L/2,-1.82},.17,.08,STEEL,18,{.axis='z'});m.cyl({x+(e>0?0:.0),yy+e*(L/2+(e>0?.06:0)),-1.775},.085,.02,"Paint 15181A r0",6,{.axis='z',.caps="+"});}};for(int i=0;i<7;i++)wrench(-5.2+i*.43,6.9-i*.09,2.1-i*.2);
    for(int i=0;i<3;i++){double x=-1.7+i*.75;m.cyl({x,6.4,-1.8},.06,1.7,WOOD,12);m.box({x,7.25,-1.78},{.62,.24,.24},i==1?"Rubber 6A2A22":STEEL,{.bevel=.03});}m.box({1.3,7.6,-1.84},{2.3,.55,.03},STEEL,{.bevel=-1});m.box({2.6,7.55,-1.82},{.6,.7,.14},ORG,{.bevel=.04});
    for(int i=0;i<6;i++){m.cyl({1.0+i*.32,5.9,-1.8},.05,.7,STEEL,10);m.cyl({1.0+i*.32,6.42,-1.8},.09,.5,i%2?ORG:BLACK,12);}ring(m,{4.5,6.6,-1.8},.75,.08,ORG,'z');ring(m,{4.5,6.6,-1.68},.68,.08,ORG,'z');coil(m,{4.9,3.53,-1.1},.5,5,.06,BLACK,5);m.box({3.9,5.1,-1.78},{2.4,.05,.5},STEEL,{.bevel=-1});for(int i=0;i<6;i++)m.cyl({3+i*.36,5.35,-1.72},.12,.46,i%3==0?"Paint B85F26 r.2":i%3==1?"Paint 8A9094 r.2":"Paint 34424E r.2",14);
    vise(m,{-5.0,3.5,1.4},0);crate(m,{-1.9,3.52,-.6},12,{1.5,.8,1.1},"Paint 545D43 r.3");
    // 손보던 구동기: 원통, 플랜지, 풀어 둔 볼트
    AT(m,{.9,3.95,.6},78){m.cyl({0,0,0},.42,1.7,"Paint 3A4348 r.3",28,{.axis='z'});flange(m,{0,0,.85},{0,0,1},.34,STEEL,8);m.cyl({0,0,1.3},.16,.9,"Steel B9BEC2",18,{.axis='z'});m.box({0,.45,-.3},{.4,.26,.6},BRASS,{.bevel=.03});m.hose({{0,.55,-.3},{.1,.9,-.6},{.5,.7,-1.1},{.8,-.36,-1.2}},.05,BLACK,.25);}for(int i=0;i<9;i++)m.cyl({1.9+g.uniform(-.4,.4),3.57,1.3+g.uniform(-.4,.4)},.05,.09,STEEL,6,{.smooth=false});m.box({2.7,3.55,.9},{1.1,.05,.8},"Canvas 7C7A6E",{.bevel=.01});
    m.box({-3.4,3.56,1.2},{1.0,.02,1.35},"Paint D2D0C6 r0",{.bevel=-1});m.box({-3.3,3.575,1.1},{.9,.02,1.2},"Paint BFC6C8 r0",{.bevel=-1});turn(m,{-2.4,3.52,1.5},{{0,.02},{.15,0},{.16,.38},{.14,.38},{.13,.06},{0,.05}},"Paint 4E5F4B r.2");
    m.hose({{4.9,3.5,-1.3},{4.9,5.2,-1.2},{4.4,6.5,-.7}},.04,DARK,.1);AT(m,{4.2,6.4,-.45},rotX(28)){turn(m,{0,-.2,0},{{.42,0},{.4,.05},{.18,.34},{.12,.42},{0,.44}},"Paint 2F4A40 r.2");}AT(k.g,{4.2,6.4,-.45},rotX(28))k.g.cyl({0,-.16,0},.26,.05,"Paint FFE2B4",18);
    drum(m,{-2.9,0,-.2},GREY);m.box({-.4,1.2,.2},{1.6,.7,1.6},"Paint 545D43 r.4",{.bevel=.04});coil(m,{1.3,.86,.3},.7,8,.08,BLACK,8);
}
inline void terminal(Scene& s){ // 통신 단말. 화면 자리(0, 6.97, 0.42)는 HangarStage의 통화 화면과 맞춘다
    Kit k(s,"HGR_Terminal");Mk& m=k.m;const S B="Paint 46565C r.4",B2="Paint 2A3135 r.35";
    m.box({0,2.2,-.2},{5.4,4.2,2.5},B,{.bevel=.06});m.box({0,.12,-.2},{5.2,.24,2.3},DARK);for(int e:{1,-1}){m.box({e*1.32,2.2,1.07},{2.5,3.7,.07},B,{.bevel=.025});m.box({e*.35,2.5,1.13},{.09,.6,.08},STEEL,{.bevel=.015});for(int i=0;i<6;i++)m.box({e*1.4,.9+i*.13,1.11},{1.6,.05,.03},DARK,{.bevel=-1});for(int q:{1,-1})m.cyl({e*2.45,2.2+q*1.4,1.12},.06,.05,STEEL,10,{.axis='z'});}
    AT(m,{0,4.62,1.0},rotX(14)){m.box({0,0,0},{5.3,.34,2.2},B,{.bevel=.05});m.box({-.55,.2,.15},{3.4,.1,1.3},B2,{.bevel=.02});for(int r=0;r<5;r++)for(int c=0;c<14;c++){if(r==4&&c>3&&c<10){if(c==4)m.box({-.55,.29,.15+.5},{1.36,.09,.19},"Paint A9A79C r0",{.bevel=.02});continue;}m.box({-2.12+c*.235+.045,.29,-.35+r*.25},{.2,.09,.2},c==0||c==13||r==4?"Paint 6B716F r0":"Paint A9A79C r0",{.bevel=.02});}
        m.box({1.95,.2,.1},{1.1,.08,1.5},B2,{.bevel=.02});for(int i=0;i<3;i++)for(int j=0;j<2;j++){turn(m,{1.62+i*.33,.24,-.35+j*.36},{{.11,0},{.1,.12},{.07,.14},{0,.14}},BLACK);m.box({1.62+i*.33,.385,-.35+j*.36-.05},{.02,.01,.09},"Paint D8D6CC r0",{.bevel=-1});}turn(m,{1.95,.24,.6},{{.05,0},{.045,.34},{.1,.38},{.1,.5},{0,.54}},BLACK);}
    // 화면 틀과 옆 장비
    AT(m,{0,6.9,-.5},rotX(-6)){m.box({0,0,-.5},{5.9,4.1,1.5},B2,{.bevel=.09});for(int e:{1,-1}){m.box({0,e*1.86,.55},{5.9,.36,.7},B2,{.bevel=.06});m.box({e*2.76,0,.55},{.38,4.08,.7},B2,{.bevel=.06});}for(int e:{1,-1})for(int f:{1,-1})m.cyl({e*2.76,f*1.86,.91},.06,.04,STEEL,10,{.axis='z'});for(int i=0;i<9;i++)m.box({0,2.06,-1.1+i*.14},{4.4,.02,.06},DARK,{.bevel=-1});m.box({0,2.28,.2},{5.9,.1,1.7},B2,{.bevel=.03});}
    m.box({-4.1,2.9,-.4},{2.2,5.8,2.2},B,{.bevel=.05});for(int i=0;i<5;i++){double y=.75+i*1.07;m.box({-4.1,y,.74},{1.95,1.0,.1},i%2?B2:"Paint 6B7473 r.3",{.bevel=.025});for(int e:{1,-1})m.hose({{-4.1+e*.85,y-.28,.78},{-4.1+e*.85,y-.28,.92},{-4.1+e*.85,y+.28,.92},{-4.1+e*.85,y+.28,.78}},.025,STEEL,.03);if(i%2)for(int j=0;j<6;j++)k.g.box({-4.6+j*.17,y+.25,.8},{.07,.05,.02},j%3==0?"Paint 7A3A10":"Paint 1F7A3A",{.bevel=-1});else{turn(m,{-4.35,y,.78},{{.2,0},{.19,.12},{0,.13}},BLACK,'z');for(int j=0;j<4;j++)m.box({-3.75+(j%2)*.24,y-.15+(j/2)*.28,.81},{.14,.1,.04},BLACK,{.bevel=-1});}}
    m.box({-4.1,6.4,-.3},{1.5,1.0,1.3},GREEN,{.bevel=.05});for(int i=0;i<8;i++)m.box({-4.5+i*.11,6.5,.36},{.04,.5,.02},DARK,{.bevel=-1});turn(m,{-3.7,6.45,.34},{{.13,0},{.12,.1},{0,.11}},BLACK,'z');
    m.hose({{-2.8,2,-1.2},{-3.6,1.2,-2},{-5.4,.18,-2.6},{-8.4,.14,-2.9}},.2,BLACK,1);for(int i=0;i<3;i++)m.hose({{-2.4+i*.3,3.4,-1.4},{-2.6+i*.3,1.0,-1.9},{-2.4+i*1.1,.12,-2.6},{-4.6+i*1.4,.1,-4}},.08,i==1?"Rubber 5A3A22":BLACK,.7);m.hose({{2.4,8.6,-1.2},{2.4,13.4,-1.2}},.05,STEEL,0,true,8);m.cyl({2.4,9.2,-1.2},.12,.8,BLACK,12);
    m.box({2.75,5.3,.6},{.4,.5,.6},BLACK,{.bevel=.05});m.hose({{2.75,5.5,.8},{3.3,5.0,1.0},{3.2,3.6,1.1},{2.8,3.4,.9}},.045,BLACK,.5);
    // 접이의자
    AT(m,{.6,0,4.6},200){for(int e:{1,-1}){m.hose({{e*.75,0,.9},{e*.75,4.0,-.85}},.05,GALV,0,true,8);m.hose({{e*.68,0,-.8},{e*.68,2.05,.6}},.05,GALV,0,true,8);}m.box({0,2.05,.05},{1.5,.12,1.4},GREEN,{.bevel=.03});m.box({0,3.6,-.72},{1.55,.75,.1},GREEN,{.bevel=.03});}
}
inline void terminalScreen(Scene& s){modules::Brush b{s,"HGR_Terminal",{},{}};b.light({0,6.95,.28},{5.1,3.3,.04},0x1B4A50,{{-6,0,0},0});for(int i=0;i<9;i++)b.light({-1.75+((i*3)%4)*.12,8.25-i*.24,.45-i*.0252},{.6+((i*7)%5)*.36,.045,.01},i==3?0xFFB45A:0x9FE6EC,{{-6,0,0},0});for(int i=0;i<8;i++)b.light({1.35+(i%4)*.3,6.35-(i/4)*.42,.24-(i/4)*.044},{.22,.28,.01},i==5?0xFF6A4A:0x3F8E96,{{-6,0,0},0});for(int i=0;i<12;i++)b.light({-1.9+i*.24,5.75+.35*std::sin(i*1.3),.205-.035*std::sin(i*1.3)*-1},{.16,.05,.01},0x9FE6EC,{{-6,0,0},0});}
inline void lamp(Scene& s){Kit k(s,"HGR_Lamp");highbay(k.m,k.g,{0,0,0},7.4);}
inline void crates(Scene& s){Kit k(s,"HGR_Crates");Mk& m=k.m;pallet(m,{0,0,0},0,5.4,4.6);crate(m,{-1.2,.28,-.9},0,{2.7,1.9,2.2});crate(m,{1.45,.28,-.9},0,{2.3,1.9,2.2});crate(m,{-1.0,.28,1.3},2,{3.0,1.5,1.9},"Paint 5E6353 r.4");crate(m,{-.4,2.2,-.9},-7,{3.0,1.7,2.1});m.box({1.6,.95,1.3},{1.7,1.3,1.6},"Wood A08258 x.4",{.bevel=.02});m.box({1.6,1.62,1.3},{1.74,.05,1.64},"Wood 8A6C4B x.4",{.bevel=-1});
    for(double x:{-1.6,.6}){Pts p={{x,.3,-2.05},{x,2.2,-2.08},{x+.05,4.0,-1.98},{x+.05,4.0,.2},{x,2.2,.3}};m.hose(p,.03,"Canvas C08A2A",.05);}drum(m,{4.2,0,-1.2},"Paint 3E5A6E r.5");drum(m,{4.3,0,.3},"Paint 3E5A6E r.5");drum(m,{5.5,0,-.6},"Paint 8E4A26 r.6");bottle(m,{4.4,0,1.7},"Paint 5E7480 r.3");}

// 벽과 바닥에 흩어진 살림. 자리는 방 좌표
inline void clutter(Scene& s){
    Kit k(s,"HGR_Clutter");Mk& m=k.m;Rng g(88);
    cabinet(m,{-3,0,-40.2},0,{3,6.4,1.8},GREY,3);cabinet(m,{3.4,0,-40.2},0,{4.4,7.2,1.8},"Paint 6E7A7A r.35",4);cabinet(m,{24.4,0,-40.2},0,{4.4,6.8,1.8},"Paint 6E7A7A r.35",5);cabinet(m,{-27,0,-40.2},0,{3,6.4,1.8},GREY,6);cabinet(m,{-44,0,-40.2},0,{4.4,7.2,1.8},"Paint 5D6A6C r.4",7);cabinet(m,{46.2,0,18},-90,{6,7,1.8},"Paint 6E7A7A r.35",8);cabinet(m,{46.2,0,11.4},-90,{4.4,6,1.8},GREY,9);cabinet(m,{46.2,0,-1.6},-90,{3,6.6,1.8},GREEN,10);
    toolbox(m,{8.9,0,-11.4},-52);toolbox(m,{-22.6,0,-12.2},38,"Paint 34424E r.4");toolbox(m,{22,0,-36.2},4);toolbox(m,{-13.5,0,-29},8,"Paint C08A2A r.4");
    for(double x:{-8.,8.,-24.,32.})extinguisher(m,{x+1.25,2.6,-40.3},0);hoseReel(m,{-8,10.4,-39.9},0);hoseReel(m,{24,10.4,-39.9},0,"Paint 34424E r.4");hoseReel(m,{-46.6,9,-8.4},90,YEL);
    for(int i=0;i<4;i++)drum(m,{-43.5+i%2*1.35,0,-34+i/2*1.35},i==2?S("Paint 8E4A26 r.6"):S("Paint 3E5A6E r.5"));drum(m,{-41.2,0,-33.2},GREY,true);
    AT(m,{12.8,0,-28.6},-20){m.box({0,.5,0},{1.6,.12,1.1},YEL);for(int e:{1,-1}){tyre(m,{e*.9,.45,-.2},.45,.22,'x',YEL);m.hose({{e*.7,.5,-.5},{e*.7,3.4,-.7},{e*.7,3.8,-1.2}},.05,YEL,.3);}m.hose({{-.7,3.8,-1.2},{.7,3.8,-1.2}},.05,YEL,0);m.box({0,2.2,-.55},{1.5,.12,.1},YEL);bottle(m,{-.38,.56,0},"Paint 5E7480 r.3");bottle(m,{.4,.56,0},"Paint 7A2F28 r.3");m.hose({{-.38,3.6,.1},{-.2,3.9,.4},{.3,2.6,.9},{.1,1.2,1.0},{.6,.1,1.3},{1.8,.08,2.2},{3.0,.08,1.6}},.05,"Rubber 7A2F28",.5);} // 용접 가스 수레
    spool(m,{-20.2,0,-26.4},24,1.3,1.2);spool(m,{42,0,-14.4},70,1.1,1.0,"Rubber 5A3A22");
    ladderA(m,{-18.4,0,-15.2},58,6.4);ladderA(m,{37.5,0,-30},-20,5.2);
    lampstand(m,k.g,{12.6,0,-13.4},-122,5.6);lampstand(m,k.g,{-19.8,0,-9.6},-140,5.4);
    for(P3 p:{P3{-7.4,0,-9.9},P3{7.2,0,-9.7},P3{-22,0,-10.6},P3{18.6,0,-11},P3{-11.2,0,-31}})cone(m,p);
    m.box({17.4,.02,-19},{3.2,.03,2.2},"Tread 6A7176 r.5",{.bevel=-1});pallet(m,{18.4,0,-21.6},8,3.4,3);for(int i=0;i<3;i++)tyre(m,{18.3,.62+i*.72,-21.6},1.35,.7,'y',"Paint 545D43 r.4");
    // 바닥을 가로지르는 전선과 공기 호스
    m.hose({{12.6,.08,-13.0},{11,.08,-15},{12.4,.08,-20},{10.4,.08,-26},{11.6,.08,-33},{9.6,.08,-39.6}},.07,BLACK,1.6);m.hose({{8.6,.07,-22},{10.6,.07,-24},{9.2,.07,-28},{7.0,.07,-32},{5.6,.07,-39}},.09,"Rubber C08A2A",1.4);m.hose({{-19.8,.08,-9.2},{-17,.08,-12},{-18.8,.08,-18},{-16.4,.08,-25},{-19.6,.08,-33},{-18.6,.08,-39}},.07,BLACK,1.5);coil(m,{11.4,0,-17.6},1.0,9,.08,"Rubber 5A3A22",9);coil(m,{-24.2,0,-37.6},1.1,10,.08,BLACK,10);
    // 떼어 낸 관절 덮개를 올린 받침, 엔진 스탠드
    AT(m,{-12.2,0,-20.4},-16){for(int e:{1,-1})for(int f:{1,-1}){m.beam({e*1.5,0,f*.9},{e*1.2,2.6,f*.25},.16,ORG);}for(int e:{1,-1})m.box({e*1.2,2.65,0},{.24,.2,1.4},ORG);m.cyl({0,3.5,0},.85,3.6,"Paint 2D3236 r.25",36,{.axis='x'});for(int i=0;i<6;i++)m.cyl({-1.35+i*.54,3.5,0},.95,.16,"Steel 777D81 r.3",36,{.axis='x'});flange(m,{1.95,3.5,0},{1,0,0},.6,STEEL,10);m.cyl({-2.2,3.5,0},.5,.9,"Steel 9AA0A4",28,{.axis='x'});for(int i=0;i<4;i++)m.hose({{-1.2+i*.6,4.35,.1},{-1.2+i*.6,4.7,.5},{-.9+i*.5,3.9,1.1},{-.6+i*.4,2.9,.9}},.06,i%2?BRASS:BLACK,.25);m.box({0,4.55,-.2},{1.5,.5,.7},"Paint 6B7473 r.3",{.bevel=.05});}
    // 지게차
    AT(m,{-37,0,24},152){const S Y="Paint C08A2A r.45";m.box({0,1.6,-1.4},{2.7,1.5,3.6},Y,{.bevel=.14});m.box({0,1.75,-3.3},{2.8,2.0,1.1},"Paint 33393C r.4",{.bevel=.2});m.box({0,1.2,1.1},{2.4,.7,1.6},Y,{.bevel=.08});m.box({0,2.65,-1.6},{1.4,.4,1.3},BLACK,{.bevel=.12});m.box({0,3.4,-2.3},{1.4,1.5,.35},BLACK,{.bevel=.12});for(int e:{1,-1}){tyre(m,{e*1.35,.85,1.2},.85,.6,'x',Y);tyre(m,{e*1.2,.7,-2.9},.7,.5,'x',Y);m.hose({{e*1.15,2.1,.8},{e*1.05,5.4,.1},{e*1.05,5.5,-2.6},{e*1.15,2.6,-3.0}},.09,DARK,.3);m.channel({e*.8,.3,2.1},{e*.8,6.2,2.1},.5,.35,.08,DARK,{(double)e,0,0});m.box({e*.7,.2,4.0},{.5,.14,3.6},STEEL,{.bevel=.03});m.box({e*.7,1.0,2.35},{.5,1.6,.16},STEEL,{.bevel=.03});m.hose({{e*.35,.8,2.05},{e*.35,5.0,2.05}},.1,STEEL,0,true,12);}for(int i=0;i<6;i++)m.box({0,5.52,-2.4+i*.48},{2.1,.06,.12},DARK,{.bevel=-1});for(double y:{.7,1.7,2.6})m.box({0,y,2.25},{2.1,.2,.14},DARK,{.bevel=.02});m.box({0,6.1,2.1},{1.9,.24,.4},DARK,{.bevel=.03});m.hose({{0,2.0,.9},{0,3.0,.4}},.05,DARK,0);m.push({0,3.05,.38},m.along({0,.9,-.45},{0,1,0}));ring(m,{},.42,.05,BLACK,'z');m.pop();}
    for(int i=0;i<3;i++)crate(m,{38.5-i*3.4,0,-37.8},i*3-3.,{2.9,1.8+.3*(i%2),2.1});crate(m,{36.8,2.1,-37.8},4,{2.9,1.6,2.0},"Paint 5E6353 r.4");
}
#ifdef KITS
void library(Scene& s){room(s);crane(s);cradle(s);bench(s);terminal(s);terminalScreen(s);lamp(s);crates(s);clutter(s);}
#else
void library(Scene& s);
#endif
} // namespace hangar
