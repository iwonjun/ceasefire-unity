#pragma once
// 공장 지대 F-2 건물 여섯 가지. Factory_v1/plant.py를 옮겼다. 몸통 치수는 충돌 상자를 따르고, 높이 14 아래 장식은 벽에서 0.3 안쪽, 그 위는 1.5 안쪽이다.
#include "kit.hpp"

namespace factory {
using namespace kit;
inline int R0(double x){return (int)std::nearbyint(x);}
inline string num(const char* k,int i){return k+std::to_string(i);}
inline vector<double> arange(double a,double b,double s){vector<double> r;int n=(int)std::ceil((b-a)/s);for(int i=0;i<n;i++)r.push_back(a+i*s);return r;}
inline vector<double> linspace(double a,double b,int n){vector<double> r;for(int i=0;i<n;i++)r.push_back(a+(b-a)*i/(n-1));return r;}

inline const Book& book(){
    static Book b=[]{
        Book b;b.prefix="FAC";Cells W,A,G;auto w6=[](int i){return cell(i*64,864,64,96);};
        W={{"corrA",cell(0,0,512,192)},{"corrB",cell(512,0,512,192)},{"corrC",cell(0,192,512,192)},{"plate",cell(512,192,512,192)},{"brick_",cell(0,384,512,192)},{"panel",cell(512,384,512,192)},{"fire_",cell(0,576,512,192)},{"roofing",cell(512,576,512,192)},{"sashA",cell(0,768,512,96)},{"sashB",cell(512,768,512,96)}};
        for(int i=0;i<5;i++)W[num("win",i)]=w6(i);const char* w2[]={"off0","off1","louver","door","shutter","dock","fold0","fold1","grate","gauge","ebox"};for(int i=0;i<11;i++)W[w2[i]]=w6(5+i);
        for(int i=0;i<8;i++)A[num("sign",i)]=cell(i%4*256,i/4*64,256,64);A["board"]=cell(0,128,512,128);const char* a1[]={"hot","overhead","f2","nosmoke"};for(int i=0;i<4;i++)A[a1[i]]=cell(512+i*128,128,128,128);
        for(int i=0;i<12;i++)A[num("num",i)]=cell(i*84,256,84,96);A["stripe"]=cell(0,352,512,32);for(int i=0;i<4;i++){A[num("cont",i)]=cell(i*256,384,256,128);A[num("contd",i)]=cell(i*128,512,128,128);}
        const char* a2[]={"hazard","worn","tarpc","coils"};for(int i=0;i<4;i++)A[a2[i]]=cell(512+i*128,512,128,128);const char* a3[]={"coilw","tread","cover"};for(int i=0;i<3;i++)A[a3[i]]=cell(i*128,640,128,128);
        A["planks"]=cell(384,640,128,64);A["grating"]=cell(384,704,128,64);A["armor"]=cell(512,640,128,128);A["crate"]=cell(640,640,128,128);A["cabwin"]=cell(768,640,128,64);A["lagw"]=cell(768,704,128,64);A["craneb"]=cell(896,640,128,64);A["brickw"]=cell(896,704,128,64);
        A["bigF2"]=cell(0,768,256,192);A["zoneA"]=cell(256,768,128,128);A["zoneB"]=cell(384,768,128,128);A["zoneC"]=cell(512,768,128,128);A["crust"]=cell(640,768,256,192);A["arrow"]=cell(896,768,128,128);
        G={{"slab",cell(0,0,1024,512)},{"asphalt",cell(0,512,512,256)},{"floorp",cell(512,512,512,256)},{"pave",cell(0,768,512,256)},{"ballast",cell(512,768,512,256)}};
        b.sheets={{"WALL",W},{"ATL",A},{"GND",G}};
        skins(b.skin,FACTORY_SKINS);
        b.palette("white offwhite conc concD concL dark black frame frameL steel soot sootD oxide oxideD rust side sideD sage sageD sageL crane craneD caution orange red redD blue blueD green greenD pipe pipeL lag lagD brass brick brickD fire fireD stone glass glassL wood woodD tarp tire hub coil coilD paint paintY asph asphD slag gravel roof warm molten amber signG signB lamp");
        b.tiled={"corrA","corrB","corrC","plate","brick_","panel","fire_","roofing","sashA","sashB","slab","asphalt","floorp","pave","ballast","tread","cover","planks","grating","armor","coilw","lagw","brickw","stripe","tarpc","crust"};
        return b;
    }();
    return b;
}
// 뚫린 자리의 옆면(깊이 q)
inline void hole(Mk& m,double x,double y,double w,double h,double q,const string& side="concD",const string& sill=""){
    m.poly({{x,y,-q},{x,y,0},{x,y+h,0},{x,y+h,-q}},side,{1,0,0});m.poly({{x+w,y,0},{x+w,y,-q},{x+w,y+h,-q},{x+w,y+h,0}},side,{-1,0,0});m.poly({{x,y+h,0},{x+w,y+h,0},{x+w,y+h,-q},{x,y+h,-q}},side,{0,-1,0});
    if(y>.01)m.poly({{x,y,0},{x+w,y,0},{x+w,y,-q},{x,y,-q}},sill.empty()?side:sill,{0,1,0});
}
struct Hole{double x,y,w,h;};
using Holes=vector<Hole>;
// 구멍 난 벽. 구멍은 겹치지 않고 왼쪽부터 준다
inline void opened(Mk& m,double x0,double w,double y0,double h,const Holes& L,const string& wall,double off=0){
    double x=x0;for(auto& a:L){if(a.x>x)m.rect(x,y0,a.x-x,h,wall,0,x+512,y0+off);if(a.y>y0)m.rect(a.x,y0,a.w,a.y-y0,wall,0,a.x+512,y0+off);if(a.y+a.h<y0+h)m.rect(a.x,a.y+a.h,a.w,y0+h-a.y-a.h,wall,0,a.x+512,a.y+a.h+off);x=a.x+a.w;}
    if(x<x0+w)m.rect(x,y0,x0+w-x,h,wall,0,x+512,y0+off);
}
inline Holes cut(const Holes& L,double y,double h){Holes r;for(auto& a:L)r.push_back({a.x,y,a.w,h});return r;} // 같은 폭으로 높이만 바꾼다
inline void ibeam(Mk& m,double x,double y0,double h,double w=.9,double d=.3,const string& t="frame"){
    m.box({x,y0+h/2,d/2},{w,h,d},t,{.skip="-z,-y"});m.rect(x-w*.28,y0+2.6,w*.56,std::max(.1,h-3.4),t!="dark"?"dark":"black",d+.01);for(double y:{y0+1.4,y0+h-1.2})m.box({x,y,d+.03},{w,1.6,.06},t,{.skip="-z"});
}
// 큰 문 한 짝. kind: fold 접이문, dock 올림문, shutter 셔터
inline void door(Mk& m,Mk& d,double x,double w,double h,const string& kind,int n_=-1,double q=.9,bool guard=true){
    int n=std::max(1,R0(w/4));double cw=w/n;hole(m,x,0,w,h,q);
    if(kind=="fold"){for(int i=0;i<n;i++){m.rect(x+i*cw,0,cw,h*.52,"fold1",-q);m.rect(x+i*cw,h*.52,cw,h*.48,"fold0",-q);}for(int i=0;i<=n;i++)m.box({x+std::min(std::max(i*cw,.1),w-.1),h/2,-q+.08},{.16,h,.16},"sageD",{.skip="-z,-y,+y"});m.box({x+w/2,h-.25,-q+.2},{w,.5,.4},"frame",{.skip="-z,+x,-x"});}
    else if(kind=="shutter"){for(int i=0;i<n;i++)for(int j=0;j<2;j++)m.rect(x+i*cw,j*h/2,cw,h/2,"shutter",-q);m.box({x+w/2,.3,-q+.1},{w,.6,.2},"dark",{.skip="-z,-y"});}
    else for(int i=0;i<n;i++)for(int j=0;j<2;j++)m.rect(x+i*cw,j*h/2,cw,h/2,"dock",-q);
    if(guard){for(int s:{-1,1}){double X=x+w/2+s*(w/2+.35);m.box({X,h/2+.3,.13},{.7,h+.6,.26},"concD",{.skip="-z,-y"});m.box({X,1.5,.15},{.72,3,.3},"caution",{.skip="-z,-y"});for(double y:{.9,2.1})m.box({X,y,.155},{.74,.5,.3},"black",{.skip="-z,-y"});}
        m.box({x+w/2,h+.35,.15},{w+1.4,.7,.3},"frame",{.skip="-z"});m.box({x+w/2,h+1.7,.13},{1.5,.45,.26},"dark",{.skip="-z"});m.box({x+w/2,h+1.42,.2},{1.2,.12,.2},"lamp",{.skip="-z"});}
    if(n_>=0)d.rect(x+w+.1,6.4,2.6,3,num("num",n_),.31);
}
inline void vent(Mk& m,double x,double y,double w=4,double h=4){m.box({x,y+h/2,.08},{w+.4,h+.4,.16},"frame",{.skip="-z,+z"});m.rect(x-w/2,y,w,h,"louver",.1);}
inline void fan(Mk& m,double x,double y,double r=1.9){
    m.box({x,y,.1},{r*2.4,r*2.4,.2},"frameL",{.skip="-z"});m.cyl({x,y,.22},r,.16,"dark",16,{.axis='z',.caps="+"});m.cyl({x,y,.26},r,.1,"steel",16,{.axis='z',.r2=r*.97,.caps=""});
    for(int k=0;k<4;k++){double a=rad(90*k+20),c=std::cos(a),s=std::sin(a);m.poly({{x+c*.3-s*.15,y+s*.3+c*.15,.305},{x+c*r*.9-s*.5,y+s*r*.9+c*.5,.31},{x+c*r*.9+s*.4,y+s*r*.9-c*.4,.305},{x+c*.3+s*.2,y+s*.3-c*.2,.305}},"steel",{0,0,1});}
    m.cyl({x,y,.3},.4,.06,"frame",8,{.axis='z',.caps="+"});
}
inline void band(Mk& m,double W,double y,double h,const string& sash,const vector<double>& C,Rng& r,const string& t="frame"){
    (void)W;for(size_t i=0;i+1<C.size();i++){double a=C[i]+.5,b=C[i+1]-.5;m.box({(a+b)/2,y+h/2,.06},{b-a,h+.5,.12},t,{.skip="-z,+z"});m.rect(a+.15,y,b-a-.3,h,sash,.09,1024+4*r.below(8),0);m.box({(a+b)/2,y-.2,.15},{b-a,.35,.3},t,{.skip="-z"});}
}
inline void pipe_run(Mk& m,double W,double y,double z,double q,const string& t,int seg=8,double step=10){
    m.cyl({0,y,z},q,W,t,seg,{.axis='x'});int n=std::max(2,int(W/step));
    for(int i=0;i<=n;i++){double x=-W/2+W*i/n;x=std::min(std::max(x,-W/2+.6),W/2-.6);m.cyl({x,y,z},q+.14,.3,"frameL",seg,{.axis='x'});if(i%2==0){m.box({x+.7,y-q-.1,z/2},{.3,.25,z+q},"frame",{.skip="-z"});m.beam({x+.7,y-q-1.4,.05},{x+.7,y-q-.15,z},.18,"frame");}}
}
inline void riser(Mk& m,double x,double y0,double y1,double q,const string& t="pipe",int seg=8){double z=.3-q;m.cyl({x,(y0+y1)/2,z},q,y1-y0,t,seg,{.caps="+"});for(double y:arange(y0+1.5,y1,5))m.cyl({x,y,z},q+.02,.3,"frame",seg);}
// 처마 판과 낮은 지붕 장식. 윗면은 기체가 서므로 높이 0.3을 넘는 것은 가장자리에만 둔다
inline void roof(Mk& m,double X,double Z,double H,bool vents=true,const string& trim="frameL"){
    m.box({0,H+.5,0},{X+1,1,Z+1},trim,{.08,"","roofing",trim});double T=H+1;
    for(int a=0;a<360;a+=90){double w=a%180?Z:X,d=a%180?X:Z;FRAME(m,0,0,a,d/2+.5)m.box({0,H+.32,0},{w+1.1,.3,.16},"frame",{.skip="-z"});}
    int n=int(std::floor(X/12));for(int i=0;i<n;i++){double x=(i-(n-1)/2.)*X/n;m.box({x,T+.1,0},{3.4,.2,Z*.52},"frame",{.skip="-y"});for(double z:linspace(-Z*.19,Z*.19,4))m.box({x,T+.16,z},{3,.2,Z*.11},"glassL",{.skip="-y"});}
    if(vents)for(int i=0;i<=n;i++){double x=(double(i)/n-.5)*(X-5);m.cyl({x,T+.3,Z/2-1.6},.75,.6,"steel",10,{.caps=""});m.cyl({x,T+1,Z/2-1.6},1,.9,"steel",10,{.r2=.35});}
    for(int s:{-1,1})m.box({s*(X/2-.1),T+.12,0},{.5,.24,Z},trim,{.skip="-y"});
}
inline vector<double> cols_of(double W,double step){int n=std::max(2,R0(W/step));vector<double> c;for(int i=0;i<=n;i++)c.push_back(-W/2+W*i/n);return c;}
inline double cl(double x,double W,double e=.45){return std::min(std::max(x,-W/2+e),W/2-e);}
struct Bld{double x,z,H,X,Z;};
struct Face{string name;double yaw,W,D;};
inline vector<Face> faces(const Bld& b,int front){static const char* n[]={"front","right","back","left"};vector<Face> r;for(int k=0;k<4;k++){int y=(front+90*k)%360;r.push_back({n[k],(double)y,y%180?b.Z:b.X,(y%180?b.X:b.Z)/2});}return r;}

inline void mill(Mk& m,Mk& d,const Bld& b,int front,int no,Rng& r){ // 압연동: 벽돌 굽, 긴 창 띠, 벽을 따라 도는 큰 관
    double H=b.H;
    for(auto& q:faces(b,front)){double W=q.W;bool fr=q.name=="front",bk=q.name=="back",ri=q.name=="right";
        FRAME(m,0,0,q.yaw,q.D)FRAME(d,b.x,b.z,q.yaw,q.D){
            auto C=cols_of(W,W>36?10:9);int n=(int)C.size()-1;vector<int> ds;if(fr){if(n>3)ds={n/2-(n%2==0),n/2+1};else ds={1};}else if(bk)ds={n/2};else if(ri)ds={1};double dw=7.2,dh=10.6;Holes L;for(int i:ds)L.push_back({(C[i]+C[i+1])/2-dw/2,0,dw,dh});
            opened(m,-W/2,W,0,3.2,cut(L,0,3.2),"brick_");opened(m,-W/2,W,3.2,H-3.2,cut(L,3.2,dh-3.2),"corrA");
            for(size_t j=0;j<L.size();j++)door(m,d,L[j].x,L[j].w,dh,bk?"shutter":"dock",fr&&j==0?no:-1);
            {double p=-W/2;for(size_t j=0;j<=L.size();j++){double e=j<L.size()?L[j].x-.7:W/2;if(L.empty())e=W/2;m.box({(p+e)/2,3.3,.14},{e-p,.4,.28},"concL",{.skip="-z"});if(j<L.size())p=L[j].x+L[j].w+.7;}}
            for(double x:C)ibeam(m,cl(x,W),0,H);band(m,W,H-6.2,4.4,"sashA",C,r);m.box({0,H-.5,.2},{W,.9,.4},"frame",{.skip="-z"});
            for(int i=0;i<n;i++){if(std::count(ds.begin(),ds.end(),i))continue;double x=(C[i]+C[i+1])/2;
                if((i+no)%3==0)fan(m,x,8.6);else if((i+no)%3==1)vent(m,x,4.6);else if(!ri)m.rect(x-2,.2,4,6,fr?"door":"ebox",.06);else vent(m,x,5,3,5);}
            if(bk||ri)pipe_run(m,W-1.5,15.3,.95,.55,"pipe");
            if(fr)d.rect(n%2?-5.6:-W/2+1.6,H>20?12:11.6,11.2,2.8,"sign0",.32);
        }}
    roof(m,b.X,b.Z,H);
}
inline void maint(Mk& m,Mk& d,const Bld& b,int front,int no,Rng&){ // 정비동: 초록 골강판, 넓은 접이문, 위험 줄무늬
    double H=b.H;
    for(auto& q:faces(b,front)){double W=q.W;bool fr=q.name=="front",bk=q.name=="back",ri=q.name=="right";
        FRAME(m,0,0,q.yaw,q.D)FRAME(d,b.x,b.z,q.yaw,q.D){
            Holes L;if(fr){if(W>45)L={{-W/2+4.2,0,16,12},{W/2-20.2,0,16,12}};else L={{-8,0,16,11.6}};}else if(bk)L={{-4,0,8,10}};else if(!ri)L={{-6,0,12,11}};
            opened(m,-W/2,W,0,2.4,cut(L,0,2.4),"panel");{Holes U;for(auto& a:L)U.push_back({a.x,2.4,a.w,a.h-2.4});opened(m,-W/2,W,2.4,H-2.4,U,"corrC");}
            for(auto& a:L){door(m,d,a.x,a.w,a.h,bk?"shutter":"fold");if(fr)d.rect(a.x,a.h+.72,a.w,.8,"stripe",.16);}
            auto C=cols_of(W,W>45?12.5:9);auto in=[&](double x){for(auto& a:L)if(a.x-.8<x&&x<a.x+a.w+.8)return true;return false;};for(double x:C)if(!in(x))ibeam(m,cl(x,W),0,H,.8,.28,"sageD");
            for(size_t i=1;i+1<C.size();i++)if(in(C[i]))m.box({C[i],H-2,.14},{.8,4,.28},"sageD",{.skip="-z"});
            m.box({0,H-5.7,.13},{W,.5,.26},"sageD",{.skip="-z"});m.box({0,H-.5,.2},{W,.9,.4},"sageD",{.skip="-z"});
            for(size_t i=0;i+1<C.size();i++){double x=(C[i]+C[i+1])/2;m.box({x,H-3.2,.06},{6.6,3.4,.12},"frame",{.skip="-z,+z"});for(int k=0;k<2;k++)m.rect(x-3.1+3.1*k,H-4.6,3.1,2.8,num("win",(int(i)+k)%3),.09);}
            if(fr){if(W>45)d.rect(-4.2,6,2.6*1.05,3,num("num",no),.06);else d.rect(-W/2+2,6,2.7,3,num("num",no),.06);d.box({0,15.1,.17},{11,2.7,.34},"dark",{.skip="-z,+z"});d.rect(-5.3,13.9,10.6,2.45,"sign1",.36);}
            if(ri||bk){double e=ri?W/4:W/3;for(double x:{-e,e}){vent(m,x,4);m.rect(x+3,.2,3.4,5.6,x>0?"door":"gauge",.06);}m.box({0,15.2,.8},{std::min(W-6,26.),1.8,1.5},"steel",{.1,"-z"});for(int x=-10;x<11;x+=5)m.box({(double)x,15.2,.82},{.25,1.95,1.66},"frame",{.skip="-z"});}
        }}
    roof(m,b.X,b.Z,H,false,"sageD");
}
inline void saw(Mk& m,Mk& d,const Bld& b,int front,int no,Rng& r){ // 자재동: 붉은 골강판, 톱니 모양 창
    double H=b.H;
    for(auto& q:faces(b,front)){double W=q.W;bool fr=q.name=="front",bk=q.name=="back";
        FRAME(m,0,0,q.yaw,q.D)FRAME(d,b.x,b.z,q.yaw,q.D){
            auto C=cols_of(W,10);int n=(int)C.size()-1;double bw=W/n;vector<int> on;if(fr)on={0,n-1};else if(bk)on={n/2};Holes L;for(int i:on)L.push_back({C[i]+bw/2-3.6,0,7.2,9.6});
            opened(m,-W/2,W,0,2.4,cut(L,0,2.4),"panel");opened(m,-W/2,W,2.4,H-2.4,cut(L,2.4,9.6-2.4),"corrB");for(size_t j=0;j<L.size();j++)door(m,d,L[j].x,L[j].w,L[j].h,j%2?"shutter":"dock",j==0&&fr?no:-1);
            double y0=H-6.4,hh=5.4;for(int i=0;i<n;i++){double a=C[i]+.7,c=C[i+1]-.7;Axes A{{a,y0,.1},{1,0,0},{0,1,0}};m.poly({{a,y0,.1},{c,y0,.1},{c,y0+hh,.1}},"sashB",{0,0,1},&A,1024+4*r.below(8),0);m.beam({a,y0,.14},{c,y0,.14},.34,"oxideD");m.beam({a,y0+.1,.14},{c,y0+hh,.14},.5,"oxideD",.3);m.beam({c,y0,.14},{c,y0+hh,.14},.34,"oxideD");}
            for(double x:C)ibeam(m,cl(x,W),0,H,.8,.28,"oxideD");m.box({0,H-.4,.2},{W,.8,.4},"oxideD",{.skip="-z"});
            if(fr){m.rect(-2,.2,4,6,"door",.06);d.box({0,9.75,.15},{11.1,3,.3},"dark",{.skip="-z,+z"});d.rect(-5.4,8.4,10.8,2.7,"sign2",.31);}
            else if(!bk){vent(m,0,4.4,5,4);for(int s:{-1,1})m.rect(s*9-1.9,.4,3.8,5.6,s>0?"ebox":"grate",.05);riser(m,W/2-2.2,0,H-.6,.7,"pipe");}
            else for(int s:{-1,1})fan(m,s*W*.33,7.6,1.7);
        }}
    roof(m,b.X,b.Z,H,true,"oxideD");
}
inline void office(Mk& m,Mk& d,const Bld& b,int front,int no,Rng& r){ // 사무동: 벽돌 3층, 콘크리트 띠, 현관 지붕
    double H=b.H,g=5.6,fh=(H-g-.8)/2;
    for(auto& f:faces(b,front)){double W=f.W;bool fr=f.name=="front";
        FRAME(m,0,0,f.yaw,f.D)FRAME(d,b.x,b.z,f.yaw,f.D){
            int n=R0(W/5.7);double bw=W/n,ww=3.6,wh=3.7,q=.6;int mid=n/2;
            for(int k=0;k<3;k++){double y0=k==0?0:k==1?g:g+fh,h=k?fh:g,y=y0+1.1;Holes L;for(int i=0;i<n;i++){double x=-W/2+(i+.5)*bw;if(k==0&&fr&&i==mid)L.push_back({x-2.4,0,4.8,4.4});else L.push_back({x-ww/2,y,ww,wh});}
                opened(m,-W/2,W,y0,h,L,k?"brick_":"panel");
                for(auto& a:L){if(a.y==0){hole(m,a.x,0,a.w,a.h,.9);for(int j=0;j<2;j++)m.rect(a.x+j*2.4,0,2.4,a.h,"off1",-.9);m.box({a.x+a.w/2,4.7,.16},{a.w+4,.45,.32},"frame",{.skip="-z"});continue;}
                    hole(m,a.x,a.y,a.w,a.h,q,"concD","concL");m.rect(a.x,a.y,a.w,a.h,r.random()<.55?"off0":"off1",-q);m.box({a.x+a.w/2,a.y-.18,.14},{a.w+.6,.36,.28},"concL",{.skip="-z"});m.box({a.x+a.w/2,a.y+a.h+.22,.1},{a.w+.6,.44,.2},"concL",{.skip="-z"});
                    if(a.y>13.4&&r.random()<.35)m.box({a.x+a.w/2+2.6,a.y+1,.6},{1.7,1.4,1.2},"offwhite",{.skip="-z",.faces={{"+z","louver"}}});}}
            for(double y:{g,H-.5})m.box({0,y,.15},{W+.1,.7,.3},"concL",{.skip="-z"});for(double x:{-W/2,W/2})m.box({cl(x,W,.6),H/2,.13},{1.2,H,.26},"concL",{.skip="-z,-y"});if(!fr)m.box({0,.5,.13},{W,1,.26},"concD",{.skip="-z,-y"});
            if(fr){double x=-W/2+(mid+.5)*bw;d.box({x,6,.15},{8.6,2.1,.3},"dark",{.skip="+z"});d.rect(x-4.15,5.05,8.3,1.9,"sign3",.31);d.rect(W/2-4.4,1.6,2.7,3,num("num",no),.06);}
            if(f.name=="left")riser(m,-W/2+1.9,0,H-1,.45,"frameL");
        }}
    roof(m,b.X,b.Z,H,false,"concL");
}
inline void power(Mk& m,Mk& d,const Bld& b,int front,int no,Rng&){ // 동력동: 벽돌, 높은 세로창, 콘크리트 기둥
    double H=b.H;
    for(auto& f:faces(b,front)){double W=f.W;bool fr=f.name=="front";
        FRAME(m,0,0,f.yaw,f.D)FRAME(d,b.x,b.z,f.yaw,f.D){
            auto C=cols_of(W,8.4);int n=(int)C.size()-1,big=fr?n/2:f.name=="left"?0:-1;double bw=W/n;Holes L;for(int i=0;i<n;i++){double x=C[i]+bw/2;if(i==big)L.push_back({x-3.1,0,6.2,9.6});else L.push_back({x-2,4.6,4,15});}
            opened(m,-W/2,W,0,H,L,"brick_");
            for(int i=0;i<n;i++){auto& a=L[i];if(i==big){door(m,d,a.x,a.w,a.h,"fold");double x=a.x+a.w/2;m.box({x,15.6,.08},{4.6,8,.16},"concL",{.skip="-z,+z"});m.rect(x-2,11.8,4,3.8,"win1",.1);m.rect(x-2,15.6,4,3.8,"win2",.1);continue;}
                hole(m,a.x,a.y,a.w,a.h,.7,"brickD","concL");for(int k=0;k<3;k++)m.rect(a.x,a.y+5*k,a.w,5,num("win",(i+k)%4),-.7);for(int k:{1,2})m.box({a.x+a.w/2,a.y+5*k,-.6},{a.w,.3,.2},"frame",{.skip="-z,+x,-x"});m.box({a.x+a.w/2,a.y-.25,.14},{a.w+.8,.5,.28},"concL",{.skip="-z"});m.box({a.x+a.w/2,a.y+a.h+.4,.14},{a.w+.8,.8,.28},"concL",{.skip="-z"});}
            for(double x:C)m.box({cl(x,W,.8),H/2,.14},{1.6,H,.28},std::abs(x)<W/2-1?"brickD":"concD",{.skip="-z,-y"});m.box({0,H-2.8,.15},{W,.7,.3},"concL",{.skip="-z"});m.box({0,H-.5,.25},{W+.3,.9,.5},"concL",{.skip="-z"});
            auto foot=[&](double p,double e){m.box({(p+e)/2,1.2,.1},{e-p,2.4,.2},"concD",{.skip="-z,-y"});};if(big>=0){foot(-W/2,L[big].x-.7);foot(L[big].x+6.9,W/2);}else foot(-W/2,W/2);
            if(fr){d.rect(-6.4,H-5.7,12.8,2.6,"sign4",.3);d.rect(L[big].x+7.6,5.4,2.7,3,num("num",no),.32);}
            if(f.name=="right")pipe_run(m,W-2,21.4,.9,.5,"pipe",8,9);
        }}
    roof(m,b.X,b.Z,H,true,"concD");
}
inline void storage(Mk& m,Mk& d,const Bld& b,int front,int no,Rng& r){ // 저장동: 아래 콘크리트, 위 골강판
    double H=b.H,k0=8;
    for(auto& f:faces(b,front)){double W=f.W;bool fr=f.name=="front";
        FRAME(m,0,0,f.yaw,f.D)FRAME(d,b.x,b.z,f.yaw,f.D){
            auto C=cols_of(W,W>40?12.5:11.6);int n=(int)C.size()-1;double bw=W/n;Holes L;for(int i=0;i<n;i++)if(fr||(f.name=="left"&&i==n/2))L.push_back({C[i]+bw/2-4,0,8,7.4});
            opened(m,-W/2,W,0,k0,L,"panel");m.rect(-W/2,k0,W,H-k0,"corrA");
            for(size_t j=0;j<L.size();j++){double a=L[j].x,c=8,e=7.4;hole(m,a,0,c,e,.9);for(int i=0;i<2;i++)for(int v=0;v<2;v++)m.rect(a+4*i,e/2*v,4,e/2,"dock",-.9);for(int s:{-1,1}){m.box({a+4+s*4.4,3.7,.14},{.8,7.4,.28},"dark",{.skip="-z,-y"});m.box({a+4+s*4.4,1,.15},{.82,2,.3},"caution",{.skip="-z,-y"});}if(fr&&j==0)d.rect(a+4-.9,7.55,1.8,2,num("num",(no+int(j))%12),.34);}
            m.box({0,k0+.1,.16},{W,.6,.32},"concL",{.skip="-z"});for(double x:C)ibeam(m,cl(x,W),k0,H-k0,.7,.25,"sideD");auto foot=[&](double x){m.box({cl(x,W,.7),k0/2,.14},{1.4,k0,.28},"concD",{.skip="-z,-y"});};if(fr){foot(C[0]);foot(C.back());}else for(double x:C)foot(x);m.box({0,H-.5,.2},{W,.9,.4},"sideD",{.skip="-z"});
            band(m,W,H-4.2,2.4,"sashA",C,r,"sideD");
            if(f.name=="back"||f.name=="right"){for(double x:{-W/4,W/4})vent(m,x,2.4,4,3.6);riser(m,-W/2+3,0,H-.7,.8,"lag");}
        }}
    roof(m,b.X,b.Z,H,true,"sideD");
}
} // namespace factory
