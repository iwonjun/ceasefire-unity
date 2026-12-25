#pragma once
// 이야기에 나오는 차량과 작은 이음 부품. 겉 치수는 예전 모델과 같다. 앞은 -Z, 원점은 바닥 가운데.
#include "parts.hpp"

namespace craft {
using namespace parts;
inline const S BLK="Paint 1A1C1E r0",CHR="Steel A9AEB2",GLS="Glass 1B2429",LENS="Glass C9CCC4",AMB="Glass B9803A",TAIL="Paint 7E1F1B r0",SEAT="Canvas 3E5568",SEATD="Canvas 2F404F";
// ---- 이음 부품
inline void rivet(Mk& m,P3 p,P3 n,double r,const S& t){const Skin* k=m.skinOf(t);auto R=m.along(n,std::abs(unit(n).y)>.9?P3{1,0,0}:P3{0,1,0});P3 a[6],b[6],o[6];for(int i=0;i<6;i++){double q=PI*i/3;P3 d=R*P3{std::cos(q),std::sin(q),0};o[i]=unit(d+n*.5);a[i]=p+d*r;b[i]=p+d*(r*.62)+n*(r*.5);}Pts c;for(int i=0;i<6;i++){int j=(i+1)%6;m.put({a[i],a[j],b[j],b[i]},{o[i],o[j],o[j],o[i]},k,nullptr,nullptr,nullptr);c.push_back(b[i]);}m.put(c,{n},k,nullptr,nullptr,nullptr);}
inline void rivets(Mk& m,P3 a,P3 b,double gap,P3 n,double r,const S& t){int k=std::max(1,(int)std::lround(len(b-a)/gap));for(int i=0;i<=k;i++)rivet(m,mix(a,b,(double)i/k),n,r,t);}
// 유리창 둘레의 고무 테. o 왼쪽 아래, U 오른쪽, V 위
inline void gasket(Mk& m,P3 o,P3 U,P3 V,double w,double h,double r,const S& t=BLK,double cut=.12){P3 n=unit(cross(U,V));cut=std::min({cut,w*.3,h*.3});Pts p;auto at=[&](double x,double y){p.push_back(o+U*x+V*y+n*(r*.3));};at(cut,0);at(w-cut,0);at(w,cut);at(w,h-cut);at(w-cut,h);at(cut,h);at(0,h-cut);at(0,cut);at(cut,0);m.hose(p,r,t,0,false,5);}
inline void vents(Mk& m,P3 o,P3 U,P3 V,double w,double h,int n,const S& t){P3 N=unit(cross(U,V));m.poly({o,o+U*w,o+U*w+V*h,o+V*h},"Paint 101112 r0",N);for(int i=0;i<n;i++){P3 a=o+V*(h*(i+.25)/n)+N*.03,b=a+V*(h*.55/n)+N*.07;m.poly({a+N*.05,a+U*w+N*.05,b+U*w-N*.05,b-N*.05},t,unit(N+V*.7));m.poly({a,a+U*w,a+U*w+N*.05,a+N*.05},t,-V);}}
// 원형 등: 테, 반사면, 유리. n이 앞
inline void lampRound(Mk& m,P3 p,P3 n,double r,const S& lens=LENS,const S& bez=CHR){m.push(p,m.along(n,{0,1,0}));turn(m,{0,0,0},{{r*1.22,-.1},{r*1.26,.02},{r*1.18,.1},{r*1.02,.12},{r,.05}},bez,'z',0,360,22);turn(m,{0,0,0},{{r*1.02,.04},{r*.8,.1},{r*.4,.14},{0,.15}},lens,'z',0,360,20);m.pop();}
inline void plateNo(Mk& m,const S& s,P3 c,P3 U,double w,double h){P3 n=unit(cross(U,{0,1,0}));m.push(c,kit::M3{U,{0,1,0},n});m.box({0,0,0},{w,h,.05},"Paint CFCCBF r.2",{.bevel=.012});for(int e:{-1,1})m.bolt({e*w*.42,h*.3,.025},{0,0,1},.03);label(m,s,{0,0,.026},{1,0,0},{0,1,0},h*.62,"Paint 22262A r0",.17);m.pop();}
inline void mirror(Mk& m,P3 root,P3 at,double w,double h,const S& t=BLK){m.hose({root,mix(root,at,.6)+P3{0,.12,0},at},.045,t,.15,false,7);m.hose({root-P3{0,h*.7,0},at-P3{0,h*.35,0}},.03,t,0,false,6);pillow(m,at,{w,h,w*.7},t,7,.45,0,14,8);m.box(at+P3{0,0,w*.3},{w*.8,h*.84,.05},"Glass 8FA0A8",{.bevel=-1});}
inline void wiper(Mk& m,P3 pivot,P3 U,P3 V,double l,double tilt){P3 n=unit(cross(U,V)),d=U*std::sin(tilt)+V*std::cos(tilt),e=U*std::cos(tilt)-V*std::sin(tilt);m.push(pivot,m.along(n,V));m.cyl({0,0,.03},.09,.1,BLK,10,{.axis='z'});m.pop();m.hose({pivot+n*.07,pivot+d*(l*.45)+n*.13,pivot+d*l*.72+n*.07},.025,BLK,.1,false,5);P3 c=pivot+d*l*.68+n*.045;m.beam(c-d*(l*.34),c+d*(l*.34),.05,"Rubber 141516",.03);(void)e;}
inline void handleBar(Mk& m,P3 a,P3 b,P3 n,double r=.035,const S& t=CHR){m.hose({a,a+n*.13,b+n*.13,b},r,t,.09,false,7);}
inline void mudflap(Mk& m,P3 c,double w,double h){m.box(c,{w,h,.05},"Rubber 1B1C1D",{.bevel=-1});m.box(c+P3{0,h/2-.06,-.03},{w,.1,.05},STEEL,{.bevel=-1});for(int i=0;i<3;i++)rivet(m,c+P3{(i-1)*w*.36,h/2-.06,-.06},{0,0,-1},.03,STEEL);}
inline void drum55(Mk& m,P3 c,double r,double l,const S& t,char ax='z'){turn(m,ax=='z'?c-P3{0,0,l/2}:c-P3{l/2,0,0},{{0,0},{r*.8,.02},{r,.1},{r,l-.1},{r*.8,l-.02},{0,l}},t,ax);}

// ------------------------------------------------------------ 시내버스 (8.5 x 9.6 x 32). body: 차체와 실내, glass: 비치는 유리
struct BusMesh{Mk body,glass;};
template<class BodyFn>inline void busInside(Mk& m,BodyFn){
    const S LIN="Paint A9A493 r.1",FLR="Tread 4A4E50",POLE="Paint C98A2A r.1";const double y=2.05;
    m.box({0,y-.08,.3},{8.0,.16,30.6},FLR,{.bevel=-1});for(int s:{-1,1}){P3 n{-s*1.,0,0};auto lin=[&](double z0,double z1,double y0,double y1,double x0,double x1,const S& t){Pts p={{s*x0,y0,z0},{s*x0,y0,z1},{s*x1,y1,z1},{s*x1,y1,z0}};P3 g=unit(cross(p[1]-p[0],p[2]-p[0]));m.poly(p,t,dot(g,n+P3{0,-.4,0})<0?-g:g);};
        double z0=-15.2,z1=15.5;if(s<0)lin(z0,z1,y,5.05,4.0,4.02,LIN);else{lin(z0,-14.3,y,5.05,4.0,4.02,LIN);lin(-11.8,.35,y,5.05,4.0,4.02,LIN);lin(2.85,z1,y,5.05,4.0,4.02,LIN);}lin(z0,z1,7.88,8.62,4.0,3.3,LIN);m.box({s*3.72,7.78,.3},{.5,.12,29.6},LIN,{.bevel=.02});
        m.hose({{s*3.2,7.35,-13.6},{s*3.2,7.35,14.8}},.055,POLE,0,true,8);for(int i=0;i<12;i++){double z=-12.6+i*2.35;m.hose({{s*3.2,7.35,z},{s*3.12,6.95,z},{s*3.12,6.7,z+.16},{s*3.12,6.7,z-.16},{s*3.12,6.95,z}},.022,"Rubber D0CFC6",0,false,5);if(i%2==0)m.hose({{s*3.2,7.35,z},{s*3.3,8.3,z}},.03,POLE,0,false,6);}
        // 창 밑 난방 덮개
        m.box({s*3.82,2.5,3},{.3,.5,23},GREY,{.bevel=.03});}
    m.poly({{-3.3,8.62,15.5},{3.3,8.62,15.5},{3.3,8.62,-15.2},{-3.3,8.62,-15.2}},LIN,{0,-1,0});for(int s:{-1,1})for(int i=0;i<6;i++)m.box({s*1.5,8.56,-11.4+i*4.9},{.5,.1,2.8},"Glass D8D4C4",{.bevel=.02});
    m.box({0,3.5,15.3},{7.9,3.0,.1},LIN,{.bevel=-1});
    // 좌석: 두 자리씩 양쪽. 문 자리는 비운다
    auto seat=[&](double x,double z,uint32_t sd){m.box({x,y+.92,z},{1.42,.3,1.2},SEAT,{.bevel=.1});AT(m,{x,y+1.95,z+.62},rotX(9)){m.box({0,0,0},{1.42,1.9,.24},SEAT,{.bevel=.1});m.box({0,.0,.14},{1.36,1.8,.06},"Paint 5C6468 r.1",{.bevel=.03});m.box({0,.78,-.04},{1.2,.36,.3},SEATD,{.bevel=.1});}for(double f:{-.45,.45})m.beam({x-.5,y,z+f},{x-.5,y+.8,z+f},.08,GREY);m.beam({x+.5,y,z},{x+.5,y+.8,z},.08,GREY);(void)sd;};
    int k=0;for(int i=0;i<13;i++){double z=-10.6+i*1.95;for(int s:{-1,1}){if(s>0&&z>-1.&&z<4.)continue;seat(s*3.1,z,k++);seat(s*1.62,z,k++);handleBar(m,{s*.92,y+2.7,z+.75},{s*2.2,y+2.7,z+.75},{0,.2,.4},.035,POLE);if(i%3==1)m.hose({{s*.86,y+.6,z+.7},{s*.86,8.6,z+.7}},.05,POLE,0,false,8);}}
    for(double x:{2.4,.9})m.hose({{x,y,-.4},{x,8.6,-.4}},.05,POLE,0,false,8);for(double x:{2.4,.9})m.hose({{x,y,3.6},{x,8.6,3.6}},.05,POLE,0,false,8);m.box({2.9,y+1.3,-.5},{2.,1.9,.08},"Glass 4A5A60",{.bevel=-1});
    // 접은 담요와 짐: 세탁소가 실어 보낸 것
    static const S bl[]={"Canvas 8C4A3E","Canvas 5E6F7C","Canvas A89468","Canvas 6A7356"};for(int i=0;i<7;i++){double z=-9.2+i*3.6;int s=i%2?1:-1;if(s>0&&z>-1.&&z<4.)continue;for(int j=0;j<2+i%2;j++)pillow(m,{s*2.4,y+1.28+j*.3,z},{1.7,.34,1.1},bl[(i+j)%4],i*5+j,.35,.08,12,6);}
    // 운전석
    m.box({-2.3,y+.9,-12.6},{1.6,.4,1.4},BLACK,{.bevel=.14});AT(m,{-2.3,y+2.1,-11.95},rotX(8))m.box({0,0,0},{1.5,2.3,.35},BLACK,{.bevel=.14});m.cyl({-2.3,y+.4,-12.6},.3,.8,GREY,14);m.box({-1.1,y+1.5,-14.7},{5.4,1.3,1.3},DARK,{.bevel=.14});AT(m,{-2.3,y+2.2,-14.3},rotX(-34)){m.box({0,0,0},{2.2,.7,.2},BLACK,{.bevel=.05});for(int i=0;i<4;i++)m.cyl({-.75+i*.5,.05,.11},.19,.04,"Paint CFCDC2 r0",16,{.axis='z',.caps="+"});}
    m.push({-2.3,y+2.35,-13.75},m.along({0,.62,.78},{0,1,0}));ring(m,{0,0,0},.78,.06,BLACK,'z',26);for(int i=0;i<3;i++){double a=PI*(.5+i*2/3.);m.hose({{0,0,-.08},{std::cos(a)*.78,std::sin(a)*.78,0}},.045,BLACK,0,false,6);}m.cyl({0,0,-.7},.07,1.3,DARK,10,{.axis='z'});m.cyl({0,0,-.03},.17,.1,BLACK,14,{.axis='z'});m.pop();
    m.hose({{-1.,y,-13},{-1.05,y+1.5,-12.9}},.05,STEEL,0,false,7);m.cyl({-1.05,y+1.6,-12.9},.12,.22,BLACK,12);m.box({-2.3,y+1.5,-11.2},{3.2,3.0,.1},LIN,{.bevel=.02});m.box({-2.3,6.4,-11.2},{3.2,2.6,.05},"Glass 4A5A60",{.bevel=-1});m.box({.6,y+1.4,-13.6},{.8,2.4,.8},"Paint 6B7D72 r.2",{.bevel=.08});m.box({.6,y+2.75,-13.6},{.5,.3,.5},"Glass 6D7C80",{.bevel=.03});
}
inline BusMesh cityBus(Mk m,Mk g,int k,const std::function<void(Mk&,const std::function<S(double,int,double,int)>&)>& hull){
    const S A=k?"Paint 4A6A80 r.35":"Paint B98F33 r.35",A2=k?"Paint 3A566A r.35":"Paint 9A7528 r.35",W="Paint C9C6BB r.3",D="Paint 1C1F21 r.2",WHT="Lane D8D4C6 r.45";const int n=9;const double z0=-14.6,st=29.2/n;
    auto win=[&](double z){double t=(z-z0)/st;return std::abs(z)<14.8&&std::abs(t-std::round(t))*st>.17;};
    // 차체에는 창 자리를 비우고 유리 메시에만 창을 넣는다
    auto door=[&](double z,int q,int sd){return sd>0&&q>=1&&q<=4&&((z>-14.36&&z<-11.74)||(z>.29&&z<2.91));};
    hull(m,[&](double z,int q,double,int sd)->S{if(door(z,q,sd))return "";if(!sd&&q==4)return "";if(q==0)return D;if(q==3)return W;if(q==4)return win(z)?S(""):D;if(q>=5)return W;return A;});hull(g,[&](double z,int q,double,int sd)->S{return sd&&q==4&&win(z)&&!door(z,q,sd)?GLS:S("");});
    busInside(m,0);
    for(int s:{-1,1}){P3 X{(double)s,0,0},U{0,0,(double)-s},V{0,1,0};auto z_=[&](double z){return s>0?z:z;};(void)z_;
        for(double z:{-10.5,10.5}){int sg=s;m.cyl({s*4.2-sg*.1,1.15,z},1.55,.3,"Rubber 0E0F10",24,{.axis='x'});Pts p;for(int i=0;i<=14;i++){double a=PI*(i/14.*1.12-.06);p.push_back({s*4.3,1.15+std::sin(a)*1.6,z+std::cos(a)*1.6});}m.hose(p,.07,"Rubber 26282A",0,true,7);tyre(m,{s*3.9,1.2,z},1.25,1.,'x',"Paint A7A69C r.45");{auto lathe=[&](vector<std::array<double,2>> q,const S& t){if(s<0)std::reverse(q.begin(),q.end());for(auto& c:q)c[1]*=s;turn(m,{s*4.25,1.2,z},q,t,'x',0,360,28);};lathe({{.86,.13},{.8,.17},{.74,.14},{.68,.05},{.44,.045},{.4,.09},{.27,.1}},"Paint A7A69C r.45");lathe({{.27,.1},{.25,.19},{.14,.24},{0,.25}},"Paint 8E2F28 r.35");}for(int i=0;i<10;i++){double a=2*PI*i/10;m.bolt({s*4.31,1.2+std::cos(a)*.56,z+std::sin(a)*.56},X,.045,CHR);}mudflap(m,{s*3.75,.85,z+1.72},1.1,1.1);}
        for(int i=0;i<n;i++){double a=z0+(i+.055)*st,w=st*.89;if(s>0&&(i==4||i==5)){double q0=i==4?a:2.95,q1=i==4?.25:a+w;gasket(m,{4.225,5.18,q1},U,{-.03,1,0},q1-q0,2.66,.045);}else if(!(s>0&&i==0)){P3 o{s*4.225,5.18,s>0?a+w:a};gasket(m,o,U,unit(P3{-s*.03,1,0}),w,2.66,.045);m.hose({{s*4.255,6.95,a},{s*4.255,6.95,a+w}},.04,CHR,0,false,5);m.box({s*4.25,7.02,a+w*.5},{.05,.1,.34},CHR,{.bevel=.012});m.hose({{s*4.24,7.05,a+w*.5},{s*4.225,7.75,a+w*.5}},.03,D,0,false,4);}
            if(i&&!(s>0&&i==5))m.hose({{s*4.262,1.45,z0+i*st},{s*4.27,4.9,z0+i*st}},.02,D,0,false,4);}
        // 옆판: 이음매와 리벳, 점검 뚜껑, 색 띠
        for(double y:{1.62,2.86,4.78})for(auto& q:s>0?vector<std::array<double,2>>{{-11.6,.1},{3.1,14.6}}:vector<std::array<double,2>>{{-14.2,14.6}})rivets(m,{s*4.268,y,q[0]},{s*4.268,y,q[1]},.62,X,.032,y>4?W:A);for(auto& q:s>0?vector<std::array<double,2>>{{-11.7,-9.06+(-3.0)},{-8.94,.22},{2.98,8.94},{12.06,14.8}}:vector<std::array<double,2>>{{-14.6,-12.06},{-8.94,8.94},{12.06,14.8}}){if(q[1]<=q[0])continue;double c=(q[0]+q[1])/2,l=q[1]-q[0];m.hose({{s*4.3,2.5,q[0]},{s*4.3,2.5,q[1]}},.05,"Rubber 26282A",0,true,6);m.box({s*4.262,2.5,c},{.06,.18,l},CHR,{.bevel=.015});}for(auto& q:s>0?vector<std::array<double,2>>{{-11.7,.22},{2.98,14.8}}:vector<std::array<double,2>>{{-14.6,14.8}})m.box({s*4.262,4.2,(q[0]+q[1])/2},{.03,.22,q[1]-q[0]},A2,{.bevel=-1});
        for(double z:{-7.4,-4.4,6.2}){if(s>0&&z>-1&&z<3)continue;m.box({s*4.27,1.9,z},{.05,.86,1.9},A,{.bevel=.015});for(int e:{-1,1})m.box({s*4.3,1.9,z+e*.75},{.05,.1,.16},CHR,{.bevel=.012});m.box({s*4.3,2.24,z},{.04,.07,.3},D,{.bevel=-1});}
        vents(m,{s*4.275,1.5,s>0?14.6:12.5},U,V,2.1,.85,7,A2);vents(m,{s*4.275,3.1,s>0?14.6:12.5},U,V,2.1,1.2,9,A2);
        for(double z:{-13.9,-7.,0.,7.,13.9})if(!(s>0&&(z<-13||z==0.))){m.box({s*4.29,4.55,z},{.08,.12,.26},AMB,{.bevel=.02});m.box({s*4.28,1.28,z},{.04,.12,.3},"Glass 9A2A20",{.bevel=-1});}
        label(m,k?"C-7 HARBOR LINE":"C-7 CITY LINE",{s*4.29,3.62,s>0?-6.3:-4.4},U,V,.72,WHT,.17);label(m,k?"4122":"4107",{s*4.29,3.62,s>0?9.2:-13.2},U,V,.6,WHT,.17);if(s<0)label(m,k?"4122":"4107",{s*4.29,3.62,10.2},U,V,.6,WHT,.17);
        // 물받이와 지붕 난간 자국
        m.hose({{s*4.02,8.4,-14.9},{s*4.02,8.4,15.2}},.05,W,0,true,6);for(int i=0;i<=n;i++)m.hose({{s*3.98,8.5,z0+i*st},{s*3.5,8.86,z0+i*st},{s*2.2,9.03,z0+i*st},{0,9.1,z0+i*st}},.03,W,.2,false,5);
        // 앞등: 겹등과 방향등, 테
        m.box({s*3.05,2.35,-15.96},{1.72,.78,.2},D,{.bevel=.08});for(double x:{2.68,3.36})lampRound(m,{s*x,2.35,-16.07},{0,0,-1},.27);m.box({s*3.88,2.35,-15.9},{.28,.56,.3},AMB,{.bevel=.07});m.box({s*3.05,2.82,-16.04},{1.7,.07,.16},CHR,{.bevel=.02});
        mirror(m,{s*3.9,8.1,-15.6},{s*4.66,6.75,-16.05},.44,1.3);
        // 뒷등: 셋씩
        for(int i=0;i<3;i++)lampRound(m,{s*3.42,2.7+i*.68,15.97},{0,0,1},.24,i==1?AMB:i==0?S("Glass C9CCC4"):TAIL,D);m.box({s*3.42,4.9,15.98},{.5,.3,.08},"Glass 9A2A20",{.bevel=.03});m.box({s*2.9,8.45,15.7},{.34,.16,.12},TAIL,{.bevel=.03});m.box({s*2.9,8.72,-15.35},{.34,.16,.12},AMB,{.bevel=.03});m.box({s*1.1,8.78,-15.3},{.3,.15,.12},AMB,{.bevel=.03});
    }
    // 문 두 개: 접히는 두 짝, 유리, 손잡이, 발판
    for(double z:{-13.05,1.6}){P3 X{1,0,0};m.box({4.24,7.62,z},{.16,.42,2.72},D,{.bevel=.04});for(int e:{-1,1})m.box({4.24,4.5,z+e*1.3},{.16,6.3,.14},D,{.bevel=.03});m.hose({{4.29,1.45,z},{4.29,7.4,z}},.05,"Rubber 26282A",0,false,6);
        for(int e:{-1,1}){double c=z+e*.63;for(double y:{1.5,4.0,7.32})m.box({4.26,y,c},{.1,.2,1.16},CHR,{.bevel=.02});for(int f:{-1,1})m.box({4.26,4.4,c+f*.53},{.1,5.9,.12},CHR,{.bevel=.02});g.box({4.25,2.75,c},{.04,2.3,.94},GLS,{.bevel=-1});g.box({4.25,5.66,c},{.04,3.1,.94},GLS,{.bevel=-1});handleBar(m,{4.31,3.3,c+e*.36},{4.31,4.9,c+e*.36},X);}
        m.box({3.7,1.35,z},{1.2,.14,2.4},"Tread 6A7176 r.4",{.bevel=.02});m.box({4.28,1.38,z},{.1,.16,2.4},YEL,{.bevel=.02});m.box({3.0,1.75,z},{1.2,.12,2.4},"Tread 6A7176 r.4",{.bevel=-1});for(int e:{-1,1})m.hose({{3.85,2.1,z+e*1.12},{3.5,3.4,z+e*1.12},{3.3,5.2,z+e*1.12}},.045,YEL,.3,false,7);m.box({4.36,7.95,z},{.1,.2,.5},LENS,{.bevel=.03});}
    // 앞: 나뉜 앞유리, 와이퍼, 행선판, 격자, 범퍼
    for(int e:{-1,1}){g.box({e*1.82,5.95,-15.98},{3.44,3.3,.06},GLS,{.bevel=-1});gasket(m,{e>0?3.56:-.08,4.28,-16.02},{-1,0,0},{0,1,0},3.48,3.34,.07,BLK,.3);wiper(m,{e*1.0-.3,4.22,-16.04},{-1,0,0},{0,1,0},2.3,e>0?.42:.42);}for(int e:{-1,1})m.box({e*3.66,5.95,-15.88},{.3,3.5,.2},D,{.bevel=.06});m.box({0,5.95,-16.03},{.16,3.5,.1},D,{.bevel=.03});m.box({0,4.12,-15.95},{7.3,.24,.26},D,{.bevel=.06});m.box({0,4.62,-15.93},{7.2,.72,.1},D,{.bevel=-1});m.box({0,7.75,-15.9},{7.2,.16,.24},D,{.bevel=.05});
    m.box({0,8.18,-15.84},{5.9,.86,.3},D,{.bevel=.09});m.box({0,8.18,-16.0},{5.4,.62,.03},"Glass 11161A",{.bevel=-1});label(m,k?"11 HARBOR":"07 NORTH",{0,8.18,-16.02},{-1,0,0},{0,1,0},.46,"Lane D9A542 r0",.17);m.box({2.3,4.78,-16.02},{1.2,.5,.03},"Paint CFCCBF r0",{.bevel=-1});label(m,k?"11":"07",{2.3,4.78,-16.04},{-1,0,0},{0,1,0},.34,"Paint 22262A r0",.2);
    m.box({0,3.32,-15.95},{4.6,1.1,.12},D,{.bevel=.05});for(int i=0;i<6;i++)m.box({0,2.9+i*.17,-16.04},{4.4,.06,.1},CHR,{.bevel=.015});turn(m,{0,3.34,-16.16},{{0,-.03},{.28,-.02},{.3,.05}},CHR,'z');label(m,"C7",{0,3.34,-16.2},{-1,0,0},{0,1,0},.24,"Paint 22262A r0",.2);
    for(int f:{-1,1}){double z=f*15.96;m.box({0,1.45,z},{8.02,.78,.46},f<0?D:D,{.bevel=.14});m.box({0,1.62,z+f*.25},{7.5,.14,.06},"Rubber 26282A",{.bevel=.02});for(int e:{-1,1}){m.box({e*3.0,1.35,z+f*.28},{.36,.62,.14},"Rubber 26282A",{.bevel=.04});ring(m,{e*1.6,1.12,z+f*.3},.16,.04,STEEL,'x',12);for(int b:{-1,1})m.bolt({e*2.2+b*.2,1.45,z+f*.23},{0,0,(double)f},.05,CHR);}}plateNo(m,k?"C7 4122":"C7 4107",{0,1.44,-16.26},{-1,0,0},1.7,.44);plateNo(m,k?"C7 4122":"C7 4107",{0,2.3,16.1},{1,0,0},1.7,.44);for(int e:{-1,1})m.box({e*3.6,1.45,-16.22},{.34,.24,.06},"Glass D6D6C8",{.bevel=.02});
    // 뒤: 유리, 기관실 문, 배기관, 사다리
    for(int e:{-1,1}){m.box({e*3.28,6.25,15.9},{1.1,2.7,.14},W,{.bevel=.03});m.box({0,6.25+e*1.27,15.9},{5.6,.3,.14},D,{.bevel=.03});}g.box({0,6.3,15.95},{5.4,2.2,.05},GLS,{.bevel=-1});gasket(m,{-2.72,5.18,15.96},{1,0,0},{0,1,0},5.44,2.24,.06,BLK,.3);m.box({0,3.55,15.95},{5.2,2.3,.12},A,{.bevel=.05});vents(m,{-2.3,2.95,16.02},{1,0,0},{0,1,0},4.6,1.5,10,A2);for(int e:{-1,1}){m.box({e*2.3,2.62,16.04},{.2,.34,.1},CHR,{.bevel=.03});for(double y:{4.72})m.cyl({e*1.6,y,16.02},.06,.5,CHR,8,{.axis='x'});}
    label(m,"EXIT",{0,7.72,16.0},{1,0,0},{0,1,0},.26,"Lane D8D4C6 r0",.18);m.hose({{-2.9,.95,12},{-2.9,.95,16.3}},.16,"Rust D8CEC4",0,true,14);m.hose({{-3.98,2.2,15.6},{-3.98,8.2,15.5}},.045,CHR,0,true,7);
    // 지붕: 환기 뚜껑, 냉방기, 안테나
    for(double z:{-6.,6.}){m.box({0,9.26,z},{5.4,.46,5},W,{.bevel=.18});for(int i=0;i<11;i++)m.box({0,9.51,z-1.9+i*.38},{4.4,.05,.16},D,{.bevel=-1});for(int e:{-1,1})for(int f:{-1,1})m.bolt({e*2.45,9.49,z+f*2.2},{0,1,0},.06,CHR);}for(double z:{-11.6,0.,11.6}){m.box({0,9.12,z},{2.2,.2,1.9},W,{.bevel=.07});m.box({0,9.24,z},{1.9,.07,1.6},"Glass B9B8AE",{.bevel=.03});for(int e:{-1,1})m.cyl({e*.7,9.2,z+1.0},.06,.3,CHR,8,{.axis='x'});}m.hose({{2.6,9.,-13.6},{2.7,10.4,-13.2}},.025,BLK,0,true,5);
    // 밑: 뼈대, 축, 변속기, 배기, 연료통
    for(int e:{-1,1})m.channel({e*1.3,1.15,-14.8},{e*1.3,1.15,14.8},.5,.25,.07,DARK);for(double z:{-12.5,-7.,-3.5,0.,3.5,7.,13.})m.box({0,1.2,z},{6.8,.22,.2},DARK,{.bevel=-1});for(double z:{-10.5,10.5}){m.cyl({0,1.15,z},.17,6.6,DARK,12,{.axis='x'});for(int e:{-1,1})for(int i=0;i<3;i++)m.box({e*2.3,1.35-.08*i,z},{.3,.07,2.4-i*.6},DARK,{.bevel=-1});}turn(m,{0,1.15,10.5},{{.2,-.7},{.55,-.35},{.55,.35},{.2,.7}},DARK,'x');m.cyl({0,1.05,4.},.11,12,STEEL,10,{.axis='z'});drum55(m,{2.6,1.05,-5.4},.5,3.4,GREY);drum55(m,{-2.8,1.05,9.6-4.2},.36,2.6,"Rust D8CEC4");m.hose({{-2.8,1.05,6.8},{-2.8,1.05,12}},.13,"Rust D8CEC4",0,false,10);for(int i=0;i<2;i++)drum55(m,{-2.6,1.1,-3.6-i*2.2},.32,1.9,DARK);
    return{std::move(m),std::move(g)};
}

// ------------------------------------------------------------ 군용 화물차에 덧붙이는 것. 운전실 앞 -11.9, 뒤 -3.3
inline void truckCab(Mk& m,const S& B,const S& B2){
    const S F="Paint 24282A r.35";
    // 앞유리: 고무 테, 와이퍼, 접이 가리개, 볼트
    {P3 a{0,6.15,-9.57},b{0,8.72,-8.42};P3 u=unit(b-a);for(int e:{1,-1}){P3 c=mix(a,b,.5)+P3{e*1.6,0,0};P3 nn=unit(cross({-1,0,0},u));gasket(m,c+P3{1.42,0,0}-u*1.12+nn*.09,{-1,0,0},u,2.84,2.24,.05,BLK,.2);for(int i=0;i<4;i++)rivet(m,c+P3{-1.2+i*.8,0,0}+u*1.3+nn*.1,nn,.05,F);m.box(mix(a,b,1.04)+P3{e*1.6,.1,-.24},{2.9,.08,.7},B2,{.bevel=.02});}}
    for(int e:{1,-1}){P3 X{(double)e,0,0};
        // 문: 이음매, 손잡이 홈, 창틀, 발판, 숫자
        P3 U{0,0,(double)-e},V{0,1,0};gasket(m,{e*3.57,6.5,-6.3+e*1.36},U,V,2.72,1.42,.05,BLK,.16);m.hose({{e*3.55,3.3,-8.1},{e*3.55,8.3,-8.05},{e*3.55,8.3,-4.7},{e*3.55,3.3,-4.7},{e*3.55,3.3,-8.1}},.028,BLK,.2,false,5);rivets(m,{e*3.54,3.6,-7.8},{e*3.54,3.6,-5.},.4,X,.04,B);rivets(m,{e*3.54,6.1,-7.8},{e*3.54,6.1,-5.6},.4,X,.04,B);m.box({e*3.535,4.7,-6.5},{.06,1.5,2.3},B,{.bevel=.03});handleBar(m,{e*3.6,5.4,-4.4},{e*3.6,7.6,-4.4},X,.05,STEEL);
        label(m,"RTC",{e*3.572,4.9,-6.5},U,V,.6,"Lane C6C2B2 r.42",.17);for(double y:{1.6,2.1})m.box({e*3.5,y,-6.2},{.1,.1,2.2},F,{.bevel=.015});for(double z:{-7.2,-5.2})m.beam({e*3.5,1.55,z},{e*3.5,2.9,z},.1,F);
        // 옆 보닛: 통풍 홈, 걸쇠, 공구
        vents(m,{e*3.46,3.9,-9.9-(e>0?0:.0)+(e>0?.9:-.9)-.1},U,V,1.7,1.2,7,B2);for(double z:{-10.7,-8.9}){m.box({e*3.5,5.35,z},{.1,.34,.16},STEEL,{.bevel=.02});m.hose({{e*3.54,5.2,z},{e*3.58,5.55,z}},.03,STEEL,0,false,5);}
        m.box({e*3.3,3.58,-7.6},{1.72,.05,4.2},"Tread 5A6063 r.4",{.bevel=-1});rivets(m,{e*4.12,3.5,-9.5},{e*4.12,3.5,-5.6},.5,X,.045,B2);
        // 앞등 보호 철망과 방향등, 견인 고리
        ring(m,{e*2.7,4.3,-11.72},.5,.045,F,'z',22);for(int i=0;i<3;i++)m.hose({{e*2.7-.5,4.05+i*.25,-11.78},{e*2.7+.5,4.05+i*.25,-11.78}},.02,F,0,false,5);turn(m,{e*3.1,5.32,-11.3},{{0,-.1},{.13,-.08},{.15,0},{.15,.12}},AMB,'z',0,360,16);m.box({e*2.7,3.45,-11.5},{.8,.3,.2},"Paint 17191A r.2",{.bevel=.03});for(int i=0;i<2;i++)m.bolt({e*(1.9+i*1.5),2.75,-11.86},{0,0,-1},.08);m.hose({{e*1.0,2.2,-12.2},{e*1.0,2.0,-12.6},{e*1.0,2.4,-12.75},{e*1.0,2.75,-12.5}},.08,STEEL,.12,false,8);m.hose({{e*1.0-.1,2.45,-12.2},{e*.5,2.0,-12.35},{0,1.85,-12.4}},.035,STEEL,.2,false,6);
        m.box({e*3.3,2.5,-3.9},{1.5,1.2,.06},"Rubber 1B1C1D",{.bevel=-1});for(int i=0;i<8;i++){double a=2*PI*i/8;m.bolt({e*3.86,1.75+std::cos(a)*.52,-7.4+std::sin(a)*.52},X,.06);}
        m.hose({{e*3.62,8.25,-8.4},{e*3.62,8.62,-7.6},{e*3.62,8.62,-4.6}},.045,B2,.2,true,6);}
    // 보닛과 지붕: 경첩, 뚜껑 문, 예비 깔개, 안테나, 눌린 골
    for(double x:{-1.9,1.9})m.beam({x,6.02,-9.68},{x,5.74,-10.95},.16,B2,.07);for(double x:{-2.6,2.6})m.box({x,5.86,-9.75},{.5,.1,.2},STEEL,{.bevel=.02});m.cyl({1.2,9.08,-5.6},.95,.2,B2,28);ring(m,{1.2,9.18,-5.6},.8,.05,F,'y',24);m.hose({{1.2,9.2,-6.3},{1.2,9.36,-6.3},{1.2,9.36,-5.9},{1.2,9.2,-5.9}},.04,F,.08,false,6);m.hose({{-3.1,8.9,-4.5},{-3.1,9.4,-4.5},{-3.05,13.6,-4.1}},.03,BLK,.1,true,5);turn(m,{-3.1,8.9,-4.5},{{.16,0},{.16,.16},{.07,.4},{.05,.6}},BLACK);
    pillow(m,{-.9,9.3,-4.7},{2.6,.7,.9},"Canvas 5F6350",41,.6,.08,18,8);for(double x:{-1.7,-.1})m.hose({{x,9.05,-5.15},{x,9.55,-5.0},{x,9.68,-4.7},{x,9.55,-4.4},{x,9.05,-4.25}},.035,"Canvas B08A3A",.1,false,5);
    // 흡기관과 배기관 테, 안개등
    for(double y:{5.0,6.0,7.0,7.9})ring(m,{3.15,y,-3.55},.45,.035,STEEL,'y',18);turn(m,{3.15,9.2,-3.55},{{.3,0},{.42,.12},{.42,.2},{0,.24}},"Rust D8CEC4");for(int i=0;i<10;i++){double a=2*PI*i/10;m.box({-2.6+std::cos(a)*.62,6.4,-3.5+std::sin(a)*.62},{.06,1.8,.06},B,{.bevel=-1});}turn(m,{-2.6,8.2,-3.5},{{.42,0},{.62,.05},{.66,.2},{.4,.42},{0,.46}},F);
    for(double x:{-.9,.9})lampRound(m,{x,3.3,-11.92},{0,0,-1},.2,AMB,F);
}
inline void truckBed(Mk& m,const S& B,const S& B2){
    const S F="Paint 24282A r.35";
    for(int e:{1,-1}){P3 X{(double)e,0,0},U{0,0,(double)-e},V{0,1,0};
        for(int i=0;i<3;i++){double z=-1.1+i*5.02;for(int f:{1,-1}){m.cyl({e*3.76,3.62,z+f*1.9},.09,.46,F,10,{.axis='z'});m.box({e*3.78,5.3,z+f*2.1},{.12,.3,.2},STEEL,{.bevel=.02});m.hose({{e*3.8,5.2,z+f*2.1},{e*3.9,5.05,z+f*2.1},{e*3.88,4.85,z+f*2.1}},.03,STEEL,.05,false,5);}rivets(m,{e*3.71,5.24,z-2.2},{e*3.71,5.24,z+2.2},.44,X,.036,B);for(double x:{-1.2,0.,1.2})m.box({e*3.72,4.55,z+x},{.07,1.3,.1},B2,{.bevel=.015});}
        for(int i=0;i<9;i++){double z=-3.2+i*1.75;m.hose({{e*3.66,3.44,z},{e*3.86,3.34,z},{e*3.86,3.16,z},{e*3.68,3.12,z}},.035,STEEL,.05,false,5);}
        // 뒷바퀴 둘레: 흙받이, 볼트, 판스프링 죔쇠, 제동 호스
        for(double z:{3.4,7.7}){for(int i=0;i<8;i++){double a=2*PI*i/8;m.bolt({e*3.86,1.75+std::cos(a)*.52,z+std::sin(a)*.52},X,.06);}for(int f:{1,-1})m.hose({{e*1.8,1.55,z+f*.3},{e*1.8,2.5,z+f*.3},{e*2.1,2.5,z+f*.3},{e*2.1,1.55,z+f*.3}},.045,STEEL,.05,false,6);m.hose({{e*1.4,2.6,z-1.},{e*1.9,2.1,z-.7},{e*2.4,1.8,z-.3}},.04,BLACK,.4,false,6);Pts p;for(int i=0;i<=10;i++){double a=PI*i/10;p.push_back({e*4.06,2.0+std::sin(a)*1.86,z+std::cos(a)*1.95});}m.hose(p,.04,F,0,true,6);}
        mudflap(m,{e*3.2,2.1,10.2},1.4,1.7);
        // 뒷등 묶음과 반사판, 번호
        m.box({e*3.2,3.0,11.6},{1.1,.5,.14},F,{.bevel=.03});for(int i=0;i<3;i++)lampRound(m,{e*(2.85+i*.34),3.0,11.68},{0,0,1},.11,i==0?AMB:i==1?TAIL:S("Glass 9A2A20"),F);m.box({e*3.65,3.55,11.62},{.24,.24,.04},"Paint 9A2A20 r0",{.bevel=-1});
        m.hose({{e*2.4,2.5,11.3},{e*2.4,2.3,11.9},{e*2.4,2.0,11.9},{e*2.4,1.9,11.6}},.07,STEEL,.1,false,7);}
    // 뒷문: 쇠사슬, 손잡이, 경첩, 발판
    for(int e:{1,-1}){m.box({e*3.3,5.25,11.62},{.24,.3,.14},STEEL,{.bevel=.02});for(int i=0;i<9;i++)ring(m,{e*(3.34-.03*i),5.1-.16*i,11.72+.02*(i%2)},.07,.018,STEEL,i%2?'x':'z',8);m.cyl({e*2.4,3.72,11.6},.1,.6,F,10,{.axis='x'});m.box({e*1.4,2.0,11.5},{.1,1.3,.1},F,{.bevel=-1});}m.box({0,1.45,11.55},{2.9,.1,.5},"Tread 5A6063 r.4",{.bevel=.02});plateNo(m,"07 114",{0,3.0,11.62},{1,0,0},1.6,.42);rivets(m,{-3.2,5.2,11.59},{3.2,5.2,11.59},.5,{0,0,1},.036,B);label(m,"KEEP CLEAR",{0,4.15,11.6},{1,0,0},{0,1,0},.44,"Lane C98A22 r.42",.17);
    // 옆에 건 삽, 곡괭이, 물통, 밧줄, 소화기, 고임목
    P3 s{-3.78,3.15,0};m.hose({{-3.95,3.0,-2.6},{-3.95,3.0,.2}},.055,WOOD,0,true,7);m.box({-3.95,3.0,.75},{.07,.62,1.0},STEEL,{.bevel=.03});m.box({-3.95,3.0,-2.75},{.09,.3,.12},WOOD,{.bevel=.02});for(double z:{-2.1,-.3})m.box({-3.93,3.0,z},{.14,.24,.12},F,{.bevel=.02});(void)s;
    for(int i=0;i<2;i++){double z=.7+i*.95;m.box({3.98,2.45,z},{.42,1.24,.8},i?S("Paint 5B6149 r.4"):S("Paint 6B5A3A r.5"),{.bevel=.09});for(int q:{-1,1})m.beam({4.2,2.0,z-.28*q},{4.2,2.9,z+.28*q},.05,B2);m.hose({{3.98,3.07,z-.25},{3.98,3.2,z-.25},{3.98,3.2,z+.25},{3.98,3.07,z+.25}},.04,F,.06,false,5);m.cyl({3.98,3.12,z+.3},.09,.12,F,10);}m.box({3.98,2.45,1.18},{.5,.1,1.95},"Canvas B08A3A",{.bevel=-1});m.box({3.85,1.74,1.18},{.6,.08,2.0},F,{.bevel=.015});
    AT(m,{2.6,1.55,-3.4},0){m.prism({{0,0},{.9,0},{.9,.6}},.5,YEL);}coil(m,{-3.95,4.6,9.4},.01,1,.01,F,1);{m.push({-3.92,4.5,8.9},rotZ(90));coil(m,{0,0,0},.52,8,.05,"Canvas A08A5E",6);m.pop();}
    // 묶은 짐의 밧줄과 걸이, 활대 밑 끈
    for(double z:{1.4,3.1,5.4,7.6}){m.hose({{-3.7,5.35,z},{-3.4,6.4,z+.06},{-2.4,z<4?7.35:6.2,z},{2.4,z<4?6.4:6.18,z},{3.4,5.9,z-.05},{3.7,5.35,z}},.035,"Canvas A08A5E",.3,false,5);}for(int i=0;i<4;i++){double z=-3.2+i*1.1;for(int e:{1,-1})m.box({e*3.6,5.5,z},{.24,.3,.24},F,{.bevel=.02});}
}

// ------------------------------------------------------------ 지게차. 폭 3.2, 길이 약 9(갈퀴까지), 높이 5.7. 앞(갈퀴)이 +Z
inline void forklift(Mk& m,double lift=.5,const S& Y="Paint C08A2A r.45",const S& no="07"){
    const S F="Paint 24282A r.35",MAST="Paint 34383B r.4",GRS="Steel 6E7478 r.4";
    // 차체: 아래틀, 기울어진 바닥, 계단, 균형추
    m.box({0,1.05,-.5},{2.5,.75,4.6},F,{.bevel=.07});m.prism({{-3.5,1.15},{-1.0,1.15},{-1.0,2.42},{-3.3,2.5},{-3.5,2.2}},2.5,Y);m.prism({{-1.0,1.3},{1.75,1.3},{1.75,1.75},{1.45,1.95},{-1.0,1.7}},2.5,Y);m.prism({{1.05,1.7},{1.75,1.7},{1.75,2.9},{1.35,3.0}},2.4,Y);
    {vector<std::array<double,2>> cw={{-4.3,1.35},{-4.05,.75},{-3.1,.7},{-3.1,2.55},{-3.9,2.6},{-4.25,2.3}};m.prism(cw,2.9,"Paint 33393C r.4");m.prism({{-4.0,.72},{-3.2,.72},{-3.2,2.56},{-3.85,2.56}},3.04,"Paint 33393C r.4");vents(m,{.8,1.4,-4.29},{-1,0,0},{0,1,0},1.6,.65,6,"Paint 33393C r.4");m.cyl({0,.95,-4.22},.12,.5,STEEL,12);m.box({0,1.05,-4.25},{.5,.34,.3},F,{.bevel=.05});label(m,"2.5 T",{0,2.32,-4.19},{-1,0,0},unit(P3{0,1,.28}),.3,"Lane C98A22 r0",.17);hazard(m,{1.4,.78,-4.12},{-1,0,0},unit(P3{0,1,-.3}),2.8,.3,"Paint C98A22 r.4","Paint 1D1F21 r.4",.4,.05);}
    // 엔진 뚜껑: 틈, 걸쇠, 통풍 홈
    m.box({0,2.5,-2.2},{2.2,.2,2.1},Y,{.bevel=.07});for(int e:{1,-1}){P3 X{(double)e,0,0},U{0,0,(double)-e};vents(m,{e*1.255,1.4,-2.2+e*.8},U,{0,1,0},1.6,.75,7,Y);m.box({e*1.27,2.3,-1.35},{.06,.2,.34},STEEL,{.bevel=.015});rivets(m,{e*1.255,1.25,-3.2},{e*1.255,1.25,1.5},.45,X,.03,Y);m.box({e*1.5,.92,.05},{.55,.1,1.3},"Tread 6A7176 r.4",{.bevel=.02});m.box({e*1.28,1.3,.05},{.1,.7,1.3},F,{.bevel=.02});label(m,no,{e*1.262,1.5,.9},U,{0,1,0},.42,"Lane 1D1F21 r0",.18);
        // 바퀴: 앞은 크고 뒤는 꺾인다
        tyre(m,{e*1.35,.85,1.2},.85,.62,'x',Y);for(int i=0;i<6;i++){double a=2*PI*i/6;m.bolt({e*1.56,.85+std::cos(a)*.3,1.2+std::sin(a)*.3},X,.05);}AT(m,{e*1.2,.68,-2.8},14)tyre(m,{0,0,0},.68,.5,'x',Y);Pts p;for(int i=0;i<=10;i++){double a=PI*(i/10.);p.push_back({e*1.5,.9+std::sin(a)*.98,1.2+std::cos(a)*1.0});}m.hose(p,.05,F,0,true,6);m.box({e*1.4,1.86,1.2},{.5,.06,1.0},F,{.bevel=.015});
        // 지붕 기둥과 손잡이, 등
        m.hose({{e*1.12,2.0,1.35},{e*1.05,3.6,1.0},{e*1.0,5.5,.35},{e*1.0,5.6,-2.5},{e*1.1,4.2,-3.0},{e*1.15,2.55,-3.1}},.09,F,.3,true,10);handleBar(m,{e*1.13,2.6,1.15},{e*1.07,3.6,.9},{(double)e,0,0},.035,YEL);AT(m,{e*.95,4.9,1.0},rotX(8)){lampRound(m,{0,0,0},{0,0,1},.2,LENS,F);m.box({0,0,-.16},{.3,.34,.24},F,{.bevel=.05});}lampRound(m,{e*1.0,4.5,-3.05},{0,0,-1},.12,TAIL,F);lampRound(m,{e*1.0,4.2,-3.08},{0,0,-1},.1,AMB,F);
        // 마스트: 바깥 레일, 안쪽 레일, 기울임 실린더, 승강 실린더, 사슬
        for(int in:{0,1}){double x=e*(in?.66:.86),y=in?lift*.5:0;m.channel({x,.25+y,2.15},{x,(in?5.5:5.7)+y,2.15},.5,.22,.07,MAST,{(double)e,0,0});}for(double y:{.7,2.1,3.5,4.9})rivet(m,{e*.98,y,2.15},X,.05,STEEL);m.cyl({e*.45,2.2,2.02},.13,3.9,F,14);m.cyl({e*.45,4.6,2.02},.08,1.6,CHR,12);turn(m,{e*.45,5.3,2.02},{{.1,-.1},{.24,-.08},{.24,.08},{.1,.1}},STEEL,'x');for(int i=0;i<26;i++)m.box({e*.45,1.2+lift+i*.16,2.36},{i%2?.12:.08,.13,.05},GRS,{.bevel=-1});m.hose({{e*.98,1.4,.5},{e*.98,1.95,2.0}},.09,F,0,true,10);m.hose({{e*.98,1.68,1.25},{e*.98,2.0,2.05}},.05,CHR,0,true,8);
        // 갈퀴: 안쪽 모서리가 얇아지는 ㄴ자
        double fx=e*.72;m.box({fx,lift+1.05,2.72},{.46,1.9,.16},GRS,{.bevel=.03});m.prism({{2.64,lift+.02},{6.3,lift+.02},{6.34,lift+.06},{3.4,lift+.17},{2.64,lift+.2}},.46,GRS);m.box({fx,lift+1.9,2.62},{.3,.2,.3},F,{.bevel=.03});}
    // 갈퀴를 거는 판과 짐받이, 마스트의 가로대
    for(double y:{.35,1.65})m.box({0,lift+y,2.56},{2.3,.3,.16},MAST,{.bevel=.03});for(int i=0;i<9;i++)m.box({-1.08+i*.27,lift+2.0,2.66},{.06,.26,.08},F,{.bevel=-1});for(double y:{2.15,3.55})m.box({0,lift+y,2.6},{2.3,.12,.12},F,{.bevel=.02});for(int i=0;i<7;i++)m.beam({-1.08+i*.36,lift+2.15,2.6},{-1.08+i*.36,lift+3.55,2.6},.08,F,.08);
    for(double y:{.5,3.1,5.55})m.box({0,y,1.98},{1.9,.24,.14},MAST,{.bevel=.03});m.hose({{.12,1.2,1.9},{.16,3.0,1.86},{.14,5.0,1.9},{.1,5.1,2.3},{.1,lift+1.8,2.44}},.045,BLACK,.2,false,7);m.hose({{-.12,1.2,1.9},{-.16,3.0,1.86},{-.14,5.0,1.9},{-.1,5.1,2.3},{-.1,lift+1.8,2.44}},.045,BLACK,.2,false,7);
    // 좌석, 안전띠, 운전대, 조작대, 발판
    m.box({0,2.72,-1.55},{1.3,.3,1.25},BLACK,{.bevel=.12});for(int e:{1,-1})pillow(m,{e*.52,2.9,-1.55},{.34,.22,1.2},BLACK,3+e,.5,0,12,6);AT(m,{0,3.5,-2.2},rotX(-10)){m.box({0,0,0},{1.25,1.5,.3},BLACK,{.bevel=.13});for(int i=0;i<4;i++)m.hose({{-.45,-.5+i*.32,.16},{.45,-.5+i*.32,.16}},.018,"Rubber 2A2B2D",0,false,4);}m.hose({{.6,2.8,-1.95},{.5,3.0,-1.5},{0,2.95,-1.35},{-.6,2.8,-1.9}},.035,"Canvas 3A3C3E",.2,false,5);
    m.box({0,2.95,1.3},{2.2,.4,.6},F,{.bevel=.08});m.hose({{0,2.4,1.2},{0,3.35,.55}},.07,F,0,true,10);m.push({0,3.42,.5},m.along({0,.84,-.54},{0,1,0}));ring(m,{},.46,.05,BLACK,'z',24);for(int i=0;i<3;i++){double a=PI*(.5+i*2/3.);m.hose({{0,0,-.06},{std::cos(a)*.46,std::sin(a)*.46,0}},.035,BLACK,0,false,6);}m.cyl({0,0,0},.12,.1,BLACK,14,{.axis='z'});turn(m,{.33,.3,.02},{{.05,0},{.05,.1},{.09,.15},{.07,.24},{0,.26}},BLACK,'z');m.pop();
    for(int i=0;i<3;i++){double x=.45+i*.2;m.hose({{x,3.1,1.2},{x,3.55,1.0}},.025,CHR,0,false,6);turn(m,{x,3.52,1.02},{{.03,0},{.07,.05},{.06,.13},{0,.16}},i==0?S("Paint 9A2A20 r0"):BLACK);}AT(m,{-.6,3.18,1.2},rotX(-30)){m.box({0,0,0},{.7,.42,.1},BLACK,{.bevel=.03});for(int i:{-1,1})m.cyl({i*.17,.02,.06},.13,.03,"Paint CFCDC2 r0",16,{.axis='z',.caps="+"});}
    m.box({0,1.98,.35},{2.2,.06,1.5},"Rubber 1B1C1D",{.bevel=-1});for(double x:{-.5,.15,.6})AT(m,{x,2.15,.95},rotX(38))m.box({0,0,0},{.24,.34,.06},"Rubber 26282A",{.bevel=.02});
    // 지붕 살, 경광등, 가스통
    for(int i=0;i<8;i++)AT(m,{0,5.6,-2.3+i*.36},rotX(20))m.box({0,0,0},{2.0,.05,.17},F,{.bevel=-1});for(double z:{.35,-2.5})m.box({0,5.58,z},{2.1,.14,.16},F,{.bevel=.03});turn(m,{.6,5.66,-2.3},{{.2,0},{.2,.07},{.15,.08},{.15,.32},{.08,.4},{0,.41}},AMB);m.cyl({.6,5.69,-2.3},.21,.08,F,16);
    drum55(m,{0,3.0,-3.45},.44,1.9,"Paint 8F9698 r.45",'x');for(double x:{-.5,.5}){ring(m,{x,3.0,-3.45},.47,.04,F,'x',22);m.box({x,2.6,-3.45},{.14,.24,.7},F,{.bevel=.02});}ring(m,{1.02,3.0,-3.45},.24,.035,STEEL,'x',16);turn(m,{.95,3.0,-3.45},{{.08,0},{.08,.16},{.05,.17},{.05,.24}},BRASS,'x');m.hose({{1.15,3.0,-3.45},{1.3,2.9,-3.3},{1.15,2.4,-2.9}},.035,BLACK,.15,false,6);m.hose({{-1.0,2.5,-3.0},{-1.0,3.6,-3.3},{-1.0,3.9,-3.5}},.08,"Rust D8CEC4",.2,true,10);
}
}
