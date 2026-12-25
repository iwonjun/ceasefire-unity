#pragma once
// 냉각탑 단지 P-6의 모듈. 원점은 바닥 가운데, 앞은 +Z다. 배치는 plant.hpp가 맡는다.
#include "nature.hpp"
#include "landmarks.hpp"

namespace plant {
using namespace kit;
using Ms=vector<Mk>;
inline string num(const char* k,int i){return k+std::to_string(i);}

// 제철소 맵이 그리는 장(FAC_WALL, FAC_ATL)을 강재, 창, 문, 표지에 같이 쓴다. 칸 자리는 Factory_v1/sheets.py와 같다
inline const Book& fac(){
    static Book b=[]{
        Book b;b.prefix="FAC";Cells W,A;
        W={{"corrA",cell(0,0,512,192)},{"corrB",cell(512,0,512,192)},{"corrC",cell(0,192,512,192)},{"plate",cell(512,192,512,192)},{"brick_",cell(0,384,512,192)},{"panel",cell(512,384,512,192)},{"roofing",cell(512,576,512,192)},{"sashA",cell(0,768,512,96)},{"sashB",cell(512,768,512,96)}};
        const char* w1[]={"win0","win1","win2","win3","win4","off0","off1","louver","door","shutter","dock","fold0","fold1","grate","gauge","ebox"};for(int i=0;i<16;i++)W[w1[i]]=cell(i*64,864,64,96);
        for(int i=0;i<8;i++)A[num("sign",i)]=cell(i%4*256,i/4*64,256,64);for(int i=0;i<12;i++)A[num("num",i)]=cell(i*84,256,84,96);
        A["nosmoke"]=cell(896,128,128,128);A["stripe"]=cell(0,352,512,32);A["hazard"]=cell(512,512,128,128);A["worn"]=cell(640,512,128,128);A["tarpc"]=cell(768,512,128,128);A["coils"]=cell(896,512,128,128);A["coilw"]=cell(0,640,128,128);
        A["tread"]=cell(128,640,128,128);A["cover"]=cell(256,640,128,128);A["planks"]=cell(384,640,128,64);A["grating"]=cell(384,704,128,64);A["armor"]=cell(512,640,128,128);A["crate"]=cell(640,640,128,128);A["lagw"]=cell(768,704,128,64);A["arrow"]=cell(896,768,128,128);
        for(int i=0;i<4;i++)A[num("contd",i)]=cell(i*128,512,128,128);
        b.sheets={{"WALL",W},{"ATL",A}};
        skins(b.skin,FACTORY_SKINS);
        b.palette("white offwhite conc concD concL dark black frame frameL steel soot sootD oxide oxideD rust side sideD sage sageD sageL crane craneD caution orange red redD blue blueD green greenD pipe pipeL lag lagD brass brick brickD fire fireD stone glass glassL wood woodD tarp tire hub coil coilD paint paintY asph asphD slag gravel roof warm molten amber signG signB lamp");
        b.tiled={"corrA","corrB","corrC","plate","brick_","panel","roofing","sashA","sashB","tread","cover","planks","grating","armor","coilw","lagw","stripe","tarpc"};
        return b;
    }();
    return b;
}
inline Mk A(const string& n){return Mk(n,fac(),"ATL");}
inline Mk W(const string& n){return Mk(n,fac(),"WALL");}
inline Mk C(const string& n){return Mk(n,"PLT_Wall_T",16);}

// ------------------------------------------------------------ 회전체와 관
inline P3 dir(double a){return{std::cos(rad(a)),0,std::sin(rad(a))};} // 각도는 배치표와 같다(0 동 +X, 90 남 +Z)
struct RP{double r,y;};
using Prof=vector<RP>;
// 단면(r, y)을 돌린다. 위로 가는 면이 바깥, 안쪽으로 가는 면이 위를 본다. turns는 둘레에서 되풀이하는 수
inline void revolve(Mk& m,const Prof& p,int seg,const string& t="",double a0=0,double arc=360,double turns=0,const std::function<double(double)>& vf={}){
    size_t n=p.size();vector<P3> fn;vector<double> s{0};double big=0;for(auto& q:p)big=std::max(big,q.r);
    for(size_t j=0;j+1<n;j++){double dr=p[j+1].r-p[j].r,dy=p[j+1].y-p[j].y,l=std::hypot(dr,dy);fn.push_back({dy/l,-dr/l,0});s.push_back(s.back()+l);}
    if(m.rep>0&&turns<=0)turns=std::max(1.,std::round(2*PI*big*arc/360/m.rep));
    auto N=[&](size_t j,size_t at){P3 a=fn[j];if(at==j&&j>0&&dot(fn[j-1],a)>.85)a=unit(a+fn[j-1]);if(at==j+1&&j+1<fn.size()&&dot(fn[j+1],a)>.85)a=unit(a+fn[j+1]);return a;};
    auto V=[&](size_t j){return vf?vf(p[j].y):-s[j]/std::max(1.,m.rep);};
    for(size_t j=0;j+1<n;j++){P3 n0=N(j,j),n1=N(j,j+1);for(int i=0;i<seg;i++){P3 d0=dir(a0+arc*i/seg),d1=dir(a0+arc*(i+1)/seg);auto P=[&](P3 d,const RP& q){return d*q.r+P3{0,q.y,0};};auto M=[&](P3 d,P3 k){return d*k.x+P3{0,k.y,0};};
        double u0=turns*i/seg,u1=turns*(i+1)/seg;bool r=m.rep>0;
        if(p[j].r<1e-6)m.add({P(d0,p[j]),P(d1,p[j+1]),P(d0,p[j+1])},{{r?u0:.5,r?V(j):.5},{u1,V(j+1)},{u0,V(j+1)}},{M(d0,n0),M(d1,n1),M(d0,n1)});
        else m.quadn({P(d0,p[j]),P(d1,p[j]),P(d1,p[j+1]),P(d0,p[j+1])},{M(d0,n0),M(d1,n0),M(d1,n1),M(d0,n1)},t,r?u0:0,r?V(j):0,r?u1:1,r?V(j+1):1);}}
}
// 꺾인 길의 모서리를 둥글린다
inline Pts bend(const Pts& c,double R,int n=4){
    Pts r{c[0]};for(size_t i=1;i+1<c.size();i++){P3 a=unit(c[i-1]-c[i]),b=unit(c[i+1]-c[i]);double k=std::min({R,len(c[i-1]-c[i])*.48,len(c[i+1]-c[i])*.48});P3 p=c[i]+a*k,q=c[i]+b*k;for(int j=0;j<=n;j++){double t=double(j)/n;r.push_back(mix(mix(p,c[i],t),mix(c[i],q,t),t));}}
    r.push_back(c.back());return r;
}
// 점들을 잇는 관. 끝은 caps면 막는다
inline void tube(Mk& m,const Pts& p,double r,const string& t="",int seg=8,bool caps=false){
    size_t n=p.size();P3 T0=unit(p[1]-p[0]),U=unit(cross(std::abs(T0.y)<.9?P3{0,1,0}:P3{1,0,0},T0));vector<Pts> ring,nor;double L=0;vector<double> s;
    for(size_t i=0;i<n;i++){P3 a=i?unit(p[i]-p[i-1]):T0,b=i+1<n?unit(p[i+1]-p[i]):a,T=unit(a+b);U=unit(U-T*dot(U,T));P3 Q=cross(T,U);double k=1/std::max(.5,dot(T,a));P3 bent=b-a;if(len(bent)>1e-6)bent=unit(bent);else bent={};
        Pts g,h;for(int j=0;j<=seg;j++){double w=2*PI*j/seg;P3 d=U*std::cos(w)+Q*std::sin(w);h.push_back(d);P3 e=d+bent*(dot(d,bent)*(k-1));g.push_back(p[i]+e*r);}ring.push_back(g);nor.push_back(h);if(i)L+=len(p[i]-p[i-1]);s.push_back(L);}
    double tu=m.rep>0?std::max(1.,std::round(2*PI*r/m.rep)):1;
    for(size_t i=0;i+1<n;i++)for(int j=0;j<seg;j++){bool q=m.rep>0;m.quadn({ring[i][j],ring[i][j+1],ring[i+1][j+1],ring[i+1][j]},{nor[i][j],nor[i][j+1],nor[i+1][j+1],nor[i+1][j]},t,q?tu*j/seg:0,q?s[i]/m.rep:0,q?tu*(j+1)/seg:1,q?s[i+1]/m.rep:1);}
    if(caps)for(int e:{0,1}){auto& g=ring[e?n-1:0];P3 d=e?unit(p[n-1]-p[n-2]):-T0;Pts q(g.begin(),g.end()-1);if(dot(cross(q[1]-q[0],q[2]-q[0]),d)<0)std::reverse(q.begin(),q.end());m.poly(q,t,d);}
}
// 관을 두르는 고리(플랜지, 띠)
inline void collar(Mk& m,P3 c,P3 axis,double r,double h,const string& t,int seg=12){axis=unit(axis);tube(m,{c-axis*(h/2),c+axis*(h/2)},r,t,seg,true);}
inline void wheel(Mk& m,P3 c,double r,const string& t="red"){Pts p;for(int i=0;i<=12;i++)p.push_back(c+dir(i*30)*r);tube(m,p,.14,t,4);for(int i=0;i<3;i++)m.beam(c-dir(i*60)*r,c+dir(i*60)*r,.16,t);m.cyl(c-P3{0,.5,0},.18,1.1,"steel",6);}
// 사다리. 벽 좌표계(+z가 바깥)에서 at(y)가 벽면 z를 준다
inline void ladder(Mk& m,double x,double y0,double y1,const std::function<double(double)>& at,double cage=1e9,const string& t="steel"){
    int n=std::max(1,(int)std::ceil((y1-y0)/8));for(int i=0;i<n;i++){double a=y0+(y1-y0)*i/n,b=y0+(y1-y0)*(i+1)/n;for(int s:{-1,1})m.beam({x+s*.75,a,at(a)+.22},{x+s*.75,b,at(b)+.22},.13,t);}
    for(double y=y0+.8;y<y1;y+=1.6)m.beam({x-.75,y,at(y)+.22},{x+.75,y,at(y)+.22},.1,t);
    for(double y=cage;y<y1;y+=5){double z=at(y)+.2;P3 q[5]={{-.75,0,0},{-1,0,1.1},{0,0,1.8},{1,0,1.1},{.75,0,0}};for(int i=0;i<4;i++)m.beam(P3{x,y,z}+q[i],P3{x,y,z}+q[i+1],.1,t);if(y+5<y1){double zz=at(y+5)+.2;for(int i=1;i<4;i++)m.beam(P3{x,y,z}+q[i],P3{x,y+5,zz}+q[i],.08,t);}}
}
// 난간(기둥과 가로대)
inline void rail(Mk& m,const Pts& p,double h=2.6,const string& t="caution",double th=.14){for(size_t i=0;i<p.size();i++){m.beam(p[i],p[i]+P3{0,h,0},th,t);if(i+1<p.size())for(double k:{.5,1.})m.beam(p[i]+P3{0,h*k,0},p[i+1]+P3{0,h*k,0},th,t);}}
// 문 번호 N, E, S, W. 가운데가 (x, y), 바깥 +z
inline void glyph(Mk& m,char ch,double x,double y,double h,const string& t,double z){
    double w=h*.72,k=h*.19,l=x-w/2,r=x+w/2,b=y-h/2,u=y+h/2;auto P=[&](double x0,double y0,double x1,double y1,double x2,double y2,double x3,double y3){m.poly({{x0,y0,z},{x1,y1,z},{x2,y2,z},{x3,y3,z}},t,{0,0,1});};
    if(ch=='N'){m.rect(l,b,k,h,t,z);m.rect(r-k,b,k,h,t,z);P(l+k,u,l+k,u-k*1.7,r-k,b,r-k,b+k*1.7);}
    if(ch=='E'){m.rect(l,b,k,h,t,z);for(double q:{b,y-k/2,u-k})m.rect(l+k,q,w-k-(q>b&&q<u-k?k*.7:0),k,t,z);}
    if(ch=='S'){for(double q:{b,y-k/2,u-k})m.rect(l,q,w,k,t,z);m.rect(l,y+k/2,k,h/2-k*1.5,t,z);m.rect(r-k,b+k,k,h/2-k*1.5,t,z);}
    if(ch=='W'){double q=w/4;P(l,u,l+k,u,l+q+k*.8,b,l+q-k*.2,b);P(r-k,u,r,u,r-q+k*.2,b,r-q-k*.8,b);P(x-k/2,u-k,x+k/2,u-k,l+q+k*.8,b,l+q-k*.2,b);P(x-k/2,u-k,x+k/2,u-k,r-q+k*.2,b,r-q-k*.8,b);}
}
// 고압 위험 표지: 노란 판, 검은 삼각 테, 번개
inline void volt(Mk& m,double x,double y,double s,double z){
    m.box({x,y,z+.05},{s,s,.1},"caution",{.skip="-z"});double e=s*.40,q=z+.12;auto T=[&](double k,const string& t,double zz){m.poly({{x-e*k,y-e*.8*k-.02*s,zz},{x+e*k,y-e*.8*k-.02*s,zz},{x,y+e*k,zz}},t,{0,0,1});};T(1,"black",q);T(.74,"caution",q+.02);
    m.poly({{x+.05*s,y+.17*s,q+.04},{x-.08*s,y-.05*s,q+.04},{x+.0*s,y-.05*s,q+.04}},"black",{0,0,1});m.poly({{x+.0*s,y-.01*s,q+.04},{x+.08*s,y-.01*s,q+.04},{x-.05*s,y-.24*s,q+.04}},"black",{0,0,1});
}
// 네 다리 격자 기둥. w0에서 w1로 좁아진다
inline void lattice(Mk& m,P3 p,P3 q,double w0,double w1,int bays,double t,const string& nm,double brace=-1,int from=0,bool pow=false){
    if(brace<0)brace=t*.55;auto at=[&](int i,double k){int sx=(i==0||i==3)?-1:1,sz=i<2?-1:1;double w=pow?w0+(w1-w0)*std::pow(k,.75):w0+(w1-w0)*k;return mix(p,q,k)+P3{sx*w/2,0,sz*w/2};};
    for(int i=0;i<4;i++)for(int b=0;b<(pow?bays:1);b++)m.beam(at(i,pow?double(b)/bays:0),at(i,pow?double(b+1)/bays:1),t,nm);
    for(int b=from;b<bays;b++){double a=double(b)/bays,c=double(b+1)/bays;for(int i=0;i<4;i++){int j=(i+1)%4;m.beam(at(i,a),at(j,c),brace,nm);m.beam(at(j,a),at(i,c),brace,nm);m.beam(at(i,a),at(j,a),brace,nm);if(b==bays-1)m.beam(at(i,c),at(j,c),brace,nm);}}
}
// 애자: 흰 갓을 겹친 기둥
inline void insulator(Mk& m,P3 p,double h,double r=.5,int n=6){m.cyl(p+P3{0,h/2,0},r*.5,h,"offwhite",8,{.caps="+"});for(int i=0;i<n;i++)m.cyl(p+P3{0,h*(i+.6)/n,0},r,h*.07,"white",8,{.r2=r*.62});m.cyl(p+P3{0,h+.15,0},r*.42,.5,"brass",6);}

// ------------------------------------------------------------ 냉각탑
constexpr double HC=92,HS=90; // 보이는 높이. 충돌은 각각 44와 50까지
inline double rc(double y){return 33.6*std::sqrt(1+std::pow((y-70)/76.5,2));}
inline double rs(double y){return 19*std::sqrt(1+std::pow((y-66)/73.,2));}
inline std::function<double(double)> tall(double H){return[H](double y){return .003+.994*(1-y/H);};}
inline Prof curve(double(*r)(double),double y0,double y1,int n,double off){Prof p;for(int i=0;i<=n;i++){double y=y0+(y1-y0)*i/n;p.push_back({r(y)+off,y});}return p;}
// 꼭대기: 점검 통로, 난간, 적백 띠, 항공 장애등
inline void rim(Mk& a,Mk& c,Mk& red,double(*r)(double),double H,int seg,int posts){
    double q=r(H);revolve(c,{{q+.05,H-1.6},{q+2.1,H-.2},{q+2.1,H+.6},{q-1.1,H+.6},{q-1.1,H-.4}},seg);
    for(int k=0;k<3;k++){double y0=H-14.4+k*4.2;revolve(a,curve(r,y0,y0+4.2,2,.09),seg,k==1?"offwhite":"redD");}
    Pts p;for(int i=0;i<=posts;i++)p.push_back(dir(360.*i/posts)*(q+1.8)+P3{0,H+.6,0});rail(a,p,2.8,"frameL",.18);
    for(int i=0;i<6;i++){P3 d=dir(60*i+15)*(q+1.8);a.beam(d+P3{0,H+.6,0},d+P3{0,H+4.4,0},.3,"frame");red.cyl(d+P3{0,H+4.9,0},.55,1.1,"red",8);}
}
struct Gate4{char ch;double yaw;const char* col;};
inline const Gate4 GATES[4]={{'E',90,"craneD"},{'S',0,"green"},{'W',-90,"redD"},{'N',180,"blue"}};
inline Ms centre(){
    Mk s("PLT_TowerC","PLT_Shell_T",40),c=C("PLT_TowerC_Wall"),w=W("PLT_TowerC_Louver"),a=A("PLT_TowerC_Steel"),red=A("PLT_TowerC_Red_Neon"),lit=A("PLT_TowerC_Lamp_Neon"),g("PLT_TowerC_Gauge_Neon","PLT_Glow_T",1);
    revolve(s,curve(rc,24.4,HC,17,0),84,"",0,360,6,tall(HC));auto in=curve(rc,24.4,HC,13,-.9);std::reverse(in.begin(),in.end());revolve(s,in,84,"",0,360,6,tall(HC));
    rim(a,c,red,rc,HC,84,42);
    // 테두리 보: 문 위에서 벽을 묶는다. 안쪽 윗면은 점검 턱
    revolve(c,{{36.1,21.7},{39.8,21.7},{39.8,24.3},{39.1,24.9},{36.1,24.7},{36.1,21.7}},84);
    for(int q=0;q<4;q++){double a0=16.4+90*q,arc=57.2;
        revolve(c,{{39.78,0},{39.78,1.4},{38.6,1.8}},14,"",a0,arc);revolve(w,{{38.75,1.6},{38.75,8.3},{38.75,15},{38.75,21.7}},10,"louver",a0,arc);revolve(c,{{36.5,21.8},{36.5,0}},14,"",a0,arc);
        for(int i=0;i<6;i++){double x0=a0+.6+56*i/6.,x1=a0+.6+56*(i+1)/6.;P3 p0=dir(x0)*39.22,p1=dir(x1)*39.22;P3 up{0,21.8,0},lo{0,1.2,0};c.beam(p0+lo,p1+up,1.3,"",.96);c.beam(p1+lo,p0+up,1.3,"",.96);}
        for(int i=0;i<=6;i++){double x=a0+.8+55.6*i/6.;AT(c,dir(x)*36.36,90-x)c.box({0,10.9,0},{1.1,21.8,.4},"",{.skip="-y,+y,+z"});}
        // 벽등과 계기함
        for(double x:{a0+14.,a0+43.}){AT(a,dir(x)*36.2,270-x){a.box({0,17,.1},{2.6,1.2,.5},"frame",{.08});a.beam({0,17.6,.1},{0,21.7,.1},.16,"steel");}AT(lit,dir(x)*36.2,270-x)lit.box({0,16.9,.4},{2.1,.7,.2},"lamp");}
        AT(w,dir(a0+4)*36.2,270-(a0+4)){w.box({0,6,.05},{3,4.2,.4},"sideD",{.faces={{"+z","ebox"}}});}
        AT(a,dir(a0+53.5)*36.2,270-(a0+53.5)){a.box({0,7,.05},{3.4,2.6,.4},"sideD",{.06});for(int i:{-1,1})a.beam({i*1.,8.3,.05},{i*1.,21.7,.05},.2,"steel");}
        AT(g,dir(a0+53.5)*36.2,270-(a0+53.5)){g.rect(-1.3,7.1,1.1,.8,"",.3);g.rect(.2,7.1,1.1,.8,"",.3);g.rect(-1.3,6.2,2.6,.35,"",.3);}
    }
    for(auto& d:GATES){FRAME(a,0,0,d.yaw,38){
        for(int k:{-1,1}){a.box({k*11.15,10.9,-1.62},{1.5,21.8,4.04},"side",{.12,"-y"});a.box({k*11.15,3.3,-1.62},{1.62,6.6,4.16},"hazard",{.skip="-y"});a.box({k*11.15,15.5,-1.62},{1.62,2.4,4.16},d.col);
            for(double y:{8.4,11.6})a.box({k*11.15,y,-1.62},{1.7,.5,4.24},"sideD");a.beam({k*10.4,18.6,.3},{k*7.2,21.8,.3},.6,"sideD");a.beam({k*10.4,18.6,-3.5},{k*7.2,21.8,-3.5},.6,"sideD");}
        a.box({0,23.1,1.35},{25,3.3,1.5},"side",{.15,"-z"});a.box({0,23.1,-3.5},{25,3.3,1.1},"side",{.15,"+z"});a.box({0,21.85,-1.1},{20.8,.3,5.2},"frame",{.skip="+y"});a.box({0,22.1,2.12},{25,.5,.1},"stripe",{.skip="-z"});
        for(int i=-5;i<=5;i++)a.box({i*2.2,24.2,2.14},{.35,.35,.16},"frame",{.skip="-z"});
        a.box({0,27.7,1.7},{6.4,5.2,.5},d.col,{.1});glyph(a,d.ch,0,27.7,3.9,"white",1.98);for(int k:{-1,1})a.beam({k*2.6,24.6,1.6},{k*2.6,26,1.6},.3,"frame");
        a.box({0,28,-2.2},{6.4,5.2,.5},d.col,{.1});AT(a,{0,28,-2.48},180)glyph(a,d.ch,0,0,3.9,"white",0);
        a.floor(-10.2,-3.6,10.2,.5,.05,"tread");}
        FRAME(lit,0,0,d.yaw,38)for(int k:{-1,1}){lit.box({k*8.,21.6,-1.1},{2.4,.2,1},"lamp",{.skip="+y"});}
    }
    FRAME(a,0,0,90-62,0){ladder(a,0,12,HC+.6,[](double y){return y<24?39.75:rc(y);},16);}
    for(auto& d:GATES)craft::coolingFit(a,d.yaw);return{s,c,w,a,red,lit,g};
}
// 탑 안: 분사 배관 고리와 살, 받침 보, 공급관 네 줄
inline Ms spray(){
    Mk p("PLT_Spray","PLT_Pipe_T",8),a=A("PLT_Spray_Steel");const double Y=31.5;
    auto ring=[&](double r,double y,double t,int n,int seg){Pts q;for(int i=0;i<=n;i++)q.push_back(dir(360.*i/n)*r+P3{0,y,0});tube(p,q,t,"",seg);};ring(32.6,Y,1.15,48,8);ring(15,Y,.6,32,6);
    for(int i=0;i<16;i++){double x=360.*i/16;P3 d=dir(x);tube(p,{d*31.8+P3{0,Y,0},d*15+P3{0,Y,0}},.38,"",6);for(double r:{29.,25.6,22.2,18.8}){a.cyl(d*r+P3{0,Y-.75,0},.14,.8,"steel",5,{.caps=""});a.cyl(d*r+P3{0,Y-1.35,0},.42,.5,"brass",6,{.r2=.16,.caps="-"});}
        a.beam(d*36.9+P3{0,Y+1.7,0},d*31+P3{0,Y+1.7,0},.45,"frameL",.6);a.beam(d*31.2+P3{0,Y+1.7,0},d*36.6+P3{0,Y-3.4,0},.3,"frameL");collar(a,d*32.6+P3{0,Y,0},{-d.z,0,d.x},1.42,.5,"frame",10);}
    for(int x:{-1,1})for(int z:{-1,1}){double an=std::atan2(24.*z,30.*x)*180/PI;P3 d=dir(an);tube(p,bend({d*40+P3{0,26,0},d*34.4+P3{0,26,0},d*34.4+P3{0,Y,0},d*32.6+P3{0,Y,0}},1.6,3),1.1,"",8);collar(a,d*36.4+P3{0,26,0},d,1.75,.5,"frame");collar(a,d*39.4+P3{0,26,0},d,1.9,.7,"frame");}
    return{p,a};
}
// 바닥 물받이. 지름 30, 바닥과 같은 높이로 둔다
inline Ms basin(){
    Mk w("PLT_Basin","PLT_Water_T",16),c=C("PLT_Basin_Rim"),a=A("PLT_Basin_Drain");
    Pts q;for(int i=0;i<48;i++)q.push_back(dir(-7.5*i)*14.4+P3{0,.05,0});w.poly(q,"",{0,1,0});revolve(c,{{15.6,.0},{15.5,.12},{14.3,.12},{14.2,.05}},48);
    for(int i=0;i<4;i++)AT(a,{},45+90*i){a.floor(-.8,15.4,.8,35.8,.07,"grating");}
    revolve(a,{{36.4,.06},{35.2,.06}},48,"concD");for(int i=0;i<12;i++){double x=30*i+15;a.beam(dir(x)*4+P3{0,.09,0},dir(x)*14+P3{0,.09,0},.16,"concD",.06);}
    return{w,c,a};
}
// 충전재 덩어리 10 x 8 x 10: 골판 묶음 세 겹과 강철 틀
inline Ms fillBlock(){
    Mk f("PLT_Fill","PLT_Fill_T",4),a=A("PLT_Fill_Frame");a.box({0,.25,0},{10,.5,10},"frame",{.skip="-y"});
    for(int i=0;i<3;i++){double y=.5+i*2.45;f.box({0,y+1.1,0},{9.6,2.2,9.6},"");a.box({0,y+2.32,0},{9.9,.25,9.9},"sideD");}
    for(int x:{-1,1})for(int z:{-1,1})a.box({x*4.75,4,z*4.75},{.5,8,.5},"side",{.skip="-y"});for(int s:{-1,1}){a.box({s*4.72,8,0},{.56,.4,10},"caution");a.box({0,8,s*4.72},{8.9,.4,.56},"caution");for(int k:{0,1})AT(a,{0,0,0},s*90+k*90+90){a.beam({-4.6,.6,4.95},{4.6,7.6,4.95},.22,"sideD");}}
    a.floor(-4.5,-4.5,4.5,4.5,8.02,"grating");return{f,a};
}
// 옆 탑: 아래는 비스듬한 X 기둥과 공기 흡입 루버, 위는 쌍곡면
inline Ms sideTower(){
    Mk s("PLT_TowerS","PLT_Shell_T",36),c=C("PLT_TowerS_Wall"),w=W("PLT_TowerS_Louver"),a=A("PLT_TowerS_Steel"),red=A("PLT_TowerS_Red_Neon");
    revolve(s,curve(rs,15.6,HS,17,0),64,"",0,360,4,tall(HS));auto in=curve(rs,HS-24,HS,4,-.8);std::reverse(in.begin(),in.end());revolve(s,in,48,"",0,360,4,tall(HS));rim(a,c,red,rs,HS,64,32);
    revolve(c,{{23.25,0},{23.25,1.2},{22.2,1.5}},64);revolve(w,{{22.3,1.2},{22.3,7.6},{22.3,14}},36,"louver");revolve(c,{{22,14},{23.28,14},{23.28,16},{22.6,16.5}},64);
    for(int i=0;i<18;i++){P3 p0=dir(20*i)*22.85,p1=dir(20*i+20)*22.85,up{0,14.1,0},lo{0,1,0};c.beam(p0+lo,p1+up,1.15,"",.8);c.beam(p1+lo,p0+up,1.15,"",.8);}
    FRAME(a,0,0,90-40,0){ladder(a,0,16.4,HS+.6,[](double y){return rs(y);},20);a.box({0,16.4,24},{4.4,.3,3},"grating");rail(a,{{-2,16.5,25.3},{2,16.5,25.3}},2.4);}
    // 옆구리로 빠지는 큰 배관
    FRAME(a,0,0,90-70,0){collar(a,{0,20,22.6},{0,0,1},2.4,.6,"frame");}
    return{s,c,w,a,red};
}

// ------------------------------------------------------------ 배관 다리와 경사로
// 원점은 다리 가운데의 땅. 상판 윗면 y 24, 길이 160, 폭 20
inline Ms bridge(){
    Mk a=A("PLT_Bridge"),p("PLT_Bridge_Pipe","PLT_Rust_T",8),q("PLT_Bridge_Pipe2","PLT_Pipe_T",8),w=W("PLT_Bridge_Plate"),c=C("PLT_Bridge_Foot");
    a.floor(-80,-8,80,8,24,"tread");for(int s:{-1,1}){a.floor(-80,s>0?8:-10,80,s>0?10:-8,24,"grating");a.box({0,23,s*9.8},{160,2,.4},"side",{.skip="+y"});a.box({0,23.9,s*9.95},{160,.35,.5},"sideD");a.box({0,22,s*9.6},{160,.3,1.1},"sideD");}
    for(int s:{-1,1})a.box({s*79.9,23,0},{.2,1.9,19.2},"stripe");a.floor(-80,-9.6,80,9.6,22.3,"sideD");w.poly({{-80,22.1,-9.6},{80,22.1,-9.6},{80,22.1,9.6},{-80,22.1,9.6}},"plate",{0,-1,0});
    for(int i=-9;i<=9;i++)a.box({i*8.,21.3,0},{.6,1.7,19},"sideD",{.skip="+y"});
    // 아래로 늘어진 워런 트러스와 배관 받침
    for(int s:{-1,1}){a.beam({-80,16.6,s*9.2},{80,16.6,s*9.2},.8,"side");for(int i=-10;i<10;i++){double x=i*8;a.beam({x,16.6,s*9.2},{x+4,21.9,s*9.2},.5,"side");a.beam({x+4,21.9,s*9.2},{x+8,16.6,s*9.2},.5,"side");a.box({x,16.6,s*9.2},{1.5,1.3,.95},"sideD");}}
    for(int i=-5;i<=5;i++){double x=i*15.2;a.beam({x,17.8,-9.2},{x,17.8,9.2},.5,"sideD");a.beam({x,14.4,-2},{x,14.4,2},.4,"sideD");for(int s:{-1,1})a.beam({x,17.8,s*2.},{x,14.4,s*2.},.3,"sideD");}
    for(int s:{-1,1}){tube(p,{{-83.5,20,s*5.},{83.5,20,s*5.}},1.7,"",14);for(double x:{-79.,-60.,-37.,-13.,13.,37.,60.,79.})collar(a,{x,20,s*5.},{1,0,0},2.1,.55,"oxideD",14);}
    tube(q,{{-83.5,16,0},{83.5,16,0}},1.1,"",12);for(double x:{-70.,-44.,-20.,20.,44.,70.})collar(a,{x,16,0},{1,0,0},1.5,.5,"frame");
    // 기둥 여덟 개. 무릎 버팀은 머리 위에만 둔다
    for(double x:{-52.,-4.,4.,52.})for(int s:{-1,1}){double z=s*8.;a.box({x,11,z},{1.1,22,1.9},"side",{.skip="-y,+y"});for(int k:{-1,1})a.box({x+k*.8,11,z},{.4,22,2.1},"side",{.skip="-y,+y"});c.box({x,.5,z},{2.6,1,2.6},"",{.1,"-y"});a.box({x,1.15,z},{2.4,.3,2.4},"sideD");for(double y:{6.,11.,16.})a.box({x,y,z},{2.05,.4,2.15},"sideD");
        a.box({x,2.9,z},{2.1,3,2.2},"hazard",{.skip="-y,+y"});for(int k:{-1,1})a.beam({x,16,z},{x+k*5,21.6,z},.6,"side");}
    // 난간: 총알을 막는 강판 난간
    auto guard=[&](double x0,double x1,double z){double L=x1-x0;int n=std::max(2,(int)std::ceil(L/5));w.box({(x0+x1)/2,25.35,z},{L,1.9,.3},"plate",{.top="sideD"});a.box({(x0+x1)/2,26.8,z},{L,.35,.6},"caution",{.08});a.box({(x0+x1)/2,24.2,z},{L,.4,.5},"sideD");for(int i=0;i<=n;i++)a.box({x0+.2+(L-.4)*i/n,25.4,z},{.4,2.8,.75},"side");};
    guard(-80,-73,10.4);guard(-55,55,10.4);guard(73,80,10.4);guard(-80,-24,-10.4);guard(-8,8,-10.4);guard(24,80,-10.4);
    for(int s:{-1,1}){ // 밸브 뭉치와 분기함
        double x=s*28;a.box({x,24.5,-5},{6,1,6},"side",{.1});tube(p,{{x-3,26.6,-5},{x+3,26.6,-5}},1.7,"",12,true);a.box({x,26.4,-5},{3.6,3.8,4.6},"oxide",{.25});a.cyl({x,28.4,-5},1.7,.5,"oxideD",12);for(int k:{-1,1}){collar(a,{x+k*2.6,26.6,-5},{1,0,0},2.2,.5,"steel",12);a.box({x+k*2.7,25.4,-5},{.5,2,5.6},"sideD");}a.cyl({x,29.4,-5},.35,2,"steel",8);wheel(a,{x,30.6,-5},1.6);
        double y=s*44;w.box({y,25.5,-6},{4,3,6},"sideD",{.top="steel",.faces={{"+z","ebox"}}});a.box({y,27.05,-6},{4.2,.2,6.2},"side");for(int k:{-1,1})tube(a,bend({{y+k*1.,24,-3.2},{y+k*1.,25,-3.2},{y+k*1.,25.6,-3}},.4,2),.18,"steel",5);}
    // 배관 문틀: 다리 위 표식
    for(double x:{-79.2,79.2}){for(int s:{-1,1})a.box({x,29.4,s*9.4},{1,10.8,1},"side");a.box({x,34.6,0},{1.1,1.2,19.8},"side");a.box({x,33.6,0},{.6,.8,17.8},"stripe");}
    return{a,p,q,w,c};
}
// 경사로. +Z 쪽이 높다. 윗면은 충돌 쐐기와 같다
inline Ms ramp(const string& n,double w,double h,double l){
    Mk c=C(n),f(n+"_Top","PLT_Floor_T",32),a=A(n+"_Steel"),d=W(n+"_Door");double k=h/l;f.poly({{-w/2,0,-l/2},{-w/2,h,l/2},{w/2,h,l/2},{w/2,0,-l/2}},"",unit(P3{0,1,-k}));
    c.poly({{-w/2,0,l/2},{w/2,0,l/2},{w/2,h,l/2},{-w/2,h,l/2}},"",{0,0,1});
    for(int s:{-1,1}){c.poly({{s*w/2.,0,-l/2},{s*w/2.,0,l/2},{s*w/2.,h,l/2}},"",{(double)s,0,0});
        a.beam({s*(w/2-.35),.12,-l/2},{s*(w/2-.35),h+.12,l/2},.7,"caution",.4);
        for(double z=-l/2+8;z<l/2;z+=8){double t=(z+l/2)*k;a.box({s*(w/2+.1),t/2,z},{.36,t,.8},"side",{.skip="-y"});}a.beam({s*(w/2+.12),.1,-l/2+.3},{s*(w/2+.12),h-.5,l/2},.36,"side",.8);
        FRAME(d,0,0,s*90,w/2){d.rect(-s*(l/2-7)-2,0,4,6.4,"door",.06);d.rect(-s*(l/2-14)-2,1.4,4,4.6,"louver",.06);}FRAME(a,0,0,s*90,w/2){a.box({-s*(l/2-7),6.6,.12},{5,.5,.3},"side");for(int g:{-1,1})a.box({-s*(l/2-7)+g*2.25,3.2,.12},{.5,6.4,.3},"side");}}
    // 미끄럼 막이 홈
    for(double z=-l/2+3;z<l/2-1;z+=4){double y=(z+l/2)*k+.03,z1=z+.5,y1=(z1+l/2)*k+.03;a.poly({{-w/2+1.6,y,z},{-w/2+1.6,y1,z1},{w/2-1.6,y1,z1},{w/2-1.6,y,z}},"concD",unit(P3{0,1,-k}));}
    return{c,f,a,d};
}

// ------------------------------------------------------------ 변전소
inline void bushings(Mk& a,double y,double z,double h=3.6){for(int i=-1;i<=1;i++){a.cyl({i*3.,y+.25,z},.75,.5,"steel",10,{.caps="+"});insulator(a,{i*3.,y+.4,z},h);}}
inline Ms transformer(int kind){
    Mk a=A(num("PLT_Trafo",kind)),w=W(num("PLT_Trafo",kind)+"_Fin"),c=C(num("PLT_Trafo",kind)+"_Base");c.box({0,.4,0},{10.4,.8,8.4},"",{.08,"-y"});
    if(kind==0){ // 양옆에 방열판이 붙은 큰 통
        a.box({0,4.3,0},{6.2,7,6.6},"sage",{.3,"-y"});for(double y:{2.4,5.6})a.box({0,y,0},{6.4,.35,6.8},"sageD");a.box({0,8,0},{6.8,.5,7.2},"sageD",{.1});
        for(int s:{-1,1}){for(int i=0;i<8;i++)a.box({s*4.2,4.3,-3.15+i*.9},{1.9,6.2,.3},"sageL",{.skip="-y"});for(double y:{1.6,7.})tube(a,{{s*4.2,y,-3.4},{s*4.2,y,3.4}},.32,"sageD",6,true);}
        tube(a,{{-3.4,8.35,2.7},{3.4,8.35,2.7}},.85,"sage",10,true);bushings(a,8.2,-1,3.6);FRAME(w,0,0,0,3.3){w.rect(-1.6,2.6,3.2,4,"ebox",.08);}FRAME(a,0,0,180,3.3){volt(a,0,5,2.4,.04);}
    }else{ // 앞뒤에 냉각 송풍기가 붙은 낮은 통
        a.box({0,3.9,0},{9.4,6.2,5},"sageD",{.35,"-y"});a.box({0,7.2,0},{8,.9,4.4},"sage",{.2});for(int i=-4;i<=4;i++)a.box({i*1.1,3.9,0},{.25,5.6,5.4},"sage");
        for(int s:{-1,1}){FRAME(a,0,0,s>0?0:180,2.7){a.box({0,3.6,.6},{8.6,5,1.1},"sideD",{.1,"-z"});for(int i:{-1,1}){a.cyl({i*2.1,3.6,1.2},1.75,.25,"frame",14,{.axis='z',.caps="+"});for(int k=0;k<4;k++)a.beam({i*2.1-1.5*std::cos(rad(45*k)),3.6-1.5*std::sin(rad(45*k)),1.36},{i*2.1+1.5*std::cos(rad(45*k)),3.6+1.5*std::sin(rad(45*k)),1.36},.22,"steel",.1);a.cyl({i*2.1,3.6,1.4},.4,.3,"caution",8,{.axis='z',.caps="+"});}}}
        a.cyl({3.4,8.3,0},.8,1.6,"sage",10);bushings(a,7.6,-.6,4.2);tube(a,bend({{3.4,8.6,0},{3.4,8.9,1.6},{0,8.9,1.6},{0,7.6,1.6}},.6,2),.22,"steel",6);FRAME(a,0,0,90,4.7){volt(a,0,5,2,.02);}FRAME(w,0,0,-90,4.7){w.rect(-1.5,1.6,3,4.4,"ebox",.06);}
    }
    craft::trafoFit(a,kind);return{a,w,c};
}
// 타서 주저앉은 변압기. 높이 6 안쪽의 낮은 엄폐
inline Ms trafoWreck(){
    Mk a=A("PLT_TrafoWreck"),c=C("PLT_TrafoWreck_Base"),g=A("PLT_TrafoWreck_Ember_Neon");c.box({0,.4,0},{10.4,.8,8.4},"",{.08,"-y"});
    a.push({0,2.9,0},rotZ(9)*rotX(-5));a.box({0,0,0},{6.4,4.6,6.4},"sootD",{.3});a.box({.3,2.4,0},{6.7,.3,6.8},"soot");for(int i=0;i<7;i++)a.box({-4.1,-.1,-2.8+i*.95},{1.6,4,.28},i%3?"soot":"oxideD");for(double x:{-2.6,2.8})a.cyl({x,3.2,-1},.45,1.6,"offwhite",8);a.pop();
    a.push({4.2,1.2,.6},rotZ(-28));for(int i=0;i<5;i++)a.box({0,.4,-2.4+i*1.1},{1.7,3.4,.28},"soot");a.pop();for(int i=0;i<3;i++)a.beam({-3.+i*2.6,.9,3.6},{-2.+i*3.1,1.4+i*.5,4.1},.3,"oxideD");
    g.box({.6,.95,3.35},{2.6,.18,.5},"molten");g.box({3.3,.9,-1.8},{.5,.16,1.4},"molten");return{a,c,g};
}
// 송전 철탑. 다리를 통로 모서리에 곧게 세워 기체가 밑으로 지나간다. 격자는 y 13 위에만 있다
constexpr double PX=6.1,PZ=7;
inline Ms pylon(){
    Mk a=A("PLT_Pylon"),c=C("PLT_Pylon_Foot");const string t="frameL";auto foot=[](int i){return P3{((i==0||i==3)?-1:1)*PX,0,(i<2?-1:1)*PZ};};auto at=[&](int i,double y){P3 f=foot(i);double sx=f.x>0?1:-1,sz=f.z>0?1:-1,u=y<13?-.5*y/13:-.5,x=std::abs(f.x)+u,z=std::abs(f.z)+u;if(y>13){double k=std::min(1.,(y-13)/7);x+=(1.5-x)*k;z+=(1.5-z)*k;}if(y>20){x-=.05*(y-20);z-=.05*(y-20);}return P3{sx*x,y,sz*z};};
    for(int i=0;i<4;i++){a.beam(at(i,0),at(i,13),.62,t);a.beam(at(i,13),at(i,20),.46,t);a.beam(at(i,20),at(i,30),.36,t);int j=(i+1)%4;for(int e:{0,1})a.beam(at(e?j:i,10.4),mix(at(e?j:i,13),at(e?i:j,13),.3),.26,t);c.box(foot(i)+P3{0,.3,0},{1.3,.6,1.3},"",{.1,"-y"});}
    double ys[]={13,20,22.5,25,27.5,30};for(int b=0;b<5;b++)for(int i=0;i<4;i++){int j=(i+1)%4;a.beam(at(i,ys[b]),at(j,ys[b+1]),.2,t);a.beam(at(j,ys[b]),at(i,ys[b+1]),.2,t);a.beam(at(i,ys[b]),at(j,ys[b]),.24,t);}
    a.cyl({0,31.2,0},.2,2.4,t,6);
    for(double y:{23.6,29.5}){double r=y<25?6:8;for(int s:{-1,1}){for(int z:{-1,1}){a.beam({s*1.1,y+.8,z*1.},{s*r,y,0},.22,t);a.beam({s*1.1,y-.8,z*1.},{s*r,y,0},.22,t);}for(double x:{r-.2,r*.55}){for(int k=0;k<4;k++)a.cyl({s*x,y-.6-k*.45,0},.34,.18,"white",7,{.r2=.2});a.beam({s*x,y,0},{s*x,y-2.3,0},.1,"steel");}}}
    for(int s:{-1,1})FRAME(a,0,0,s>0?0:180,1.5)volt(a,0,18.6,2,.2);return{a,c};
}
// 늘어진 전선
inline Mk wire(const string& n,const vector<std::array<P3,2>>& spans,double sag=.06,double t=.16){Mk a=A(n);for(auto& s:spans){double L=len(s[1]-s[0]);int k=std::max(4,std::min(14,(int)(L/12)));Pts p;for(int i=0;i<=k;i++){double u=double(i)/k;p.push_back(mix(s[0],s[1],u)-P3{0,4*u*(1-u)*L*sag,0});}tube(a,p,t,"black",3);}return a;}
// 울타리: 뾰족한 강철 살. 폭 n칸
inline Ms fence(const string& n,double L){Mk a=A(n);int k=std::max(1,(int)std::round(L/9));for(int i=0;i<=k;i++){double x=-L/2+L*i/k;a.box({x,3.1,0},{.4,6.2,.4},"frame",{.skip="-y"});}for(double y:{1.2,5.})a.beam({-L/2,y,0},{L/2,y,0},.26,"steel");int m=(int)std::round(L/1.1);for(int i=0;i<m;i++){double x=-L/2+L*(i+.5)/m;a.beam({x,.3,.14},{x,6,.14},.2,"steel",.1);}AT(a,{0,0,.2})volt(a,0,3.6,2.2,.05);return{a};}

// ------------------------------------------------------------ 제어실
inline Ms office(){
    Mk a=A("PLT_Office"),w=W("PLT_Office_Wall"),c=C("PLT_Office_Base"),r=C("PLT_Office_Roof");
    for(int k=0;k<4;k++){bool e=k%2;double L=e?14:60,d=e?30:7;FRAME(w,0,0,k*90,d){w.rect(-L/2,1.2,L,2.9,"panel");w.rect(-L/2,6.9,L,7.1,"panel",0,512,6.9);if(e)w.rect(-L/2,4.1,L,2.8,"sashA",-.25,512,1);else for(int s:{-1,1})w.rect(s>0?5.2:-30,4.1,24.8,2.8,"sashA",-.25,512,1);}
        FRAME(c,0,0,k*90,d){if(e)c.box({0,.65,.1},{L+.4,1.3,.3},"",{.skip="-z,-y"});else for(int s:{-1,1})c.box({s*17.6,.65,.1},{25.2,1.3,.3},"",{.skip="-z,-y"});c.box({0,14.6,-.4},{e?L-.4:L,1.25,.85},"",{.05,"-y"});}
        FRAME(a,0,0,k*90,d){for(int s:{-1,1}){double L2=e?L:24.8,x=e?0:s*17.6;if(e&&s>0)continue;a.box({x,6.95,.05},{L2,.35,.45},"sideD",{.skip="-z"});a.box({x,4.05,.08},{L2,.3,.5},"sideD",{.skip="-z"});int n=e?3:6;for(int i=0;i<=n;i++)a.box({x-L2/2+L2*i/n,5.5,.02},{.5,2.8,.4},"sideD",{.skip="-z"});}a.box({0,10.6,.06},{L,.5,.2},"green",{.skip="-z"});}}
    for(int k:{0,180}){FRAME(a,0,0,k,7){ // 출입문: 강철 문틀, 처마, 이름판
        for(int s:{-1,1})a.box({s*4.6,4.4,.02},{1.2,8.8,.6},"side",{.1,"-z,-y"});a.box({0,8.5,.02},{10.4,1.1,.6},"side",{.1,"-z"});a.box({0,9.3,.4},{11.6,.4,1.3},"sideD",{.1});a.rect(-4.6,9.9,9.2,2.3,"sign3",.12);a.box({0,.1,.4},{8.4,.2,1.4},"steel",{.skip="-y"});for(int s:{-1,1})a.box({s*.35,3.8,-.1},{.22,2.2,.35},"steel");}
        FRAME(w,0,0,k,7){w.rect(-4,0,4,8,"fold0",-.15);w.rect(0,0,4,8,"fold0",-.15);w.rect(6.4,1.6,2,2.2,"gauge",.05);}}
    r.floor(-29.2,-6.2,29.2,6.2,14.05,"");w.box({-18.17,15.96,-1.69},{5.41,3.93,6.29},"corrA",{.top="steel"});w.box({-18.16,15.27,1.86},{5.61,2.55,6.13},"sideD",{.top="steel",.faces={{"+z","louver"}}});
    a.cyl({25,17.5,2},2.5,4.4,"oxide",16);for(double y:{15.4,17.5,19.6})a.cyl({25,y,2},2.56,.3,"oxideD",16,{.caps=""});a.cyl({25,20,2},2.5,.6,"oxideD",16,{.r2=.6});for(int s:{-1,1})for(int t:{-1,1})a.beam({25+s*1.6,14,2+t*1.6},{25+s*1.6,15.4,2+t*1.6},.4,"side");
    lattice(a,{9,14,2},{9,33,2},1.8,.7,6,.22,"frameL");a.cyl({9,34.6,2},.1,3.4,"steel",5);for(int i=0;i<2;i++)a.cyl({9,26.+i*4,3.2},1.3,.4,"offwhite",12,{.axis='z'});for(double x:{-6.,0.}){a.box({x,15,2.6},{3,1.9,3},"side",{.15});a.cyl({x,16,2.6},1.1,.2,"frame",12);}
    craft::controlHouseFit(a);return{a,w,c,r};
}
// 켜진 창과 문. 정전되면 끈다
inline Mk officeGlow(){Mk w=W("PLT_OfficeGlow_Neon");for(int k:{0,180})FRAME(w,0,0,k,7)for(int s:{-1,1})for(int i=0;i<6;i++){if((i*7+s+k/90)%3==0)continue;double x=s*17.6-12.4+24.8*i/6+.3;w.rect(x,4.2,3.6,2.5,(i+s)%2?"win4":"win1",-.18);}return w;}
inline Mk doorGlow(){Mk a=A("PLT_DoorGlow_Neon");FRAME(a,0,0,0,7){for(int s:{-1,1})a.box({s*3.85,3.9,.05},{.22,7.6,.2},"lamp",{.skip="-z"});a.box({0,7.75,.05},{7.9,.24,.2},"lamp",{.skip="-z"});a.box({0,9.05,.6},{8,.14,.7},"lamp",{.skip="+y"});}return a;}

// ------------------------------------------------------------ 터빈 건물 50 x 22 x 50. 앞(+Z)에 셔터 두 개
inline Ms hall(int id){
    Mk p(num("PLT_Hall",id),"PLT_Panel_T",16),a=A(num("PLT_Hall",id)+"_Steel"),w=W(num("PLT_Hall",id)+"_Win"),c=C(num("PLT_Hall",id)+"_Base");
    for(int k=0;k<4;k++){bool front=k==0;FRAME(p,0,0,k*90,25)p.rect(-25,3.4,50,18.6,"");FRAME(c,0,0,k*90,25){if(front){for(auto x:{std::array<double,2>{-25,-18},{-7,7},{18,25}})c.box({(x[0]+x[1])/2,1.8,-.1},{x[1]-x[0],3.6,.7},"",{.05,"-z,-y"});}else c.box({0,1.8,-.1},{50.4,3.6,.7},"",{.05,"-z,-y"});}
        FRAME(a,0,0,k*90,25){for(int i=0;i<=5;i++){double x=-25+i*10.;if(front&&(i==1||i==4))x+=i==1?-3.:3.;if(front&&(i==2||i==3))x+=i==2?-2.:2.;a.box({x,11,.08},{1,22,.4},"side",{.skip="-z,-y"});}a.box({0,21.5,.1},{50.6,1,.45},"sideD",{.skip="-z"});a.box({0,14.6,.02},{50,.3,.3},"side",{.skip="-z"});}
        auto win=[&](double x,double y,double ww,double h){FRAME(w,0,0,k*90,25)w.rect(x-ww/2,y,ww,h,"sashA",.03,512+x*2,0);FRAME(a,0,0,k*90,25){for(int s:{-1,1})a.box({x+s*(ww/2+.15),y+h/2,.08},{.4,h+.7,.4},"frame",{.skip="-z"});a.box({x,y-.2,.14},{ww+.9,.4,.5},"concL",{.skip="-z"});a.box({x,y+h+.15,.08},{ww+.7,.35,.4},"frame",{.skip="-z"});}};
        if(front){win(0,5,8,14);for(int s:{-1,1})win(s*12.5,13.4,8,5.6);for(int s:{-1,1})win(s*21.5,5,4,14);}else for(int i=0;i<5;i++){if(k==2&&i==2)continue;win(-20+i*10,5,6,14);}
        if(k%2)FRAME(w,0,0,k*90,25)for(int i:{-1,1})w.rect(i*15-2,19.4,4,1.8,"louver",.06);}
    FRAME(w,0,0,0,25)for(int s:{-1,1})for(int i:{-1,0})for(int j:{0,1})w.rect(s*12.5+i*5,j*5.5,5,5.5,"shutter",.05);
    FRAME(a,0,0,0,25){for(int s:{-1,1}){for(int g:{-1,1})a.box({s*12.5+g*5.3,5.7,.1},{.6,11.4,.4},"hazard",{.skip="-z"});a.box({s*12.5,11.5,.12},{11.2,.7,.4},"caution",{.skip="-z"});}a.rect(-6,19.4,12,2,"sign4",.36);a.rect(18.2,1.,3,3.4,num("num",id-1),.4);}
    // 지붕: 홈통, 용마루 환기탑 두 줄(끝에 충돌체를 둔다)
    w.box({0,22.5,0},{51,1,51},"sideD",{.top="roofing"});a.box({0,23.1,25.2},{51,.4,.5},"side");a.box({0,23.1,-25.2},{51,.4,.5},"side");for(int s:{-1,1})a.box({s*25.2,23.1,0},{.5,.4,50},"side");
    for(double z:{10.,-14.}){AT(p,{0,23,z}){p.box({0,1.5,0},{40,3,5.4},"",{.skip="-y,+y"});}AT(a,{0,23,z}){a.prism({{-3.4,3.},{3.4,3.},{0,4.6}},40.8,"side");for(int s:{-1,1})a.box({0,2.7,s*2.75},{40,.4,.2},"sideD");}AT(w,{0,23,z})for(int s:{0,180})FRAME(w,0,0,s,2.7)for(int i=0;i<10;i++)w.rect(-20+i*4,.5,3.8,2,"louver",.04);}
    for(double x:{-18.,18.}){a.cyl({x,25,-21.5},1.4,4,"steel",12,{.caps=""});a.cyl({x,27.4,-21.5},2.1,1.2,"steel",12,{.r2=.4});}
    // 뒤쪽 배기관
    Mk q(num("PLT_Hall",id)+"_Duct","PLT_Pipe_T",8);tube(q,bend({{8,9,-24.6},{8,9,-27.6},{8,38,-27.6}},2,4),1.9,"",14,true);for(double y:{14.,22.,30.})a.cyl({8,y,-27.6},2.2,.6,"frame",14);a.cyl({8,38.6,-27.6},2.5,.5,"frame",14);for(double y:{14.,22.})a.beam({8,y,-25},{8,y,-27},1,"frame");c.box({8,1.2,-27.6},{4.4,2.4,4.4},"",{.15,"-y"});tube(q,{{8,2.4,-27.6},{8,9,-27.6}},1.9,"",14);
    craft::turbineHallFit(a);return{p,a,w,c,q};
}
inline Mk hallGlow(){Mk w=W("PLT_HallGlow_Neon");FRAME(w,0,0,0,25){for(int j=0;j<2;j++)for(int i:{-1,0})w.rect(i*4,5+j*7,4,7,j?"win4":"win1",.08);for(int s:{-1,1})for(int i:{-1,0})w.rect(s*12.5+i*4,13.4,4,5.6,i?"win1":"win3",.08);}return w;}

// ------------------------------------------------------------ 펌프, 탱크, 굴뚝, 방폭벽, 컨테이너
inline Ms pumpA(){ // 10 x 8 x 12, 위로 토출관
    Mk a=A("PLT_PumpA"),p("PLT_PumpA_Pipe","PLT_Pipe_T",8),c=C("PLT_PumpA_Base"),w=W("PLT_PumpA_Box");c.box({0,.5,0},{10.2,1,12.2},"",{.1,"-y"});
    a.cyl({0,4.2,-2.8},3.4,4.6,"blue",20,{.axis='z'});a.cyl({0,4.2,-5.4},2.6,.8,"blueD",16,{.axis='z'});a.cyl({0,4.2,-.3},2.9,.5,"blueD",16,{.axis='z'});a.cyl({0,4.4,3.2},2.7,4.6,"side",18,{.axis='z'});for(int i=0;i<14;i++){double x=i*360./14;P3 d{std::cos(rad(x)),std::sin(rad(x)),0};a.beam(P3{0,4.4,1.1}+d*2.8,P3{0,4.4,5.2}+d*2.8,.35,"sideD",.18);}a.cyl({0,4.4,5.7},2.4,.5,"frame",16,{.axis='z'});a.box({0,7.3,3.2},{2.2,1,2.4},"sideD",{.1});
    for(int s:{-1,1}){a.box({s*2.6,1.6,-2.8},{1.6,1.6,4},"blueD",{.1,"-y"});a.box({s*2.3,1.6,3.2},{1.2,1.6,3.6},"sideD",{.1,"-y"});}w.box({-4,3.6,3.4},{1.8,5.2,3},"sideD",{.top="steel",.faces={{"-x","ebox"}}});w.box({4,2.8,.6},{1.8,3.6,3.4},"sideD",{.top="steel",.faces={{"+x","gauge"}}});
    tube(p,bend({{4.9,3.4,-2.8},{3,3.4,-2.8},{2,3.4,-2.8}},.4,2),1.3,"",10,true);collar(a,{4.6,3.4,-2.8},{1,0,0},1.8,.5,"frame");tube(p,{{-4.9,3.4,-2.8},{-2,3.4,-2.8}},1.3,"",10,true);collar(a,{-4.6,3.4,-2.8},{1,0,0},1.8,.5,"frame");a.cyl({0,8,-.0},1.9,.7,"blueD",14);return{a,p,c,w};
}
inline Ms pumpB(){ // 12 x 9 x 10, 덮개 씌운 급수 펌프
    Mk a=A("PLT_PumpB"),w=W("PLT_PumpB_Box"),c=C("PLT_PumpB_Base"),p("PLT_PumpB_Pipe","PLT_Pipe_T",8);c.box({0,.4,0},{12.2,.8,10.2},"",{.1,"-y"});a.box({-1.4,4.3,0},{8.6,7,8.6},"blue",{.35,"-y"});a.box({-1.4,8.1,0},{7.4,.8,7.4},"blueD",{.2});for(double x:{-4.4,-1.4,1.6})a.box({x,4.3,0},{.4,7.1,8.9},"blueD");
    for(int s:{0,180})FRAME(w,0,0,s,4.4)for(int i:{-1,0})w.rect((s?1.4:-1.4)+i*2.8+.2,2.2,2.4,3.6,i?"louver":"grate",.05);
    a.cyl({4.4,3.4,0},2.4,3,"blueD",16,{.axis='x'});tube(p,bend({{4.4,5.6,0},{4.4,8.4,0},{1.6,8.4,0}},1.2,3),1.1,"",10);for(int s:{-1,1}){tube(p,{{4.6,3,s*1.5},{4.6,3,s*4.8}},1.2,"",10,true);collar(a,{4.6,3,s*4.5},{0,0,1},1.7,.5,"frame");}a.cyl({-4,9.6,2.6},.6,2.4,"soot",8);return{a,w,c,p};
}
inline Ms tank(){ // 누운 탱크. 길이 30(z), 지름 6
    Mk r("PLT_Tank","PLT_Rust_T",8),a=A("PLT_Tank_Steel"),c=C("PLT_Tank_Saddle");tube(r,{{0,3.05,-13.4},{0,3.05,13.4}},2.95,"",20);
    for(int s:{-1,1}){Pts q{{0,3.05,s*13.4},{0,3.05,s*14.4},{0,3.05,s*14.95}};double R[]={2.95,2.5,0};for(int j=0;j<2;j++)for(int i=0;i<20;i++){P3 d0{std::cos(rad(18*i)),std::sin(rad(18*i)),0},d1{std::cos(rad(18*i+18)),std::sin(rad(18*i+18)),0},z{0,0,(double)s};double k=j?.9:.35,e=j?1:.9;r.add({q[j]+d0*R[j],q[j]+d1*R[j],q[j+1]+d1*R[j+1],q[j+1]+d0*R[j+1]},{{i*.1,0},{i*.1+.1,0},{i*.1+.1,.15},{i*.1,.15}},{unit(d0+z*k),unit(d1+z*k),unit(d1*(1.4-e)+z),unit(d0*(1.4-e)+z)});}}
    for(double z:{-13.,-6.5,0.,6.5,13.})collar(a,{0,3.05,z},{0,0,1},3.02,.35,"oxideD",20);for(double z:{-9.,9.})c.box({0,1,z},{5.4,2,1.8},"",{.1,"-y"});a.cyl({0,6.1,3},.9,.5,"oxideD",12);a.cyl({0,6.45,3},1.1,.25,"steel",12);a.cyl({0,6.1,-4},.35,1.2,"steel",8);wheel(a,{0,6.7,-4},.7);FRAME(a,0,0,90,3.02)a.rect(-3.5,2.4,3,2,"hazard",.06);return{r,a,c};
}
inline Ms exchanger(){ // 16 x 10 x 10, 압축기실
    Mk w=W("PLT_Comp"),a=A("PLT_Comp_Steel"),c=C("PLT_Comp_Base"),p("PLT_Comp_Pipe","PLT_Rust_T",8);c.box({0,.6,0},{16.3,1.2,10.3},"",{.1,"-y"});w.box({0,5.2,0},{15.6,8.2,9.6},"corrB",{.skip="-y,+y"});a.box({0,9.5,0},{16.3,.8,10.3},"oxideD",{.15});for(int x:{-1,1})for(int z:{-1,1})a.box({x*7.8,5.2,z*4.8},{.6,8.2,.6},"oxideD");
    for(int s:{0,180}){FRAME(w,0,0,s,4.8){w.rect(-6.6,1.3,4,6,"door",.05);w.rect(-1,2.6,3,4.5,"louver",.05);w.rect(2.4,2.6,3,4.5,"louver",.05);}FRAME(a,0,0,s,4.8)a.box({.7+1.,7.4,.15},{7.4,.3,.3},"frame");}
    for(int i:{-1,0,1})a.cyl({i*4.6,10.7,0},1.3,1.6,"steel",12,{.r2=1.1});tube(p,bend({{-5,9.6,2.6},{-5,12.4,2.6},{5,12.4,2.6},{5,9.6,2.6}},1.2,3),.6,"",8);return{w,a,c,p};
}
inline Ms container(int k){ // 10 x 12 x 26. 두 단으로 쌓은 이동 발전기 함. k 0 주황, 1 녹색
    Mk w=W(num("PLT_Cont",k)),a=A(num("PLT_Cont",k)+"_Frame");const char* col=k?"greenD":"orange";for(int j=0;j<2;j++){double y=j*6.05;
        for(int s:{-1,1}){FRAME(w,0,0,s*90,4.85)w.rect(-12.7,y+.3,25.4,5.3,k?"corrC":"corrB",0,512,.3);FRAME(a,0,0,s*90,4.9){for(double yy:{.2,5.7})a.box({0,y+yy,0},{26,.45,.3},col,{.skip="-z"});for(int i:{-1,1})a.box({i*12.7,y+2.95,0},{.6,5.9,.3},col,{.skip="-z"});}}
        FRAME(a,0,0,0,12.85){a.rect(-4.8,y+.2,9.6,5.6,num("contd",k?2:3));}FRAME(a,0,0,180,12.85)a.rect(-4.8,y+.2,9.6,5.6,num("contd",k?2:3));a.box({0,y+5.85,0},{9.9,.3,25.9},col);}
    FRAME(w,0,0,90,4.95){w.rect(-9,7.2,3,3.4,"louver",.02);w.rect(5,1.4,3,3.4,"louver",.02);}FRAME(w,0,0,-90,4.95){w.rect(-9,1.4,3,3.4,"louver",.02);w.rect(5,7.2,3,3.4,"ebox",.02);}return{w,a};
}
inline Ms stack(){ // 벽돌 굴뚝. 높이 80, 지름 8
    Mk w=W("PLT_Stack"),a=A("PLT_Stack_Steel"),r=A("PLT_Stack_Red_Neon"),c=C("PLT_Stack_Base");auto R=[](double y){return 4.05-.9*y/80;};revolve(c,{{4.3,0},{4.3,3.4},{3.9,3.8}},24);
    for(int i=0;i<6;i++){double y0=3+i*77./6,y1=3+(i+1)*77./6;w.cyl({0,(y0+y1)/2,0},R(y0),y1-y0,"brick_",24,{.r2=R(y1),.caps=i==5?"+":""});a.cyl({0,y1-.4,0},R(y1)+.1,.8,"soot",24,{.caps="+-"});}
    a.cyl({0,78,0},R(78)+.12,3,"redD",24,{.caps=""});a.cyl({0,73,0},R(73)+.12,3,"offwhite",24,{.caps=""});for(double y:{44.,68.}){a.cyl({0,y,0},R(y)+2,.35,"frame",20);Pts p;for(int i=0;i<=14;i++)p.push_back(dir(i*360./14)*(R(y)+1.85)+P3{0,y+.2,0});rail(a,p,2.4,"frameL");for(int i=0;i<3;i++)r.cyl(dir(120*i)*(R(y)+1.85)+P3{0,y+3,0},.4,.7,"red",6);}
    FRAME(a,0,0,45,0)ladder(a,0,14,80,[&](double y){return R(y)+.12;},18);return{w,a,r,c};
}
inline Ms blast(int id){ // 방폭벽 4 x 14 x 30(z). 콘크리트에 버팀 뼈대
    Mk c=C(num("PLT_Blast",id)),a=A(num("PLT_Blast",id)+"_Steel");c.push({},90);c.prism({{-2.2,0},{2.2,0},{1.75,14},{-1.75,14}},30,"");c.pop();
    for(int s:{-1,1})FRAME(a,0,0,s*90,1.98){for(double x:{-14.,-7.,0.,7.,14.})a.beam({x,.2,.2},{x,13.8,-.2},.7,"side",.36);for(double y:{4.5,9.5})a.box({0,y,.08-(y-7)*.03},{29.6,.5,.36},"side",{.skip="-z"});a.rect(-5.2,5.4,3.4,3.8,num("num",id+3),.24);}
    a.box({0,14.2,0},{3.8,.5,30.2},"stripe",{.top="caution"});return{c,a};
}
// 경계벽 한 칸. 안쪽 면이 z 0, 두께 6
inline Ms bwall(const string& n,double L){
    Mk c=C(n),a=A(n+"_Top");c.rect(-L/2,0,L,30,"");for(double x:{-L/2+.9,0.})c.box({x,15,.05},{1.8,30,.5},"",{.skip="-z,-y,+y"});c.box({0,1,.02},{L,2,.36},"",{.skip="-z,-y"});c.box({0,30.4,-3},{L,.9,6.6},"",{.08,"-y"});c.rect(-L/2,20.8,L,.6,"",.12);
    int k=(int)std::round(L/10);for(int i=0;i<k;i++){double x=-L/2+L*(i+.5)/k;a.box({x,32.6,-2.4},{.4,3.6,.4},"frame",{.skip="-y"});a.beam({x,34.2,-2.4},{x,35.6,-1.},.24,"frame");}for(int i=0;i<4;i++)a.beam({-L/2,31.8+i*.9,-2.4},{L/2,31.8+i*.9,-2.4},.1,"steel");a.beam({-L/2,35.5,-1},{L/2,35.5,-1},.1,"steel");
    tube(a,{{-L/2,18.4,.7},{L/2,18.4,.7}},.35,"lag",6);for(double x:{-L/4,L/4})a.box({x,18.4,.5},{.5,1.2,1},"frame",{.skip="-z"});return{c,a};
}
// 가로등. 켜진 머리는 따로 둔다
inline Ms lampPost(){Mk a=A("PLT_Lamp"),c=C("PLT_Lamp_Foot");c.cyl({0,.5,0},.9,1,"",10,{.caps="+"});a.cyl({0,9.6,0},.34,17.4,"frame",8,{.r2=.22,.caps=""});a.beam({0,18,0},{0,18.8,4.2},.26,"frame");a.box({0,18.7,4.4},{1.1,.4,2.6},"frame",{.08});a.box({0,3.4,.4},{.7,1.2,.3},"side");return{a,c};}
inline Mk lampGlow(){Mk a=A("PLT_Lamp_Glow_Neon");a.box({0,18.44,4.5},{.8,.12,2},"lamp",{.skip="+y"});return a;}
// 높은 조명탑(34). 투광등 네 개가 +Z를 비춘다
inline Ms mast(){Mk a=A("PLT_Mast"),c=C("PLT_Mast_Foot");c.box({0,1.4,0},{3,2.8,3},"",{.2,"-y"});a.cyl({0,18,0},.62,30.6,"frameL",10,{.r2=.36,.caps=""});a.box({0,33.4,0},{8.4,.5,.6},"frame");a.box({0,32,-.2},{4,.2,2.6},"grating");rail(a,{{-2,32.1,-1.4},{2,32.1,-1.4}},1.8);for(int i=0;i<4;i++){a.push({-3.4+i*2.27,34.3,.4},rotX(32));a.box({0,0,0},{1.9,1.5,.8},"frame",{.12});a.pop();}ladder(a,0,3,32,[](double){return -.95;});a.box({0,4,.7},{1.2,2,.5},"side");return{a,c};}
inline Mk mastGlow(){Mk a=A("PLT_Mast_Glow_Neon");for(int i=0;i<4;i++){a.push({-3.4+i*2.27,34.3,.4},rotX(32));a.rect(-.8,-.6,1.6,1.2,"lamp",.43);a.pop();}return a;}

// 본진: 정비 마당, 뒤벽, 옆벽, 앞 방벽. 원점은 (±202, 0, 0), 앞(+X)이 전장
inline Ms base(){
    Mk f("PLT_Base_Pad","PLT_Floor_T",32),c=C("PLT_Base"),a=A("PLT_Base_Steel"),w=W("PLT_Base_Door"),n=A("PLT_Base_Glow_Neon");f.box({0,.3,0},{64,.6,124},"",{.skip="-y"});for(int s:{-1,1}){a.floor(-32,s>0?60.8:-61.8,32,s>0?61.8:-60.8,.64,"stripe");for(int i=0;i<3;i++){double z=-32+i*32;(void)s;if(s>0){for(int e:{-1,1})a.floor(-22,z+e*9-.25,-2,z+e*9+.25,.65,"caution");a.floor(-2.5,z-9,-2,z+9,.65,"caution");}}}
    c.box({-36,17,0},{6,34,130},"",{.skip="-y,-x"});for(int s:{-1,1}){c.box({-21,11,s*64.},{30,22,6},"",{.1,"-y"});c.box({40,6,s*26.},{8,12,18},"",{.3,"-y"});for(double x:{-34.,-21.,-8.})for(int e:{-1,1})c.box({x+(x<-30?.9:0),11,s*64.+e*3.05},{1.4,22,.35},"");a.box({40,12.1,s*26.},{8.1,.3,18.1},"stripe",{.top="caution"});a.box({-21,22.2,s*64.},{30.2,.4,6.2},"side");
        FRAME(a,40,s*26.,90,4){for(double x:{-7.,0.,7.})a.box({x,6,.05},{.8,11.8,.4},"side",{.skip="-z"});a.rect(-3.,3.4,5,5,"hazard",.02);}}
    FRAME(w,-36,0,90,3){for(int i=-1;i<=1;i++)for(int j:{-1,0})for(int k:{0,1})w.rect(i*32+j*9,.6+k*9,9,9,"dock",.08);for(int i=-7;i<=7;i++)w.rect(i*8-2.5,24.5,5,4.5,"win0",.08);}
    FRAME(a,-36,0,90,3){for(int i=-1;i<=1;i++){for(int e:{-1,1})a.box({i*32+e*9.5,9.6,.15},{1,18.6,.4},"side",{.skip="-z"});a.box({i*32.,19,.15},{20,1,.4},"side",{.skip="-z"});a.rect(i*32-1.5,19.8,3,3.4,num("num",i+7),.2);}a.box({0,33.6,.15},{130,.8,.5},"sideD",{.skip="-z"});}
    // 처마와 기둥
    a.box({-28,20.5,0},{16,.9,96},"side",{.1});for(int i=-5;i<=5;i++)a.beam({-34.5,20,i*9.4},{-20.2,20,i*9.4},.6,"sideD",.8);a.beam({-20.4,19.6,-48},{-20.4,19.6,48},.7,"sideD");for(int s:{-1,1})a.box({-22,10,s*40.},{1.2,20,1.2},"side",{.1,"-y"});for(int i=-2;i<=2;i++){a.box({-26,19.7,i*18.},{1.4,.5,6},"frame");n.box({-26,19.4,i*18.},{.9,.14,5.4},"lamp",{.skip="+y"});}
    return{f,c,a,w,n};
}
// 머리 위 배관(가운데 (105, 26, 60), 길이 90)과 탑으로 가는 공급관. 원점은 (0,0,0), 동남쪽 기준
inline Ms rack(bool riser){
    string n=riser?"PLT_RackS":"PLT_RackN";Mk r(n,"PLT_Rust_T",8),q(n+"_Lag","PLT_Pipe_T",8),a=A(n+"_Steel"),c=C(n+"_Foot");
    tube(r,bend({{150,26,60},{60,26,60},{60,26,48},{31.2,26,25}},3,4),1.5,"",12,true);tube(q,{{150,28.6,61},{66,28.6,61}},.6,"",8,true);for(double x:{148.,126.,112.,98.,84.,70.})collar(a,{x,26,60},{1,0,0},1.9,.5,"oxideD");
    a.box({107,24,63},{84,.25,1.8},"grating");for(int s:{-1,1})a.beam({65,24.4,63+s*.9},{149,24.4,63+s*.9},.35,"frameL");for(int i=0;i<3;i++)tube(a,{{66,24.3,62.6+i*.4},{148,24.3,62.6+i*.4}},.14,i==1?"oxide":"black",4);
    for(double x:{92.,105.,140.}){double y0=x>130?23:0;for(int s:{-1,1})a.box({x,(y0+25)/2,60+(s>0?4.4:-2.4)},{.8,25-y0,.8},"side",{.skip="-y"});a.box({x,23.6,61},{1,.8,8.6},"side");a.beam({x,y0?23.4:16,64},{x,24,58},.3,"sideD");if(!y0){for(int s:{-1,1})c.box({x,.5,60+(s>0?4.4:-2.4)},{1.8,1,1.8},"",{.1,"-y"});a.beam({x,16,57.6},{x,24,64},.3,"sideD");a.box({x,3,57.6},{.9,3,.9},"hazard",{.skip="-y,+y"});a.box({x,3,64.4},{.9,3,.9},"hazard",{.skip="-y,+y"});}}
    if(riser){tube(q,{{60,8,48},{60,24.7,48}},1.4,"",12);for(double y:{9.,16.5,24.})a.cyl({60,y,48},1.9,.5,"frame",12);a.cyl({60,26,48},1.75,3.2,"oxideD",12);}
    return{r,q,a,c};
}

// ------------------------------------------------------------ 12임무의 남쪽 마당
inline Ms barrier(){Mk c=C("PLT_Barrier"),a=A("PLT_Barrier_Steel");c.push({},90);c.prism({{-1.3,0},{1.3,0},{1.3,.9},{.65,2},{.5,4.6},{-.5,4.6},{-.65,2},{-1.3,.9}},14,"",false);c.pop();
    for(int e:{0,180})FRAME(c,0,0,e,7){double y[]={0,.9,2,4.6},h[]={1.3,1.3,.65,.5};for(int i=0;i<3;i++){Axes q{{0,0,0},{1,0,0},{0,1,0}};c.poly({{-h[i],y[i],0},{h[i],y[i],0},{h[i+1],y[i+1],0},{-h[i+1],y[i+1],0}},"",{0,0,1},&q);}} // 끝면은 오목해서 셋으로 나눈다
   for(int s:{-1,1}){a.box({0,4.64,s*5.4},{.9,.1,1.4},"caution");a.box({0,3.6,s*6.4},{1.2,1.1,.6},"hazard");}return{c,a};}
inline Ms drum(){Mk a=A("PLT_Drum");for(int s:{-1,1}){a.cyl({s*2.,3.4,0},3.4,.45,"wood",20,{.axis='x'});for(int i=0;i<4;i++){double x=45*i;P3 d{0,std::sin(rad(x)),std::cos(rad(x))};a.beam(P3{s*2.27,3.4,0}-d*3.2,P3{s*2.27,3.4,0}+d*3.2,.5,"woodD",.12);}a.cyl({s*2.3,3.4,0},.8,.3,"steel",10,{.axis='x'});}a.cyl({0,3.4,0},2.7,3.6,"black",20,{.axis='x',.caps=""});for(int i=-3;i<=3;i++)a.cyl({i*.48,3.4,0},2.78,.2,"dark",20,{.axis='x'});for(int s:{-1,1})a.box({0,.4,s*2.6},{4.6,.8,.7},"woodD");return{a};}
// 받침대에 실린 발전기 고정자. 10 x 11 x 26, 거인도 돌아가는 강한 엄폐
inline Ms stator(){
    Mk a=A("PLT_Stator"),c=C("PLT_Stator_Base"),w=W("PLT_Stator_Box");c.box({0,.7,0},{10,1.4,26},"",{.15,"-y"});tube(a,{{0,6,-10.5},{0,6,10.5}},4.7,"sage",20,true);for(int i=-3;i<=3;i++)collar(a,{0,6,i*3.3},{0,0,1},4.98,.5,"sageD",20);for(int s:{-1,1}){collar(a,{0,6,s*11.},{0,0,1},4.3,1.,"side",20);collar(a,{0,6,s*12.},{0,0,1},1.7,1.6,"steel",14);for(int i=0;i<10;i++){P3 d{std::cos(rad(36*i)),std::sin(rad(36*i)),0};a.beam(P3{0,6,s*11.4}+d*3.9,P3{0,6,s*11.75}+d*3.9,.4,"brass");}for(double z:{-8.,0.,8.})a.box({s*3.9,2.4,z},{2,2.2,2.4},"oxide",{.15,"-y"});}
    a.box({0,10.6,0},{4.4,1,14},"sageD",{.2});w.box({0,2.6,12.2},{7,2.4,1.4},"sideD",{.faces={{"+z","louver"}}});a.beam({-3.4,1.4,-12.6},{-3.4,9,-9.6},.3,"caution");a.beam({3.4,1.4,-12.6},{3.4,9,-9.6},.3,"caution");craft::statorFit(a);return{a,c,w};
}
// 거대 기체 출입구. 트인 폭 36, 높이 46. 안쪽 면이 z 0(마당은 +Z)
inline Ms bigGate(){
    Mk c=C("PLT_BigGate"),a=A("PLT_BigGate_Steel"),n=A("PLT_BigGate_Beacon_Neon");
    for(int s:{-1,1}){c.box({s*22.5,25,-3},{9,50,10},"",{.3,"-y"});for(double y:{16.,33.,49.4})c.box({s*22.5,y,-3},{9.5,1.2,10.5},"",{.1});a.box({s*18.1,8,-3},{.4,16,10.1},"hazard",{.skip="-y"});a.box({s*18.05,31,-3},{.4,30,8},"side");FRAME(a,s*22.5,-3,0,5){a.rect(-3.4,17.6,6.8,7.8,"num6",.06);a.box({0,28.6,.2},{5,1.6,.5},"frame",{.1});}for(int i:{-1,1})n.cyl({s*22.5+i*1.4,28.6,2.6},.55,.5,"amber",10,{.axis='z'});n.cyl({s*22.5,51.2,-3},.9,1.6,"red",10);
        FRAME(a,s*22.5,-3,0,5){ladder(a,-s*3.4,2,50,[](double){return .05;});}
    }
    a.box({0,47.6,-3},{54,3.2,6},"side",{.2});for(int z:{-1,1}){for(int i=-4;i<4;i++){a.beam({i*4.5,49,-3+z*3.1},{i*4.5+2.25,53,-3+z*2.},.4,"sideD");a.beam({i*4.5+2.25,53,-3+z*2.},{i*4.5+4.5,49,-3+z*3.1},.4,"sideD");}a.beam({-18,53,-3+z*2.},{18,53,-3+z*2.},.6,"side");}a.box({0,46.3,.1},{36,.9,.2},"stripe",{.skip="-z"});a.box({0,46.1,-9.4},{96,.8,1.6},"frame");
    for(int i=-3;i<=3;i++){a.box({i*5.,45.6,-3},{2.4,.8,2.4},"frame",{.1});}craft::bigGateFit(a);return{c,a,n};
}
// 출입구의 강철 문짝 하나(20 x 44). 원점은 문짝 가운데의 땅
inline Ms gateLeaf(){Mk w=W("PLT_GateLeaf"),a=A("PLT_GateLeaf_Steel");w.box({0,22.5,0},{20,44,1.4},"plate",{.skip="-y"});for(int s:{-1,1}){for(double x:{-9.4,-3.,3.,9.4})a.box({x,22.5,s*.9},{.8,44,.6},"side");for(double y:{2.,12.,22.5,33.,44.})a.box({0,y,s*.9},{19.6,.8,.5},"side");a.box({0,7,s*.75},{19,2.4,.12},"stripe");}craft::leafFit(a);return{w,a};}
inline Mk gateGlow(){Mk n=A("PLT_BigGate_Glow_Neon");for(int i=-3;i<=3;i++)n.box({i*5.,45.1,-3},{1.9,.2,1.9},"lamp",{.skip="+y"});return n;}
// 넘어진 철탑 조각(장식이 아니라 낮은 엄폐)
inline Ms fallen(){Mk a=A("PLT_Fallen");for(int s:{-1,1})for(double y:{.4,3.4})a.beam({-13,y+(y>1?.4:0),s*1.6},{13,y,s*1.4},.5,"frameL");for(int i=-4;i<4;i++){double x=i*3.2;for(int s:{-1,1}){a.beam({x,.4,s*1.6},{x+3.2,3.6,s*1.6},.3,"frameL");a.beam({x+3.2,.4,s*1.6},{x,3.6,s*1.6},.3,"frameL");}a.beam({x,3.6,-1.6},{x+3.2,3.6,1.6},.26,"frameL");}for(double x:{-9.,0.,8.})a.box({x,1.9,0},{2.6,3,2.4},"sootD",{.2});return{a};}

// 전기함 세 칸(9 x 6.4 x 3). 벽이나 도로가에 둔다
inline Ms cabinet(){Mk w=W("PLT_Cabinet"),a=A("PLT_Cabinet_Steel"),c=C("PLT_Cabinet_Foot");c.box({0,.3,0},{9.4,.6,3.4},"",{.08,"-y"});for(int i=-1;i<=1;i++)w.box({i*3.,3.3,0},{2.9,5.4,2.8},"sideD",{.faces={{"+z",i?"ebox":"gauge"},{"-z","louver"}}});a.box({0,6.15,0},{9.3,.35,3.3},"side",{.08});for(int i:{-1,1})tube(a,bend({{i*3.,6.2,0},{i*3.,7.4,0},{i*3.,7.4,-1.8}},.5,2),.2,"steel",5,true);return{w,a,c};}
// 눈을 밀어 놓은 둔덕(높이 1.5, 장식). 벽 밑에 둔다
inline Ms berm(){Mk a=A("PLT_Berm");const int n=9;Rng r(77);double H[10][4];for(int i=0;i<=n;i++)for(int j=0;j<4;j++)H[i][j]=(j==0||j==3||i==0||i==n)?0:(j==1?1.45:1.05)*r.uniform(.65,1.05);double Z[4]={0,1.3,2.8,4.6};for(int i=0;i<n;i++)for(int j=0;j<3;j++){auto P=[&](int p,int q){return P3{-9+p*2.,H[p][q],Z[q]+(q==3?.5*std::sin(p*1.7):0)};};auto N=[&](int p,int q){double dx=(H[std::min(n,p+1)][q]-H[std::max(0,p-1)][q])/4,dz=(H[p][std::min(3,q+1)]-H[p][std::max(0,q-1)])/2.6;return unit(P3{-dx,1,-dz});};a.quadn({P(i,j+1),P(i+1,j+1),P(i+1,j),P(i,j)},{N(i,j+1),N(i+1,j+1),N(i+1,j),N(i,j)},"white");}return{a};}
// 담 위쪽을 지나는 마당 배관(길이 39.75, y 23)
inline Ms yardPipe(){Mk q("PLT_YardPipe","PLT_Pipe_T",8),r("PLT_YardPipe_R","PLT_Rust_T",8),a=A("PLT_YardPipe_Steel");double L=39.75;tube(q,{{-L/2,24,2.2},{L/2,24,2.2}},1.3,"",10);tube(r,{{-L/2,26.6,1.4},{L/2,26.6,1.4}},.7,"",8);for(int i:{-1,1}){double x=i*L/4;a.box({x,22.4,1.7},{.8,.5,3.4},"side");a.beam({x,22.2,3.},{x,19.6,.1},.4,"sideD");a.box({x,24.6,.2},{.8,4.8,.4},"side");collar(a,{x,24,2.2},{1,0,0},1.6,.4,"frame",10);}collar(a,{0,24,2.2},{1,0,0},1.75,.5,"frame",10);return{q,r,a};}
// 보일러 건물 56 x 62 x 40. 마당 담 밖에 서는 높은 윤곽
inline Ms boiler(){
    Mk p("PLT_Boiler","PLT_Panel_T",16),a=A("PLT_Boiler_Steel"),w=W("PLT_Boiler_Win"),q("PLT_Boiler_Duct","PLT_Rust_T",8);p.box({0,24,0},{56,48,40},"",{.skip="-y,+y"});p.box({-6,55,-3},{36,14,26},"",{.skip="-y,+y"});w.box({0,48.3,0},{57,.8,41},"sideD",{.top="roofing"});w.box({-6,62.3,-3},{37,.8,27},"sideD",{.top="roofing"});
    FRAME(a,0,0,0,20){for(int i=0;i<=7;i++)a.box({-28+i*8.,24,.2},{1,48,.6},"side",{.skip="-z,-y"});for(double y:{12.,24.,36.})a.box({0,y,.2},{56,.7,.7},"sideD",{.skip="-z"});}for(int s:{-1,1})FRAME(a,0,0,s*90,28)for(int i=0;i<=5;i++)a.box({-20+i*8.,24,.2},{1,48,.6},"side",{.skip="-z,-y"});
    FRAME(w,0,0,0,20){for(int i=0;i<7;i++){w.rect(-27+i*8.,26,6,8,"sashA",.06,512+i*4,0);w.rect(-27+i*8.,38,6,6,"sashA",.06,512+i*8,0);}}FRAME(w,-6,-3,0,13)for(int i=0;i<5;i++)w.rect(-16+i*7.,51,5,6,"louver",.06);
    for(int s:{-1,1}){tube(q,bend({{20+s*3.4,48,-4},{20+s*3.4,60,-4},{6,60,-4}},4,4),2.6,"",12);collar(a,{20+s*3.4,53,-4},{0,1,0},3.1,.7,"frame",12);}for(double x:{-20.,8.})a.cyl({x,66,-8},1.8,7,"steel",12,{.r2=1.5});Pts r{{-28,48.7,20},{0,48.7,20},{28,48.7,20}};rail(a,r,3,"caution",.24);return{p,a,w,q};
}
inline Mk boilerGlow(){Mk w=W("PLT_BoilerGlow_Neon");FRAME(w,0,0,0,20){for(int i=0;i<7;i++){if(i%3!=1)w.rect(-27+i*8.,26,6,8,i%2?"win1":"win4",.12);if(i%4!=2)w.rect(-27+i*8.,38,6,6,i%2?"win3":"win1",.12);}}return w;}
// 원료 저장탑 셋과 꼭대기 운반 통로
inline Ms silos(){
    Mk c=C("PLT_Silo"),a=A("PLT_Silo_Steel"),w=W("PLT_Silo_Top"),r=A("PLT_Silo_Red_Neon");for(int i=-1;i<=1;i++){P3 o{i*25.,0,0};c.cyl(o+P3{0,28,0},11,56,"",28,{.caps=""});for(double y:{14.,28.,42.,55.})a.cyl(o+P3{0,y,0},11.15,.7,"sideD",28,{.caps=""});AT(a,o){a.cyl({0,57,0},11.4,2,"side",28,{.r2=9.,.caps="+"});}}
    w.box({0,62,0},{78,8,9},"corrA",{.skip="-y"});a.box({0,66.4,0},{79,.8,10},"sideD");for(int s:{0,180})FRAME(w,0,0,s,4.5)for(int i=0;i<9;i++)w.rect(-36+i*8.4,61.5,4,2.4,"louver",.06);FRAME(a,0,0,0,0)ladder(a,12.5,20,57,[](double){return 10.6;},26);for(int i:{-1,1})r.cyl({i*38.,67.4,0},.7,1.2,"red",8);return{c,a,w,r};
}

// ------------------------------------------------------------ 먼 배경
inline Ms farTower(){Mk s("PLT_FarTower","PLT_Shell_T",60);revolve(s,curve(rc,0,HC,9,0),36,"",0,360,4,tall(HC));return{s};}
inline Ms farPylon(){Mk a=A("PLT_FarPylon");lattice(a,{0,0,0},{0,52,0},15,3,5,.8,"frameL",.45,0,true);lattice(a,{0,52,0},{0,74,0},3,1.4,3,.6,"frameL",.35);for(double y:{46.,56.,66.}){double r=y<50?15:y<60?18:13;for(int s:{-1,1}){for(int z:{-1,1})a.beam({s*1.5,y+2,z*1.},{s*r,y,0},.5,"frameL");a.beam({s*1.5,y-1.,0},{s*r,y,0},.5,"frameL");a.beam({s*r,y,0},{s*r,y-3.6,0},.4,"white");}}return{a};}
// 울타리 밖의 땅과 산. 안쪽은 평평하고, 멀어질수록 물길이 파인 산이 된다
inline const nature::Relief& relief(){static const nature::Relief r=[]{nature::Relief q;q.fill(0,110,3000,760,[](double x,double z){double dx=std::max(0.,std::abs(x)-240),dz=std::max(0.,std::abs(z-125)-300),d=std::hypot(dx,dz);using namespace nature;double wx=x+80*(fbm3({x/300,1,z/300},3,41)-.5),wz=z+80*(fbm3({x/300,9,z/300},3,43)-.5);
        double n=ridge3({wx/420,.5,wz/420},6,29),b=fbm3({x/760,2,z/760},2,31);return -.6+(fbm3({x/80,4,z/80},4,7)-.5)*9*smooth(20,200,d)+smooth(260,980,d)*(14+170*std::pow(n,1.4)+90*b);});q.erode(90000,5,[](double x,double z){return std::abs(x)<270&&z>-200&&z<455;});for(int j=0;j<q.n;j++)for(int i=0;i<q.n;i++){double x=q.x0+i*q.cell(),z=q.z0+j*q.cell(),d=std::hypot(std::max(0.,std::abs(x)-240),std::max(0.,std::abs(z-125)-300));float& h=q.h[(size_t)j*q.n+i];h=(float)(-.6+(h+.6)*nature::smooth(4,46,d));}return q;}();return r;}
inline Ms hills(){Mk m=A("PLT_Hills");nature::land(m,relief(),0,110,1490,300,.36,{.rock="Rock 77756E w",.flat="Earth 6B6350 w",.snowLine=0,.snow=0,.cut=.80});return{m};}
// 산자락의 숲. snow는 가지에 앉은 눈
inline Ms woods(bool white){Ms v;auto& r=relief();for(int q=0;q<4;q++){Mk c=A("PLT_Forest"+std::string(white?"S":"")+std::to_string(q)+"_Cut");Rng g(700+q);int n=0;for(int i=0;i<9000&&n<330;i++){double a=2*PI*(q+g.random())/4,d=330+std::pow(g.random(),.8)*700,x=std::cos(a)*d,z=110+std::sin(a)*d*1.15;if(std::abs(x)<290&&z>-215&&z<470)continue;bool wire=std::abs(z+330)<34||(std::abs(x)>240&&std::abs(z-140-(std::abs(x)-330)*.19)<34);if(wire)continue;P3 w=r.normal(x,z,6);double den=nature::fbm3({x/150,7,z/150},3,61);if(w.y<.72||g.random()>nature::smooth(.40,.60,den))continue;nature::pineFar(c,{x,r.at(x,z)-.8,z},g.uniform(24,44),q*1000+i,i%2?0x3C4A39:0x4A5238,white?.6:0,9);n++;}v.push_back(c);}return v;}
} // namespace plant
