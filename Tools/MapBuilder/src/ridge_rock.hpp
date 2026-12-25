#pragma once
// 능선 R-4의 바위. 바위는 상자를 평면으로 깎은 볼록 다면체를 지층 높이마다 잘라 어긋나게 쌓아 만든다.
#include "kit.hpp"
#include "tex.hpp"
#include "nature.hpp"

namespace ridge {
using namespace kit;

// ------------------------------------------------------------ 볼록 다면체
struct Hull{
    vector<Pts> f;
    static Hull box(P3 lo,P3 hi){Hull h;auto P=[&](int i){return P3{i&1?hi.x:lo.x,i&2?hi.y:lo.y,i&4?hi.z:lo.z};};for(auto q:{std::array<int,4>{0,4,6,2},{1,3,7,5},{0,1,5,4},{2,6,7,3},{0,2,3,1},{4,5,7,6}})h.f.push_back({P(q[0]),P(q[1]),P(q[2]),P(q[3])});return h;}
    // dot(p, n) <= d 쪽만 남긴다
    void cut(P3 n,double d){
        n=unit(n);vector<Pts> out;Pts rim;
        for(auto& p:f){Pts q;for(size_t i=0;i<p.size();i++){P3 a=p[i],b=p[(i+1)%p.size()];double da=dot(a,n)-d,db=dot(b,n)-d;if(da<=1e-7)q.push_back(a);if((da<-1e-7&&db>1e-7)||(da>1e-7&&db<-1e-7)){P3 c=mix(a,b,da/(da-db));q.push_back(c);rim.push_back(c);}else if(std::abs(da)<=1e-7)rim.push_back(a);}if(q.size()>2)out.push_back(q);}
        f=out;if(rim.size()<3)return;P3 c;for(auto& p:rim)c=c+p;c=c*(1./rim.size());P3 u=unit(cross(std::abs(n.y)<.9?P3{0,1,0}:P3{1,0,0},n)),v=cross(n,u);vector<std::pair<double,P3>> s;for(auto& p:rim)s.push_back({std::atan2(dot(p-c,v),dot(p-c,u)),p});std::sort(s.begin(),s.end(),[](auto& a,auto& b){return a.first<b.first;});
        Pts cap;for(auto& p:s)if(cap.empty()||len(p.second-cap.back())>1e-4)cap.push_back(p.second);while(cap.size()>2&&len(cap.front()-cap.back())<1e-4)cap.pop_back();if(cap.size()>2)f.push_back(cap);
    }
    double top(P3 n)const{double m=-1e18;for(auto& p:f)for(auto& a:p)m=std::max(m,dot(a,n));return m;}
};
inline P3 newell(const Pts& p){P3 g;for(size_t i=1;i+1<p.size();i++)g=g+cross(p[i]-p[0],p[i+1]-p[0]);return g;}

// 바위 한 벌. 면은 거칠게만 만들고 nature::weather가 지층과 금을 따라 깎는다
struct Stone{
    Mk a;double s;
    explicit Stone(const string& n,double size=30,const string& hard="RDG_Rock_T"):a(n,hard,size),s(size){}
    void push(P3 p,double yaw=0){a.push(p,yaw);}
    void pop(){a.pop();}
    vector<Mk> all()const{return{a};}
    void face(const Pts& p){P3 g=newell(p);if(len(g)<.02)return;a.add(p,vector<std::array<double,2>>(p.size()),{unit(g)});}
};
struct Bed{double y0,y1,d;bool soft;double back=0;}; // 지층: 높이, 앞뒤 어긋남, 무른 층인지, 이 층부터 뒤로 물러나는 거리
// 세계 높이에 맞춘 지층. 무른 층은 얇고 안으로 들어간다
inline vector<Bed> beds(double lo,double hi,Rng& r,double hard=5,double soft=1.3){vector<Bed> v;double y=lo;bool s=false;while(y<hi-.4){double h=(s?soft:hard)*(s?r.uniform(.35,1.7):r.uniform(.45,1.6));if(hi-y-h<1.2)h=hi-y;v.push_back({y,y+h,0,s});y+=h;s=!s;}return v;}

// 평면도 외곽선. p 자리, n 바깥 방향, s 길이
struct Plan{Pts p,n;vector<double> s,off;vector<int> crack;bool closed=false;};
// 앞면이 z = 0인 벽의 외곽선. 큰 면, 모난 턱, 좁고 깊은 금
inline Plan wall_plan(double x0,double x1,double lo,double hi,Rng& r,double wmin=2.6,double wmax=8.5,double cracks=.2){
    Plan q;double x=x0,z=r.uniform(lo,hi);auto put=[&](double X,double Z,int c=0){q.p.push_back({X,0,Z});q.n.push_back({0,0,1});q.s.push_back(X);q.off.push_back(Z);q.crack.push_back(c);};put(x0,z);
    while(x<x1-.01){double w=r.uniform(wmin,wmax);if(x1-x-w<wmin)w=x1-x;if(w>4.4)put(x+w*r.uniform(.3,.7),std::clamp(z+r.uniform(-.6,.6)*(hi-lo),lo,hi));x+=w;double t=std::clamp(z+r.uniform(-.55,.55)*(hi-lo),lo,hi);put(x,t);z=t;if(x>x1-1.6)continue;
        double k=r.random();if(k<cracks){double d=r.uniform(.5,1)*(hi-lo+.6),g=r.uniform(.25,.75);put(x+g*.5,lo-d*.8,1);put(x+g,z=std::clamp(t+r.uniform(-.3,.3)*(hi-lo),lo,hi));x+=g;}
        else if(k<cracks+.36){z=t>(lo+hi)/2?r.uniform(lo,lo+(hi-lo)*.35):r.uniform(hi-(hi-lo)*.35,hi);double g=r.uniform(.12,.5);put(x+g,z);x+=g;}}
    q.s.back()=q.p.back().x=x1;return q;}
// 닫힌 외곽선(원 둘레를 모나게)
inline Plan ring_plan(double rx,double rz,int n,double rough,Rng& r,double pow=2.6){
    Plan q;q.closed=true;double len_=0;for(int i=0;i<=n;i++){if(i==n){q.p.push_back(q.p[0]);q.n.push_back(q.n[0]);}else{double a=(i+r.uniform(-.28,.28))*2*PI/n,c=std::cos(a),s=std::sin(a),k=std::pow(std::pow(std::abs(c),pow)+std::pow(std::abs(s),pow),-1/pow)*r.uniform(1-rough,1);q.p.push_back({c*rx*k,0,s*rz*k});q.n.push_back(unit(P3{c/rx,0,s/rz}));}
        if(i)len_+=len(q.p[i]-q.p[i-1]);q.s.push_back(len_);q.off.push_back(0);q.crack.push_back(0);}return q;}
// 꺾인 길을 따라가는 벽. 바위가 왼쪽, 바깥이 오른쪽. 모서리는 비스듬히 깎는다
inline Plan path_plan(const Pts& c,double lo,double hi,Rng& r,double wmin=3,double wmax=10,double cracks=.2,double chamfer=.6){
    Plan q;double at=0;for(size_t i=0;i+1<c.size();i++){P3 d=c[i+1]-c[i];double L=len(d);d=unit(d);P3 n=cross(d,{0,1,0});double a=i?chamfer*r.uniform(.6,1.2):0,b=i+2<c.size()?chamfer*r.uniform(.6,1.2):0;auto w=wall_plan(a,L-b,lo,hi,r,wmin,wmax,cracks);
        for(size_t j=0;j<w.p.size();j++){q.p.push_back(c[i]+d*w.p[j].x+n*w.p[j].z);q.n.push_back(n);q.s.push_back(at+w.p[j].x);q.off.push_back(w.p[j].z);q.crack.push_back(w.crack[j]);}at+=L;}return q;}
struct Skin{double jitter=.22,block=.3,loose=0,wave=.6,out=1e9,over=0,shear=0;double lean=0;std::function<double(P3)> top;double dip=0;double cap=0;int capmode=0;}; // cap: 윗면이 뒤로 들어가는 길이(0이면 없음)
// 외곽선을 지층마다 어긋나게 세워 이어진 절벽 면을 만든다. 빈틈이 없다
inline void face_up(Stone& st,const Plan& q,const vector<Bed>& B,const Skin& o,Rng& r){
    size_t n=q.p.size();double Y0=B.front().y0,Y1=B.back().y1,ph=r.uniform(0,6);struct Line{Pts p;int kind;vector<double> pinch;};vector<Line> L;double run=0;double bx=r.uniform(0,30);
    vector<double> big(n);for(size_t j=0;j<n;j++)big[j]=r.uniform(-1,1);if(q.closed)big[n-1]=big[0];
    for(size_t i=0;i<B.size();i++){auto& b=B[i];run+=b.back;double h=b.y1-b.y0;int rows=b.soft?2:h>3.2?4:3;vector<double> jx(n),jz(n);for(size_t j=0;j<n;j++){jx[j]=r.uniform(-.28,.28);jz[j]=r.uniform(-1,1);}if(q.closed)jx[n-1]=jx[0],jz[n-1]=jz[0];
        vector<double> lay(n),pin(n,0.);vector<char> open(n);double w1=r.uniform(0,6),w2=r.uniform(.05,.12),slip=r.uniform(-.7,.7)*o.shear;if(b.soft)for(size_t j=0;j<n;j++)pin[j]=std::clamp(.55+.75*std::sin(q.s[j]*w2+w1)+r.uniform(-.2,.2),0.,1.);if(q.closed&&b.soft)pin[n-1]=pin[0];double cur=r.uniform(-1,1);bool cut=r.random()<.5;for(size_t j=0;j<n;j++){if(j&&q.s[j]-q.s[j-1]<.7&&!q.crack[j])cur=r.uniform(-1,1);if(q.crack[j])cut=r.random()<.5;lay[j]=cur*o.block;open[j]=cut;}if(q.closed)lay[n-1]=lay[0];
        for(int k=0;k<rows;k++){double t=rows==2?k:rows==3?std::array<double,3>{0,.82,1}[k]:std::array<double,4>{0,.45,.86,1}[k];Line l;l.kind=b.soft;l.pinch=pin;
            vector<double> mid(n);for(size_t j=0;j<n;j++)mid[j]=r.uniform(-1,1);if(q.closed)mid[n-1]=mid[0];
            for(size_t j=0;j<n;j++){double yy=b.y0+h*t,d=(b.soft?b.d*pin[j]*1.5:b.d)-run-o.lean*(yy-Y0)+(jz[j]*o.jitter+(b.soft?lay[j]*.4:lay[j]))*(b.y0>13.9?1+o.loose*2:1);if(!b.soft){if(k==rows-1)d-=.16+.32*std::abs(mid[j]);else if(k==0)d-=.1*std::abs(mid[j]);else d+=mid[j]*o.jitter*.7;}
                if(q.crack[j])d=open[j]?d+std::min(0.,jz[j])*.6:d-q.off[j]+(q.off[j-1]+q.off[j+1])*.5;double lim=o.out+(yy>13.9?o.over*std::min(1.,(yy-13.9)/2.5):0);if(d+q.off[j]>lim&&!q.closed)d=lim-q.off[j];double edge=(!q.closed&&(j==0||j+1==n))?0:1;P3 e=cross({0,1,0},q.n[j]);P3 p=q.p[j]+q.n[j]*d+e*((jx[j]+slip+o.shear*.075*(yy-Y0)*std::sin(q.s[j]*.075+ph*2))*edge);double wave=std::sin(PI*std::clamp((yy-Y0)/(Y1-Y0),0.,1.));double y=yy+wave*(o.dip*(q.s[j]-q.s[n/2])+o.wave*std::sin(q.s[j]*.11+ph))+(k&&k<rows-1?mid[(j*7+3)%n]*h*.06*(q.closed?0:1):0);if(i==0&&k==0)y=b.y0;if(o.top)y=std::min(y,o.top(p));p.y=y;l.p.push_back(p);}
            L.push_back(l);}}
    auto tri=[&](P3 a,P3 b,P3 c,std::array<double,2> ua,std::array<double,2> ub,std::array<double,2> uc,P3 out,int kind){P3 g=cross(b-a,c-a);double A=len(g);if(A<.004)return;P3 m=g*(1/A);if(dot(m,out)<0)m=-m;(void)kind;(void)ua;(void)ub;(void)uc;st.a.add({a,b,c},{{0,0},{0,0},{0,0}},{m});};
    auto uv=[&](size_t j,const P3& p){return std::array<double,2>{(q.s[j]+bx)/st.s,-(p.y+bx*.7)/st.s};};
    for(size_t i=0;i+1<L.size();i++){auto&a=L[i];auto&b=L[i+1];for(size_t j=0;j+1<n;j++){int kind=a.kind&&b.kind&&a.pinch[j]+a.pinch[j+1]>.7;P3 A=a.p[j],C=a.p[j+1],D=b.p[j+1],E=b.p[j];P3 out=(q.n[j]+q.n[j+1])*.5;P3 mv=(D+E-A-C)*.5;if(std::abs(mv.y)<.12)out=dot(mv,out)>0?P3{0,-1,0}:P3{0,1,0};
        auto ua=uv(j,A),uc=uv(j+1,C),ud=uv(j+1,D),ue=uv(j,E);if((i*3+j*5+j/3)%2){tri(A,C,D,ua,uc,ud,out,kind);tri(A,D,E,ua,ud,ue,out,kind);}else{tri(A,C,E,ua,uc,ue,out,kind);tri(C,D,E,uc,ud,ue,out,kind);}}}
    auto& e=L.back().p;if(o.capmode==1)for(size_t j=0;j+1<n;j++){P3 A=e[j],C=e[j+1],D=C-q.n[j+1]*o.cap,E=A-q.n[j]*o.cap;tri(A,C,D,{},{},{},{0,1,0},0);tri(A,D,E,{},{},{},{0,1,0},0);}
    if(o.capmode==2){P3 c;for(size_t j=0;j+1<n;j++)c=c+e[j];c=c*(1./(n-1));c.y+=o.cap;Pts in;for(size_t j=0;j<n;j++){P3 p=mix(c,e[j],.55);p.y+=o.cap*.3*big[j];in.push_back(p);}for(size_t j=0;j+1<n;j++){tri(e[j],e[j+1],in[j+1],{},{},{},{0,1,0},0);tri(e[j],in[j+1],in[j],{},{},{},{0,1,0},0);tri(in[j],in[j+1],c,{},{},{},{0,1,0},0);}}
}

// 덩어리 바위 하나. 충돌 상자를 비스듬한 면으로 깎고 얇은 틈 한 줄을 낸다. 높이 14 아래에서는 상자에서 1쯤까지만 깎는다(허공에 총알이 막히지 않게)
inline void boulder(Stone& st,P3 c,P3 s,double yaw,Rng& r,double hard=1){
    P3 g=s+P3{.5,.3,.5},h=g*.5;Hull k=Hull::box(-h,h);double m=std::min({g.x,g.y,g.z}),q=std::min(.98,m*.17)*std::min(1.,hard);bool tall=c.y+h.y>15.5;
    for(int sx:{-1,1})for(int sz:{-1,1}){double a=r.uniform(26,64);for(double t:{a-r.uniform(9,17),a+r.uniform(9,17)}){P3 n=unit(P3{sx*std::cos(rad(t)),r.uniform(-.03,.07),sz*std::sin(rad(t))});k.cut(n,dot(P3{sx*h.x,n.y>0?h.y*.2:-h.y*.2,sz*h.z},n)-q*r.uniform(.6,1.));}}
    for(int i=0;i<4;i++){double a=i*90+r.uniform(-7,7);P3 n=unit(P3{std::sin(rad(a)),r.uniform(0,.09),std::cos(rad(a))});k.cut(n,k.top(n)-q*r.uniform(.2,.75));}                                // 앞면을 조금씩 튼다
    for(int i=0;i<8;i++){double a=i*45+r.uniform(-17,17);P3 n=unit(P3{std::sin(rad(a)),r.uniform(.55,1.7),std::cos(rad(a))});k.cut(n,k.top(n)-q*r.uniform(.25,1.05));}                         // 위 모서리
    double w=std::max(h.x,h.z),tilt=std::min(.3,.62/w);P3 n=unit(P3{r.uniform(-tilt,tilt),1,r.uniform(-tilt,tilt)});k.cut(n,k.top(n)-q*r.uniform(.05,.3));
    if(tall)for(int i=0;i<3;i++){double a=i*120+r.uniform(0,90);P3 n=unit(P3{std::sin(rad(a)),r.uniform(.7,1.6),std::cos(rad(a))});k.cut(n,std::max(k.top(n)-m*r.uniform(.08,.26),dot(P3{std::sin(rad(a))*w*.96,14.2-c.y,std::cos(rad(a))*w*.96},n)));}
    double z0=0;for(int i=g.y>9?6:5;i>0;i--)z0+=r.uniform(0,1);uint32_t seed=(uint32_t)(z0*1e6); // 난수를 예전과 똑같은 개수만 뽑는다. 그래야 옆 바위와 그 충돌이 원본 자리에 놓인다
    size_t f0=st.a.f.size();st.push(c,yaw);for(auto& p:k.f){P3 n=unit(newell(p));if(n.y<-.95&&p[0].y<-h.y+.2)continue;st.face(p);}st.pop();
    double z=std::clamp(m/9,.22,1.);nature::weather(st.a,f0,{.cell=std::clamp(m*.15,.56,1.4),.amp=.8,.strata=3.4,.ledge=.5,.crack=.7,.flat=.7,.seed=seed,.tone=.22,.scale=z,.sand=.8,.foot=c.y-h.y});
}
// 잔돌 하나(지층 없음)
inline void chip(Mk& m,P3 c,P3 s,double yaw,Rng& r,double size=14){
    auto k=Hull::box(s*-.5,s*.5);double q=std::min({s.x,s.y,s.z});for(int i=0;i<7;i++){double a=i*51+r.uniform(-20,20);P3 n=unit(P3{std::sin(rad(a)),r.uniform(-.1,1.1),std::cos(rad(a))});k.cut(n,k.top(n)-q*r.uniform(.1,.38));}m.push(c,yaw);
    for(auto& p:k.f){P3 g=newell(p);if(len(g)<.004)continue;P3 n=unit(g);if(n.y<-.9)continue;P3 u=std::abs(n.y)>.8?P3{1,0,0}:unit(cross({0,1,0},n)),v=cross(n,u);vector<std::array<double,2>> uv;for(auto& q:p)uv.push_back({(dot(q,u)+c.x*3)/size,-(dot(q,v)+c.z*3)/size});m.add(p,uv,{n});}
    m.pop();
}
// 잔돌 무더기를 한꺼번에 깎는다
inline void rub(Mk& m,double cell,uint32_t seed){nature::weather(m,0,{.cell=cell,.amp=.7,.strata=3,.ledge=.4,.crack=.35,.flat=.8,.seed=seed,.tone=.3,.scale=.2,.sand=.55});}
// 절벽 한 줄. 길 c를 따라 바닥 y0에서 윗면 y1까지. top(p)는 그 자리의 윗면(경사로용)
struct Wall{double y0=0,y1=24;uint32_t seed=1;std::function<double(P3)> top;double cap=2.4;double lo=-.75,hi=.2;double wmin=3,wmax=10,cracks=.2;uint32_t layer=300;double over=.8,dip=.0;};
inline vector<Bed> ridge_beds(double y0,double y1,uint32_t layer,double over=.8){Rng rb(layer);auto B=beds(y0,y1,rb);for(auto& b:B)b.d=b.soft?-rb.uniform(.28,.42):rb.uniform(-.1,.12)+((b.y0+b.y1)/2>15?rb.uniform(-over*.6,over):0);return B;}
inline void cliff(Stone& st,const Pts& c,const Wall& o){Rng r(o.seed);auto q=path_plan(c,o.lo,o.hi,r,o.wmin,o.wmax,o.cracks);Skin k;k.jitter=.12;k.top=o.top;k.dip=o.dip;k.block=.16;k.out=.2;k.over=.6;k.shear=.35;k.cap=o.cap;k.capmode=o.cap>0;face_up(st,q,ridge_beds(o.y0,o.y1,o.layer,o.over),k,r);}
// 경계 절벽. 높이 14 아래는 충돌면(z = 0)에서 1 안에 붙고, 그 위는 층마다 뒤로 물러난다
inline void canyon(Stone& st,const Pts& c,double y1,uint32_t seed,const std::function<double(P3)>& top,double back=2.6,double cap=26){
    Rng r(seed);auto q=path_plan(c,-.55,.12,r,3,8,.1,1.4);Skin k;k.jitter=.16;k.block=.2;k.loose=1.;k.wave=1.1;k.out=.2;k.shear=.5;k.top=top;k.cap=cap;k.capmode=1;auto B=beds(0,y1,r,8.5,2.2);bool f=true;for(auto& b:B){bool low=b.y0<13.9;b.d=low?(b.soft?-r.uniform(.2,.38):r.uniform(-.1,.12)):b.soft?-r.uniform(.5,1.1):r.uniform(-.4,.4);if(!b.soft&&!f&&!low)b.back=r.random()<.3?back*r.uniform(1.6,2.8):back*r.uniform(.1,.7);f=false;}face_up(st,q,B,k,r);
}
// 먼 메사 하나. 위는 층진 절벽, 아래는 비탈. 가운데가 원점
inline void mesa(Stone& st,double rx,double rz,double h,uint32_t seed,int n=22){
    Rng r(seed);auto q=ring_plan(rx,rz,n,.24,r,2.4);double foot=h*r.uniform(.3,.42);Skin k;k.jitter=rx*.012;k.block=rx*.03;k.wave=h*.012;k.capmode=2;k.cap=h*.03;auto B=beds(foot,h,r,h*.2,h*.045);bool f=true;for(auto& b:B){b.d=b.soft?-rx*.02:r.uniform(-.01,.01)*rx;if(!b.soft&&!f)b.back=rx*r.uniform(.0,.09);f=false;}face_up(st,q,B,k,r);
    for(int j=0;j<n;j++){P3 a=q.p[j],b=q.p[j+1],na=q.n[j],nb=q.n[j+1];double ra=foot*1.25*(j%2?1.15:.85),rb=foot*1.25*((j+1)%n%2?1.15:.85);P3 up{0,foot+.6,0};st.face({a+up,b+up,b+nb*rb,a+na*ra});}
    double z=rx/14;nature::weather(st.a,0,{.cell=rx*.078,.amp=1.3,.strata=4.2,.ledge=.8,.crack=1.1,.flat=.8,.seed=seed,.tone=.3,.scale=z,.sand=.85});
}
// 절벽 밑에 쌓인 부스러기. 앞면이 z = 0, 바깥 +z로 3 안쪽, 높이 1.2 이하(발에 걸리지 않는다)
inline void talus(Mk& m,double x0,double x1,uint32_t seed,double dens=.7,double reach=3,double big=2){
    Rng r(seed);double x=x0+r.uniform(0,9);while(x<x1){double w=r.uniform(3,8);int n=int(w*dens*2.4);for(int i=0;i<n;i++){double u=(r.random()+r.random()-1)*w*.5,k=std::pow(r.random(),1.5)*(1-std::abs(u)/w),s=(1-k*.5)*(1-std::abs(u)/w)*r.uniform(.6,1)*big*(i==0?1.5:1);double X=std::clamp(x+u,x0,x1);chip(m,{X,s*.2,k*reach+.1},{s*r.uniform(.9,1.6),s*.8,s*r.uniform(.8,1.2)},r.uniform(0,360),r);}x+=w+r.uniform(4,15);}
}
// 벽 밑에 쌓인 모래. 앞면이 z = 0, 바깥 +z로 비스듬히 깔린다
inline void drift(Mk& m,double x0,double x1,uint32_t seed,double h=1.3,double reach=3.4,double size=44,double back=-1.2){
    Rng r(seed);vector<std::array<double,3>> v;for(double x=x0;;x+=r.uniform(2.6,5.5)){x=std::min(x,x1);bool e=x<=x0||x>=x1;double k=e?.05:std::max(.06,.5+.5*std::sin(x*.17+seed)+r.uniform(-.3,.25));v.push_back({x,h*k,reach*(.35+.65*k)*r.uniform(.8,1.1)});if(x>=x1)break;}
    auto P=[&](size_t i,int k){auto&a=v[i];return k==0?P3{a[0],a[1]*1.06,back}:k==1?P3{a[0],a[1]*.42,a[2]*.45}:P3{a[0],-.06,a[2]};};
    auto N=[&](size_t i,int k){size_t l=i?i-1:i,g=std::min(i+1,v.size()-1);P3 u=P(g,k)-P(l,k),w=P(i,std::min(k+1,2))-P(i,std::max(k-1,0));P3 n=unit(cross(w,u));return n.y<0?-n:n;};
    for(size_t i=0;i+1<v.size();i++)for(int k=0;k<2;k++){Pts q{P(i,k),P(i,k+1),P(i+1,k+1),P(i+1,k)};vector<std::array<double,2>> t;for(auto&e:q)t.push_back({e.x/size,-e.z/size});m.add(q,t,{N(i,k),N(i,k+1),N(i+1,k+1),N(i+1,k)});}
}
} // namespace ridge
