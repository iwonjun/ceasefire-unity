#pragma once
// 시가지 C-7 건물. City_v1/buildings.py를 옮겼다. 몸통 치수와 옥상 물건은 충돌 부품을 그대로 따른다.
#include "kit.hpp"

namespace city {
using namespace kit;
inline int R0(double x){return (int)std::nearbyint(x);}
inline bool blackout=false; // 정전된 도시: 불 켜진 창을 그리지 않는다

inline const Book& book(){
    static Book b=[]{
        Book b;b.prefix="CTY";Cells W,A,G;
        W={{"brickA",cell(0,0,512,192)},{"brickB",cell(512,0,512,192)},{"stone",cell(0,192,512,192)},{"panel",cell(512,192,512,192)},{"plaster",cell(0,384,512,192)},{"roofing",cell(512,384,512,192)},{"corrA",cell(0,576,512,192)},{"corrB",cell(512,576,512,192)},{"glassA",cell(0,768,512,96)},{"glassB",cell(512,768,512,96)}};
        for(int i=0;i<10;i++)W["win"+std::to_string(i)]=cell(i*64,864,64,96);
        const char* w2[]={"shopA","shopB","shutter","louver","door","dock"};for(int i=0;i<6;i++)W[w2[i]]=cell(640+i*64,864,64,96);
        for(int i=0;i<12;i++)A["shop"+std::to_string(i)]=cell(i%4*256,i/4*64,256,64);
        for(int i=0;i<8;i++)A["blade"+std::to_string(i)]=cell(i*64,192,64,192);
        A["hwyA"]=cell(512,192,256,192);A["hwyB"]=cell(768,192,256,192);for(int i=0;i<4;i++)A["ad"+std::to_string(i)]=cell(i*256,384,256,128);
        const char* a1[]={"noentry","check","detour","c7"};for(int i=0;i<4;i++)A[a1[i]]=cell(i*128,512,128,128);A["clockface"]=cell(516,516,120,120);A["hazard"]=cell(640,512,128,128);A["awning"]=cell(768,512,128,128);A["worn"]=cell(896,512,128,128);
        for(int i=0;i<3;i++)A["cont"+std::to_string(i)]=cell(i*256,640,256,128);A["contd0"]=cell(768,640,128,128);A["contd1"]=cell(896,640,128,128);A["bus0"]=cell(0,768,512,64);A["bus1"]=cell(0,832,512,64);A["busf"]=cell(512,768,128,128);A["grille"]=cell(640,768,128,128);A["tarpc"]=cell(768,768,128,128);A["armor"]=cell(896,768,128,128);
        const char* a2[]={"planks","leafA_","leafB_","leafC_","cover","tread"};for(int i=0;i<6;i++)A[a2[i]]=cell(i*128,896,128,64);
        G={{"asphalt",cell(0,0,1024,512)},{"walk",cell(0,512,512,256)},{"plaza",cell(512,512,512,256)},{"dirtg",cell(0,768,512,256)},{"slab",cell(512,768,512,256)}};
        b.sheets={{"WALL",W},{"ATL",A},{"GND",G}};
        skins(b.skin,CITY_SKINS);
        b.palette("white offwhite stone stoneD conc concD concL dark frame frameL steel black glass glassL roof roofD brick brickD tan cream sage slate navy wine rust rustD wood woodD caution orange crane red olive oliveD oliveL sand sandD tarp tire hub busA busB busW lampOff leafA leafB leafC bark soil dirt hedge copper gold clock paint paintY asph asphD curb warm amber signG signB plum");
        b.tiled={"brickA","brickB","stone","panel","plaster","roofing","corrA","corrB","glassA","glassB","asphalt","walk","plaza","dirtg","slab","cover","tread","planks","armor","leafA_","leafB_","leafC_"};
        return b;
    }();
    return b;
}
inline string num(const char* k,int i){return k+std::to_string(i);}

inline string pick(Rng& r,bool white=false,double lit=.05){int k=r.weighted({5,3,1.5,0,2.5});if(r.random()<lit&&!blackout)k=3;return num("win",k+(white?5:0));}

// 뚫린 자리의 옆면. bottom이 비면 바닥은 그리지 않는다
inline void jamb(Mk& m,double x,double y,double w,double h,double q,const string& side,const string& bottom="",const string& up=""){
    m.poly({{x,y+h,-q},{x,y+h,0},{x,y,0},{x,y,-q}},side,{1,0,0});m.poly({{x+w,y+h,0},{x+w,y+h,-q},{x+w,y,-q},{x+w,y,0}},side,{-1,0,0});
    m.poly({{x,y+h,-q},{x+w,y+h,-q},{x+w,y+h,0},{x,y+h,0}},up.empty()?side:up,{0,-1,0});if(!bottom.empty())m.poly({{x,y,0},{x+w,y,0},{x+w,y,-q},{x,y,-q}},bottom,{0,1,0});
}
struct Pun{double bay=8,ww=4.4,wh=4.2,sill=1,d=.7;string trim="concL";bool white=false;double lit=.05;bool sills=true;double off=0;string reveal="stoneD";double blank=0;};
inline std::pair<int,double> punched(Mk& m,double W,double y0,int nf,double fh,const string& wall,Rng& r,Pun o){
    int n=std::max(1,R0(W/o.bay));double bw=W/n,H=nf*fh,e=(bw-o.ww)/2;
    for(int i=0;i<=n;i++){double a=-W/2+(i==0?0:i*bw-e),b=-W/2+(i==n?W:i*bw+e);m.rect(a,y0,b-a,H,wall,0,a+512,y0+o.off);}
    for(int i=0;i<n;i++){
        double x=-W/2+i*bw+e;
        for(int f=0;f<=nf;f++){double a=y0+(f==0?0:(f-1)*fh+o.sill+o.wh),b=y0+(f==nf?H:f*fh+o.sill);if(b-a>1e-6)m.rect(x,a,o.ww,b-a,wall,0,x+512,a+o.off);}
        for(int f=0;f<nf;f++){double y=y0+f*fh+o.sill,q;if(r.random()<o.blank){m.rect(x,y,o.ww,o.wh,wall,-.25);q=.25;}else{m.rect(x,y,o.ww,o.wh,pick(r,o.white,o.lit),-o.d);q=o.d;}
            jamb(m,x,y,o.ww,o.wh,q,o.reveal,o.trim);if(o.sills)m.box({x+o.ww/2,y-.2,.13},{o.ww+.7,.4,.26},o.trim,{.skip="-z"});}
    }
    return{n,bw};
}
inline void ribbon(Mk& m,double W,double y0,int nf,double fh,const string& glass,const string& band,Rng& r,double prot=.3){
    for(int f=0;f<nf;f++){double k=glass=="glassB"?r.below(12)*32./12:r.below(8)*4.;m.rect(-W/2,y0+f*fh,W,fh,glass,0,512+k,0);if(!band.empty())m.box({0,y0+f*fh+.75,prot/2},{W,1.5,prot},band,{.skip="-z"});}
}
inline void lobby(Mk& m,double W,double g,const string& wall,Rng& r,double bay=9,bool canopy=true,const string& trim="concL",bool door=true){
    int n=std::max(2,R0(W/bay));double bw=W/n,p=1.6,h=g-1.8;
    for(int i=0;i<=n;i++){double a=-W/2+(i==0?0:i*bw-p/2),b=-W/2+(i==n?W:i*bw+p/2);m.rect(a,0,b-a,h,wall);m.box({(a+b)/2,.7,.13},{b-a+.2,1.4,.26},"stoneD",{.skip="-z,-y"});}
    m.rect(-W/2,h,W,g-h,wall);m.box({0,h+.3,.14},{W,.6,.28},trim,{.skip="-z"});m.box({0,g-.25,.15},{W+.2,.5,.3},trim,{.skip="-z"});
    for(int i=0;i<n;i++){double x=-W/2+i*bw+p/2,w=bw-p;bool mid=i==n/2;m.rect(x,0,w,h,"glassB",-.9,512+r.below(4)*8,0);m.rect(x,0,w,1.1,"dark",-.8);jamb(m,x,0,w,h,.9,"stoneD");
        if(mid&&door){for(int k:{-1,1})m.rect(x+w/2+(k-1)*1.1,.5,2.2,4.6,"win0",-.7);m.box({x+w/2,5.4,-.4},{5,.5,.9},"frame",{.skip="-z"});
            if(canopy){m.box({x+w/2,h+.3,.5},{bw+1,.5,1},"frame",{.08,"-z"});for(int s:{-1,1})m.beam({x+w/2+s*bw/2,h+.5,.85},{x+w/2+s*bw/2,h+1.7,.1},.16,"steel");}}}
}
inline void storefront(Mk& m,Mk& d,double W,double g,const string& wall,Rng& r,const vector<string>& signs,const string& awn,const string& trim){
    int n=std::max(1,R0(W/10));double bw=W/n,p=1.1,h=g-2.1;int doorat=r.below(n);
    for(int i=0;i<=n;i++){double a=-W/2+(i==0?0:i*bw-p/2),b=-W/2+(i==n?W:i*bw+p/2);m.rect(a,0,b-a,h,wall);}
    m.rect(-W/2,h,W,g-h,"dark");m.box({0,g-.2,.15},{W,.45,.3},trim,{.skip="-z"});m.box({0,h-.1,.14},{W,.3,.28},trim,{.skip="-z"});
    for(int i=0;i<n;i++){
        double x=-W/2+i*bw+p/2,w=bw-p;int k=std::max(1,R0(w/4));double cw=w/k;bool closed=n>2&&r.random()<.3&&i!=doorat;double q=.85;jamb(m,x,0,w,h,q,"stoneD","","dark");
        if(closed){for(int j=0;j<k;j++)m.rect(x+j*cw,0,cw,h,"shutter",-.4);}
        else{string c=r.below(2)==0?"shopA":"shopB";
            for(int j=0;j<k;j++){if(i==doorat&&j==k/2)m.rect(x+j*cw,0,cw,h,"win4",-.8);
                else{m.rect(x+j*cw,1.2,cw,h-1.2,c,-.8);static const char* pal[]={"wine","navy","dark"};string b=j==0?pal[r.below(3)]:"dark";m.rect(x+j*cw,0,cw,1.2,b,-.55);m.floor(x+j*cw,-.8,x+j*cw+cw,-.55,1.2,"frameL");}
                if(j)m.box({x+j*cw,h/2,-.65},{.22,h,.3},"frame",{.skip="-z,-y,+y"});}}
        if(!awn.empty()&&!closed&&(i+n)%2==0){d.poly({{x-.2,h-1.2,1},{x+w+.2,h-1.2,1},{x+w+.2,h+.1,.2},{x-.2,h+.1,.2}},awn);d.poly({{x-.2,h-1.75,1},{x+w+.2,h-1.75,1},{x+w+.2,h-1.2,1},{x-.2,h-1.2,1}},awn);d.poly({{x-.2,h+.1,.18},{x+w+.2,h+.1,.18},{x+w+.2,h-1.2,.98},{x-.2,h-1.2,.98}},"dark");}
    }
    double sw=std::min(W-2,W<24?7.6:8.4);int k=W<30?1:2;for(int j=0;j<k;j++){double x=k==1?0:(j-.5)*W*.5;d.box({x,g-1.15,.24},{sw+.3,1.95,.36},"dark",{.skip="-z,+z"});d.rect(x-sw/2,g-2.05,sw,1.8,signs[j%signs.size()],.43);}
}
inline void cornice(Mk& m,double W,double y,const string& t="concL",bool big=false){
    m.box({0,y-.35,big?.35:.2},{W+(big?.7:.4),.7,big?.7:.4},t,{.skip="-z"});
    if(big){m.box({0,y-1.1,.2},{W+.4,.5,.4},t,{.skip="-z"});int n=int(W/2.5);for(int i=0;i<n;i++)m.box({-W/2+W*(i+.5)/n,y-1.6,.22},{.6,.6,.44},t,{.skip="-z"});}
}
inline void acbox(Mk& m,P3 c,P3 s,double yaw=0){
    AT(m,{c.x,c.y-s.y/2,c.z},yaw){double X=s.x,Y=s.y,Z=s.z;m.box({0,Y/2,0},s,"steel",{.12,"-y"});
        for(int a=0;a<360;a+=90)AT(m,{},a){double w=a%180?Z:X;m.rect(-w*.4,Y*.18,w*.8,Y*.62,"louver",(a%180==0?Z:X)/2+.02);}
        double q=std::min(X,Z)*.34;m.cyl({0,Y+.06,0},q,.16,"dark",12,{.caps="+"});m.cyl({0,Y+.1,0},q*1.12,.22,"frameL",12,{.caps=""});m.box({0,Y+.18,0},{q*2,.08,.2},"steel",{.skip="-y"});m.box({0,Y+.18,0},{.2,.08,q*2},"steel",{.skip="-y"});}
}
inline void tank(Mk& m,P3 c,P3 s){
    double y0=c.y-s.y/2,q=s.x/2;m.cyl({c.x,c.y+.2,c.z},q,s.y-.4,"woodD",12,{.caps=""});m.cyl({c.x,y0+s.y+.5,c.z},q+.1,1.1,"rustD",12,{.r2=.2,.caps=""});
    for(double k:{.18,.5,.82})m.cyl({c.x,y0+s.y*k,c.z},q+.06,.18,"frame",12,{.caps=""});m.cyl({c.x,y0+.2,c.z},q+.1,.4,"frame",12,{.caps="+"});
}
inline double vol(const Row& p){return p.s.x*p.s.y*p.s.z;}
inline size_t shellAt(const vector<Row>& L){size_t k=0;for(size_t i=1;i<L.size();i++)if(vol(L[i])>vol(L[k]))k=i;return k;}
struct Side{string name;double yaw,W,D;};
inline vector<Side> sides(const Row& b){double X=b.s.x,Z=b.s.z,y=b.yaw;return{{"front",y+180,X,Z/2},{"left",y+90,Z,X/2},{"back",y,X,Z/2},{"right",y+270,Z,X/2}};}
inline vector<P3> finish(Mk& m,const vector<Row>& L,size_t body,const string& wall){
    const Row& b=L[body];double H=b.p.y+b.s.y/2,X=b.s.x,Z=b.s.z;if(R0(b.yaw)%180)std::swap(X,Z);m.floor(-X/2,-Z/2,X/2,Z/2,H,"roofing");vector<P3> posts;
    for(size_t i=0;i<L.size();i++){if(i==body)continue;auto& p=L[i];P3 c{p.p.x-b.p.x,p.p.y,p.p.z-b.p.z},s=p.s;
        if(p.shape=="C")tank(m,c,s);
        else if(s.y==1.2&&std::min(s.x,s.z)==.8)AT(m,c,p.yaw)m.box({},s,wall,{.12,"-y","concL","concL"});
        else if(p.mat=="Frame"&&s.x<1){posts.push_back(c);m.box(c,s,"frame",{.skip="-y"});}
        else if(p.mat=="ConcreteDark"){AT(m,{c.x,c.y-s.y/2,c.z},p.yaw){m.box({0,s.y/2,0},s,wall,{.12,"-y","roofing"});m.rect(-1.1,0,2.2,std::min(4.2,s.y-.4),"door",s.z/2+.03);m.box({0,s.y+.1,0},{s.x+.5,.25,s.z+.5},"concL");}}
        else acbox(m,c,s,p.yaw);}
    return posts;
}
inline void wallac(Mk& m,double x,double y){m.box({x,y+.8,.6},{2.2,1.5,1.2},"offwhite",{.skip="-z",.faces={{"+z","louver"}}});m.box({x,y-.05,.6},{2.4,.15,1.3},"frame",{.skip="-z"});}
inline void drain(Mk& m,const Row& b){double H=b.s.y;for(auto& q:sides(b))if(q.name=="left"||q.name=="right")FRAME(m,0,0,q.yaw,q.D){double x=(q.W/2-.8)*(q.name=="left"?1:-1);m.cyl({x,H/2,.2},.22,H-.6,"frameL",6,{.caps=""});for(int y=4;y<int(H);y+=8)m.box({x,(double)y,.15},{.7,.25,.3},"frame",{.skip="-z"});}}
inline void billboard(Mk& m,Mk& d,const vector<P3>& posts,double cx,double cz,int i){
    P3 a=posts[0],b=posts[1];double xm=(a.x+b.x)/2,zm=(a.z+b.z)/2,top=a.y+3,yaw=std::abs(b.x-a.x)>std::abs(b.z-a.z)?0:90;
    AT(m,{xm,0,zm},yaw){for(int k:{-1,0,1})m.beam({k*4.,top-5.6,1.6},{k*4.,top+1,.5},.3,"frame");m.box({0,top+.1,.9},{12.6,.15,1.2},"frame");}
    AT(d,{cx+xm,0,cz+zm},yaw){d.box({0,top+3,0},{12.6,6.4,.6},"frame",{.skip="+z,-z"});
        for(int q:{0,180})AT(d,{},q){d.rect(-6.3,top-.2,12.6,6.4,"frameL",.3);d.rect(-6,top,12,6,num("ad",i%4),.33);for(int s:{-1,1})d.beam({s*4.,top+6.2,.3},{s*4.,top+6.8,1.5},.15,"frame");for(int s:{-1,1})d.box({s*4.,top+6.8,1.6},{1.2,.3,.5},"dark");}}
}
inline void shop(Mk& m,Mk& d,const vector<Row>& L,int i,Rng& r){
    size_t bi=shellAt(L);const Row& b=L[bi];double H=b.s.y,cx=b.p.x,cz=b.p.z;static const char* ws[]={"brickA","plaster","brickB","brickA","stone","plaster","brickB"};string wall=ws[i%7];double g=H>15?8:7.4;
    int nf=std::max(1,R0((H-g-.8)/6));double fh=(H-g-.8)/nf;bool white=i%3==1;static const char* ts[]={"concL","offwhite","stone"};string trim=ts[i%3];vector<string> signs{num("shop",(i*5)%12),num("shop",(i*5+7)%12)};
    static const char* aw[]={"","awning","","awning","awning"};static const char* so[]={"wine","sage","navy"};string awn=aw[i%5];if(awn.empty())awn=so[i%3];
    for(auto& q:sides(b)){double W=q.W;bool front=q.name=="front",back=q.name=="back";
        FRAME(m,0,0,q.yaw,q.D)FRAME(d,cx,cz,q.yaw,q.D){
            if(front)storefront(m,d,W,g,wall,r,signs,awn,trim);
            else{m.rect(-W/2,0,W,g,wall);m.box({0,.6,.12},{W,1.2,.24},"stoneD",{.skip="-z,-y"});
                if(!back&&W>12){m.rect(-1.2,0,2.4,4.6,"door",.05);m.box({0,4.9,.1},{3.2,.4,.2},trim,{.skip="-z"});m.rect(-W/2+2,2.2,3,2.6,"louver",.05);}
                else{m.rect(-W/4-2,0,4,5.6,"shutter",.05);if(W>=20)m.rect(W/4-2,0,4,5.6,"shutter",.05);}}
            punched(m,W,g,nf,fh,wall,r,{front||back?7.5:8.5,4.2,std::min(4.2,fh-1.6),.9,.65,trim,white,.1,true,0,"stoneD",front?0:.25});
            m.rect(-W/2,H-.8,W,.8,wall);cornice(m,W,H,trim,front&&i%2==0);
            if(front&&H>=18){double x=(W/2-1.4)*(i%2?1:-1),y=14.1;d.box({x,y+2.9,1.5},{.45,6,2.1},"dark",{.skip="+x,-x"});for(int s:{1,-1})AT(d,{x+s*.24,0,1.5},90*s)d.rect(-1.05,y-.1,2.1,6,num("blade",i%8));for(int k:{1,5})d.beam({x,y+k,0},{x,y+k,.6},.16,"frame");}
            if(!front&&!back)for(int k=0;k<1+(W>18);k++){double xx=-W/4+k*W/2+r.uniform(-1,1);if(H>16.5)wallac(m,xx,H>17?std::max(g+.2,14.2):H-2.2);}
        }}
    auto posts=finish(m,L,bi,"concD");if(posts.size()==2)billboard(m,d,posts,cx,cz,i);drain(m,b);
}
inline void office(Mk& m,Mk& d,const vector<Row>& L,int i,Rng& r){
    size_t bi=shellAt(L);const Row& b=L[bi];double H=b.s.y;int nf=int((H-7.2-1)/6);double g=H-6*nf-1,cx=b.p.x,cz=b.p.z;int style=i%2;static const char* ws[]={"panel","stone","brickB"};string wall=ws[i%3],lw=style?"stone":wall;
    for(auto& q:sides(b)){double W=q.W;bool front=q.name=="front",main=front||q.name=="back";
        FRAME(m,0,0,q.yaw,q.D)FRAME(d,cx,cz,q.yaw,q.D){
            if(front)lobby(m,W,g,lw,r);else lobby(m,W,g,lw,r,10,false,"concL",false);
            if(!style){auto [n,bw]=punched(m,W,g,nf,6,wall,r,{7.6,4.8,4.2,.9,.8,"concL",false,.05});for(int k=0;k<=n;k++){double x=std::min(std::max(-W/2+k*bw,-W/2+.5),W/2-.5);m.box({x,g+nf*3+.5,.15},{1,nf*6+1.,.3},"concL",{.skip="-z,-y"});}}
            else{ribbon(m,W,g,nf,6,"glassB",i%4==1?"panel":"concL",r,.3);for(int s:{-1,1})m.box({s*(W/2-1.3),g+nf*3,.2},{2.6,nf*6.,.4},wall,{.skip="-z,-y"});
                if(main){m.box({W*.22,g+nf*3+.5,.3},{4.5,nf*6+1.,.6},"stone",{.skip="-z,-y"});for(int f=0;f<nf;f++)m.rect(W*.22-1.2,g+f*6+1.2,2.4,3.6,"win0",.63);}}
            m.rect(-W/2,H-1,W,1,wall);cornice(m,W,H,"concL",style==0);
            if(!main&&!style)for(int k=0;k<3;k++)for(int f=0;f<nf-1;f++)if(r.random()<.28&&g+6*f+7>14)wallac(m,-W/2+W*(k+.5)/3+3.6,g+6*f+7);
            if(front)d.rect(-4,g-1.75,8,1.6,num("shop",style?9:4+i%7),.32);
        }}
    finish(m,L,bi,"concD");drain(m,b);
}
inline void balcony(Mk& m,double x,double y,double w,double d,const string& t="concL",const string& rail="frame"){
    m.box({x,y-.2,d/2},{w,.4,d},t,{.skip="-z"});m.box({x,y+2.1,d-.08},{w,.16,.16},rail);m.box({x,y+.3,d-.08},{w,.12,.12},rail,{.skip="-y"});for(int s:{-1,1})m.box({x+s*(w/2-.08),y+2.1,d/2},{.16,.16,d},rail,{.skip="-z,+z"});
    int k=int(w/.9);for(int j=0;j<=k;j++)m.box({x-w/2+.08+(w-.16)*j/k,y+1.1,d-.08},{.1,2,.1},rail,{.skip="-y,+y"});
}
inline void fire_escape(Mk& m,double W,double y0,int nf,double H){
    (void)W;(void)H;double x=0,w=9,d=2.1;vector<double> ys;for(int f=0;f<nf;f++)if(y0+6*f>=14)ys.push_back(y0+6*f);
    for(size_t k=0;k<ys.size();k++){double y=ys[k];m.box({x,y+.55,d/2+.1},{w,.18,d},"rustD",{.skip="-z"});m.box({x,y+2.7,d},{w,.12,.12},"frame");m.box({x,y+1.7,d},{w,.1,.1},"frame");
        for(int j=0;j<5;j++)m.box({x-w/2+w*j/4,y+1.6,d},{.12,2.2,.12},"frame",{.skip="-y,+y"});for(int s:{-1,1}){m.box({x+s*w/2,y+2.7,d/2+.1},{.12,.12,d},"frame",{.skip="-z,+z"});m.beam({x+s*w*.4,y+.5,d-.2},{x+s*w*.4,y-1,0},.15,"frame");}
        if(k+1<ys.size()){int s=k%2?1:-1;for(double zz:{.5,1.6})m.beam({x-s*3.2,y+.6,zz},{x+s*3.2,y+6.5,zz},.16,"rustD");for(int t=1;t<9;t++)m.box({x-s*3.2+s*6.4*t/9,y+.6+5.9*t/9,1.05},{.55,.1,1.1},"frame",{.skip="-y"});}}
    if(!ys.empty()){for(double a:{0.,1.1})m.beam({x+3.6+a,ys[0]+.5,d-.2},{x+3.6+a,ys[0]-4,d-.2},.12,"frame");for(int k=0;k<5;k++)m.box({x+4.15,ys[0]-3.6+k*.8,d-.2},{1.1,.1,.1},"frame");}
}
inline void apartment(Mk& m,Mk&,const vector<Row>& L,int i,Rng& r){
    size_t bi=shellAt(L);const Row& b=L[bi];double H=b.s.y;int nf=int((H-8.2)/6);double g=H-6*int((H-7.2-1)/6)-1;int style=i%2;string wall=style?"brickA":i%4==0?"plaster":"brickB";bool white=!style;
    for(auto& q:sides(b)){double W=q.W;bool front=q.name=="front",back=q.name=="back";
        FRAME(m,0,0,q.yaw,q.D){
            if(front)lobby(m,W,g,"stone",r,8.5,false,"offwhite");
            else{m.rect(-W/2,0,W,g,"stone");m.box({0,g-.25,.15},{W+.2,.5,.3},"offwhite",{.skip="-z"});m.box({0,.6,.12},{W,1.2,.24},"stoneD",{.skip="-z,-y"});for(int k=0;k<3;k++)m.rect((k-1)*W/3-1.5,2.4,3,2.8,k%2?"louver":"win1",.04);}
            auto [n,bw]=punched(m,W,g,nf,6,wall,r,{7.4,4,4.4,.8,.7,"offwhite",white,.07,!front,0,style?"offwhite":"stoneD",front?0:.12});
            if(front||back)for(int k=0;k<n;k++){if(style&&k%2==0&&n>3&&k!=0&&k!=n-1)continue;
                for(int f=0;f<nf;f++){double y=g+f*6+.8,x=-W/2+(k+.5)*bw;if(y>=14)balcony(m,x,y,bw-1,front?2.2:1.3,"offwhite","frame");else{m.box({x,y+1.4,.14},{4.4,.14,.14},"frame");m.box({x,y+.4,.14},{4.4,.1,.1},"frame");for(int z=-2;z<3;z++)m.box({x+z*.8,y+.8,.14},{.1,1.5,.1},"frame",{.skip="-y,+y"});}
                    if(y>=14&&r.random()<.22)m.box({x+bw/2-1.8,y+.8,.7},{1.6,1.5,1},"offwhite",{.skip="-z,-y",.faces={{"+z","louver"}}});}}
            else if(style&&q.name=="left")fire_escape(m,W,g,nf,H);
            else for(int k=0;k<n-1;k++)for(int f=0;f<nf;f++)if(r.random()<.3&&g+6*f+1.4>14)wallac(m,-W/2+(k+.5)*bw+3.4,g+6*f+1.4);
            m.rect(-W/2,H-1,W,1,wall);cornice(m,W,H,style?"offwhite":"concL",style);
        }}
    finish(m,L,bi,"concD");drain(m,b);
}
inline void warehouse(Mk& m,Mk& d,const vector<Row>& L,int i,Rng& r){
    size_t bi=shellAt(L);const Row& b=L[bi];double H=b.s.y,cx=b.p.x,cz=b.p.z;string wall=(i/2+i)%2?"corrB":"corrA",fr="frame";
    for(auto& q:sides(b)){double W=q.W;bool lr=q.name=="left"||q.name=="right";
        FRAME(m,0,0,q.yaw,q.D)FRAME(d,cx,cz,q.yaw,q.D){
            int n=std::max(2,R0(W/12));double bw=W/n;std::set<int> doors;if(!(lr&&i%3)){if(n==3)doors={1};else if(n>3)for(int k=0;k<n;k+=2)doors.insert(k);else doors={0};}double dh=std::min(11.,H-5),dw=9;
            for(int k=0;k<n;k++){double x=-W/2+k*bw;
                if(doors.count(k)&&q.name!="back"){double a=(bw-dw)/2,z=.8,X=x+a;m.rect(x,0,a,2.4,"panel");m.rect(x+bw-a,0,a,2.4,"panel");m.rect(x,2.4,a,H-2.4,wall);m.rect(x+bw-a,2.4,a,H-2.4,wall);m.rect(x+a,dh,dw,H-dh,wall);
                    for(int u=0;u<2;u++)for(int v=0;v<2;v++){bool dk=r.random()<.8||v;m.rect(X+u*dw/2,v*dh/2,dw/2,dh/2,dk?"dock":"shutter",-z);}
                    jamb(m,X,0,dw,dh,z,"concD");for(int s:{-1,1}){m.box({X+dw/2+s*(dw/2+.3),dh/2,.12},{.6,dh+.6,.24},"concD",{.skip="-z,-y"});m.box({X+dw/2+s*(dw/2+.3),1.2,.15},{.62,2.4,.3},"caution",{.skip="-z,-y"});}
                    m.box({X+dw/2,dh+.3,.15},{dw+1.2,.6,.3},"concD",{.skip="-z"});m.box({X+dw/2,dh+1.6,.14},{1.6,.5,.28},"frame",{.skip="-z"});}
                else{m.rect(x,0,bw,2.4,"panel");m.rect(x,2.4,bw,H-2.4,wall);if(q.name!="back"&&k%2==1){m.rect(x+bw/2-2,3.4,4,4,"louver",.05);m.box({x+bw/2,7.6,.12},{4.6,.3,.24},"frame",{.skip="-z"});}}
                if(H>=20){double ww=bw-3;m.box({x+bw/2,H-3.6,.1},{ww+.5,3.1,.2},"frame",{.skip="-z,+z"});for(int j=0;j<2;j++)m.rect(x+bw/2-ww/2+j*ww/2,H-5,ww/2,2.6,"win4",.12);}}
            for(int k=0;k<=n;k++){double x=std::min(std::max(-W/2+k*bw,-W/2+.4),W/2-.4);m.box({x,H/2,.15},{.8,H,.3},fr,{.skip="-z,-y"});}
            m.box({0,2.5,.1},{W,.3,.2},"concL",{.skip="-z"});m.box({0,H-.5,.16},{W,.5,.32},fr,{.skip="-z"});
            if(q.name=="front"&&H>18)d.rect(W/2-10,H>22?H-8:H-6.2,4.01,4,"c7",.1);
        }}
    for(size_t k=0;k<L.size();k++){auto& p=L[k];if(k==bi||!p.solid)continue;P3 s=p.s,c{p.p.x-cx,p.p.y,p.p.z-cz};double X=s.x,Z=s.z;if(R0(p.yaw)%180)std::swap(X,Z);m.box(c,{X,s.y,Z},"frameL",{.15,"-y","roofing"});
        double y=c.y+s.y/2;int n=int(std::max(X,Z)/9);bool lx=X>Z;for(int j=0;j<n;j++){double t=(j+.5)/n-.5;P3 cc{c.x+(lx?t*X:0),y+.13,c.z+(lx?0:t*Z)};m.box(cc,lx?P3{3,.26,Z*.6}:P3{X*.6,.26,3},"glassL",{.skip="-y"});}
        for(int sx:{-1,1})m.cyl({c.x+sx*X*.42,y+.15,c.z+sx*Z*.3},1.1,.3,"steel",10,{.caps="+"});}
    drain(m,b);
}
inline void podium(Mk& m,double W,double h,Rng& r,const string& stone){
    int n=std::max(3,R0(W/9));double bw=W/n,p=2,t=h-1.6;
    for(int i=0;i<=n;i++){double a=-W/2+(i==0?0:i*bw-p/2),b=-W/2+(i==n?W:i*bw+p/2);m.rect(a,0,b-a,t,stone);m.box({(a+b)/2,.6,.13},{b-a+.2,1.2,.26},"stoneD",{.skip="-z,-y"});}
    m.rect(-W/2,t,W,h-t,stone);m.box({0,t+.2,.14},{W,.4,.28},"frame",{.skip="-z"});m.box({0,h-.2,.15},{W+.3,.4,.3},"concL",{.skip="-z"});
    for(int i=0;i<n;i++){double x=-W/2+i*bw+p/2,w=bw-p,q=.9;m.rect(x,0,w,t,"glassB",-q,512+r.below(4)*8,0);m.rect(x,0,w,1,"dark",-.8);jamb(m,x,0,w,t,q,"stoneD");}
}
inline void mast(Mk& m,double y0,double h,double w=1.6,const string& t="frameL"){
    int k=int(h/2.6);auto P=[&](double a,double y){double s=w*(1-.6*(y/h));return P3{std::cos(a)*s,y0+y,std::sin(a)*s};};
    for(int j=0;j<3;j++){double a=j*2.0944,b=(j+1)*2.0944;m.beam(P(a,0),P(a,h),.22,t);for(int q=0;q<k;q++)m.beam(P(q%2?a:b,h*q/k),P(q%2?b:a,h*(q+1)/k),.12,t);}
    m.beam({0,y0+h-1,0},{0,y0+h+6,0},.2,"white");m.cyl({w*.6,y0+h*.55,0},.9,.5,"white",10,{.axis='x'});m.cyl({0,y0+h*.75,w*.5},.7,.5,"white",10,{.axis='z'});
}
inline void tower(Mk& m,Mk&,const vector<Row>& L,int i,Rng& r,int plainYaw){
    size_t pi=0,bi=shellAt(L);for(size_t k=1;k<L.size();k++)if(L[k].p.y<L[pi].p.y)pi=k;const Row &pod=L[pi],&b=L[bi];double H=b.p.y+b.s.y/2;static const int st[]={0,1,2,1,0,2,1,0,2,0};int style=st[i%10];double h0=8;int nf=int((H-h0-4)/6);double top=h0+nf*6;
    double X=pod.s.x,Z=pod.s.z;if(R0(pod.yaw)%180)std::swap(X,Z);static const char* ps[]={"stone","panel","stone"};
    for(auto& q:sides(pod))FRAME(m,0,0,q.yaw,q.D)podium(m,q.W,h0,r,ps[style]);
    m.floor(-X/2,-Z/2,X/2,Z/2,h0,"roofing");
    for(auto& q:sides(b)){double W=q.W;bool plain=R0(q.yaw)%360==plainYaw;
        FRAME(m,0,0,q.yaw,q.D){
            auto cl=[&](double x,double e){return std::min(std::max(x,-W/2+e),W/2-e);};
            if(style==0){ribbon(m,W,h0,nf,6,"glassA","",r);
                if(!plain){int n=R0(W/6);static const char* fs_[]={"concL","tan","cream"};string fin=fs_[i%3];
                    for(int k=0;k<=n;k++){double x=cl(-W/2+W*k/n,.35);bool big=k%3==0;string t=big?fin:"frameL";double w=big?.7:.4;m.box({x,h0+3,.14},{w,6,.28},t,{.skip="-z,+y,-y"});double d=big?1.1:.55;m.box({x,(h0+6+H)/2+(big?2:0),d/2},{w,H-h0-6+(big?4:0),d},t,{.skip="-z"});}
                    for(int f=4;f<nf;f+=5)m.box({0,h0+f*6+.7,.3},{W,1.4,.6},"frame",{.skip="-z"});}}
            else if(style==1){ribbon(m,W,h0,nf,6,"glassB","",r);static const char* w_[]={"stone","panel","brickB","plaster"};string w=w_[i%4];
                if(!plain){int n=R0(W/9);auto d=[](double y){return y<14?.28:.9;};for(int k=0;k<=n;k++){double x=cl(-W/2+W*k/n,.9);m.box({x,h0+3,.14},{1.8,6,.28},w,{.skip="-z,+y,-y"});m.box({x,(h0+6+H)/2,.45},{1.8,H-h0-6,.9},w,{.skip="-z"});}
                    for(int f=0;f<=nf;f+=2){double y=h0+f*6;m.box({0,y+.7,d(y)/2},{W,1.4,d(y)-.02},w,{.skip="-z"});}}}
            else{ribbon(m,W,h0,nf,6,i%2?"glassA":"glassB","",r);
                if(!plain){static const char* b_[]={"offwhite","sage","tan"};for(int f=0;f<=nf;f++){double y=h0+f*6,p=y<14?.28:.75;m.box({0,y+.3,p/2},{W+(y<14?0:1),.55,p},b_[i%3],{.skip="-z"});}
                    double w=9,x=(W/2-w/2-3)*(q.name=="front"||q.name=="back"?1:-1);m.box({x,h0+3,.14},{w,6,.28},"stone",{.skip="-z,+y,-y"});m.box({x,(h0+6+H+5)/2,.6},{w,H-h0-1,1.2},"stone",{.skip="-z"});for(int f=1;f<nf;f++)m.rect(x-1.5,h0+f*6+1.5,3,3,f%2?"win0":"win1",1.23);}}
            m.rect(-W/2,top,W,H-top,"panel");m.box({0,H-.5,.5},{W+.6,1,1},"concL",{.skip="-z"});
            if(H-top>3){int n=std::max(2,R0(W/8));for(int k=0;k<n;k++)m.rect(-W/2+W*(k+.5)/n-2,top+.5,4,H-top-1.8,"louver",.04);}
        }}
    X=b.s.x;Z=b.s.z;if(R0(b.yaw)%180)std::swap(X,Z);m.floor(-X/2,-Z/2,X/2,Z/2,H,"roofing");
    const Row* pen=nullptr;for(size_t k=0;k<L.size();k++)if(k!=pi&&k!=bi&&L[k].solid&&L[k].shape=="B"&&(!pen||vol(L[k])>vol(*pen)))pen=&L[k];P3 s=pen->s;double y0=pen->p.y-s.y/2;
    AT(m,{},pen->yaw){m.box({0,y0+s.y/2,0},s,"panel",{.3,"-y","roofing","concL"});
        for(int a:{0,180,90,270}){double w=a%180?s.z:s.x,d=(a%180?s.x:s.z)/2;FRAME(m,0,0,a,d){int k=R0(w/8);for(int j=0;j<k;j++)m.rect(-w/2+w*(j+.5)/k-2.4,y0+1,4.8,4,"louver",.05);}}
        acbox(m,{-s.x*.3,y0+s.y+1.5,0},{7,3,6});acbox(m,{s.x*.3,y0+s.y+1.5,-s.z*.2},{6,3,5});}
    m.box({0,y0+s.y+.6,s.z*.3},{4,1.2,4},"concD",{.skip="-y"});mast(m,H+s.y,18);
}
inline void halfcol(Mk& m,double x,double y0,double h,double rad,double prot,int seg=10){
    double c=prot-rad,a0=std::asin(std::min(1.,std::max(-1.,-c/rad)));for(int k=0;k<seg;k++){double p=a0+(PI-2*a0)*k/seg,q=a0+(PI-2*a0)*(k+1)/seg;auto P=[&](double a,double y){return P3{x+rad*std::cos(a),y,c+rad*std::sin(a)};};auto n=[](double a){return P3{std::cos(a),0,std::sin(a)};};
        Cell t=m.tex("offwhite").first;auto uv=[&](double d,double e){return std::array<double,2>{(t.x+6*(d+.3))/1024,(t.y+6*(e+.3))/1024};};m.add({P(q,y0+1.2),P(p,y0+1.2),P(p,y0+h-1.4),P(q,y0+h-1.4)},{uv(1,1),uv(0,1),uv(0,0),uv(1,0)},{n(q),n(p),n(p),n(q)});}
    m.box({x,y0+.6,prot/2},{rad*2.4,1.2,prot},"stone",{.skip="-z,-y"});m.box({x,y0+h-.7,prot/2+.1},{rad*2.6,1.4,prot+.2},"offwhite",{.skip="-z"});
}
inline void cityhall(Mk& m,Mk& d,const vector<Row>& L,Rng& r){
    size_t bi=shellAt(L);const Row& b=L[bi];double H=b.s.y,cx=b.p.x,cz=b.p.z;
    for(auto& q:sides(b)){double W=q.W;
        FRAME(m,0,0,q.yaw,q.D)FRAME(d,cx,cz,q.yaw,q.D){
            if(q.name=="front"){double T=22;
                for(int s:{-1,1})AT(m,{s*(W/2+T/2)/2,0,0}){double w=(W-T)/2;int n=5;double bw=w/n;auto cl=[&](double x,double e){return std::min(std::max(x,-w/2+e),w/2-e);};
                    m.rect(-w/2,0,w,2,"stone");m.box({0,1,.14},{w,2,.28},"stoneD",{.skip="-z,-y"});m.rect(-w/2,24,w,4,"stone");m.box({0,24.4,.3},{w,.8,.6},"stone",{.skip="-z"});m.box({0,27.4,.5},{w,1.2,1},"concL",{.15,"-z"});
                    for(int k=0;k<n;k++){double x=-w/2+k*bw+1.6,ww=bw-3.2,z=.95;m.rect(x,2,ww,22,"glassB",-z,512+8*k,0);jamb(m,x,2,ww,22,z,"stoneD","stoneD");for(double y:{8.4,14.8})m.box({x+ww/2,y,-.55},{ww,.7,.8},"copper",{.skip="-z"});}
                    for(int k=0;k<=n;k++){double x=cl(-w/2+k*bw,1.6),a=k==0?-w/2:-w/2+k*bw-1.6,e=k==n?w/2:-w/2+k*bw+1.6;m.rect(a,2,e-a,22,"stone");halfcol(m,x,2,22,1.05,.28);}
                    punched(m,w,28,9,6,"stone",r,{7.8,4.2,4.4,.8,.8,"offwhite",true,.06});
                    for(int k=0;k<=n;k++)m.box({cl(-w/2+k*bw,.7),55,.3},{1.4,54,.6},"stone",{.skip="-z,-y"});
                    m.box({0,51.6,.25},{w,.8,.5},"offwhite",{.skip="-z"});m.rect(-w/2,82,w,8,"stone");m.box({0,84,.3},{w,1,.6},"offwhite",{.skip="-z"});cornice(m,w,H,"offwhite",true);}
                m.box({0,7,-.4},{T,14,1.36},"stone",{.skip="-z,-y,+y"});m.box({0,66,.9},{T,104,1.8},"stone",{.3,"-z","","stone"});
                m.box({0,122,-6},{T-2,8,T-4},"stone",{.4,"-y","","stone"});m.box({0,118,-6.2},{T,.9,T-2},"offwhite",{.2});m.box({0,126.5,-6},{T-.5,1,T-2.5},"offwhite",{.2});
                m.cyl({0,131,-6},12.2,8,"copper",4,{.r2=5,.caps="",.smooth=false,.a0=45});m.cyl({0,137.5,-6},3.2,5,"stone",8,{.caps="+"});m.cyl({0,143,-6},3.6,6,"copper",8,{.r2=.3,.caps="",.smooth=false});m.beam({0,145,-6},{0,153,-6},.3,"gold");
                for(int s:{-1,1}){m.box({s*(T/2-1.2),66,2},{2.4,104,.8},"offwhite",{.15,"-z","","offwhite"});m.box({s*3.8,45,1.95},{.8,50,.5},"offwhite",{.skip="-z"});}
                for(int y=20;y<72;y+=6)for(double x:{-6.4,0.,6.4}){int k=y/6+int(x);k=((k%3)+3)%3;m.rect(x-2,y+.8,4,4.4,k?"win7":"win5",1.84);m.box({x,y+.5,1.95},{4.6,.4,.4},"offwhite",{.skip="-z"});}
                m.box({0,73.5,2},{T-4.8,1,.7},"gold",{.skip="-z"});m.cyl({0,84,2.05},8,.7,"offwhite",28,{.axis='z',.caps="+"});m.cyl({0,84,2.3},7.4,.4,"frame",28,{.axis='z',.caps="+"});
                {Pts p;for(int k=0;k<28;k++){double a=2*PI*k/28;p.push_back({7*std::cos(a),84+7*std::sin(a),2.56});}d.poly(p,"clockface",{0,0,1});}m.box({0,95,2},{T-6,1.2,.8},"offwhite",{.15,"-z"});
                for(int k=0;k<3;k++)m.rect(-6+k*4.2,97.5,3.6,14,"louver",1.86);
                for(int s:{-1,1}){m.rect(s*2.6-2.5,.5,5,11,"win4",.3);m.box({s*2.6,11.7,.28},{5.4,.5,.1},"gold",{.skip="-z"});m.box({s*8.6,6.5,.29},{2.2,13,.1},"offwhite",{.skip="-z,-y"});}
                m.box({0,13.4,.2},{T,1.1,.4},"offwhite",{.skip="-z"});
            }else if(q.name=="back"){m.rect(-W/2,0,W,28,"stone");punched(m,W,28,10,6,"stone",r,{12.5,4.2,4.4,.8,.5,"offwhite",true,.03,false});m.rect(-W/2,88,W,2,"stone");}
            else{m.rect(-W/2,0,W,2,"stone");m.box({0,1,.14},{W,2,.28},"stoneD",{.skip="-z,-y"});punched(m,W,2,4,6.5,"stone",r,{9,4.4,5,.9,.8,"offwhite",true});m.box({0,27.4,.5},{W,1.2,1},"concL",{.15,"-z"});punched(m,W,28,9,6,"stone",r,{7.5,4.2,4.4,.8,.8,"offwhite",true});m.rect(-W/2,82,W,8,"stone");m.box({0,84,.3},{W,1,.6},"offwhite",{.skip="-z"});cornice(m,W,H,"offwhite",true);}
        }}
    finish(m,L,bi,"stoneD");
}
} // namespace city
