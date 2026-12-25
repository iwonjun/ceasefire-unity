#pragma once
// 시가지 C-7 소품과 구조물. City_v1/props.py를 옮겼다. 원점은 따로 적지 않으면 바닥 한가운데, 앞은 -Z.
#include "city_buildings.hpp"
#include "nature.hpp"

namespace city {
inline Mk wall(const string& n){return Mk(n,book(),"WALL");}
inline Mk atl(const string& n){return Mk(n,book(),"ATL");}
inline Mk gnd(const string& n){return Mk(n,book(),"GND");}
using MM=vector<Mk>;

inline void wheel(Mk& m,double x,double y,double z,double r=1.15,double w=1.1){int old=m.lod;if(w<.95)m.lod=1;parts::tyre(m,{x,y,z},r,w,'x',w<.95?"Steel 8D9296":"Paint 4C5048 r.5");m.lod=old;}
// 앞뒤 단면을 이어 만든 매끈한 차체: z 자리, 반폭, 밑과 어깨 높이, 윗면이 부푼 정도. pick이 칸마다 재질을 고른다
struct Sec{double z,w,y0,y1,crown;};
using Prof2=vector<std::array<double,2>>;
template<class F>inline void carBody(Mk& m,const vector<Sec>& s,const Prof2& f,int sub,F pick,bool caps=true){
    vector<Sec> S;for(size_t i=0;i+1<s.size();i++){auto&b=s[i];auto&d=s[i+1];auto&a=i?s[i-1]:b;auto&e=i+2<s.size()?s[i+2]:d;for(int k=0;k<sub;k++){double t=(double)k/sub;auto H=[&](double Sec::*q){double p0=a.*q,p1=b.*q,p2=d.*q,p3=e.*q;double v=.5*(2*p1+(p2-p0)*t+(2*p0-5*p1+4*p2-p3)*t*t+(3*p1-p0-3*p2+p3)*t*t*t);return std::clamp(v,std::min(p1,p2)-.05,std::max(p1,p2)+.05);};S.push_back({b.z+(d.z-b.z)*t,H(&Sec::w),H(&Sec::y0),H(&Sec::y1),H(&Sec::crown)});}}S.push_back(s.back());
    int n=(int)S.size(),h=(int)f.size(),k=2*h-1;auto P=[&](int i,int j){i=std::clamp(i,0,n-1);j=std::clamp(j,0,k-1);int q=j<h?j:k-1-j;double sg=j<h?-1:1;auto&a=S[i];return P3{sg*f[q][0]*a.w,a.y0+(a.y1-a.y0)*f[q][1]+(f[q][1]>.97?a.crown*(1-f[q][0]*f[q][0]):0),a.z};};
    auto N=[&](int i,int j){P3 u=P(i+1,j)-P(i-1,j),v=P(i,j+1)-P(i,j-1);P3 q=unit(cross(v,u));P3 p=P(i,j);return dot(q,P3{p.x,p.y-(S[i].y0+S[i].y1)/2,0})<0?-q:q;};
    for(int i=0;i+1<n;i++)for(int j=0;j+1<k;j++){int q=j<h-1?j:k-2-j;string t=pick((S[i].z+S[i+1].z)/2,q,(S[i+1].y1-S[i].y1)/std::max(1e-6,S[i+1].z-S[i].z));if(!t.empty())m.quadn({P(i,j),P(i+1,j),P(i+1,j+1),P(i,j+1)},{N(i,j),N(i+1,j),N(i+1,j+1),N(i,j+1)},t);}
    if(caps)for(int e:{0,n-1})for(int j=0;j+1<h;j++){P3 d{0,0,e?1.:-1.};string t=pick(S[e].z,j,0);m.quadn({P(e,j),P(e,j+1),P(e,k-2-j),P(e,k-1-j)},{d,d,d,d},t);}
}
inline const Prof2& bodyProf(){static const Prof2 f={{.84,0},{.955,.07},{.99,.30},{1,.5},{.985,.72},{.96,.88},{.90,.975},{.78,1.},{.5,1.},{0,1.}};return f;}
// 바퀴집: 어두운 원판과 둘레의 턱
inline void arch(Mk& m,double x,double z,double r,const string& t){int s=x>0?1:-1;m.cyl({x-s*.12,1.15,z},r,.3,"Rubber 0E0F10",22,{.axis='x'});Pts p;for(int i=0;i<=16;i++){double a=PI*(-.06+1.12*i/16);p.push_back({x+s*.02,1.15+std::sin(a)*r,z+std::cos(a)*r});}m.hose(p,.07,t,0,false,6);}
inline Mk apc(){
    Mk m=atl("CTY_Car_APC");const string A="Paint 5B6150 r.5",B="Paint 4C5243 r.55",D="Paint 23272A r.35",G="Glass 1A2226";m.prism({{-7.5,1.7},{-6.8,.9},{7,.9},{7.5,1.5},{7.5,3.4},{7.2,3.7},{-6.4,3.7},{-7.5,2.8}},6.3,A);
    for(int s:{-1,1}){m.box({s*3.3,3.05,.3},{.34,1.1,13.6},B,{.07});for(int i=0;i<6;i++){m.box({s*3.5,3.05,-5.4+i*2.28},{.1,.94,2.1},A,{.03});for(double y:{2.72,3.38})for(double z:{-.85,.85})m.cyl({s*3.56,y,-5.4+i*2.28+z},.06,.06,D,6,{.axis='x'});}
        for(double z:{-5.3,-1.8,1.8,5.3}){wheel(m,s*2.85,1.15,z,1.15,1.0);m.cyl({s*3.22,1.15,z},1.42,.1,"Rubber 0E0F10",22,{.axis='x'});m.box({s*3.36,2.42,z},{.5,.12,2.9},B,{.03});}
        m.cyl({s*2.35,2.62,-7.5},.3,.24,D,16,{.axis='z',.caps="-"});m.cyl({s*2.35,2.62,-7.62},.24,.06,"Glass C9CCC4",16,{.axis='z',.caps="-"});m.hose({{s*1.9,2.3,-7.7},{s*1.9,2.98,-7.8},{s*2.8,2.98,-7.8},{s*2.8,2.3,-7.7}},.05,D,0,false,6);m.box({s*1.4,1.5,-7.45},{.34,.5,.5},D,{.05});
        m.box({s*2.4,3.98,6.3},{1.2,.6,1.7},B,{.08});m.hose({{s*2.9,3.7,4.6},{s*2.92,6.4,4.8},{s*2.9,9,5.5}},.035,D,0,false,5);for(int i=0;i<3;i++)m.cyl({s*(2.5+i*.32),6.0-i*.06,-1.2},.14,.5,D,10,{.axis='z'});m.box({s*2.2,2.1,7.56},{.6,.4,.12},"Paint 7E1F1B r0",{.04});m.box({s*2.75,5.0,-2.35},{.5,.7,.12},D,{.05});}
    m.prism({{-2.8,3.7},{5.2,3.7},{5.2,5.6},{4.9,5.9},{-1.9,5.9},{-2.8,5}},6.2,A);for(int s:{-1,1}){m.box({s*1.4,4.6,-2.78},{1.9,.62,.2},D,{.05});m.box({s*1.4,4.6,-2.86},{1.6,.4,.1},G,{.02});for(double z:{1.2,3.4}){m.box({s*3.12,4.95,z},{.14,1.,1.5},D,{.05});m.box({s*3.2,4.95,z},{.06,.62,1.1},G,{.02});}m.hose({{s*3.2,4.1,-1.6},{s*3.36,4.1,-1.5},{s*3.36,4.1,4.6},{s*3.2,4.1,4.7}},.06,B,0,true,7);}
    parts::turn(m,{0,5.9,1.6},{{1.62,0},{1.66,.08},{1.6,.26},{1.42,.3}},B);m.box({0,6.65,1.4},{1.7,1.,2.3},A,{.18});m.box({0,6.75,.2},{.9,.6,.6},B,{.1});m.hose({{0,6.75,0},{0,6.75,-2.6}},.1,D,0,true,10);m.hose({{0,6.75,-2.4},{0,6.75,-2.9}},.15,D,0,true,10);m.box({.75,7.25,1.1},{.5,.5,.7},D,{.06});m.cyl({-.55,7.2,2.1},.5,.12,B,20,{.caps="+"});
    parts::label(m,"C-7 21",{-1.9,5.2,5.21},{1,0,0},{0,1,0},.6,"Lane CBC7BA r.42",.17);m.box({0,2.4,7.55},{2.6,2.2,.14},B,{.05});m.hose({{-.9,2.4,7.7},{-.5,2.4,7.75}},.05,D,0,false,6);for(int s:{-1,1})m.hose({{s*1.2,3.76,-6.1},{s*1.2,3.95,-6.1},{s*1.2,3.95,-4.9},{s*1.2,3.76,-4.9}},.05,D,0,false,6);
    m.box({-1.6,3.78,-4.4},{2.2,.14,1.8},B,{.04});m.box({1.6,3.78,-4.4},{2.2,.14,1.8},B,{.04});m.hose({{-2.8,3.85,-3.2},{-1,3.8,-3.4},{1.2,3.82,-3.3},{2.7,3.85,-3.0}},.07,"Steel 5C5F60 r.6",.05,false,6);for(int i=0;i<7;i++)m.box({0,3.76,5.6+i*.24},{3.2,.06,.12},D,{.bevel=-1});return m;
}
inline Mk jeep(){
    Mk m=atl("CTY_Car_Jeep");const string A="Paint 8D7F62 r.45",B="Paint 756A52 r.5",D="Paint 1E2123 r.3",G="Glass 1B2429";
    carBody(m,{{-7.45,2.9,1.5,3.0,.02},{-7.25,3.2,1.15,3.42,.05},{-6.6,3.3,1.,3.62,.1},{-4.6,3.35,.95,3.74,.12},{-2.7,3.36,.95,3.84,.1},{.5,3.36,.95,3.84,.0},{7.1,3.36,.95,3.84,0},{7.4,3.28,1.05,3.76,0}},bodyProf(),4,[&](double,int,double){return A;});
    m.box({0,2.45,-7.4},{3.6,1.3,.24},D,{.06});for(int i=0;i<8;i++)m.box({-1.54+i*.44,2.45,-7.54},{.16,1.16,.1},A,{.03});for(int s:{-1,1}){m.cyl({s*2.4,2.5,-7.42},.42,.24,D,20,{.axis='z',.caps="-"});m.cyl({s*2.4,2.5,-7.55},.34,.08,"Glass C9CCC4",20,{.axis='z',.caps="-"});}
    m.box({0,1.35,-7.75},{6.6,.62,.42},D,{.08});m.cyl({0,1.42,-8.02},.26,1.6,"Steel 7C8185 r.4",14,{.axis='x'});for(int s:{-1,1})m.hose({{s*1.6,1.6,-7.9},{s*1.6,2.0,-8.05},{s*1.9,2.0,-8.05},{s*1.9,1.6,-7.9}},.06,"Paint 7E1F1B r.4",0,false,6);
    for(int s:{-1,1}){for(double z:{-5.2,4.9}){arch(m,s*3.32,z,1.5,B);wheel(m,s*3.,1.25,z,1.25,1.);m.box({s*3.45,2.72,z},{.46,.12,3.},B,{.04});}m.box({s*3.4,1.05,-.1},{.7,.14,5.4},D,{.04});for(double z:{-2.3,.35}){m.hose({{s*3.38,1.3,z},{s*3.4,2.4,z},{s*3.34,3.7,z}},.022,D,0,false,4);}m.box({s*3.43,3.05,-.1},{.1,.14,.5},D,{.03});
        parts::pillow(m,{s*3.85,4.35,-2.2},{.42,.72,.26},D,s+9,.6,0,12,8);m.beam({s*3.3,4.1,-2.1},{s*3.7,4.25,-2.2},.08,D);m.box({s*2.7,2.9,7.42},{.5,.62,.14},"Paint 7E1F1B r0",{.04});m.hose({{s*3.0,3.86,-2.7},{s*2.9,5.75,-1.85}},.11,A,0,true,8);m.hose({{s*3.12,3.86,.6},{s*3.05,5.8,.6}},.1,A,0,true,8);m.poly({{s*3.12,3.9,-2.45},{s*3.12,3.9,.5},{s*3.03,5.68,.5},{s*3.03,5.68,-1.75}},G,{(double)s,.05,0});m.box({s*3.12,3.88,-.9},{.12,.12,3.},D,{.03});}
    m.poly({{2.95,3.9,-2.68},{-2.95,3.9,-2.68},{-2.85,5.7,-1.86},{2.85,5.7,-1.86}},G,unit(P3{0,.41,-.91}));for(double e:{0.,1.}){double y=3.88+e*1.86,z=-2.7+e*.86;m.hose({{-3,y,z},{3,y,z}},.09,A,0,true,8);}m.hose({{0,3.9,-2.7},{0,5.7,-1.88}},.05,D,0,false,6);for(int s:{-1,1})m.hose({{s*.4,3.95,-2.76},{s*1.9,4.7,-2.4}},.025,D,0,false,4);
    m.box({0,5.8,-.6},{6.,.14,2.6},B,{.06});parts::pillow(m,{0,4.72,2.95},{6.55,2.45,5.},"tarpc",41,.17,.05,56,22);for(double z:{1.2,2.9,4.6})m.hose({{-3.3,3.95,z},{-3.2,5.4,z},{-2.6,5.93,z},{0,5.98,z},{2.6,5.93,z},{3.2,5.4,z},{3.3,3.95,z}},.05,B,0,false,6);
    parts::pillow(m,{1.7,4.1,6.35},{2.,.7,1.5},"Canvas 5F6350",12,.35,.12);parts::tyre(m,{-1.5,2.7,7.85},1.15,.8,'z',"Paint 756A52 r.5");m.box({1.7,2.5,7.72},{1.,1.4,.5},"Paint 4C5243 r.5",{.12});m.hose({{1.4,3.25,7.72},{1.4,3.4,7.72},{2.,3.4,7.72},{2.,3.25,7.72}},.04,D,0,false,5);parts::label(m,"C-7",{0,3.35,7.43},{1,0,0},{0,1,0},.5,"Lane CBC7BA r.42",.17);m.hose({{-2.9,3.8,6.6},{-2.95,7.,6.8},{-3.1,9.4,7.6}},.03,D,0,false,5);return m;
}
inline Mk trailer(){
    Mk m=atl("CTY_Car_Crate");m.box({0,2.9,0},{6.9,1.5,15},"slate",{.15});m.box({0,1.7,0},{4.6,1.3,13.8},"dark");
    for(int s:{-1,1}){for(double z:{-5.4,2.6,5.2})wheel(m,s*2.9,1.1,z,1.1,1.1);for(double z:{-6.,-3.,0.,3.,6.})m.box({s*3.48,2.9,z},{.1,1.2,.3},"frame");}
    m.box({0,4.8,1.2},{6.3,2.2,7.9},"planks",{.skip="-y"});for(int s:{-1,1}){for(double z:{-2.7,1.2,5.1})m.box({s*3.2,4.8,z},{.14,2.2,.5},"woodD");m.box({0,4.8,1.2+s*4.},{6.4,.5,.12},"woodD");}
    for(double z:{-.6,3.})m.box({0,5.93,z},{6.5,.08,.35},"caution",{.skip="-y"});m.box({0,3.95,-5.6},{5.6,.6,2.6},"tarp",{.15,"-y"});return m;
}
inline Mk bus(int k){
    Mk m=atl(k?"CTY_Bus_B":"CTY_Bus_A");const string A=k?"Paint 4A6A80 r.35":"Paint B98F33 r.35",W="Paint C9C6BB r.3",D="Paint 1C1F21 r.2",G="Glass 1B2429";
    static const Prof2 F={{.965,0},{.995,.05},{1,.18},{1,.47},{1,.515},{.992,.87},{.97,.93},{.9,.985},{.6,1.},{0,1.}};vector<Sec> S={{-16.,3.72,1.3,8.35,.05},{-15.86,3.95,1.12,8.62,.08},{-15.5,4.14,1.02,8.84,.1},{-14.9,4.22,1.,8.94,.12}};const int n=9;double z0=-14.6,st=29.2/n;for(int i=0;i<=n;i++)for(double e:{-.16,.16})S.push_back({z0+i*st+e,4.24,1.,8.96,.14});S.push_back({15.3,4.2,1.,8.92,.12});S.push_back({15.8,4.,1.1,8.7,.08});S.push_back({15.96,3.8,1.25,8.45,.05});
    carBody(m,S,F,1,[&](double z,int q,double)->string{if(q==0)return D;if(q==3)return W;if(q==4){double t=(z-z0)/st;return std::abs(z)<14.8&&std::abs(t-std::round(t))*st>.17?G:D;}if(q>=5)return W;return A;});
    for(int s:{-1,1}){for(double z:{-10.5,10.5}){arch(m,s*4.2,z,1.55,D);wheel(m,s*3.75,1.2,z,1.25,1.);}for(int i=0;i<n;i++){m.hose({{s*4.255,6.95,z0+(i+.08)*st},{s*4.255,6.95,z0+(i+.92)*st}},.035,D,0,false,4);if(i%2==0)m.hose({{s*4.26,1.5,z0+i*st},{s*4.265,4.6,z0+i*st}},.02,D,0,false,4);}m.hose({{s*4.27,2.5,-14.5},{s*4.27,2.5,14.8}},.06,"Rubber 26282A",0,false,6);
        m.box({s*3.1,2.35,-15.98},{1.1,.62,.24},D,{.1});m.box({s*3.1,2.35,-16.08},{.9,.44,.12},"Glass C9CCC4",{.08});m.box({s*3.3,3.4,15.94},{.5,1.6,.14},"Paint 7E1F1B r0",{.06});parts::pillow(m,{s*4.62,6.7,-15.9},{.4,1.15,.42},D,s+5,.6,0,12,8);m.hose({{s*3.9,8.1,-15.7},{s*4.5,8.0,-16.0},{s*4.62,7.3,-15.95}},.05,D,0,false,6);
        m.hose({{s*.5,4.45,-16.1},{s*1.3,6.1,-16.1}},.035,D,0,false,5);}
    m.box({0,5.95,-15.94},{7.1,3.5,.2},G,{.12});m.box({0,5.95,-16.05},{.12,3.4,.06},D);m.box({0,8.12,-15.86},{5.6,.8,.26},D,{.08});parts::label(m,k?"11 HARBOR":"07 NORTH",{0,8.12,-16.0},{-1,0,0},{0,1,0},.5,"Lane D9A542 r0",.17);m.box({0,1.45,-15.95},{8.,.85,.5},D,{.16});m.box({0,1.45,15.95},{8.,.85,.4},D,{.14});m.box({0,6.3,15.92},{5.4,2.2,.16},G,{.12});m.box({0,3.3,15.95},{4.4,1.9,.12},A,{.05});for(int i=0;i<7;i++)m.box({0,2.65+i*.22,16.02},{3.6,.07,.05},D,{.bevel=-1});
    for(double z:{-13.05,1.6}){m.box({4.22,4.4,z},{.12,6.1,2.5},D,{.05});for(int e:{-1,1})m.box({4.29,4.55,z+e*.6},{.06,5.3,1.02},G,{.02});}
    for(double z:{-6.,6.}){m.box({0,9.28,z},{5.4,.5,5},W,{.18});for(int i=0;i<9;i++)m.box({0,9.55,z-1.8+i*.45},{4,.05,.16},D,{.bevel=-1});}m.box({0,9.14,0},{2.4,.16,1.8},W,{.06});return m;
}
inline const vector<std::array<double,2>>& jersey(){static vector<std::array<double,2>> P={{0,0},{1.1,0},{1.1,.75},{.62,1.5},{.45,3.2},{.3,3.4},{-.3,3.4},{-.45,3.2},{-.62,1.5},{-1.1,.75},{-1.1,0}};return P;}
inline Mk barrier(int k){
    Mk m=atl(k?"CTY_Barrier_B":"CTY_Barrier_A");
    AT(m,{},90){for(int s:{-1,1})AT(m,{s*2.52,0,0})m.prism(jersey(),4.94,"cover",true,"concD");for(int s:{-1,1})m.box({s*2.5,3.42,0},{.5,.3,.4},"frame",{.skip="-y"});
        for(int a:{0,180})AT(m,{},a){if(k)m.poly({{-4.4,1.62,.66},{4.4,1.62,.66},{4.4,2.7,.55},{-4.4,2.7,.55}},"hazard");else m.poly({{1.6,1.7,.66},{3.2,1.7,.66},{3.2,3,.53},{1.6,3,.53}},"c7");}}
    return m;
}
inline Mk container(int k){
    Mk m=atl(k?"CTY_Container_B":"CTY_Container_A");static const int cols[2][4]={{0,1,1,0},{1,2,0,1}};
    static const char* H[]={"A9612F","4B5C6B","5A6446"};static const char* T[]={"ORE 5527","NLC 1184","FSW 0376"};for(int j=0;j<4;j++){int c=cols[k][j];double x=j%2?2.5:-2.5;parts::freight(m,{x,j/2?9.:3.,0},H[c],T[c],x>0?1:-1,j/2,k*4+j);}
    return m;
}
// 각진 잎 덩어리. 정이십면체를 한 번 나눈다
inline void blob(Mk& m,P3 c,double r,const string& t,Rng& g,double sq=.8){
    double p=(1+std::sqrt(5.))/2;vector<P3> U={{-1,p,0},{1,p,0},{-1,-p,0},{1,-p,0},{0,-1,p},{0,1,p},{0,-1,-p},{0,1,-p},{p,0,-1},{p,0,1},{-p,0,-1},{-p,0,1}};for(auto& a:U)a=unit(a);
    static const int F[20][3]={{0,11,5},{0,5,1},{0,1,7},{0,7,10},{0,10,11},{1,5,9},{5,11,4},{11,10,2},{10,7,6},{7,1,8},{3,9,4},{3,4,2},{3,2,6},{3,6,8},{3,8,9},{4,9,5},{2,4,11},{6,2,10},{8,6,7},{9,8,1}};
    std::map<std::pair<int,int>,int> mid;auto md=[&](int a,int b){auto k=std::minmax(a,b);auto i=mid.find(k);if(i!=mid.end())return i->second;U.push_back(unit(U[a]+U[b]));return mid[k]=(int)U.size()-1;};
    vector<std::array<int,3>> G;for(auto& f:F){int a=f[0],b=f[1],d=f[2],x=md(a,b),y=md(b,d),z=md(d,a);G.push_back({a,x,z});G.push_back({b,y,x});G.push_back({d,z,y});G.push_back({x,y,z});}
    vector<P3> P;for(auto& d:U){double k=g.uniform(.84,1.1)*r;P.push_back({c.x+d.x*k,c.y+d.y*k*sq,c.z+d.z*k});}Cell q=m.tex(t).first;
    for(auto& f:G){P3 n=unit(cross(P[f[1]]-P[f[0]],P[f[2]]-P[f[0]]));vector<P3> ns;for(int k:f)ns.push_back(unit(n*1.1+U[k]));double u=g.uniform(0,.72),v=g.uniform(0,.45);auto uv=[&](double a,double b){return std::array<double,2>{(q.x+q.w*(u+a))/1024,(q.y+q.h*(v+b))/1024};};m.add({P[f[0]],P[f[1]],P[f[2]]},{uv(0,0),uv(.25,0),uv(.12,.5)},ns);}
}
inline MM tree(int k,bool bare=false){
    string id=string(bare?"CTY_BareTree_":"CTY_Tree_")+char('A'+k);Mk m=atl(id),c=atl(id+"_Cut");static const double H[]={17,18.5,14};static const uint32_t T[]={0x8A7D3E,0x7E6A34,0x6F7A40};nature::broadleaf(m,c,H[k]*(bare?.85:1),40+k*7,T[k],bare,bare?"Wood 3A322B x.6":"Wood 665545 x.6");nature::tuft(c,{.5,-.05,.3},1.1,.8,5,0x7C7A46,k+3);return bare?MM{m}:MM{m,c};
}
inline MM lamp(){
    Mk m=atl("CTY_Lamp"),n=atl("CTY_Lamp_Neon");m.cyl({0,.7,0},.55,1.4,"dark",8,{.r2=.42});m.cyl({0,7.6,0},.26,13,"frame",8,{.r2=.18,.caps=""});m.beam({0,13.4,0},{0,15,-1.4},.24,"frame");m.beam({0,15,-1.4},{0,15.1,-4.6},.24,"frame");m.box({0,15.05,-4.3},{1.2,.35,2.4},"dark",{.1});n.box({0,14.84,-4.3},{.9,.08,2},"warm",{.skip="+y"});
    m.box({.7,9.6,0},{.9,3.2,.08},"navy");m.box({.6,11.25,0},{1.2,.12,.12},"frame");m.box({.6,7.95,0},{1.2,.12,.12},"frame");return{m,n};
}
inline MM signal(){
    Mk m=atl("CTY_Signal"),n=atl("CTY_Signal_Neon");m.cyl({0,.6,0},.5,1.2,"dark",8,{.r2=.4});m.cyl({0,6.4,0},.26,11.6,"frame",8,{.caps="+"});m.beam({0,11.6,0},{4.9,11.9,0},.26,"frame");m.beam({0,10,0},{2.4,11.7,0},.14,"frame");m.box({4.6,11,0},{1.3,3.4,1.1},"black",{.1});
    for(int a:{0,180})AT(m,{4.6,0,0},a)AT(n,{4.6,0,0},a){static const char* t[]={"red","dark","dark"};for(int j=0;j<3;j++){m.cyl({0,12.-j,.62},.4,.25,"black",8,{.axis='z',.caps=""});(j==1?n:m).cyl({0,12.-j,.58},.33,.08,j==1?"amber":t[j],8,{.axis='z',.caps="+"});}}
    m.box({0,5,.3},{.9,1.4,.3},"caution",{.05});m.box({0,9,.3},{1.6,1.6,.08},"signB");return{m,n};
}
inline MM planter(){
    Mk m=atl("CTY_Planter"),b=atl("CTY_Planter_Cut");for(int a=0;a<360;a+=90)AT(m,{},a){m.rect(-6,.5,12,2,"cover",5.9);m.box({0,2.75,5.55},{12,.5,.9},"stone",{.1,"-y"});m.box({0,.8,5.95},{12.1,.6,.1},"stoneD",{.skip="-z,-y"});for(double x:{-3.6,0.,3.6})m.box({x,1.7,5.95},{.3,1.6,.12},"stoneD",{.skip="-z"});}
    m.floor(-5.2,-5.2,5.2,5.2,2.7,"soil");Rng g(5);for(int k=0;k<11;k++){double a=k*.57,r=3.5+(k%3)*.4,h=g.uniform(.9,1.5);nature::crown(b,{r*std::cos(a),2.75+h*.6,r*std::sin(a)},{1.3,h*.7,1.3},30,.46,k%2?0x66703F:0x7A7342,k+90);}for(int k=0;k<16;k++)nature::tuft(b,{g.uniform(-4.8,4.8),2.7,g.uniform(-4.8,4.8)},g.uniform(.8,1.7),.7,4,k%2?0x8A8450:0x757A45,k+200);return{m,b};
}
inline Mk monument(){
    Mk m=wall("CTY_Monument");string n="stone";m.box({0,1.3,0},{12,1.6,12},n,{.2,"-y","","concL"});m.box({0,2.8,0},{11.4,1.4,11.4},n,{.2,"-y","","concL"});
    for(int a=0;a<360;a+=90)AT(m,{},a){m.box({0,2.75,5.72},{6,.9,.1},"gold",{.skip="-z"});m.box({0,5.5,2.4},{4,4,.3},"frame",{.skip="-z,-y"});m.box({0,5.6,2.56},{3,2.8,.1},"gold",{.skip="-z"});m.rect(-1.7,3.5,3.4,29.6,n,2.2);for(int s:{-1,1})m.box({s*2.1,18.3,2.2},{.8,29.6,.6},"concL",{.skip="-y"});}
    for(double y:{3.9,11.,18.4,25.8,33.1})m.box({0,y,0},{5.5,.8,5.5},y>4?"copper":"concL",{.12});
    m.box({0,34.6,0},{4,2.2,4},"concL",{.2});m.box({0,37.5,0},{3,3.8,3},"copper",{.2});m.box({0,39.6,0},{3.6,.5,3.6},"gold",{.1});m.cyl({0,42.6,0},2.1,5.6,"copper",4,{.r2=.12,.caps="",.smooth=false,.a0=45});m.cyl({0,46.6,0},.32,3,"gold",6,{.r2=.05,.caps="-"});
    for(int a=0;a<360;a+=90)AT(m,{},a){m.box({0,37.5,1.55},{1.3,2.6,.2},"gold",{.skip="-z"});m.box({0,37.5,1.67},{.9,2.1,.1},"glass",{.skip="-z"});}return m;
}
inline Mk kiosk(){
    Mk m=atl("CTY_Kiosk");m.box({0,4,0},{5.8,7,5.8},"sage",{.12,"-y"});m.box({0,7.85,0},{8,.5,8},"cream",{.12});m.box({0,8.3,0},{5,.5,5},"sage",{.15,"-y"});m.box({0,1,0},{6,1,6},"dark",{.skip="-y"});
    for(int a=0;a<360;a+=90)AT(m,{},a){m.box({0,7.1,3},{6,.9,.16},"dark",{.skip="-z"});m.rect(-2.8,6.7,5.6,.85,a%180?"shop6":"shop10",3.1);m.rect(-2.4,2.2,4.8,3.9,"glass",2.94);
        if(a%180==0){struct I{double x,h;const char* t;};for(auto& q:{I{-1.7,1,"wine"},I{-.6,.7,"cream"},I{.6,1.1,"copper"},I{1.7,.8,"orange"}})m.box({q.x,2.75,2.97},{.9,q.h,.1},q.t);}else m.rect(-1.9,2.6,3.8,3,"ad0",2.98);
        m.poly({{-2.9,5.7,3.28},{2.9,5.7,3.28},{2.9,6.7,2.98},{-2.9,6.7,2.98}},"awning");for(double x:{-2.5,0.,2.5})m.box({x,4.1,2.96},{.25,4.2,.1},"frame");m.box({0,2.1,3},{5.4,.25,.2},"cream");}
    return m;
}
inline Mk gantry(){
    Mk m=atl("CTY_Gantry_W");for(double z:{-15.5,15.5}){m.box({0,7,z},{.9,14,.9},"frame",{.1});m.box({0,.5,z},{1.2,1,1.2},"dark");}
    for(double y:{13.,14.6})for(double x:{-.7,.7})m.beam({x,y,-15.5},{x,y,15.5},.22,"frameL");for(int k=0;k<10;k++){double z=-15.5+3.1*k;m.beam({.7,13,z},{.7,14.6,z+3.1},.14,"frameL");m.beam({-.7,14.6,z},{-.7,13,z+3.1},.14,"frameL");}
    for(int a:{90,270})AT(m,{},a)for(int k:{0,1}){double x=k?6.6:-6.6;m.box({x,14.1,.95},{8.4,6.4,.3},"frame",{.skip="+z"});m.rect(x-4.1,11,8.2,6.2,k?"hwyB":"hwyA",1.11);}return m;
}
struct Rail{double x,L,z;};
inline MM deck(const string& name,const vector<Rail>& rails,const vector<double>& piers){
    Mk m=wall(name),n=wall(name+"_Neon");
    for(int z:{-1,1})AT(m,{},z>0?0:180){m.rect(-40,23,80,3,"panel",17,1024,3);m.box({0,25.7,17.05},{80,.6,.1},"concL",{.skip="-z"});m.box({0,23.3,17.05},{80,.35,.1},"concD",{.skip="-z"});}
    m.poly({{-40,23,-17},{40,23,-17},{40,23,17},{-40,23,17}},"panel");for(double z:{-11.,-3.7,3.7,11.}){m.box({0,22,z},{80,2,1.8},"concD",{.skip="+y,+x,-x"});m.box({0,21.1,z},{80,.3,2.6},"concD",{.skip="+x,-x"});}
    for(int x=-35;x<40;x+=10)m.box({(double)x,22.3,0},{.7,1.4,22},"frame",{.skip="+y"});
    for(double x:piers){m.cyl({x,11,0},2.5,21,"panel",20,{.caps=""});m.cyl({x,1,0},2.8,2,"concD",20,{.caps="+"});m.cyl({x,5.2,0},2.54,1.2,"caution",20);m.cyl({x,5.2,0},2.56,.4,"dark",20);m.cyl({x,20.2,0},2.5,1.6,"concL",20,{.r2=2.95,.caps=""});
        AT(m,{x,0,0},90){m.prism({{-3,21},{3,21},{3,23},{-3,23}},18,"panel");m.prism({{-3,21},{3,21},{3,23},{-3,23}},28,"panel",true,"concL");}
        for(int a:{0,180})AT(m,{x,0,0},a)m.cyl({1.2,11,2.35},.2,20,"frameL",6,{.caps=""});for(int s:{-1,1}){m.box({x+s*3.4,19.6,0},{.8,.5,5},"dark");n.box({x+s*3.4,19.3,0},{.6,.1,4.4},"warm",{.skip="+y"});}}
    for(auto& q:rails)AT(m,{q.x,26,q.z},q.z>0?0:180){double L=q.L;m.prism({{-.6,0},{.6,0},{.6,3},{.42,3.2},{-.3,3.2},{-.6,1.2}},L,"panel",true,"concL");m.box({0,.5,-.6},{L,.25,.08},"concD");
        int k=int(L/8);for(int j=0;j<=k;j++)m.box({-L/2+L*j/k+(j==0?.2:j==k?-.2:0),4,.1},{.22,1.8,.22},"frame",{.skip="-y"});for(double y:{4.1,4.85})m.box({0,y,.1},{L,.14,.14},"frameL",{.skip="+x,-x"});}
    return{m,n};
}
inline void rampside(Mk& m,int s,double hx,double hz,double H,int n,double rib,double curb,double curb2,double upz,int posts){
    AT(m,{},s>0?0:180){Axes A{{0,0,0},{1,0,0},{0,1,0}};Pts P=s>0?Pts{{-hx,0,hz},{hx,0,hz},{hx,H,hz}}:Pts{{-hx,0,hz},{hx,0,hz},{-hx,H,hz}};m.poly(P,"panel",{0,0,1},&A,1024,0);
        for(int k=1;k<n;k++){double x=-hx+2*hx*k/n,h=H*(s>0?(x+hx):(hx-x))/(2*hx);m.box({x,h/2,hz+.12},{rib,h,.24},"concL",{.skip="-z,-y,+y"});}
        P3 a{s>0?-hx:hx,.15,hz},b{s>0?hx:-hx,H+.15,hz};m.beam(a,b,curb,"concL",curb2);P3 up{0,1.9,upz};if(posts>0){m.beam(a+up,b+up,.14,"frameL");m.beam(a+up*.55,b+up*.55,.1,"frameL");for(int t=0;t<=posts;t++)m.beam(mix(a,b,t/(double)posts),mix(a,b,t/(double)posts)+up,.16,"frame");}}
}
inline Mk ramp(){
    Mk m=wall("CTY_Ramp");for(int s:{1,-1})rampside(m,s,35,17,26,9,1.2,1.1,.5,-.3,10);m.rect(18,3,6,6,"louver",17.03);
    AT(m,{35,0,0},90){m.rect(-17,0,34,23,"panel");m.box({0,20,.1},{34,1,.2},"concL",{.skip="-z"});for(double x:{-16.2,-5.6,5.6,16.2})m.box({x,11.5,.12},{1.4,23,.24},"concL",{.skip="-z,-y,+y"});}return m;
}
inline MM onramp(){
    Mk m=wall("CTY_OnRamp"),n=wall("CTY_OnRamp_Neon");
    AT(m,{-7,0,0}){for(int s:{1,-1})rampside(m,s,30,8,26,7,1,.8,.4,-.2,s>0?8:0);AT(m,{30,0,0},90){m.rect(-8,0,16,23,"panel");m.box({0,20,.1},{16,1,.2},"concL",{.skip="-z"});}}
    AT(m,{30,0,0})AT(n,{30,0,0}){m.rect(-7,23,14,3,"panel",8,1024,3);m.poly({{-7,23,-8},{7,23,-8},{7,23,8},{-7,23,8}},"panel");AT(m,{7,0,0},90)m.rect(-8,23,16,3,"panel",0,1024,3);
        m.box({0,11.5,0},{2,23,2},"concD",{.2,"-y,+y"});m.box({0,22.4,0},{12,1.2,1.6},"concD");m.box({0,1,0},{2.4,2,2.4},"dark",{.1,"-y"});for(double y:{1.,1.9}){m.box({0,26+y,7.7},{14,.14,.14},"frameL");m.box({6.8,26+y,0},{.14,.14,15.6},"frameL");}
        for(double x:{-6.8,0.,6.8})m.box({x,27,7.7},{.2,2,.2},"frame");for(double z:{-7.7,0.})m.box({6.8,27,z},{.2,2,.2},"frame");n.box({0,21.7,0},{4,.1,.7},"warm",{.skip="+y"});m.box({0,21.78,0},{4.4,.1,1},"dark");}
    return{m,n};
}
inline Mk siteframe(){
    Mk m=wall("CTY_SiteFrame");Rng r(3);struct F{double a,W,d;};for(auto& q:{F{0,44,15},F{180,44,15},F{90,30,22},F{270,30,22}})FRAME(m,0,0,q.a,q.d){m.rect(-q.W/2,12.5,q.W,1.5,"panel",0,1024,1);m.box({0,13.8,.06},{q.W,.25,.12},"wood",{.skip="-z"});}
    m.poly({{-22,12.5,-15},{22,12.5,-15},{22,12.5,15},{-22,12.5,15}},"panel");m.floor(-22,-15,22,15,14,"panel");
    for(double x:{-20.,0.,20.})for(double z:{-13.,0.,13.}){m.box({x,6.25,z},{2,12.5,2},"panel",{.12,"-y,+y","","concL"});m.box({x,12.2,z},{2.8,.6,2.8},"concD",{.12,"+y"});m.box({x,.6,z},{2.3,1.2,2.3},"concD",{.skip="-y"});
        double h=r.uniform(3.5,6);for(double a:{-.7,0.,.7})for(double b:{-.7,.7}){double y=14+h+r.uniform(-.6,.6);m.beam({x+a,14,z+b},{x+a*1.1,y,z+b*1.1},.13,"rust");}for(double k:{.8,2.,3.2})m.box({x,14+k,z},{1.7,.1,1.7},"rustD");}
    for(double z:{-13.,13.})m.box({0,12.2,z},{40,.6,1.2},"concD",{.skip="+y"});for(double x:{-20.,0.,20.})m.box({x,12.2,0},{1.2,.6,26},"concD",{.skip="+y"});m.box({-12,14.2,6},{9,.4,5},"wood",{.skip="-y"});m.box({10,14.15,-6},{7,.3,7},"roofD",{.skip="-y"});
    AT(m,{39,0,0}){Axes A{{0,0,0},{1,0,0},{0,1,0}};for(int s:{1,-1})AT(m,{},s>0?0:180){m.poly(s>0?Pts{{-17,0,5},{17,0,5},{-17,14,5}}:Pts{{-17,0,5},{17,0,5},{17,14,5}},"corrB",{0,0,1},&A,1024,0);for(double x:{-14.,-7.,0.,7.,14.})m.box({x,3.5*(1-x*s/17),5.1},{.5,7*(1-x*s/17),.2},"frame",{.skip="-z,-y,+y"});}AT(m,{-17,0,0},270)m.rect(-5,0,10,14,"corrB");}
    return m;
}
inline Mk scaffold(){
    Mk m=atl("CTY_Scaffold");for(int k=0;k<7;k++){double x=-24+8*k;m.cyl({x,11,0},.2,22,"crane",6,{.caps="+"});m.box({x,.15,0},{1,.3,1},"dark",{.skip="-y"});if(k<6)m.beam({x,14.5,0},{x+8,21.5,0},.16,"frameL");}
    for(double y:{7.,14.4,21.4})m.beam({-24,y,0},{24,y,0},.24,"crane");m.box({0,14.7,-.5},{48,.25,1.6},"planks");m.box({0,21.6,-.5},{48,.25,1.6},"planks");for(double y:{16.2,23.})m.beam({-24,y,0},{24,y,0},.14,"frameL");
    for(int k=0;k<7;k++)m.beam({-24+8.*k,21.6,0},{-24+8.*k,23,0},.16,"frameL");for(int a:{0,180})AT(m,{-4,0,0},a)m.rect(-1.3,11.2,2.6,2.6,"check",.3);return m;
}
inline Mk crane(){
    Mk m=atl("CTY_Crane");string c="crane";double h=80;for(double x:{-1.8,1.8})for(double z:{-1.8,1.8})m.box({x,h/2,z},{.4,h,.4},c,{.skip="-y"});
    for(int k=0;k<20;k++)for(int a=0;a<4;a++)AT(m,{0,k*4.,0},a*90){int s=k%2?1:-1;m.beam({-1.8*s,0,1.8},{1.8*s,4,1.8},.2,c);m.beam({-1.8,4,1.8},{1.8,4,1.8},.16,c);}
    m.box({0,1.5,0},{3.7,3,3.7},"cover",{.skip="-y"});m.cyl({0,80.4,0},2.6,1.2,"dark",14);m.box({2.6,83,2.6},{3,4,3.4},"offwhite",{.2});m.box({3.4,83.4,2.7},{1.6,2,3},"glass");
    m.beam({-20,81,-1.4},{46,81,-1.4},.34,c);m.beam({-20,81,1.4},{46,81,1.4},.34,c);m.beam({-20,84,0},{46,84,0},.34,c);
    for(int k=0;k<22;k++){double x=-20+3*k;for(double z:{-1.4,1.4}){m.beam({x,81,z},{x+1.5,84,0},.15,c);m.beam({x+1.5,84,0},{x+3,81,z},.15,c);}m.beam({x,81,-1.4},{x+3,81,1.4},.13,c);}
    m.beam({0,82,-1.2},{0,94,0},.4,c);m.beam({0,82,1.2},{0,94,0},.4,c);m.beam({0,94,0},{34,84,0},.14,"black");m.beam({0,94,0},{-18,84,0},.14,"black");m.box({-17,80.6,0},{6,5,4.4},"cover",{.2});
    m.box({30,80.6,0},{2.4,.6,2.4},"dark");for(double a:{-.8,.8})m.beam({30+a,80.4,0},{30,62,0},.1,"black");m.box({30,61.4,0},{1.4,1.6,1},"caution",{.15});m.beam({30,60.6,0},{30,58.6,0},.3,"black");return m;
}
inline MM base(){
    Mk m=wall("CTY_Base"),n=wall("CTY_Base_Neon");struct F{double a,w,d;};for(auto& q:{F{0,64,62},F{180,64,62},F{90,124,32},F{270,124,32}})FRAME(m,0,0,q.a,q.d)m.rect(-q.w/2,0,q.w,.6,"concL");
    FRAME(m,-36,0,90,3){double W=130,H=34;m.rect(-65,0,W,H,"panel");for(int k=0;k<8;k++){double x=std::min(std::max(-65+W*k/7,-64.),64.);m.box({x,H/2,.15},{2,H,.3},"concL",{.skip="-z,-y"});m.box({x,24,.7},{1.4,20,1.4},"frame",{.skip="-z"});}
        for(double c:{-37.,0.,37.}){m.box({c,8,.1},{17.4,16,.2},"frame",{.skip="-z,-y,+z"});for(int i=0;i<4;i++)for(int j=0;j<3;j++)m.rect(c-8+4*i,5*j,4,5,"dock",.22);m.box({c,15.6,.2},{18,1.2,.4},"concD",{.skip="-z"});for(int s:{-1,1})m.box({c+s*8.8,1.6,.2},{.7,3.2,.4},"caution",{.skip="-z,-y"});for(int s:{-1,1})m.box({c+s*8.8,9.4,.2},{.7,12.4,.4},"concD",{.skip="-z"});}
        m.box({0,33.4,.4},{W,1.2,.8},"concL",{.skip="-z"});for(double x:{-52.,-22.,16.,46.})m.rect(x,24,6,5,"louver",.05);}
    m.box({-36,34.2,0},{6.4,.4,130},"concL",{.skip="-y"});for(double z:{-65.,65.})m.poly({{-39,0,z},{-33,0,z},{-33,34,z},{-39,34,z}},"panel",{0,0,z>0?1.:-1.});
    for(int s:{-1,1}){for(int a:{0,180})FRAME(m,-21,s*64,a,3){m.rect(-15,0,30,22,"panel");for(double x:{-14.3,-7.,0.,7.,14.3})m.box({x,11,.14},{1.4,22,.28},"concL",{.skip="-z,-y"});m.box({0,1.2,.1},{30,2.4,.2},"concD",{.skip="-z,-y"});m.rect(-11.6,9,3.4,5,"louver",.05);m.rect(2.2,.6,2.6,5,"door",.22);}
        FRAME(m,-21,s*64,90,15){m.rect(-3,0,6,22,"panel");m.box({0,11,.12},{3,22,.24},"concL",{.skip="-z,-y"});}m.box({-21,22.2,s*64.},{30.4,.5,6.4},"concL",{.1});
        P3 c{40,6,s*26.};m.box(c,{8,12,18},"panel",{.3,"-y","","concL"});
        for(auto& q:{F{90,18,4},F{270,18,4},F{0,8,9},F{180,8,9}})FRAME(m,c.x,c.z,q.a,q.d){double w=q.w;bool big=w>9;m.box({0,1,.14},{w,2,.28},"concD",{.skip="-z,-y"});m.box({0,11.2,.14},{w,.8,.28},"concD",{.skip="-z"});m.box({0,10.4,.1},{w,.5,.2},"caution",{.skip="-z"});
            for(double x:big?vector<double>{-8.4,-2.9,2.9,8.4}:vector<double>{-3.4,3.4})m.box({x,6,.12},{.9,7.8,.24},"concD",{.skip="-z,-y,+y"});for(double x:big?vector<double>{-5.6,0,5.6}:vector<double>{0})m.box({x,5.8,.1},{big?3.6:4.6,4.6,.2},"concL",{.skip="-z"});for(double x:big?vector<double>{-5.6,0,5.6}:vector<double>{0})m.cyl({x,8.9,.1},.3,.3,"frame",8,{.axis='z'});}}
    for(double z:{-40.,40.}){m.box({-22,10,z},{1.2,20,1.2},"frame",{.1,"-y,+y"});m.box({-22,1,z},{2.2,.8,2.2},"dark");for(int s:{-1,1})m.beam({-22,15,z},{-22,19.8,z+s*6},.5,"frame");}
    m.box({-28,20.6,0},{16,.7,96},"frameL",{.1});for(int z=-45;z<46;z+=9)m.box({-28,19.9,(double)z},{16,.7,.6},"frame",{.skip="+y"});for(double x:{-34.,-22.})m.box({x,19.7,0},{.6,.8,94},"frame",{.skip="+y"});for(double z:{-24.,-8.,8.,24.}){m.box({-26,19.3,z},{1.2,.5,8},"dark");n.box({-26,19,z},{.8,.1,7.4},"warm",{.skip="+y"});}
    return{m,n};
}
inline Mk bwall(const string& name,double W,double H){
    Mk m=wall(name);m.rect(-W/2,0,W,H,"panel");m.box({0,1.5,.14},{W,3,.28},"concD",{.skip="-z,-y,+x,-x"});int c=int(W/10);for(int k=0;k<c;k++){double x=-W/2+W*(k+.5)/c;m.box({x,H/2,.14},{1.6,H,.28},"concL",{.skip="-z,-y"});if(k%2)m.beam({x,H-9,.2},{x,H-.5,3.4},.7,"concD");}
    m.box({0,H-.4,1.7},{W,.5,3.6},"frame",{.skip="+x,-x"});m.box({0,16,.2},{W,.8,.4},"concL",{.skip="-z,+x,-x"});m.box({0,H-.8,.1},{W,1.6,.2},"concL",{.skip="-z,+x,-x"});for(double y:{1.2,2.2})m.box({0,H+y,3.3},{W,.14,.14},"frameL",{.skip="+x,-x"});
    for(int k=0;k<5;k++)m.box({-W/2+W*(k+.5)/5,H+1.1,3.3},{.18,2.2,.18},"frame",{.skip="-y"});m.poly({{-W/2,H,0},{W/2,H,0},{W/2,H,-6},{-W/2,H,-6}},"concL");m.rect(-W/4-3,7,6,5,"louver",.05);
    int k=int(W*1.1);auto P=[&](int i){return P3{-W/2+W*i/k,H+1.2+.8*std::sin(i*1.9),-2+.8*std::cos(i*1.9)};};for(int i=0;i<k;i++)m.beam(P(i),P(i+1),.08,"steel");return m;
}
inline Mk skyline(int k){
    Mk m=wall(string("CTY_Far_")+char('A'+k));struct S{double W,D;int H;const char*g,*w;};static const S T[]={{46,36,96,"glassA","concL"},{60,34,66,"glassB","panel"},{34,34,132,"glassB","stone"},{54,40,48,"brickB","offwhite"}};auto q=T[k];double W=q.W,D=q.D;int H=q.H;
    struct F{double a,w,d;};for(auto& f:{F{0,W,D/2},F{180,W,D/2},F{90,D,W/2},F{270,D,W/2}})FRAME(m,0,0,f.a,f.d){double ww=f.w;
        if(k==3){m.rect(-ww/2,0,ww,H,"brickB");int n=int(ww/9);for(int i=0;i<n;i++)for(int u=0;u<int((H-8)/6);u++)m.rect(-ww/2+ww*(i+.5)/n-2,7+6*u,4,4,(i*3+u)%4?"win1":"win4",.05);}
        else{m.rect(-ww/2,0,ww,H,k==0?"Paint 3A464D r0":k==1?"Paint 343D42 r0":"Paint 40474A r0");for(int y=4;y<H-3;y+=6){m.box({0,(double)y,.12},{ww,1.9,.24},q.w,{.skip="-z,+x,-x"});for(int i=0;i<int(ww/5.5);i++){int c=(i*7+y*3+k*5+i*y)%11;if(c<3)m.rect(-ww/2+ww*(i+.5)/int(ww/5.5)-2.2,y+1.2,4.4,3.6,c==0?"Paint 77766C r0":c==1?"Paint 1E2428 r0":"Paint 59646A r0",.1);}}int n=R0(ww/11);for(int i=0;i<=n;i++){double x=std::min(std::max(-ww/2+ww*i/n,-ww/2+.7),ww/2-.7);m.box({x,H/2.,.4},{1.4,(double)H,.8},q.w,{.skip="-z,-y"});}for(int y=24;y<H;y+=24)m.box({0,(double)y,.3},{ww,1.6,.6},q.w,{.skip="-z"});}
        m.box({0,H-.8,.5},{ww+1,1.6,1},q.w,{.skip="-z"});}
    m.floor(-W/2,-D/2,W/2,D/2,H,"roofing");m.box({0,H+3.,0},{W*.6,6,D*.6},"panel",{.skip="-y",.top="roofing"});m.box({W*.15,H+8.,0},{W*.25,4,D*.3},"concD",{.skip="-y"});m.beam({-W*.15,H+6.,0},{-W*.15,H+22.,0},.5,"frameL");return m;
}
} // namespace city
