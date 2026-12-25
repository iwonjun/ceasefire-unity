#pragma once
// 폐허 만들기. 온전한 건물 메시를 들쭉날쭉한 높이면으로 잘라 내고, 안쪽 벽·층 바닥·방·철근·잔해를 채운다.
#include "city_map.hpp"

namespace city {
constexpr double WHOLE=1e4; // 잘리지 않은 곳의 높이
struct Bite{double x,z,rx,rz,low,edge=1.6;}; // 몸통 반폭에 대한 비율 자리와 반지름, 가운데 남는 높이(전체 높이의 비율)
struct Hole{int side;double u,y,r;};         // 벽 구멍. side 0 앞(-Z) 1 왼 2 뒤 3 오른, u는 -1~1, y는 스터드
struct Damage{vector<Bite> bites;vector<Hole> holes;double broken=.35;int seed=1;};

// 건물 안 격자의 높이면. 격자점은 조금씩 흔들어 층 바닥 끝이 곧게 나오지 않게 한다
struct Cut{
    double X,Z,H;int nx,nz;double sx,sz;vector<double> h;
    Cut(double X_,double Z_,double H_,const Damage& d):X(X_),Z(Z_),H(H_){
        nx=std::max(4,R0((X+4)/3.2));nz=std::max(4,R0((Z+4)/3.2));sx=(X+4)/nx;sz=(Z+4)/nz;Rng r(900+d.seed);h.assign((nx+1)*(nz+1),WHOLE);
        for(int j=0;j<=nz;j++)for(int i=0;i<=nx;i++){double x=-X/2-2+i*sx,z=-Z/2-2+j*sz,b=WHOLE,n=r.uniform(-1,1),n2=r.uniform(0,1);
            for(auto& q:d.bites){double u=(x/(X/2)-q.x)/q.rx,v=(z/(Z/2)-q.z)/q.rz,t=std::sqrt(u*u+v*v);if(t<1){double lo=H*q.low,y=lo+(H-lo)*std::pow(t,q.edge)+n*2.4+(n2>.8?3.5:0);if(y<H+3)b=std::min(b,std::max(2.5,y));}}
            h[j*(nx+1)+i]=b;}
    }
    double at(int i,int j)const{return h[std::clamp(j,0,nz)*(nx+1)+std::clamp(i,0,nx)];}
    double height(double x,double z)const{double a=(x+X/2+2)/sx,b=(z+Z/2+2)/sz;int i=std::clamp((int)std::floor(a),0,nx-1),j=std::clamp((int)std::floor(b),0,nz-1);a-=i;b-=j;double p=at(i,j),q=at(i+1,j),r=at(i+1,j+1),s=at(i,j+1);if(p>9e3&&q>9e3&&r>9e3&&s>9e3)return WHOLE;
        auto c=[&](double k){return std::min(k,H+4);};p=c(p);q=c(q);r=c(r);s=c(s);return a>=b?p+(q-p)*a+(r-q)*b:p+(r-s)*a+(s-p)*b;}
    double low(double x0,double x1,double z0,double z1)const{int a=std::clamp((int)std::floor((x0+X/2+2)/sx),0,nx),b=std::clamp((int)std::ceil((x1+X/2+2)/sx),0,nx),c=std::clamp((int)std::floor((z0+Z/2+2)/sz),0,nz),d=std::clamp((int)std::ceil((z1+Z/2+2)/sz),0,nz);double m=WHOLE;for(int j=c;j<=d;j++)for(int i=a;i<=b;i++)m=std::min(m,at(i,j));return m;}
    bool any()const{for(double a:h)if(a<9e3)return true;return false;}
};
struct Pv{P3 p,n;double u=0,v=0,s=0,t=0,w=0;uint32_t col=0;std::array<float,4> ex{};}; // w: 모서리 닳음
using Poly=vector<Pv>;
inline Poly clipPlane(const Poly& s,P3 n,double d){ // dot(p,n)<=d 쪽을 남긴다
    Poly out;for(size_t i=0;i<s.size();i++){const Pv &a=s[i],&b=s[(i+1)%s.size()];double da=d-dot(a.p,n),db=d-dot(b.p,n);if(da>=-1e-7)out.push_back(a);if((da>1e-7&&db<-1e-7)||(da<-1e-7&&db>1e-7)){double t=da/(da-db);Pv c=a;c.p=mix(a.p,b.p,t);c.n=mix(a.n,b.n,t);c.u+=(b.u-a.u)*t;c.v+=(b.v-a.v)*t;c.s+=(b.s-a.s)*t;c.t+=(b.t-a.t)*t;c.w+=(b.w-a.w)*t;out.push_back(c);}}
    return out;
}
inline P3 P(const V& a){return{a.x,a.y,a.z};}
inline vector<Poly> polys(const Mk& m){ // 같은 첫 꼭짓점으로 이어지는 삼각형 부채를 원래 다각형으로 되돌린다
    vector<Poly> r;auto pv=[&](unsigned i){auto& a=m.v[i];return Pv{P(a.p),P(a.n),a.u,a.v,a.s,a.t,(a.col>>24)/255.,a.col&0xffffffu,{a.ex[0],a.ex[1],a.ex[2],a.ex[3]}};};
    for(size_t i=0;i<m.f.size();){unsigned a=m.f[i];Poly q={pv(a),pv(m.f[i+1]),pv(m.f[i+2])};unsigned last=m.f[i+2];i+=3;while(i<m.f.size()&&m.f[i]==a&&m.f[i+1]==last){last=m.f[i+2];q.push_back(pv(last));i+=3;}r.push_back(std::move(q));}
    return r;
}
inline void emit(Mk& m,const Poly& q){if(q.size()<3)return;unsigned b=(unsigned)m.v.size();for(auto& a:q){Vertex o;o.p=V(a.p);o.n=V(a.n);o.u=(float)a.u;o.v=(float)a.v;o.s=(float)a.s;o.t=(float)a.t;o.col=a.col|(uint32_t)std::lround(tex::clamp01(a.w)*255)<<24;for(int k=0;k<4;k++)o.ex[k]=a.ex[k];if(a.ex[1]==1)m.pictures=true;m.v.push_back(o);}for(unsigned i=1;i+1<q.size();i++){m.f.push_back(b);m.f.push_back(b+i);m.f.push_back(b+i+1);}}
inline void bounds(const Poly& q,P3& lo,P3& hi){lo={1e9,1e9,1e9};hi=-lo;for(auto& a:q)for(int i=0;i<3;i++){lo.at(i)=std::min(lo.at(i),a.p.at(i));hi.at(i)=std::max(hi.at(i),a.p.at(i));}}

// 높이면 위를 잘라 낸다. o는 다각형 좌표를 건물 중심으로 옮기는 값
inline void slice(Mk& out,const Poly& q,const Cut& c,P3 o={}){
    P3 lo,hi;bounds(q,lo,hi);double m=c.low(lo.x-o.x,hi.x-o.x,lo.z-o.z,hi.z-o.z);if(hi.y<=m){emit(out,q);return;}
    double x0=o.x-c.X/2-2,z0=o.z-c.Z/2-2;int i0=std::clamp((int)std::floor((lo.x-x0)/c.sx+1e-6),0,c.nx-1),i1=std::clamp((int)std::ceil((hi.x-x0)/c.sx-1e-6)-1,0,c.nx-1),j0=std::clamp((int)std::floor((lo.z-z0)/c.sz+1e-6),0,c.nz-1),j1=std::clamp((int)std::ceil((hi.z-z0)/c.sz-1e-6)-1,0,c.nz-1);i1=std::max(i0,i1);j1=std::max(j0,j1);
    // 온전한 칸이 이어지면 한 조각으로 묶는다
    for(int j=j0;j<=j1;j++){Poly row=q;if(j>j0)row=clipPlane(row,{0,0,-1},-(z0+j*c.sz));if(j<j1)row=clipPlane(row,{0,0,1},z0+(j+1)*c.sz);if(row.size()<3)continue;
        for(int i=i0;i<=i1;){auto full=[&](int k){return c.at(k,j)>=hi.y&&c.at(k+1,j)>=hi.y&&c.at(k,j+1)>=hi.y&&c.at(k+1,j+1)>=hi.y;};int e=i;bool ok=full(i);if(ok)while(e<i1&&full(e+1))e++;
            Poly s=row;if(i>i0)s=clipPlane(s,{-1,0,0},-(x0+i*c.sx));if(e<i1)s=clipPlane(s,{1,0,0},x0+(e+1)*c.sx);
            if(s.size()>=3){if(ok)emit(out,s);else{double a=x0+i*c.sx,b=z0+j*c.sz;auto cap=[&](double k){return std::min(k,c.H+4);};double p=cap(c.at(i,j)),qh=cap(c.at(i+1,j)),r=cap(c.at(i+1,j+1)),t=cap(c.at(i,j+1));P3 dg{-1/c.sx,0,1/c.sz};double dd=dot({a,0,b},dg);
                for(int k:{0,1}){Poly z=clipPlane(s,k?-dg:dg,k?-dd:dd);if(z.size()<3)continue;double gx=k?(r-t)/c.sx:(qh-p)/c.sx,gz=k?(t-p)/c.sz:(r-qh)/c.sz;emit(out,clipPlane(z,{-gx,1,-gz},p-gx*a-gz*b));}}}
            i=e+1;}
    }
}
// 볼록 다각기둥 안쪽을 도려낸다. planes는 바깥을 향한다
inline void carve(vector<Poly>& qs,const vector<std::pair<P3,double>>& planes,P3 c,double r){
    vector<Poly> out;for(auto& q:qs){P3 lo,hi;bounds(q,lo,hi);bool far=false;for(int i=0;i<3;i++)far|=lo.at(i)>c.at(i)+r||hi.at(i)<c.at(i)-r;if(far){out.push_back(std::move(q));continue;}
        Poly in=q;for(auto& [n,d]:planes){Poly o=clipPlane(in,-n,-d);if(o.size()>=3)out.push_back(o);in=clipPlane(in,n,d);if(in.size()<3)break;}}
    qs.swap(out);
}
inline bool isGlass(const Poly& q){return q[0].ex[1]!=1&&(int)q[0].ex[0]==surf::Glass;}
inline bool inCell(const Poly& q,const Cell& c){if(q[0].ex[1]!=1)return false;double u=0,v=0;for(auto& a:q){u+=a.u;v+=a.v;}u=u/q.size()*1024;v=v/q.size()*1024;return u>c.x&&u<c.x+c.w&&v>c.y&&v<c.y+c.h;}
inline void recolor(Poly& q,const string& t){const Skin& k=book().skin.at(t);double size=surf::info(k.layer).size*k.scale;for(auto& a:q){double old=a.ex[1]==1?surf::info(surf::Paint).size:surf::info((int)a.ex[0]).size;a.s*=old/size;a.t*=old/size;a.col=Mk::rgba(k.tint,0)&0xffffffu;a.ex={(float)k.layer,0,a.ex[2],(float)k.rust};}}

inline void chunk(Mk& m,P3 c,double s,Rng& r,const string& t){double a=r.uniform(.5,1.3)*s,b=r.uniform(.25,.7)*s,d=r.uniform(.5,1.2)*s;size_t f=m.f.size();m.push(c,rotY(r.uniform(0,360))*rotX(r.uniform(-28,28))*rotZ(r.uniform(-28,28)));m.box({},{a,b,d},t,{.bevel=s>1.4?.08*s:0});m.pop();if(s>.75)nature::weather(m,f,{.cell=s*.34,.amp=.55,.strata=9,.ledge=.05,.crack=.35,.flat=1,.seed=(uint32_t)r.below(1<<30),.tone=.12,.scale=s*.17});}
inline void rebar(Mk& m,P3 p,P3 d,Rng& r){P3 q=p+d*r.uniform(.6,1.8)+P3{r.uniform(-.5,.5),r.uniform(-.4,.3),r.uniform(-.5,.5)};m.beam(p,q,.11,"rust");m.beam(q,q+d*r.uniform(.2,.7)+P3{r.uniform(-.6,.6),r.uniform(-.7,.1),r.uniform(-.6,.6)},.1,"rust");}

struct Block{P3 c,s;}; // 충돌 상자(건물 좌표)
struct Ruin{Mk mesh;vector<Block> blocks;Cut cut;};
// base: 몸통 부품, g0: 1층 높이, fh: 층 높이
inline Ruin ruin(const Mk& src,const Map::Bld& bl,const Damage& d){
    const Row& b=bl.parts[shellAt(bl.parts)];double X=b.s.x,Z=b.s.z,H=b.p.y+b.s.y/2;if(R0(b.yaw)%180)std::swap(X,Z);double base=b.p.y-b.s.y/2;Cut cut(X,Z,H,d);Rng r(1700+d.seed);Mk m(src.name+"_R",book(),"WALL");auto& W=book().sheets.at("WALL");
    auto qs=polys(src);bool ware=bl.kind=="Warehouse";
    // 유리: 큰 유리 띠는 3스터드 칸으로 나눠 군데군데 깨뜨린다
    vector<Poly> gl;for(auto& q:qs){bool g=inCell(q,W.at("glassA"))||inCell(q,W.at("glassB"));bool w=false;if(!g)for(int i=0;i<10&&!w;i++)w=inCell(q,W.at("win"+std::to_string(i)));if(!g&&!w)w=inCell(q,W.at("shopA"))||inCell(q,W.at("shopB"));
        if(w){if(r.random()<d.broken)recolor(q,r.random()<.7?"black":"dark");gl.push_back(q);continue;}
        if(!g){gl.push_back(q);continue;}
        P3 lo,hi;bounds(q,lo,hi);bool ax=hi.x-lo.x>hi.z-lo.z;double L=ax?hi.x-lo.x:hi.z-lo.z,s0=ax?lo.x:lo.z;if(lo.y>70||L<4){if(r.random()<d.broken*.4)recolor(q,"black");gl.push_back(q);continue;}
        int n=std::max(1,R0(L/4));vector<char> br(n);bool some=false;for(auto& k:br){k=r.random()<d.broken*.8;some|=k;}if(!some){gl.push_back(q);continue;}
        for(int i=0;i<n;){int e=i;while(e+1<n&&br[e+1]==br[i])e++;P3 ax_=ax?P3{1,0,0}:P3{0,0,1};Poly s=q;if(i)s=clipPlane(s,-ax_,-(s0+L*i/n));if(e<n-1)s=clipPlane(s,ax_,s0+L*(e+1)/n);if(s.size()>=3){if(br[i])recolor(s,"black");gl.push_back(s);}i=e+1;}}
    qs.swap(gl);
    // 벽 구멍
    struct S{P3 o,u,n;double w;};S sd[4]={{{0,0,-Z/2},{-1,0,0},{0,0,-1},X},{{-X/2,0,0},{0,0,1},{-1,0,0},Z},{{0,0,Z/2},{1,0,0},{0,0,1},X},{{X/2,0,0},{0,0,-1},{1,0,0},Z}};
    for(auto& h:d.holes){auto& s=sd[h.side];double um=std::max(0.,s.w/2-h.r*1.4-1);P3 c=s.o+s.u*std::clamp(h.u*s.w/2,-um,um)+P3{0,h.y,0};if(h.y+h.r+2>H||cut.low(c.x-h.r-1,c.x+h.r+1,c.z-h.r-1,c.z+h.r+1)<h.y+h.r+2)continue;/* 이미 무너진 자리 */int n=9;vector<P3> rim;double a0=r.uniform(0,40);for(int k=0;k<n;k++){double a=rad(a0+360.*k/n+r.uniform(-9,9)),q=h.r*r.uniform(.78,1.12);rim.push_back(s.u*(std::cos(a)*q)+P3{0,std::sin(a)*q*.95,0});}
        // 볼록하게 다듬는다
        for(int pass=0;pass<4;pass++)for(int k=0;k<n;k++){P3 a=rim[(k+n-1)%n],b2=rim[k],e=rim[(k+1)%n];P3 t=e-a,nn=cross(t,s.n);double w=dot(b2-a,nn);if(w<0.02)rim[k]=b2+nn*((0.05-w)/dot(nn,nn));}
        vector<std::pair<P3,double>> pl;for(int k=0;k<n;k++){P3 a=c+rim[k],e=c+rim[(k+1)%n];P3 nn=unit(cross(e-a,s.n));pl.push_back({nn,dot(a,nn)});}pl.push_back({s.n,dot(c,s.n)+3});pl.push_back({-s.n,-dot(c,s.n)+2.2});
        carve(qs,pl,c,h.r*1.25);
        double dp=6;P3 in=-s.n;for(int k=0;k<n;k++){P3 a=c+rim[k],e=c+rim[(k+1)%n];Pts q={a,e,e+in*1.5,a+in*1.5};P3 nn=unit(c-(a+e)*.5);m.poly(q,k%2?"concD":"stoneD",nn);if(r.random()<.8)rebar(m,mix(a,e,r.random())+in*.7,unit(nn*.7+s.n*r.uniform(0,.8)),r);}
        // 안쪽 방: 뒷벽, 바닥, 천장, 옆벽
        double w=h.r*1.35,y0=c.y-h.r*1.2,y1=c.y+h.r*1.2;P3 A=c+in*1.45;auto pt=[&](double u,double y,double k){P3 p=A+s.u*u+in*k;p.y=y;return p;};static const char* room[]={"dark","slate","concD","stoneD"};string rc=room[r.below(4)];
        m.poly({pt(-w,y0,dp),pt(w,y0,dp),pt(w,y1,dp),pt(-w,y1,dp)},rc,s.n);m.poly({pt(-w,y0,0),pt(w,y0,0),pt(w,y0,dp),pt(-w,y0,dp)},"concD",{0,1,0});m.poly({pt(-w,y1,0),pt(w,y1,0),pt(w,y1,dp),pt(-w,y1,dp)},"dark",{0,-1,0});
        m.poly({pt(-w,y0,0),pt(-w,y0,dp),pt(-w,y1,dp),pt(-w,y1,0)},rc,s.u);m.poly({pt(w,y0,0),pt(w,y0,dp),pt(w,y1,dp),pt(w,y1,0)},rc,-s.u);
        double fy=c.y-h.r*.25;P3 F=A+in*dp*.5;F.y=fy;if(h.r>3.4){P3 sz=s.u.x!=0?P3{2*w,.8,dp}:P3{dp,.8,2*w};m.box(F,sz,"concD");}for(int k=0;k<5;k++)chunk(m,pt(r.uniform(-w,w)*.7,y0+.4,r.uniform(.6,dp-1)),r.uniform(.7,1.5),r,k%2?"concL":"concD");
    }
    for(auto& q:qs)slice(m,q,cut);
    vector<Block> blocks;
    if(cut.any()){
        double g=ware?0:base>1?base:H>26?H-6*int((H-8.2)/6)-1:7.6,fh=6;if(bl.kind=="Tower")g=8;int nf=ware?0:std::max(1,int((H-g-.5)/fh));if(bl.kind=="Shop"){nf=std::max(1,R0((H-g-.8)/6));fh=(H-g-.8)/nf;}
        double t=1.5,top=0;for(double a:cut.h)top=std::min(top==0?WHOLE:top,a);double from=std::max(base,std::floor((top-g)/fh)*fh+g-1);if(ware)from=base;
        // 안쪽 벽과 잘린 윗면
        for(auto& s:sd){int n=std::max(3,R0(s.w/3.2));for(int k=0;k<n;k++){double u0=-s.w/2+s.w*k/n,u1=-s.w/2+s.w*(k+1)/n;auto wp=[&](double u,double in,double y){P3 p=s.o+s.u*u-s.n*in;p.y=y;return p;};auto hh=[&](double u,double in){P3 p=wp(u,in,0);return std::min(cut.height(p.x,p.z),H);};
                double ua=std::max(u0,-s.w/2+t),ub=std::min(u1,s.w/2-t);double a=hh(ua,t),b2=hh(ub,t);if(a>from+.2||b2>from+.2){Axes A{wp(0,t,0),-s.u,{0,1,0}};if(ub>ua)m.poly({wp(ua,t,from),wp(ub,t,from),wp(ub,t,std::max(b2,from)),wp(ua,t,std::max(a,from))},ware?"corrB":"plaster",-s.n,&A,1024,0);}
                double oa=hh(u0,0),ob=hh(u1,0);if(oa<H-.01||ob<H-.01||a<H-.01||b2<H-.01)if(std::max({oa,ob,a,b2})>base){m.poly({wp(u0,-.02,oa),wp(u1,-.02,ob),wp(ub,t,b2),wp(ua,t,a)},"concD",{0,1,0});if(!ware&&r.random()<.55)rebar(m,mix(wp(u0,.7,oa),wp(u1,.7,ob),r.random()),{0,1,0},r);}
                // 창틀 뒤가 보이는 안쪽 창
                if(!ware&&k%2==0&&ub>ua)for(int f=0;f<nf;f++){double y=g+f*fh+1.2;if(y<from||y+3.4>std::min(a,b2)-.4)continue;m.poly({wp(ua,t+.05,y),wp(ub,t+.05,y),wp(ub,t+.05,y+3.4),wp(ua,t+.05,y+3.4)},r.random()<.5?"glassL":"dark",-s.n);}}}
        // 층 바닥과 방
        if(!ware){double ix=X-2*t,iz=Z-2*t;double cs=bl.kind=="Tower"||H>80?6.4:4.8;int nx=std::max(2,R0(ix/cs)),nz=std::max(2,R0(iz/cs));auto id=[&](int i,int j){return j*(nx+1)+i;};vector<P3> gp((nx+1)*(nz+1));for(int j=0;j<=nz;j++)for(int i=0;i<=nx;i++){bool e=i==0||j==0||i==nx||j==nz;gp[id(i,j)]={-ix/2+ix*i/nx+(e?0:r.uniform(-1.3,1.3)),0,-iz/2+iz*j/nz+(e?0:r.uniform(-1.3,1.3))};}
            auto lv=[&](int i,int j){if(i<0||j<0||i>=nx||j>=nz)return 99;P3 c=(gp[id(i,j)]+gp[id(i+1,j+1)])*.5;double h=cut.height(c.x,c.z);if(h>=H-.3)return nf+1;return h<g?0:std::min(nf,1+int((h-g)/fh));}; // 0 땅, k 층 바닥 k장, nf+1 지붕까지 온전
            auto Y=[&](int k){return k==0?.55:g+(k-1)*fh;};static const char* rooms[]={"concD","stoneD","tan","concD","stone","roofD"};double th=.9;
            for(int j=0;j<nz;j++)for(int i=0;i<nx;i++){int a=lv(i,j);P3 q[4]={gp[id(i,j+1)],gp[id(i+1,j+1)],gp[id(i+1,j)],gp[id(i,j)]};auto up=[](P3 p,double y){p.y=y;return p;};
                if(a<=nf){double y=Y(a);m.poly({up(q[0],y),up(q[1],y),up(q[2],y),up(q[3],y)},(i*7+j*3+a)%5==0?"wood":a?"conc":"concD",{0,1,0});int n=r.below(3);for(int k=0;k<n;k++){P3 c=mix(mix(q[0],q[1],r.uniform(.2,.8)),mix(q[3],q[2],r.uniform(.2,.8)),r.uniform(.2,.8));double s=r.uniform(.6,a?1.5:2.6);chunk(m,up(c,y+s*.15),s,r,r.random()<.5?"concL":"concD");}}
                static const int DI[4]={0,1,0,-1},DJ[4]={1,0,-1,0};
                for(int e=0;e<4;e++){int c=lv(i+DI[e],j+DJ[e]);if(c>=a||c>nf)continue;P3 A=q[e],B=q[(e+1)%4];P3 mid=(q[0]+q[1]+q[2]+q[3])*.25,nn=cross(B-A,{0,1,0});nn=unit(nn);if(dot(nn,(A+B)*.5-mid)<0)nn=-nn;P3 in=-nn*3.4;P3 ai=A+in,bi=B+in;
                    for(int k=c+1;k<=std::min(a,nf+1);k++){double y=k==nf+1?H:Y(k),y0=Y(k-1);if(y-th<=y0)continue;string rc=rooms[(i/2*5+j/2*3+k*7)%6];
                        m.poly({up(A,y-th),up(B,y-th),up(B,y),up(A,y)},"concD",nn);m.poly({up(A,y-th),up(B,y-th),up(bi,y-th),up(ai,y-th)},"concD",{0,-1,0});m.poly({up(ai,y0),up(bi,y0),up(bi,y-th),up(ai,y-th)},rc,nn);if(k-1!=c)m.poly({up(A,y0),up(B,y0),up(bi,y0),up(ai,y0)},"woodD",{0,1,0});else m.poly({up(A,y0),up(B,y0),up(bi,y0),up(ai,y0)},"conc",{0,1,0});
                        if((i+j+k)%2==0){m.poly({up(A,y0),up(ai,y0),up(ai,y-th),up(A,y-th)},rc,unit(B-A));}if((i+j+k)%3==0)m.poly({up(B,y0),up(bi,y0),up(bi,y-th),up(B,y-th)},rc,unit(A-B));
                        if((i*3+j+k)%4==0)m.box(up(mix(A,B,.5)-nn*2.9,y0+1.9),{1.6,3.8,1.6},"woodD");
                        for(int z=0;z<2;z++)if(r.random()<.6)rebar(m,up(mix(A,B,r.random()),y-th*.5),nn,r);}}}
        }else{ // 창고: 휘어진 지붕 트러스와 바닥 잔해
            m.floor(-X/2+t,-Z/2+t,X/2-t,Z/2-t,.55,"roofing");int n=std::max(2,R0(X/9));for(int k=1;k<n;k++){double x=-X/2+X*k/n;P3 a{x,H-1,-Z/2+t},b2{x,H-1,Z/2-t};int s=6;P3 pr;for(int i=0;i<=s;i++){P3 p=mix(a,b2,i/(double)s);double h=cut.height(p.x,p.z);if(h<H)p.y=std::max(1.2,std::min(p.y,h-1)+r.uniform(-1.6,.4));if(i){m.beam(pr,p,.45,"rustD");m.beam(pr-P3{0,1.4,0},p-P3{0,1.4,0},.3,"rustD");m.beam(pr,p-P3{0,1.4,0},.2,"rust");}pr=p;}}
            for(int k=0;k<14;k++){double s=r.uniform(1.4,3.4);P3 p{r.uniform(-.42,.42)*X,.6+s*.15,r.uniform(-.42,.42)*Z};if(cut.height(p.x,p.z)<H)chunk(m,p,s,r,k%3?"concD":"concL");}}
        // 충돌: 칸마다 평균 높이
        int cx=std::max(1,R0(X/14)),cz=std::max(1,R0(Z/14));for(int j=0;j<cz;j++)for(int i=0;i<cx;i++){double a=0;for(int v=0;v<5;v++)for(int u=0;u<5;u++)a+=std::min(H,cut.height(-X/2+X*(i+(u+.5)/5)/cx,-Z/2+Z*(j+(v+.5)/5)/cz));a/=25;blocks.push_back({{-X/2+X*(i+.5)/cx,base+(a-base)/2,-Z/2+Z*(j+.5)/cz},{X/cx,std::max(1.,a-base),Z/cz}});}
    }else blocks.push_back({{0,b.p.y,0},{X,b.s.y,Z}});
    return{m,blocks,cut};
}
// 여러 건물에 걸친 간판 메시. 건물이 사라진 자리의 간판을 없앤다
inline Mk ruinSigns(const Mk& src,const vector<std::pair<P3,const Cut*>>& cuts){
    Mk m(src.name+"_R",book(),"ATL");Rng r(31);for(auto& q:polys(src)){P3 lo,hi;bounds(q,lo,hi);P3 c=(lo+hi)*.5;const Cut* k=nullptr;P3 o;for(auto& [p,x]:cuts)if(std::abs(c.x-p.x)<x->X/2+4&&std::abs(c.z-p.z)<x->Z/2+4){k=x;o=p;break;}
        if(k){double h=std::min({k->height(c.x-o.x,c.z-o.z),k->height((c.x-o.x)*.9,(c.z-o.z)*.9)});if(hi.y>h-.5)continue;}emit(m,q);}
    return m;
}
// 잔해 더미. 가운데 바닥이 원점, 밑이 넓은 언덕에 콘크리트 조각과 철근이 섞인다
inline Mk rubble(const string& name,double rx,double rz,double h,int seed,const string& chip="brickA"){
    Mk m=wall(name);Rng r(500+seed);int n=14,k=4;vector<vector<P3>> g(k+1,vector<P3>(n));for(int i=0;i<=k;i++)for(int j=0;j<n;j++){double t=1-i/(double)k,a=2*PI*(j+.5*(i%2))/n,q=t*r.uniform(.86,1.12);g[i][j]={std::cos(a)*rx*q,i==0?-.1:h*std::pow(1-t,.8)*r.uniform(.72,1.1),std::sin(a)*rz*q};}P3 top{0,h,0};
    for(int i=0;i<k;i++)for(int j=0;j<n;j++){int e=(j+1)%n;auto tri=[&](P3 a,P3 b,P3 c){P3 nn=cross(b-a,c-a);if(nn.y<0){std::swap(b,c);nn=-nn;}m.poly({a,b,c},"Gravel 8B857B w",unit(nn));};if(i==k-1){tri(g[i][j],g[i][e],top);continue;}if(i%2){tri(g[i][j],g[i][e],g[i+1][e]);tri(g[i][j],g[i+1][e],g[i+1][j]);}else{tri(g[i][j],g[i][e],g[i+1][j]);tri(g[i][e],g[i+1][e],g[i+1][j]);}}
    nature::weather(m,0,{.cell=.75,.amp=.8,.strata=3,.ledge=.2,.crack=.5,.flat=2.2,.seed=(uint32_t)seed,.tone=.25,.scale=.32});
    int c=int(22+rx*rz*.8);c=std::min(c,84);static const char* t[]={"concD","concL","concD","stoneD"};for(int i=0;i<c;i++){double a=r.uniform(0,2*PI),q=std::sqrt(r.random()),y=h*std::pow(1-q,.8);double s=r.uniform(.6,1.8)*(q>.7?.8:1.25);chunk(m,{std::cos(a)*rx*q*1.08,std::max(.1,y),std::sin(a)*rz*q*1.08},s,r,i%5==4?chip:t[i%4]);}
    for(int i=0;i<5;i++){double a=r.uniform(0,2*PI),q=r.uniform(.1,.6);P3 p{std::cos(a)*rx*q,h*(1-q)*.8,std::sin(a)*rz*q};rebar(m,p,unit({r.uniform(-1,1),1.2,r.uniform(-1,1)}),r);}
    for(int i=0;i<2+int(rx/4);i++){double a=r.uniform(0,360),q=r.uniform(.2,.7);m.push({std::cos(a)*rx*q,h*(1-q)*.75+.3,std::sin(a)*rz*q},rotY(a)*rotX(r.uniform(-24,24)));m.box({},{r.uniform(2,3.6),.45,r.uniform(3,5.5)},i%2?"panel":"concL",{.bevel=.06});m.pop();}
    return m;
}
// 포탄 구덩이. 바닥 충돌이 평평하므로 낮은 테두리와 어두운 속으로 그린다
inline Mk crater(const string& name,double R,int seed){
    Mk m=atl(name);Rng r(700+seed);const int n=44;auto ray=[&](int i){double a=2*PI*i/n;return 1+.34*(nature::fbm3({std::cos(a)*1.9,seed*3.,std::sin(a)*1.9},3,seed)-.5);};struct Ring{double q,y,ao;};
    auto skirt=[&](const vector<Ring>& g,const string& t){const Skin k=*m.skinOf(t);unsigned o=(unsigned)m.v.size();size_t c=g.size();auto P=[&](int i,int j){i=(i+n)%n;double a=2*PI*i/n;auto&e=g[std::clamp(j,0,(int)c-1)];double q=e.q*R*(1+(ray(i)-1)*std::min(1.,e.q*1.6))*(1+.07*(nature::hash3(i,j,seed,5)-.5)*(e.q>.2));return P3{std::cos(a)*q,e.y+(e.q>.15&&j+1<(int)c?.16*(nature::hash3(i,j,seed,9)-.5):0),std::sin(a)*q};};
        for(size_t j=0;j<c;j++)for(int i=0;i<n;i++){P3 u=P(i+1,j)-P(i-1,j),w=P(i,j+1)-P(i,(int)j-1),q=unit(cross(u,w));if(q.y<0)q=-q;Vertex v{};v.p=V(P(i,j));v.n=V(q);v.col=Mk::rgba(k.tint,.1);v.ex[0]=(float)k.layer;v.ex[1]=2;v.ex[2]=(float)g[j].ao;v.ex[3]=.2f;m.v.push_back(v);}
        for(size_t j=0;j+1<c;j++)for(int i=0;i<n;i++){unsigned a=(unsigned)(o+j*n+i),b=(unsigned)(o+j*n+(i+1)%n),d=a+n,e=b+n;m.f.insert(m.f.end(),{a,e,d,a,b,e});}};
    skirt({{0,.21,.25},{.22,.22,.3},{.42,.25,.42},{.6,.31,.6},{.76,.44,.8},{.9,.60,.95},{1.0,.64,1}},"Earth 4B4238 w");skirt({{.98,.58,1},{1.1,.50,1},{1.22,.30,.95},{1.38,.15,.9},{1.58,.05,.95},{1.85,-.04,1}},"Gravel 5D5850 w");
    for(int i=0;i<15;i++){double a=2*PI*(i+r.uniform(-.3,.3))/15,q=R*ray((int)(a/(2*PI)*n+n)%n)*r.uniform(.96,1.26);size_t f=m.f.size();m.push({std::cos(a)*q,r.uniform(.42,.62),std::sin(a)*q},rotY(-a*180/PI+r.uniform(-18,18))*rotZ(r.uniform(10,34)));m.box({},{r.uniform(1.2,2.7),.42,r.uniform(1.1,2.4)},i%3?"asphD":"asph");m.pop();nature::weather(m,f,{.cell=.5,.amp=.6,.strata=9,.ledge=.05,.crack=.4,.flat=.6,.seed=(uint32_t)(seed*50+i),.tone=.1,.scale=.2});}
    for(int i=0;i<30;i++){double a=r.uniform(0,2*PI),q=r.uniform(.7,1.9);chunk(m,{std::cos(a)*R*q,.12+.3*std::max(0.,1.3-q),std::sin(a)*R*q},r.uniform(.35,1.1),r,i%3?"asphD":"dirt");}return m;
}
} // namespace city
