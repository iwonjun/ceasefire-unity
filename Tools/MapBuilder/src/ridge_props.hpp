#pragma once
// 능선 R-4의 시설: 접시 안테나, 중계탑, 통신실, 정비고, 잔해, 모래주머니, 본진, 송출 장비. 치수는 충돌 부품을 따른다.
#include "ridge_rock.hpp"
#include "city_ruin.hpp"
#include "city_props.hpp"
#include "landmarks.hpp"

namespace ridge {
inline const Book& book(){
    static Book b=[]{
        Book b;b.prefix="FAC";Cells W,A,G;auto w6=[](int i){return cell(i*64,864,64,96);};
        W={{"corrA",cell(0,0,512,192)},{"corrB",cell(512,0,512,192)},{"corrC",cell(0,192,512,192)},{"plate",cell(512,192,512,192)},{"brick_",cell(0,384,512,192)},{"panel",cell(512,384,512,192)},{"fire_",cell(0,576,512,192)},{"roofing",cell(512,576,512,192)},{"sashA",cell(0,768,512,96)},{"sashB",cell(512,768,512,96)}};
        for(int i=0;i<5;i++)W["win"+std::to_string(i)]=w6(i);const char* w[]={"off0","off1","louver","door","shutter","dock","fold0","fold1","grate","gauge","ebox"};for(int i=0;i<11;i++)W[w[i]]=w6(5+i);
        A={{"stripe",cell(0,352,512,32)},{"hazard",cell(512,512,128,128)},{"worn",cell(640,512,128,128)},{"tarpc",cell(768,512,128,128)},{"tread",cell(128,640,128,128)},{"cover",cell(256,640,128,128)},{"planks",cell(384,640,128,64)},{"grating",cell(384,704,128,64)},{"armor",cell(512,640,128,128)},{"crate",cell(640,640,128,128)},{"cabwin",cell(768,640,128,64)}};
        G={{"slab",cell(0,0,1024,512)},{"pave",cell(0,768,512,256)},{"ballast",cell(512,768,512,256)}};b.sheets={{"WALL",W},{"ATL",A},{"GND",G}};
        skins(b.skin,FACTORY_SKINS);
        b.palette("white offwhite conc concD concL dark black frame frameL steel soot sootD oxide oxideD rust side sideD sage sageD sageL crane craneD caution orange red redD blue blueD green greenD pipe pipeL lag lagD brass brick brickD fire fireD stone glass glassL wood woodD tarp tire hub coil coilD paint paintY asph asphD slag gravel roof warm molten amber signG signB lamp");
        b.tiled={"corrA","corrB","corrC","plate","brick_","panel","fire_","roofing","sashA","sashB","slab","pave","ballast","tread","cover","planks","grating","armor","stripe","tarpc"};return b;}();
    return b;
}
inline Mk atl(const string& n){return Mk(n,book(),"ATL");}
inline Mk wal(const string& n){return Mk(n,book(),"WALL");}
inline void both(Mk& m,const Pts& p,const string& t){P3 n=unit(newell(p));m.poly(p,t,n);m.poly(p,t,-n);} // 앞뒤가 다 보이는 얇은 판
inline void rod(Mk& m,P3 p,P3 q,double r,const string& t,int seg=6){P3 d=q-p,u=unit(cross(std::abs(unit(d).y)<.9?P3{0,1,0}:P3{1,0,0},d)),v=unit(cross(d,u));for(int i=0;i<seg;i++){double a=2*PI*i/seg,b=2*PI*(i+1)/seg;P3 x=u*std::cos(a)+v*std::sin(a),y=u*std::cos(b)+v*std::sin(b);m.quadn({p+x*r,p+y*r,q+y*r,q+x*r},{x,y,y,x},t);}}
inline void cable(Mk& m,P3 p,P3 q,double sag,double r,const string& t="black",int n=12){P3 a=p;for(int i=1;i<=n;i++){double k=double(i)/n;P3 b=mix(p,q,k)-P3{0,sag*4*k*(1-k),0};m.beam(a,b,r*2,t);a=b;}}
inline void ground_cable(Mk& m,const Pts& p,double r=.12,const string& t="dark"){for(size_t i=0;i+1<p.size();i++)m.beam(p[i]+P3{0,r,0},p[i+1]+P3{0,r,0},r*2,t);}
inline void truss(Mk& m,P3 p,P3 q,double h,int n,double t=.5,double web=.28,const string& c="frame"){P3 up{0,h,0};m.beam(p,q,t,c);m.beam(p+up,q+up,t,c);for(int i=0;i<n;i++){P3 a=mix(p,q,double(i)/n),b=mix(p,q,double(i+1)/n);if(i)m.beam(a,a+up,web,c);m.beam(i%2?a:a+up,i%2?b+up:b,web,c);}}

// ------------------------------------------------------------ 접시 안테나
// 원점은 접시 가운데, 앞이 -x. 충돌은 두께 2, 반지름 R의 누운 원기둥
inline vector<Mk> dish(const string& name,double R,uint32_t seed,bool feed=true){
    Rng r(seed);Mk d(name,"RDG_Dish_T",12),k=atl(name+"_Frame");int S=R>12?36:28,K=5;auto fx=[&](double t){return -1.3+1.35*(1-t*t);};auto gx=[&](double t){return -1.02+2.25*(1-t*t);};
    auto at=[&](double t,int i,bool front){double a=2*PI*i/S;return P3{front?fx(t):gx(t),std::sin(a)*t*R,std::cos(a)*t*R};};auto nr=[&](double t,int i,bool front){double a=2*PI*i/S,g=(front?-2.7:4.5)*t/R;return unit(P3{front?-1.:1.,std::sin(a)*g,std::cos(a)*g});};
    for(bool front:{true,false})for(int q=0;q<K;q++)for(int i=0;i<S;i++){double t0=double(q)/K,t1=double(q+1)/K;auto uv=[&](double t,int j){return std::array<double,2>{j*3./S,t*1.25};};
        if(q==0)d.add({at(0,i,front),at(t1,i,front),at(t1,i+1,front)},{uv(0,i),uv(t1,i),uv(t1,i+1)},{nr(0,i,front),nr(t1,i,front),nr(t1,i+1,front)});
        else d.add({at(t0,i,front),at(t1,i,front),at(t1,i+1,front),at(t0,i+1,front)},{uv(t0,i),uv(t1,i),uv(t1,i+1),uv(t0,i+1)},{nr(t0,i,front),nr(t1,i,front),nr(t1,i+1,front),nr(t0,i+1,front)});}
    for(int i=0;i<S;i++){double a=2*PI*i/S,b=2*PI*(i+1)/S;P3 u{0,std::sin(a),std::cos(a)},v{0,std::sin(b),std::cos(b)};P3 X{1,0,0};for(auto& s:{std::array<double,4>{-1.32,R-.35,-1.32,R+.22},{-1.32,R+.22,-.86,R+.22},{-.86,R+.22,-.86,R-.3}}){Pts p{X*s[0]+u*s[1],X*s[0]+v*s[1],X*s[2]+v*s[3],X*s[2]+u*s[3]};P3 n=unit(newell(p));P3 w=s[0]==s[2]?X*(s[0]<-1?-1.:1.):(u+v);k.poly(p,"offwhite",dot(n,w)<0?-n:n);}}
    int ribs=R>12?16:12;for(int i=0;i<ribs;i++){double a=2*PI*i/ribs;P3 u{0,std::sin(a),std::cos(a)};P3 p=P3{gx(.1)+.12,0,0}+u*(R*.1);for(double t:{.45,.75,.97}){P3 q=P3{gx(t)+.12,0,0}+u*(R*t);k.beam(p,q,.34,"frameL",.5);p=q;}}
    for(double t:{.45,.75}){for(int i=0;i<ribs;i++){double a=2*PI*i/ribs,b=2*PI*(i+1)/ribs;k.beam(P3{gx(t)+.2,std::sin(a)*R*t,std::cos(a)*R*t},P3{gx(t)+.2,std::sin(b)*R*t,std::cos(b)*R*t},.26,"frame");}}
    k.cyl({1.5,0,0},R*.13,1.5,"frame",12,{.axis='x'});k.cyl({-.1,0,0},R*.06,.5,"frameL",10,{.axis='x'});
    if(feed){for(int i=0;i<3;i++){double a=rad(90+120*i);P3 u{0,std::sin(a),std::cos(a)};k.beam(P3{fx(.82)-.05,0,0}+u*(R*.82),P3{-8.6,0,0}+u*.5,.3,"offwhite");}k.cyl({-8.9,0,0},.8,1.5,"offwhite",10,{.axis='x',.r2=.55});k.cyl({-7.9,0,0},.95,.5,"steel",10,{.axis='x'});k.box({-9.8,0,0},{.7,1,1},"frame",{.1});cable(k,{fx(.82),R*.82,0},{-8.6,.6,0},-.3,.06);}
    return{d,k};
}
// 접시 받침: 콘크리트 8x5x8, 기둥 반지름 1.5, 접시 뒤의 요크. 원점은 바닥 가운데
inline vector<Mk> stand(const string& name,double cy,double R){
    Mk c(name,"RDG_Conc_T",16),k=atl(name+"_Frame"),w=wal(name+"_Fit");c.box({0,2.45,0},{8,4.9,8},"",{.bevel=.22,.skip="-y"});c.box({0,.5,0},{8.5,1,8.5},"",{.bevel=.15,.skip="-y"});c.box({0,5,0},{5,.3,5},"",{.bevel=.1,.skip="-y"});
    k.cyl({0,(5+cy-1)/2,0},1.5,cy-6,"offwhite",14,{.caps=""});k.cyl({0,5.5,0},2.1,.5,"frame",14);for(int i=0;i<8;i++){double a=i*45+22;k.cyl({1.85*std::cos(rad(a)),5.85,1.85*std::sin(rad(a))},.16,.3,"steel",6);}
    k.cyl({0,cy-1.6,0},1.9,1.2,"frameL",14);for(int s:{-1,1}){k.box({1.5,cy-.8,s*1.5},{3.6,2.2,.6},"frameL",{.1});k.beam({.2,cy-1.6,s*1.5},{2.6,cy+R*.32,s*1.5},.5,"frame");k.cyl({2.2,cy,s*1.9},.7,.35,"steel",10,{.axis='z'});}
    k.box({3.6,cy+.1,0},{1.8,2.2,2.6},"frame",{.2});k.cyl({2.9,cy-2.6,0},.3,3.6,"steel",8,{.axis='y'});                                                                   // 균형추와 구동축
    for(double y=5.6;y<cy-2;y+=.8)k.beam({1.62,y,-.45},{1.62,y,.45},.1,"steel");for(int s:{-1,1})k.beam({1.62,5.3,s*.45},{1.62,cy-2,s*.45},.12,"steel");
    FRAME(w,0,0,90,4){w.rect(-1.5,.9,3,3.9,"door",.24);w.rect(1.9,1.4,1.5,2.4,"ebox",.24);}FRAME(w,0,0,0,4){w.rect(-2.2,2.2,2.2,2,"louver",.24);}
    for(double a:{0.,90.,180.,270.})FRAME(k,0,0,a,4)k.rect(-3.9,4.25,7.8,.5,"stripe",.24);ground_cable(k,{{3,0,4.2},{3.4,0,6.5},{1,0,9.5},{2,0,13}});k.box({3,2.4,4.25},{.5,4.8,.3},"frame",{.skip="-y"});
    return{c,k,w};
}
// 엎어진 접시: 반지름 10, 높이 3 원기둥과 가운데 5x6x5
inline vector<Mk> fallen(const string& name,uint32_t seed){
    Rng r(seed);Mk d(name,"RDG_Dish_T",12),k=atl(name+"_Frame");int S=30;vector<double> dent(S+1);for(int i=0;i<S;i++)dent[i]=r.random()<.2?r.uniform(.3,.75):r.uniform(0,.12);dent[S]=dent[0];const double T[]={0,.3,.55,.8,1};
    auto y=[&](double t,int i){return 1.95+1.35*(1-t*t)-(t>.7?dent[i]*(t-.7)*3.3:0);};auto P=[&](double t,int i){double a=2*PI*i/S;return P3{std::cos(a)*t*10.15,y(t,i),std::sin(a)*t*10.15};};
    for(int q=0;q<4;q++)for(int i=0;i<S;i++){Pts p{P(T[q],i),P(T[q],i+1),P(T[q+1],i+1),P(T[q+1],i)};vector<std::array<double,2>> uv{{i*3./S,T[q]},{(i+1)*3./S,T[q]},{(i+1)*3./S,T[q+1]},{i*3./S,T[q+1]}};if(!q){p.erase(p.begin());uv.erase(uv.begin());}P3 n=unit(newell(p));d.add(p,uv,{n.y<0?-n:n});}
    for(int i=0;i<S;i++){double a=2*PI*i/S,b=2*PI*(i+1)/S;P3 u{std::cos(a),0,std::sin(a)},v{std::cos(b),0,std::sin(b)};P3 A=P(1,i),B=P(1,i+1),C=v*9.6+P3{0,-.05,0},D=u*9.6+P3{0,-.05,0};d.add({A,B,C,D},{{i*3./S,0},{(i+1)*3./S,0},{(i+1)*3./S,.2},{i*3./S,.2}},{unit(u+v)});k.beam(A,B,.4,"rust");}
    for(int i=0;i<12;i++){int j=i*S/12;P3 p=P(.24,j)+P3{0,.12,0};for(double t:{.55,.97}){P3 q=P(t,j)+P3{0,.1,0};k.beam(p,q,.32,i%3?"frameL":"rust",.36);p=q;}}
    k.cyl({0,3.2,0},2.9,.8,"frame",12);AT(k,{0,0,0},14){k.box({0,4.5,0},{5,2.9,5},"oxideD",{.25});k.box({.3,5.7,-.2},{3.6,.9,3.8},"frame",{.2});k.cyl({-2.6,4.4,0},.7,.5,"steel",10,{.axis='x'});}for(int i=0;i<4;i++){double a=r.uniform(0,360);k.beam({std::cos(rad(a))*1.4,5.6,std::sin(rad(a))*1.4},{std::cos(rad(a))*2.8,6.2+r.random(),std::sin(rad(a))*2.8},.2,"rust");}
    return{d,k};
}

// ------------------------------------------------------------ 중계탑. 원점은 탑 바닥 가운데(능선 윗면). 다리 ±3, 높이 46, 가운데 기둥 2.5
inline vector<Mk> tower(){
    Mk m=atl("RDG_Tower"),w=wal("RDG_TowerFit"),c("RDG_TowerFoot","RDG_Conc_T",16);const double H=46;
    for(int sx:{-1,1})for(int sz:{-1,1}){m.box({sx*3.,H/2,sz*3.},{.8,H,.8},sx*sz>0?"red":"red",{.bevel=.12,.skip="-y"});c.box({sx*3.,.35,sz*3.},{2.4,.7,2.4},"",{.bevel=.15,.skip="-y"});for(double y=6;y<H;y+=12)m.box({sx*3.,y+3,sz*3.},{.86,6,.86},"white",{.bevel=.12,.skip="-y,+y"});}
    m.box({0,H/2,0},{2.5,H,2.5},"frame",{.bevel=.15,.skip="-y"});for(double a:{0.,90.,180.,270.})FRAME(m,0,0,a,1.25){for(double y=2;y<H-2;y+=4)m.box({0,y,.05},{2.56,.35,.1},"frameL",{.skip="-z"});m.rect(-.5,.5,1,H-2,"dark",.03);}
    int n=8;double b=H/n;for(int i=0;i<n;i++)for(double a:{0.,90.,180.,270.})AT(m,{0,0,0},a){double y=i*b;m.beam({-3,y+.2,3},{3,y+b-.2,3},.36,i%2?"white":"red");m.beam({3,y+.2,3},{-3,y+b-.2,3},.36,i%2?"white":"red");m.beam({-3,y+b,3},{3,y+b,3},.42,"frameL");}
    for(double y:{14.,30.,H}){m.box({0,y,0},{8.6,.3,8.6},"frame",{.top="grating"});for(double a:{0.,90.,180.,270.})AT(m,{0,0,0},a){m.beam({-4.2,y+2,4.2},{4.2,y+2,4.2},.16,"caution");m.beam({-4.2,y+1.1,4.2},{4.2,y+1.1,4.2},.12,"caution");for(double x:{-4.2,-1.4,1.4,4.2})m.beam({x,y,4.2},{x,y+2,4.2},.14,"caution");}}
    for(double y=.6;y<H;y+=1.1)m.beam({-.6,y,-3.5},{.6,y,-3.5},.12,"steel");for(int s:{-1,1})m.beam({s*.6,.2,-3.5},{s*.6,H,-3.5},.16,"steel");
    // 무선 드럼과 섹터 안테나
    for(auto& q:{std::array<double,3>{35.5,40,2.2},{26,300,1.8},{37,160,1.7},{22,200,1.5}})AT(m,{0,q[0],0},q[1]){m.beam({0,0,3},{0,0,4.6},.4,"frame");m.cyl({0,0,5.1},q[2],1.3,"white",14,{.axis='z'});m.cyl({0,0,5.8},q[2]*.96,.12,"offwhite",14,{.axis='z',.r2=q[2]*.8});}
    for(double a:{30.,150.,270.})AT(m,{0,H,0},a){m.beam({0,1.2,4.2},{0,1.2,5},.25,"frame");m.beam({0,.3,5},{0,7.6,5},.25,"steel");for(double x:{-1.3,0.,1.3})m.box({x,4.6,5.4},{.8,5,.4},"white",{.08});m.beam({-1.6,3.4,5.1},{1.6,3.4,5.1},.2,"steel");}
    m.beam({0,H,0},{0,H+9,0},.5,"steel");m.beam({0,H+9,0},{0,H+15,0},.18,"white");m.beam({2.6,H,2.6},{2.6,H+7,2.6},.14,"white");m.beam({-2.6,H,-2.4},{-2.6,H+8.5,-2.4},.14,"white");m.box({0,H+1,0},{1.7,1.4,1.7},"frame",{.bevel=.15});
    w.box({0,1.9,3.5},{3.4,3.6,.9},"sageD",{.bevel=.08,.skip="-y",.faces={{"+z","louver"}}});w.box({-3.6,1.6,0},{.9,3,2.6},"sage",{.bevel=.08,.skip="-y",.faces={{"-x","ebox"}}});
    craft::relayTowerFit(m);return{m,w,c};
}
inline Mk beacon(){Mk m=atl("RDG_Beacon_Neon");m.cyl({0,0,0},.62,1.3,"amber",10);m.cyl({0,.85,0},.45,.4,"amber",10,{.r2=.15});return m;}
inline Mk beacon_cage(){Mk m=atl("RDG_BeaconCage");m.cyl({0,-.85,0},.9,.3,"frame",10);m.cyl({0,1.25,0},.75,.2,"frame",10);for(int i=0;i<4;i++){double a=rad(i*90+45);m.beam({.72*std::cos(a),-.7,.72*std::sin(a)},{.72*std::cos(a),1.2,.72*std::sin(a)},.12,"frame");}return m;}
inline Mk dead_beacon(){Mk m=atl("RDG_BeaconOff");m.cyl({0,0,0},.6,1.3,"oxide",10);return m;}
// 작은 표지등: 돛대 위 1x1x1
inline vector<Mk> mast(){Mk m=atl("RDG_Mast"),c("RDG_MastFoot","RDG_Conc_T",16);c.box({0,.3,0},{2.4,.6,2.4},"",{.bevel=.12,.skip="-y"});m.beam({0,0,0},{0,16,0},.6,"steel");m.beam({-1.4,12,0},{1.4,12,0},.2,"frame");for(double x:{-1.4,-.5,.5,1.4})m.beam({x,11,0},{x,13.6,0},.12,"white");m.box({0,5,.5},{1.3,2,.7},"sage",{.08});for(double a:{0.,120.,240.}){P3 d{std::cos(rad(a)),0,std::sin(rad(a))};m.beam({0,11,0},d*5,.07,"black");m.box(d*5+P3{0,.15,0},{.5,.4,.5},"frame",{.skip="-y"});}return{m,c};}

// 통신실 14x9x8. 원점은 바닥 가운데, 문이 북쪽(-z)
inline vector<Mk> comms(){
    Mk c("RDG_Comms","RDG_Conc_T",18),w=wal("RDG_CommsFit"),k=atl("RDG_CommsTop");c.box({0,4.5,0},{14,9,8},"",{.bevel=.2,.skip="-y"});c.box({0,.4,0},{14.5,.8,8.5},"",{.bevel=.12,.skip="-y"});k.box({0,9.4,0},{15,.8,9},"frame",{.bevel=.12});k.box({0,9.9,0},{13.4,.3,7.4},"roof",{.skip="-y"});
    FRAME(w,0,0,180,4){w.box({3.9,2.95,.18},{3.5,5.5,.36},"frame",{.skip="-z"});w.rect(2.4,.8,3,4.6,"door",.4);w.box({-2,5.2,.15},{7.4,3.4,.3},"frame",{.skip="-z"});for(int i=0;i<3;i++)w.rect(-5.4+i*2.4,3.8,2.1,2.8,"off0",.32);w.box({3.9,6.6,.7},{4.4,.3,1.5},"frameL",{.skip="-z"});w.rect(-6.6,.9,1.6,2.4,"ebox",.24);w.rect(-4.4,1,2.2,1.6,"louver",.24);}
    FRAME(w,0,0,0,4){w.rect(-5.6,1.2,3.2,3.4,"louver",.24);w.rect(-1.4,1.2,3.2,3.4,"louver",.24);w.rect(3.4,1,2.2,3.6,"gauge",.24);}FRAME(w,0,0,90,7){w.rect(-2.6,3.4,4.6,2.6,"off1",.24);}FRAME(w,0,0,270,7){w.rect(-1.6,1,3,4.6,"shutter",.24);w.box({2.6,4.6,.2},{.4,8.2,.3},"steel",{.skip="-z"});}
    for(double x:{-4.6,1.2}){k.box({x,10.9,.6},{3.2,1.9,2.6},"steel",{.12});k.cyl({x,11.9,.6},1,.2,"dark",12);}k.beam({5.6,10,-2.6},{5.6,17,-2.6},.24,"white");k.beam({5.6,14,-2.6},{4.2,14,-2.6},.14,"white");AT(k,{4.2,11.2,2},30){k.cyl({0,0,0},1.6,.3,"white",14,{.axis='z',.r2=1.2});k.beam({0,-1.4,-.3},{0,0,-.2},.3,"frame");k.beam({0,0,.1},{0,0,1.5},.12,"frame");}
    for(double z:{-3.9,3.9})k.beam({-7.1,10.6,z},{7.1,10.6,z},.12,"caution");ground_cable(k,{{-4,0,-4.4},{-3,0,-9},{-1,0,-14},{-1.4,0,-24.5}},.11);ground_cable(k,{{-5,0,-4.4},{-4.4,0,-10},{-2,0,-15},{-2.2,0,-24.5}},.09);
    craft::hutFit(k);return{c,w,k};
}
inline Mk comms_glow(){Mk m=wal("RDG_Comms_Neon");FRAME(m,0,0,180,4)for(int i=0;i<3;i++)m.rect(-5.3+i*2.4,3.9,1.9,2.6,"warm",.36);return m;}

// ------------------------------------------------------------ 모래주머니. 원점은 바닥 가운데, 길이는 x
inline Mk bags(const string& name,double L,double H,double D,uint32_t seed){Mk m=atl(name);nature::sandbags(m,L,std::max(2,(int)std::lround((H-.1)/.68)),std::max(1,(int)std::lround(D/1.23)),seed,"Canvas A08F6C","Canvas 8C7B5B");return m;}
// 장비함 9x7x6
inline vector<Mk> shelter(int k){
    Mk m=wal("RDG_Shelter"+std::to_string(k)),t=atl("RDG_ShelterTop"+std::to_string(k));string c=k%2?"sageD":"greenD",e=k%2?"sage":"green";m.box({0,3.5,0},{8.8,7,5.8},c,{.bevel=.15,.skip="-y"});m.box({0,.35,0},{9.2,.7,6.2},"frame",{.bevel=.1,.skip="-y"});
    for(double a:{0.,180.})FRAME(m,0,0,a,2.9){for(double x:{-4.1,-1.4,1.4,4.1})m.box({x,3.6,.1},{.4,6.2,.24},e,{.skip="-z"});m.rect(-3.7,1.4,2.1,3,"louver",.06);m.rect(1.7,1.2,2.1,3.6,a==0?"ebox":"door",.06);m.rect(-1.1,3.2,2.2,1.6,"gauge",.06);}
    for(double a:{90.,270.})FRAME(m,0,0,a,4.4){m.box({0,3.6,.1},{.4,6.2,.24},e,{.skip="-z"});m.rect(-2.4,.8,2,4.4,"door",.06);m.rect(.5,3.6,1.9,1.8,"louver",.06);}
    t.box({0,7.2,0},{9.4,.45,6.4},"frame",{.bevel=.12});t.box({-2,7.9,0},{2.6,1,2.6},"steel",{.12});t.cyl({-2,8.45,0},.95,.16,"dark",12);for(double x:{1.6,2.6})t.cyl({x,8,1.4},.35,1.2,"steel",8);t.beam({3.8,7.4,-2.4},{3.8,12,-2.4},.14,"white");ground_cable(t,{{4.6,0,1},{7,0,1.6},{9,0,-.6},{12,0,-1}});
    return{m,t};
}
// 콘크리트 방벽 8x8x3
inline vector<Mk> blast(const string& name,double L,double H,double D){Mk c(name,"RDG_Conc_T",18),k=atl(name+"_Trim");c.box({0,H/2,0},{L,H,D},"",{.bevel=.2,.skip="-y"});c.box({0,.55,0},{L+.4,1.1,D+.5},"",{.bevel=.18,.skip="-y"});k.box({0,H+.12,0},{L+.15,.35,D+.15},"concD",{.bevel=.08});for(double a:{0.,180.})FRAME(k,0,0,a,D/2){k.rect(-L/2+.3,H-1.5,L-.6,.9,"stripe",.05);for(int s:{-1,1})k.cyl({s*(L/2-1.2),H*.62,.12},.28,.24,"steel",6,{.axis='z'});}return{c,k};}

// ------------------------------------------------------------ 무너진 정비고. 원점은 (0, 0, 140). 벽 두께 2, 처마 18, 지붕 구멍 36x22
inline vector<Mk> hangar(){
    Mk s("RDG_Hangar","RDG_Metal_T",18),c("RDG_HangarBase","RDG_Conc_T",24),f=atl("RDG_HangarFrame"),w=wal("RDG_HangarFit"),t("RDG_HangarRoof","RDG_Metal_T",18),u("RDG_HangarRust","RDG_Rust_T",12);Rng r(77);
    struct W{double x,z,L,yaw;};for(auto& q:{W{-33,-30,38,180},{33,-30,38,180},{-31,30,42,0},{31,30,42,0},{-52,-21,18,270},{-52,21,18,270},{52,-21,18,90},{52,21,18,90}}){
        for(auto*m:{&s,&c,&f,&w,&u})m->push({q.x,0,q.z},q.yaw);s.rect(-q.L/2,1.6,q.L,16.6,"",.95);c.box({0,.85,0},{q.L,1.7,2.5},"",{.bevel=.12,.skip="-y"});
        s.push({0,0,0},180);s.rect(-q.L/2,1.6,q.L,16.6,"",.9);s.pop();for(int e:{-1,1})f.box({e*(q.L/2-.12),9.6,0},{.3,16.2,2.1},"frame",{.skip="-y,+y"});
        int n=std::max(2,(int)std::lround(q.L/6.3));for(int i=0;i<=n;i++){double x=-q.L/2+q.L*i/n;x=std::clamp(x,-q.L/2+.4,q.L/2-.4);for(int g:{-1,1})f.box({x,9.8,g*1.05},{.5,16.4,.4},"frame",{.skip=g>0?"-z,-y,+y":"+z,-y,+y"});}
        for(double y:{6.4,11.8})for(int g:{-1,1})f.box({0,y,g*1.02},{q.L,.4,.3},"frameL",{.skip=g>0?"-z,-x,+x":"+z,-x,+x"});
        for(int i=0;i<n;i++){double x=-q.L/2+q.L*(i+.5)/n;if(q.L>30&&i%2==0)w.rect(x-2.4,12.6,4.8,3,"win"+std::to_string(i%4==0?0:4),1.06);if(q.L>30&&i==n/2)w.rect(x-1.7,1.7,3.4,4.4,"door",1.08);if(q.L<30&&i==1)w.rect(x-1.8,7.2,3.6,3.6,"louver",1.06);}
        for(int i=0;i<(q.L>30?3:1);i++){double x=r.uniform(-q.L*.4,q.L*.4),a=r.uniform(4,8),b=r.uniform(3,7.5);Pts p{{x,1.7,1.0}};int k=14;vector<double> e;for(int j=0;j<=k;j++)e.push_back(r.uniform(.45,1));(void)p;const int K=56;auto Y=[&](int j,double q){double g=double(j)/K,n=nature::fbm3({x+g*a*1.7,b,q},4,i+91);double v=g*k;int v0=std::min(k-1,(int)v);double m=e[v0]+(e[v0+1]-e[v0])*nature::smooth(0,1,v-v0);return 1.7+(.35+b*.2*std::pow(std::sin(PI*g),.5)*(.5*m+1.1*n))*q*nature::smooth(0,.06,std::min(g,1-g));};auto X=[&](int j){return x+a*(double(j)/K-.5);};for(int j=0;j<K;j++){u.poly({{X(j),1.7,1.0},{X(j+1),1.7,1.0},{X(j+1),Y(j+1,1),1.0},{X(j),Y(j,1),1.0}},"",{0,0,1});u.poly({{X(j),1.7,1.012},{X(j+1),1.7,1.012},{X(j+1),Y(j+1,.45),1.012},{X(j),Y(j,.45),1.012}},"Rubber 0C0B0B",{0,0,1});}}
        for(auto*m:{&s,&c,&f,&w,&u})m->pop();}
    // 기둥
    for(int sx:{-1,1})for(auto& q:{std::array<double,2>{52,-30},{52,-12},{52,12},{52,30},{14,-30},{10,30}}){f.box({sx*q[0],9.5,q[1]},{2.6,19,2.6},"frame",{.bevel=.15,.skip="-y"});c.box({sx*q[0],.8,q[1]},{3.1,1.6,3.1},"",{.bevel=.15,.skip="-y"});for(double a:{0.,90.,180.,270.})FRAME(f,sx*q[0],q[1],a,1.3){f.rect(-1.25,2,2.5,2.4,"stripe",.04);f.rect(-.7,4.8,1.4,12.4,"dark",.03);}}
    for(int sx:{-1,1})for(int z:{-16,16}){f.box({sx*27.,9,(double)z},{3,18,3},"frameL",{.bevel=.18,.skip="-y"});c.box({sx*27.,.7,(double)z},{3.5,1.4,3.5},"",{.bevel=.15,.skip="-y"});for(double a:{0.,90.,180.,270.})FRAME(f,sx*27,z,a,1.5){f.rect(-1.45,1.8,2.9,2.6,"stripe",.04);f.rect(-.8,4.8,1.6,11.8,"frame",.03);}for(double g:{-1.,1.})f.beam({sx*27.,12.6,z+g*1.4},{sx*27.,16.8,z+g*5.4},.6,"frame");}
    // 지붕: 네 판과 처마
    for(auto& q:{std::array<double,4>{0,-21,106,20},{0,21,106,20},{-35.5,0,35,24},{35.5,0,35,24}}){t.box({q[0],18.75,q[1]},{q[2],1.1,q[3]},"",{.skip="+x,-x,+z,-z"});for(double x=-q[2]/2+3;x<q[2]/2;x+=8.6)w.box({q[0]+x,19.42,q[1]},{.5,.25,q[3]},"roof",{.skip="-y"});}
    for(double a:{0.,180.})FRAME(f,0,0,a,31){f.box({0,18.7,.1},{106.6,1.7,.5},"frame",{.bevel=.1});f.box({0,19.7,-.1},{106.6,.35,.6},"frameL");}for(double a:{90.,270.})FRAME(f,0,0,a,53){f.box({0,18.7,.1},{62.4,1.7,.5},"frame",{.bevel=.1});f.box({0,19.7,-.1},{62.4,.35,.6},"frameL");}
    for(double x:{-46.,-34.,34.,46.}){w.box({x,20.1,-20},{4,1.3,5},"steel",{.15});w.box({x,20.8,-20},{3.2,.1,4.2},"dark",{.skip="-y"});}for(double x:{-30.,30.}){w.cyl({x,20.6,18},1.5,2.2,"steel",12);w.cyl({x,22,18},2,.6,"oxide",12,{.r2=.4});}
    // 트러스: 온전한 것과 구멍에서 휘어 내려온 것
    for(double x:{-48.,-36.,-24.,24.,36.,48.})truss(f,{x,16.4,-29.4},{x,16.4,29.4},1.7,14,.45,.24);for(double z:{-29.,-11.2,11.2,29.})f.beam({-52,17.6,z},{52,17.6,z},.7,"frame",1);
    for(double x:{-12.,0.,12.})for(int g:{-1,1}){truss(f,{x,16.4,g*29.4},{x,16.4,g*11.5},1.7,5,.45,.24);P3 a{x,16.4,g*11.5};double bend=0;for(int i=0;i<3;i++){bend+=r.uniform(12,26);double l=r.uniform(1.8,3);P3 b=a+P3{r.uniform(-.5,.5),-std::sin(rad(bend))*l,-g*std::cos(rad(bend))*l};f.beam(a,b,.42,i==2?"rust":"frame");f.beam(a+P3{0,1.7-i*.3,0},b+P3{0,1.4-i*.3,0},.4,"rust");f.beam(a+P3{0,1.7-i*.3,0},b,.22,"rust");a=b;}}
    // 찢긴 지붕판: 구멍 가장자리에서 아래로 말린 조각
    auto torn=[&](P3 o,P3 along,P3 in,double L){double x=0;while(x<L-.6){double g=std::min(r.uniform(1.6,3.8),L-x),l=r.uniform(1.2,5.2),a=r.uniform(8,62),k=r.uniform(.15,.95),q=r.uniform(.05,.5);P3 p0=o+along*x,p1=o+along*(x+g),d1=in*std::cos(rad(a))-P3{0,std::sin(rad(a)),0},d2=in*std::cos(rad(a+34))-P3{0,std::sin(rad(a+34)),0};P3 m0=p0+along*(g*q*.3)+d1*(l*.5),m1=p1-along*(g*q*.4)+d1*(l*.5*r.uniform(.7,1)),tip=mix(m0,m1,k)+d2*(l*.6);both(t,{p0,p1,m1,m0},"");both(r.random()<.5?u:t,{m0,m1,tip},"");x+=g;}};
    torn({-18,18.9,-11},{1,0,0},{0,0,1},36);torn({-18,18.9,11},{1,0,0},{0,0,-1},36);torn({-18,18.9,-11},{0,0,1},{1,0,0},22);torn({18,18.9,-11},{0,0,1},{-1,0,0},22);for(double a:{0.,180.})FRAME(f,0,0,a,11)f.beam({-18,18.4,0},{18,18.4,0},.5,"rust",1.1);for(double a:{90.,270.})FRAME(f,0,0,a,18)f.beam({-11,18.4,0},{11,18.4,0},.5,"rust",1.1);
    // 문 위: 북쪽 문 상인방과 경고판, 문틀에 걸린 접이문
    f.box({0,16.6,-30.4},{26,2.4,1.2},"frame",{.bevel=.12});f.box({0,15.1,-31.1},{18,2.6,.35},"caution",{.bevel=.06});for(double x=-8;x<8.1;x+=3.2)f.poly({{x-.9,13.9,-31.32},{x+.7,13.9,-31.32},{x+1.7,16.3,-31.32},{x+.1,16.3,-31.32}},"black",{0,0,-1});f.box({0,17,30.4},{18,1.8,1.2},"frame",{.bevel=.12});for(int g:{-1,1})f.box({g*52.,17,0},{1.2,1.8,22},"frame",{.bevel=.12});
    for(double a:{180.,0.})for(int g:{-1,1})FRAME(f,0,0,a,30){f.box({g*(a?33.:31.),13,1.35},{a?30.:34.,1.6,.25},"oxide",{.skip="-z"});}
    return{s,c,f,w,t,u};
}
inline vector<Mk> hangar_floor(){
    Mk c("RDG_HangarFloor","RDG_Conc_T",30),k=atl("RDG_HangarDebris"),u("RDG_HangarScrap","RDG_Rust_T",12);Rng r(31);for(int i=0;i<7;i++)for(int j=0;j<4;j++){double w=103./7,d=62./4;c.box({-51.5+(i+.5)*w,-.2,-31+(j+.5)*d},{w-.05,.5,d-.05},(i*3+j*5)%7==2?"Slab 77736A w":"Slab 837F75 w",{.bevel=.03,.skip="-y"});}c.box({0,.02,-37},{34,.1,12},"Slab 8C877B w",{.skip="-y"});for(int g:{-1,1})k.floor(g*13.4-.4,-30,g*13.4+.4,30,.08,"caution");
    for(int i=0;i<22;i++){double x=r.uniform(-16,16),z=r.uniform(-9,9),a=r.uniform(0,360),l=r.uniform(1.6,4.6);AT(u,P3{x,.12+r.uniform(0,.3),z},rotY(a)*rotX(r.uniform(-7,7)))both(u,{{-l/2,0,-l*.3},{l/2,.1,-l*.24},{l*.4,.05,l*.3},{-l*.3,0,l*.25}},"");if(i%3==0)AT(k,{x,.25,z+1},a+40)k.box({0,0,0},{l*1.3,.3,.3},"rust");}
    for(int i=0;i<16;i++){double x=r.uniform(-49,49),z=(i%2?1:-1)*r.uniform(20,28);AT(k,{x,.2,z},r.uniform(0,90))k.box({0,0,0},{r.uniform(.6,1.6),.35,r.uniform(.6,1.4)},i%3?"concD":"rust");}
    return{c,k,u};
}
// 정비고 안의 엄폐물: 8x8x8 정비대 화물, 8x6x12 불탄 차체, 14x6x10 지붕 잔해 쐐기, 6x3x4 엔진
inline Mk cube(int k){Mk m=wal("RDG_Cargo"+std::to_string(k));string c=k?"oxide":"orange",d=k?"oxideD":"rust";m.box({0,4,0},{7.8,8,7.8},k?"corrC":"corrC",{.skip="-y"});for(int a:{-1,1})for(int b:{-1,1})m.box({a*3.75,4,b*3.75},{.7,8,.7},c,{.bevel=.08,.skip="-y"});for(double y:{.35,7.7})for(double a:{0.,90.,180.,270.})FRAME(m,0,0,a,3.85)m.box({0,y,0},{7.4,.7,.5},c,{.bevel=.06});m.box({0,8,0},{7.2,.25,7.2},d,{.skip="-y"});FRAME(m,0,0,0,3.9){m.rect(-3.2,.9,3.1,6.4,"fold0",.06);m.rect(.1,.9,3.1,6.4,"fold1",.06);}FRAME(m,0,0,180,3.9)m.rect(-1.7,1,3.4,4.8,"ebox",.08);return m;}
// 불탄 표면: 조각마다 그을음이나 녹 색으로 바꾼다
inline void scorch(Mk& m,const Mk& src,int seed){Rng r(seed);for(auto& q:city::polys(src)){P3 lo,hi;city::bounds(q,lo,hi);P3 e=(lo+hi)*.5;double a=nature::fbm3({e.x*.45,e.y*.6,e.z*.4},3,seed*7);city::recolor(q,city::isGlass(q)?"black":a<.40?"black":a<.49?"dark":a<.6?"rustD":"rust");city::emit(m,q);}}
// 불탄 보급차 8x6x12: 엔진 덮개가 낮고 뒤가 높은 차체
inline vector<Mk> burnt(){
    Mk a=atl("RDG_Burnt"),b=atl("RDG_BurntSrc");const string C="Paint 7A5A48 r.9",D="Paint 1B1A19 r.6",G="Glass 14181A";static const city::Prof2 F={{.86,0},{.96,.05},{.995,.2},{1,.42},{1,.57},{.975,.82},{.93,.94},{.80,.985},{.5,1.},{0,1.}};
    city::carBody(b,{{-5.9,3.3,1.5,3.0,.02},{-5.6,3.62,1.2,3.4,.05},{-4.9,3.76,1.05,3.62,.08},{-2.8,3.8,1,3.86,.08},{-2.3,3.8,1,4.2,.06},{-1.2,3.8,1,5.7,.06},{-.5,3.8,1,5.98,.08},{4.7,3.8,1,6.02,.08},{5.5,3.7,1.05,5.86,.05},{5.85,3.5,1.2,5.5,.02}},F,5,[&](double z,int q,double slope)->string{if(slope>.8&&q>=5&&z>-2.9)return G;if(q==4&&z>-.7&&z<4.9&&std::abs(z-1.35)>.16&&std::abs(z-3.35)>.12)return G;return C;});
    for(int s:{-1,1}){for(double z:{-3.9,3.7}){city::arch(b,s*3.78,z,1.42,C);parts::tyre(b,{s*3.35,1.02,z},1.,.62,'x',"Steel 5A4A40 r.9");}for(double z:{-.75,1.35,3.35})b.hose({{s*3.7,1.1,z},{s*3.815,2.2,z},{s*3.815,3.4,z},{s*3.72,5.2,z}},.03,D,0,false,4);b.hose({{s*3.83,3.86,-.6},{s*3.83,3.86,4.9}},.05,C,0,false,5);b.cyl({s*2.5,2.55,-5.85},.42,.2,D,18,{.axis='z',.caps="-"});b.box({s*2.7,2.7,5.83},{.5,1.2,.1},D,{.03});b.box({s*3.88,3.3,.9},{.08,.14,.5},D,{.02});
        for(double z:{.2,2.6})b.hose({{s*2.3,6.16,z-.9},{s*2.3,6.16,z+.9}},.05,"Steel 5A4A40 r.9",0,false,5);}
    b.box({0,2.5,-5.86},{3.2,1.1,.2},D,{.05});for(int i=0;i<7;i++)b.box({-1.35+i*.45,2.5,-5.98},{.14,1.,.08},C,{.02});b.box({.1,1.42,-5.98},{6.4,.5,.3},C,{.1});b.box({0,1.5,5.95},{6.4,.5,.24},C,{.08});
    // 튀어 오른 엔진 덮개와 그 밑의 엔진, 뚫린 지붕
    AT(b,P3{.1,3.95,-2.75},rotX(16)*rotY(-3))b.box({0,.12,-1.35},{5.6,.09,2.7},C,{.03});b.box({0,3.75,-4},{3.4,.5,1.8},D,{.12});for(int i=0;i<4;i++)b.cyl({-1.1+i*.7,4.02,-4},.16,.3,"Steel 5A4A40 r.9",10);for(double z:{.6,1.5,2.4})b.beam({-2.2,6.13,z},{2.1,6.08,z+.2},.12,"Steel 5A4A40 r.9");
    Rng g(17);for(int i=0;i<16;i++){double t=g.uniform(0,2*PI);AT(b,P3{std::cos(t)*g.uniform(4.2,5.2),.1,std::sin(t)*g.uniform(5.5,6.8)},g.uniform(0,360))b.box({0,0,0},{g.uniform(.2,.8),.06,g.uniform(.15,.5)},C,{.bevel=-1});}
    scorch(a,b,13);return{a};
}
inline vector<Mk> slope_wreck(){ // 쐐기 14x6x10: +z 쪽이 높다
    Mk t("RDG_RoofFall","RDG_Metal_T",18),m=atl("RDG_RoofFallFrame");Rng r(5);t.prism({{-5,0},{5,0},{5,5.8},{-5,.25}},13.8,"");for(double x:{-6.4,-2.2,2.2,6.4}){m.beam({x,.4,-5.2},{x,6.15,5.1},.4,"rust",.3);}for(double z:{-3.,0.,3.})m.beam({-7,(z+5)*.58+.35,z},{7,(z+5)*.58+.35,z},.28,"frame");for(int i=0;i<5;i++){double x=r.uniform(-6,6);m.beam({x,5.4,4.9},{x+r.uniform(-1.5,1.5),7.2+r.random(),5.6},.22,"rust");}FRAME(m,0,0,0,5)for(double x:{-5.,0.,5.})m.box({x,2.6,.05},{.6,5.2,.3},"frame",{.skip="-z,-y"});return{t,m};
}
inline Mk engine(){Mk m=atl("RDG_Engine");m.box({0,.35,0},{6,.7,4},"frame",{.bevel=.08,.skip="-y"});m.cyl({-.3,1.75,0},1.25,4.4,"steel",14,{.axis='x'});m.cyl({2.1,1.75,0},1.45,.8,"frameL",14,{.axis='x'});m.cyl({-2.6,1.75,0},.9,.7,"soot",12,{.axis='x',.r2=1.2});for(double x:{-1.6,-.4,.8})m.cyl({x,1.75,0},1.36,.2,"brass",14,{.axis='x'});for(int s:{-1,1}){m.box({0,1.3,s*1.6},{4.6,1.4,.5},"oxide",{.1});m.beam({-2,2.6,s*.8},{1.8,2.7,s*.8},.25,"pipe");}return m;}
// 불탄 기체 다리(잔해): 받침 10x1x6 위
inline vector<Mk> stump(){Mk m=atl("RDG_Stump"),u("RDG_StumpBody","RDG_Rust_T",10);u.box({0,.5,0},{10,1,6},"",{.bevel=.15,.skip="-y"});m.box({0,1.8,0},{3.6,1.8,4.2},"soot",{.bevel=.3});m.cyl({0,3.6,0},1.1,3.4,"steel",12);for(int s:{-1,1}){m.box({s*1.5,4,0},{.6,4.4,2},"frame",{.bevel=.15});m.cyl({s*1.9,5.8,0},1.1,.5,"frameL",12,{.axis='x'});}u.box({.2,7.8,.1},{5.6,3.6,4},"",{.bevel=.5});m.box({-.6,9.7,0},{3.2,.7,2.6},"sootD",{.2});for(auto& p:{P3{2,9.4,1},P3{-2,9.6,-1.2},P3{.6,10,1.3}})m.beam(p,p+P3{p.x*.35,1.4,.3},.22,"rust");m.beam({3,8,-1},{4.6,5.6,-1.6},.3,"black");return{u,m};}
// 버려진 버스 8.5x8x32(y 1~9)
inline vector<Mk> bus(){Mk m=atl("RDG_Bus");scorch(m,city::bus(0),29);return{m};}
inline vector<Mk> tank_v(){Mk u("RDG_TankV","RDG_Metal_T",18),m=atl("RDG_TankVFit"),c("RDG_TankVBase","RDG_Conc_T",18);u.cyl({0,7.2,0},6,13.6,"",24,{.caps=""});u.cyl({0,14.5,0},6.1,1,"",24,{.r2=1.2,.caps="+"});c.cyl({0,.3,0},6.3,.6,"",24);for(double y:{.9,5.,9.4,13.9})m.cyl({0,y,0},6.12,.35,y>13?"red":"frame",24);for(double y=1;y<14;y+=1)m.beam({-.6,y,6.35},{.6,y,6.35},.12,"steel");for(int s:{-1,1})m.beam({s*.6,.4,6.35},{s*.6,15.4,6.35},.14,"steel");for(int i=0;i<12;i++){double a=rad(i*30);m.beam({5.8*std::cos(a),14,5.8*std::sin(a)},{5.8*std::cos(a),15.6,5.8*std::sin(a)},.12,"caution");double b=rad(i*30+30);m.beam({5.8*std::cos(a),15.6,5.8*std::sin(a)},{5.8*std::cos(b),15.6,5.8*std::sin(b)},.12,"caution");}m.cyl({0,1.6,-6.6},.5,1.6,"pipe",8,{.axis='z'});m.cyl({0,1.6,-7.4},.8,.25,"frame",10,{.axis='z'});return{u,m,c};}
inline vector<Mk> tank_h(){Mk u("RDG_TankH","RDG_Rust_T",12),m=atl("RDG_TankHFit");u.cyl({0,3.1,0},2.9,23.4,"",20,{.axis='x',.caps=""});for(int s:{-1,1}){u.cyl({s*12.3,3.1,0},s>0?2.9:1.6,1.2,"",20,{.axis='x',.r2=s>0?1.6:2.9});for(double x:{8.,3.}){m.box({s*x,.9,0},{1,1.8,5.6},"frame",{.bevel=.1,.skip="-y"});m.cyl({s*x,3.1,0},3,.4,"frame",20,{.axis='x',.caps=""});}}m.cyl({3,6.2,0},.8,.6,"frameL",10);m.beam({-9,5.9,0},{-9,7,0},.4,"pipe");m.beam({-9,7,0},{-14,7,0},.4,"pipe");m.beam({-14,7,0},{-14,0,0},.4,"pipe");return{u,m};}
// 전신주와 투광등
inline Mk pole(){Mk m=atl("RDG_Pole");m.cyl({0,12,0},.6,24,"wood",8,{.r2=.42});for(double y:{22.,20.4}){m.box({0,y,.5},{6.4,.45,.45},"woodD");for(double x:{-2.8,-1.4,1.4,2.8})m.cyl({x,y+.45,.5},.16,.5,"offwhite",6);}m.cyl({0,18.4,-1},.75,2.2,"steel",10);m.beam({-1.6,20.4,.5},{0,18.6,.2},.14,"frame");return m;}
inline Mk flood(){Mk m=atl("RDG_Flood");m.cyl({0,.4,0},.95,.8,"concD",8);m.cyl({0,11,0},.45,21.6,"frame",8,{.r2=.32});m.box({0,21.7,0},{4.4,.35,.5},"frame");for(double x:{-1.3,1.3}){m.box({x,22.4,-.2},{1.9,1.3,1},"frame",{.1});m.box({x,22.4,-.72},{1.6,1,.08},"lamp",{.skip="+z"});}m.box({.7,4.4,0},{.7,1.6,.9},"sage",{.08});return m;}
inline Mk flood_on(){Mk m=atl("RDG_Flood_Neon");for(double x:{-1.3,1.3})m.box({x,22.4,-.78},{1.6,1,.08},"warm",{.skip="+z"});return m;}
// 길가 등: 높이 14, 팔이 +z로 3
inline Mk roadlamp(){Mk m=atl("RDG_RoadLamp");m.box({0,.5,0},{1.4,1,1.4},"concD",{.bevel=.12,.skip="-y"});m.cyl({0,7.4,0},.28,13.4,"frame",8,{.r2=.2});m.beam({0,13.8,0},{0,14.4,3},.24,"frame");m.box({0,14.3,3.2},{.9,.4,2},"frameL",{.1});m.box({0,14.08,3.2},{.7,.06,1.6},"lamp",{.skip="+y"});return m;}
inline Mk roadlamp_on(){Mk m=atl("RDG_RoadLamp_Neon");m.box({0,14.03,3.2},{.72,.08,1.64},"warm",{.skip="+y"});return m;}
inline Mk post(){Mk m=atl("RDG_EdgePost");m.box({0,1.35,0},{.5,2.7,.35},"offwhite",{.bevel=.08,.skip="-y"});m.box({0,2.1,0},{.54,.5,.39},"red",{.skip="-y,+y"});m.box({0,2.62,0},{.52,.2,.37},"black");return m;}
// 터널 틀과 등
inline Mk portal(){Mk m=atl("RDG_TunnelFrame");for(int s:{-1,1}){m.box({s*10.7,9,0},{1.2,18,1.5},"frame",{.bevel=.12,.skip="-y"});m.box({s*10.7,1.4,0},{1.4,2.8,1.7},"caution",{.bevel=.1,.skip="-y"});for(double y:{5.,9.,13.})m.box({s*10.7,y,0},{1.35,.4,1.65},"frameL");m.beam({s*10.2,14.4,0},{s*7.2,17.5,0},.6,"frame");}m.box({0,17.7,0},{22,1.2,1.5},"frame",{.bevel=.12});for(double x=-9;x<9.5;x+=2.6)m.poly({{x-.7,17.2,.78},{x+.4,17.2,.78},{x+1.2,18.2,.78},{x+.1,18.2,.78}},"caution",{0,0,1});return m;}
inline Mk tunnel_rib(){Mk m=atl("RDG_TunnelRib");for(int s:{-1,1})m.box({s*10.75,8.8,0},{.7,17.6,.8},"frame",{.bevel=.08,.skip="-y"});m.box({0,17.4,0},{21.6,.7,.8},"frame",{.bevel=.08});for(int s:{-1,1})m.beam({s*10.4,13.6,0},{s*7.,17.2,0},.5,"frame");return m;}
inline Mk tunnel_lamp(){Mk m=atl("RDG_TunnelLamp");m.box({0,17.1,0},{2.4,.3,.9},"frameL",{.06});m.box({0,16.92,0},{2,.08,.6},"lamp",{.skip="+y"});m.beam({-10,16.4,-22},{-10,16.4,22},.2,"black");return m;}
inline Mk tunnel_on(){Mk m=atl("RDG_TunnelLamp_Neon");m.box({0,16.87,0},{2.04,.08,.64},"warm",{.skip="+y"});return m;}

// ------------------------------------------------------------ 본진(원점 (-252, 0, 0), 앞이 +x)
inline vector<Mk> base(){
    Mk c("RDG_Base","RDG_Conc_T",24),w=wal("RDG_BaseFit"),k=atl("RDG_BaseTrim"),s("RDG_BaseShed","RDG_Metal_T",18);c.box({0,.3,0},{64,.6,124},"",{.bevel=.2,.skip="-y"});c.box({-36,17,0},{6,34,130},"",{.bevel=.4,.skip="-y,-x"});for(int g:{-1,1}){c.box({-21,11,g*64.},{30,22,6},"",{.bevel=.35,.skip="-y"});c.box({40,6,g*26.},{8,12,18},"",{.bevel=.35,.skip="-y"});c.box({40,.6,g*26.},{8.5,1.2,18.5},"",{.bevel=.2,.skip="-y"});}
    FRAME(w,0,0,90,-33){for(double z:{-36.,0.,36.}){w.box({z,8.6,.12},{24,17,.24},"frame",{.skip="-z,-y"});for(int i=0;i<5;i++)w.rect(z-11.2+i*4.5,.6,4.4,15.4,i%2?"fold0":"fold1",.28);w.box({z,17.4,.5},{25,1,1},"frameL",{.skip="-z"});}for(double z:{-55.,-18.,18.,55.}){w.box({z,13,.3},{2.6,26,.6},"concD",{.bevel=.1,.skip="-z,-y"});w.rect(z-1.1,3,2.2,3.4,"ebox",.66);}for(double z:{-46.,-26.,-10.,10.,26.,46.})w.rect(z-2.6,22,5.2,3.2,"win4",.1);w.box({0,30,.2},{126,.8,.4},"concL",{.skip="-z"});}
    FRAME(k,0,0,90,-33)for(double z:{-36.,0.,36.})k.rect(z-11.8,16.1,23.6,.8,"stripe",.3);
    // 처마(충돌 없음)와 받침 기둥
    s.box({-28,20.6,0},{16.4,.7,96.4},"",{});k.box({-20,20.5,0},{.6,1.4,96.8},"frame");for(int g:{-1,1}){k.box({-28,20.5,g*48.3},{16.6,1.4,.6},"frame");k.box({-22,10,g*40.},{1.2,20,1.2},"frame",{.bevel=.12,.skip="-y"});k.box({-22,1.6,g*40.},{1.5,2.6,1.5},"caution",{.bevel=.1,.skip="-y"});k.beam({-22,15.5,g*40.},{-28,20,g*40.},.5,"frame");k.beam({-22,15.5,g*40.},{-22,20,g*34.},.5,"frame");}
    for(double z=-42;z<=42;z+=14)truss(k,{-33,18.8,z},{-20.3,18.8,z},1.2,4,.35,.2);
    for(int g:{-1,1}){FRAME(k,40,g*26,90,4)k.rect(-8.8,9.6,17.6,1.6,"stripe",.05);FRAME(k,40,g*26,270,4)k.rect(-8.8,9.6,17.6,1.6,"stripe",.05);k.box({40,12.15,g*26.},{8.2,.3,18.2},"concD",{.bevel=.08});for(int q:{-1,1})for(double z:{-6.,0.,6.})k.cyl({40+q*4.05,6,g*26.+z},.4,.3,"steel",6,{.axis='x'});}
    for(double x:{-10.,8.,24.}){k.floor(x-.25,-58,x+.25,58,.63,"paint");}for(int g:{-1,1}){k.floor(-30,g*20.-.25,31,g*20.+.25,.63,"paintY");k.floor(30.6,-60,31.6,60,.63,"stripe");for(double x:{-28.,-20.,-12.})FRAME(w,0,0,g>0?180:0,g>0?-61:-61){w.rect(g*x-1.8,8,3.6,4.6,"louver",.08);}}
    return{c,w,k,s};
}
// 경계 절벽의 닫힌 격납문. 원점은 바닥 가운데, 앞이 +z, 폭 20 높이 18
inline vector<Mk> gate(){
    Mk c("RDG_Gate","RDG_Conc_T",20),w=wal("RDG_GateDoor"),k=atl("RDG_GateTrim");for(int s:{-1,1})c.box({s*11.6,10,-4},{3.4,20,8},"",{.bevel=.3,.skip="-y,-z"});c.box({0,20.4,-4},{27,4.4,8},"",{.bevel=.3,.skip="-z"});c.box({0,.1,-4},{20,.2,8},"",{.skip="-y"});
    w.box({0,9,-6},{20,18.2,.8},"frame",{.skip="-z,-y"});for(int i=0;i<4;i++)w.rect(-9.6+i*4.8,.6,4.7,16.4,i%2?"fold0":"fold1",-5.5);for(double y:{4.,9.,14.})w.box({0,y,-5.4},{19.6,.6,.35},"frameL",{.skip="-z"});k.rect(-9.8,16.6,19.6,1.1,"stripe",-5.4);for(int s:{-1,1}){k.rect(s*11.6-1.5,2,3,2.6,"stripe",.06);k.box({s*8.4,18,-1},{2.2,.4,1},"frameL",{.06});k.box({s*8.4,17.78,-1},{1.8,.08,.7},"lamp",{.skip="+y"});}
    return{c,w,k};
}

// ------------------------------------------------------------ 송출 장비(M11)
// 콘솔 트레일러 14x7x6: 원점은 바닥 가운데, 열린 면이 +z
inline vector<Mk> trailer(){
    Mk m=wal("RDG_Trailer"),k=atl("RDG_TrailerFit");m.box({0,4.2,0},{13.6,5.4,5.6},"sage",{.bevel=.2});m.box({0,1.4,0},{13.2,.5,4.6},"frame",{.bevel=.08});FRAME(m,0,0,180,2.8){m.rect(-6.2,2.2,2.2,4,"door",.06);m.rect(-3.2,3.6,2.8,2.2,"louver",.06);m.rect(.6,2.4,2,3.2,"ebox",.06);m.rect(3.2,3.2,3,2.2,"gauge",.06);}
    FRAME(m,0,0,0,2.8){m.box({0,4.1,.08},{11.4,4,.16},"frame",{.skip="-z"});m.rect(-5.3,2.4,10.6,3.4,"dark",.18);for(int i=0;i<4;i++){m.box({-3.9+i*2.6,2.8,.3},{2.2,.8,.5},"sageD",{.bevel=.06});}m.box({0,6.6,1.3},{12,.2,2.8},"sageL",{.skip="-z"});}
    for(double x:{-4.4,-2.2,4.}){for(int s:{-1,1}){k.cyl({x,1,s*2.35},1,.9,"tire",12,{.axis='z'});k.cyl({x,1,s*2.82},.5,.12,"hub",8,{.axis='z'});}}k.beam({6.6,1.4,0},{9.6,1,0},.4,"frame");k.box({8.8,.5,0},{.4,1,.4},"steel");for(int s:{-1,1})for(double x:{-6.,6.3})k.beam({x,1.4,s*2.6},{x,0,s*2.9},.25,"steel");
    k.box({-3.8,7.3,0},{3.4,.9,2.8},"steel",{.12});k.cyl({-3.8,7.8,0},1,.14,"dark",12);for(double x:{2.,3.6,5.2})k.beam({x,6.9,-1.6},{x,13.4,-1.6},.12,"white");AT(k,P3{1.6,8.5,.8},rotY(200)*rotX(-24)){k.cyl({0,0,0},2,.4,"white",16,{.axis='z',.r2=1.5});k.beam({0,0,.2},{0,0,2},.14,"frame");}k.beam({1.6,6.9,.8},{1.6,8.3,.8},.3,"frame");
    craft::vanFit(k);return{m,k};
}
inline Mk trailer_glow(){Mk m=wal("RDG_Trailer_Neon");FRAME(m,0,0,0,2.8)for(int i=0;i<4;i++){m.rect(-4.9+i*2.6,3.4,2,1.9,i%2?"glassL":"warm",.24);}return m;}
inline vector<Mk> generator(){Mk m=wal("RDG_Generator"),k=atl("RDG_GeneratorFit");m.box({0,2.8,0},{8,4,4.8},"crane",{.bevel=.18});m.box({0,.45,0},{8.6,.9,5},"frame",{.bevel=.1,.skip="-y"});for(double a:{0.,180.})FRAME(m,0,0,a,2.4){m.rect(-3.6,1.4,3,2.8,"louver",.06);m.rect(.2,1.4,1.7,2.8,"door",.06);m.rect(2.2,1.6,1.5,2.4,"gauge",.06);}FRAME(m,0,0,90,4)m.rect(-1.8,1.3,3.6,3,"louver",.06);k.cyl({-2.4,5.6,.8},.35,1.8,"soot",8);k.cyl({-2.4,6.6,.8},.45,.3,"sootD",8);k.box({1.4,5,0},{3,.4,3},"craneD",{.1});for(int s:{-1,1})k.beam({s*3.2,4.8,-1.8},{s*3.2,5.4,-1.8},.25,"steel");k.beam({-3.2,5.4,-1.8},{3.2,5.4,-1.8},.2,"steel");craft::gensetFit(k,4.,2.4,.9,4.8);return{m,k};}
inline Mk reel(){Mk m=atl("RDG_Reel");for(int s:{-1,1}){m.cyl({s*1.05,1.6,0},1.6,.22,"wood",16,{.axis='x'});m.cyl({s*1.2,1.6,0},.4,.16,"steel",8,{.axis='x'});}m.cyl({0,1.6,0},1.12,1.9,"black",14,{.axis='x',.caps=""});ground_cable(m,{{0,0,1.2},{.5,0,3.5},{-.6,0,6}},.14);return m;}
// 이동식 접시: 지름 9, 삼각 받침. 앞이 -z 위쪽을 본다
inline vector<Mk> field_dish(){auto d=dish("RDG_FieldDish",4.6,9,false);Mk k=atl("RDG_FieldDishStand");k.cyl({0,2.4,0},.5,4.4,"frame",10);k.box({0,.4,0},{2.6,.8,2.6},"sageD",{.bevel=.1,.skip="-y"});for(double a:{30.,150.,270.})k.beam({0,3,0},{3.2*std::cos(rad(a)),0,3.2*std::sin(rad(a))},.35,"steel");Mk a("RDG_FieldDish_A","RDG_Dish_T",12),b=atl("RDG_FieldDish_F");auto tilt=[&](Mk& to,const Mk& from){to.push({0,5.4,.6},rotX(28)*rotY(-90));for(size_t i=0;i<from.f.size();i+=3){Pts p;vector<P3> n;vector<std::array<double,2>> u;for(int j=0;j<3;j++){auto& v=from.v[from.f[i+j]];p.push_back({v.p.x,v.p.y,v.p.z});n.push_back({v.n.x,v.n.y,v.n.z});u.push_back({v.u,v.v});}to.add(p,u,n);}to.pop();};tilt(a,d[0]);tilt(b,d[1]);k.beam({0,5.2,-.4},{0,8.2,-3.6},.2,"offwhite");k.cyl({0,8.4,-3.8},.4,.7,"offwhite",8);return{a,b,k};}
inline Mk case_stack(){Mk m=atl("RDG_Cases");m.box({0,.9,0},{3,1.8,2},"tarp",{.bevel=.12,.skip="-y"});m.box({.3,2.4,.1},{2.2,1.2,1.6},"sageD",{.1});AT(m,{2.7,.6,.3},24)m.box({0,0,0},{1.7,1.2,1.5},"greenD",{.bevel=.1,.skip="-y"});for(double x:{-1.,1.})m.box({x,.9,1.03},{.2,1.7,.06},"frame");return m;}

// ------------------------------------------------------------ 마른 풀. 반지름 R 안에 n포기
inline Mk grass(const string& name,double R,int n,uint32_t seed){Mk m=atl(name+"_Cut");Rng r(seed);for(int i=0;i<n;i++){double a=r.uniform(0,2*PI),d=R*std::sqrt(r.random());P3 p{d*std::cos(a),-.06,d*std::sin(a)};if(i%4)nature::tuft(m,p,r.uniform(1.1,2.7),r.uniform(.5,1.05),5,i%3?0xCDB27A:0xB3A268,seed*50+i);else{double h=r.uniform(1.1,1.9);nature::crown(m,p+P3{0,h*.55,0},{h*.95,h*.5,h*.95},16,h*.30,i%8?0xB0A66C:0xC2AC74,seed*50+i);nature::tuft(m,p,h*1.15,h*.8,7,0xB79C62,seed*70+i);}}return m;}
// 송전탑(원경)
inline Mk pylon(){Mk m=atl("RDG_Pylon");for(double a:{0.,90.,180.,270.})AT(m,{0,0,0},a){m.beam({9,0,9},{2.4,44,2.4},1,"frameL");m.beam({2.4,44,2.4},{1.4,72,1.4},.8,"frameL");for(int i=0;i<4;i++){double t=i/4.,u=(i+1)/4.,x=9-6.6*t,y=9-6.6*u;m.beam({-x,44*t,x},{y,44*u,y},.5,"frameL");m.beam({-y,44*u,y},{y,44*u,y},.5,"frameL");}}for(double y:{46.,58.,70.}){double w=y<50?17:y<60?14:10;m.beam({-w,y,0},{w,y,0},1,"frameL");for(int s:{-1,1})m.beam({s*w,y,0},{s*1.6,y+4,0},.6,"frameL");}return m;}
} // namespace ridge
