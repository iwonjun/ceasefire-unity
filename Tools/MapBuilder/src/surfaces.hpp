#pragma once
// 실사풍 표면 재질. 되풀이해도 이음새가 없는 2048 화소 장을 재질마다 두 장씩 낸다.
//   A: 색 배율(빨강, 초록, 파랑. 0.5가 1배) + 가림막(도장이 벗겨지는 순서, 또는 높이)   sRGB
//   B: 노멀 x, y + 거칠기 + 틈새 그늘                                                  선형
// 색은 정점 색(바탕색)에 곱해 쓰므로, 나무나 바위처럼 고유한 색이 있는 것만 색을 담는다.
#include "tex.hpp"
#include <atomic>
#include <random>

namespace surf {
using std::string; using std::vector; using tex::Rgb; using tex::clamp01; using tex::fbm; using tex::hash; using tex::lerp; using tex::step; using tex::value; using tex::worley;

// 층 번호. 셰이더(MapSurface.hlsl)와 Unity(SurfaceArrays.cs)가 같은 순서를 쓴다
enum Layer{Paint,Steel,Galv,Rust,Conc,Form,Slab,Plaster,Corrug,Panel,Tread,Brick,Block,Asphalt,Paver,Setts,Gravel,Earth,Sand,Rock,Snow,Roof,Wood,Canvas,Rubber,Glass,Needle,Lane,Count};
struct Info{const char* name;double size;double metal;bool painted;}; // size: 장 하나의 폭(미터). painted: 닳으면 쇠가 드러난다
inline const Info& info(int k){
    static const Info T[Count]={{"Paint",4,0,true},{"Steel",2,1,false},{"Galv",2.5,1,false},{"Rust",2.5,.15,false},{"Conc",4,0,false},{"Form",4.8,0,false},{"Slab",6,0,false},{"Plaster",4,0,false},{"Corrug",2,0,true},{"Panel",4,0,true},{"Tread",1,1,false},{"Brick",1.92,0,false},{"Block",3.2,0,false},{"Asphalt",4,0,false},{"Paver",2.4,0,false},{"Setts",1.6,0,false},{"Gravel",2.5,0,false},{"Earth",5,0,false},{"Sand",5,0,false},{"Rock",7,0,false},{"Snow",5,0,false},{"Roof",4,0,false},{"Wood",2.4,0,false},{"Canvas",1.2,0,false},{"Rubber",1,0,false},{"Glass",3,0,false},{"Needle",2,0,false},{"Lane",3,0,true}};
    return T[k];
}

template<class F> void rows(int n,F f){int k=std::max(1u,std::min(10u,std::thread::hardware_concurrency()-2));std::atomic<int> next{0};vector<std::thread> job;for(int w=0;w<k;w++)job.emplace_back([&]{for(int y;(y=next++)<n;)f(y);});for(auto& j:job)j.join();}

// 화소 판 하나. 좌표는 감아 돈다
struct Field{
    int n;vector<float> a;explicit Field(int n,float v=0):n(n),a((size_t)n*n,v){}
    float& at(int x,int y){return a[(size_t)(y&(n-1))*n+(x&(n-1))];}
    float get(int x,int y)const{return a[(size_t)(y&(n-1))*n+(x&(n-1))];}
    // 부드러운 붓으로 선을 긋는다. 값은 큰 쪽이 남는다. 좌표는 0~1, 굵기는 화소
    void line(double x0,double y0,double x1,double y1,double w,double v){
        x0*=n;y0*=n;x1*=n;y1*=n;double dx=x1-x0,dy=y1-y0,l=std::sqrt(dx*dx+dy*dy);if(l<1e-6)return;int r=(int)std::ceil(w)+1;
        for(int y=(int)std::min(y0,y1)-r;y<=(int)std::max(y0,y1)+r;y++)for(int x=(int)std::min(x0,x1)-r;x<=(int)std::max(x0,x1)+r;x++){double t=clamp01(((x-x0)*dx+(y-y0)*dy)/(l*l)),ex=x-(x0+dx*t),ey=y-(y0+dy*t),d=std::sqrt(ex*ex+ey*ey);float q=(float)(v*(1-step(w*.35,w,d)));if(q>0){float& p=at(x,y);p=std::max(p,q);}}
    }
    // 갈라진 금: 조금씩 꺾이며 나아간다
    void crack(std::mt19937& g,double x,double y,double dir,int steps,double w,double v,double branch=.05){
        std::uniform_real_distribution<double> u(-1,1);for(int i=0;i<steps;i++){dir+=u(g)*u(g)*u(g)*1.1;double l=(6+4*u(g))/n,nx=x+std::cos(dir)*l,ny=y+std::sin(dir)*l;double k=w*(1-.6*i/steps);line(x,y,nx,ny,k,v*(1-.5*i/steps));x=nx;y=ny;if((u(g)+1)/2<branch&&steps>14)crack(g,x,y,dir+(u(g)>0?1:-1)*.9,steps/3,k*.7,v*.7,0);}
    }
    Field blur(int r)const{ // 상자 흐림 두 번
        Field o=*this;for(int pass=0;pass<2;pass++){Field t(n);rows(n,[&](int y){double s=0;for(int x=-r;x<=r;x++)s+=o.get(x,y);for(int x=0;x<n;x++){t.a[(size_t)y*n+x]=(float)(s/(2*r+1));s+=o.get(x+r+1,y)-o.get(x-r,y);}});rows(n,[&](int x){double s=0;for(int y=-r;y<=r;y++)s+=t.get(x,y);for(int y=0;y<n;y++){o.a[(size_t)y*n+x]=(float)(s/(2*r+1));s+=t.get(x,y+r+1)-t.get(x,y-r);}});}return o;
    }
};
struct Px{Rgb c{1,1,1};double h=0,rough=.8,mask=.5;}; // c: 선형 배율(1이 바탕색 그대로), h: 미터
using Fn=std::function<Px(double u,double v,int x,int y)>;
struct Out{Bytes a,b;int n;};
inline unsigned char srgb(double x){x=clamp01(x);x=x<=.0031308?x*12.92:1.055*std::pow(x,1/2.4)-.055;return(unsigned char)std::lround(x*255);}
inline Out bake(int n,double size,const Fn& f,double relief=1){
    vector<Px> t((size_t)n*n);rows(n,[&](int y){for(int x=0;x<n;x++)t[(size_t)y*n+x]=f((x+.5)/n,(y+.5)/n,x,y);});
    Field H(n);double lo=1e9,hi=-1e9;for(size_t i=0;i<t.size();i++){H.a[i]=(float)t[i].h;lo=std::min(lo,t[i].h);hi=std::max(hi,t[i].h);}
    Field s1=H.blur(3),s2=H.blur(14);double px=size/n,scale=std::max(1e-4,hi-lo);Out o{Bytes((size_t)n*n*4),Bytes((size_t)n*n*4),n};
    rows(n,[&](int y){for(int x=0;x<n;x++){size_t i=(size_t)y*n+x;auto& p=t[i];
        double gx=(H.get(x+1,y)-H.get(x-1,y))/(2*px)*relief,gy=(H.get(x,y+1)-H.get(x,y-1))/(2*px)*relief,l=1/std::sqrt(gx*gx+gy*gy+1);
        double dip=std::max(0.,(double)s1.a[i]-H.a[i])*2.2+std::max(0.,(double)s2.a[i]-H.a[i])*1.3,ao=1-.75*clamp01(dip/(scale*.55));
        o.a[i*4]=srgb(p.c.r*.5);o.a[i*4+1]=srgb(p.c.g*.5);o.a[i*4+2]=srgb(p.c.b*.5);o.a[i*4+3]=(unsigned char)std::lround(clamp01(p.mask)*255);
        o.b[i*4]=(unsigned char)std::lround(127.5-gx*l*127.5);o.b[i*4+1]=(unsigned char)std::lround(127.5+gy*l*127.5);o.b[i*4+2]=(unsigned char)std::lround(clamp01(p.rough)*255);o.b[i*4+3]=(unsigned char)std::lround(ao*255);}});
    return o;
}

inline Rgb lin(unsigned c){auto f=[](double x){x/=255;return x<=.04045?x/12.92:std::pow((x+.055)/1.055,2.4);};return{f(c>>16&255),f(c>>8&255),f(c&255)};}
inline double ridge(double x){return 1-std::abs(2*x-1);}
// 짧게 긁힌 자국 판
inline Field scratches(int n,uint32_t seed,int count,double lo,double hi,double w){
    Field f(n);std::mt19937 g(seed);std::uniform_real_distribution<double> u(0,1);for(int i=0;i<count;i++){double x=u(g),y=u(g),a=u(g)*6.283,l=lo+(hi-lo)*u(g)*u(g);f.line(x,y,x+std::cos(a)*l,y+std::sin(a)*l,w*(.6+.8*u(g)),.35+.65*u(g));}return f;
}
inline Field cracks(int n,uint32_t seed,int count,int steps,double w){Field f(n);std::mt19937 g(seed);std::uniform_real_distribution<double> u(0,1);for(int i=0;i<count;i++)f.crack(g,u(g),u(g),u(g)*6.283,(int)(steps*(.5+u(g))),w,1);return f;}
// 번진 얼룩 판
inline Field blots(int n,uint32_t seed,int count,double lo,double hi){Field f(n);std::mt19937 g(seed);std::uniform_real_distribution<double> u(0,1);for(int i=0;i<count;i++){double x=u(g),y=u(g),r=(lo+(hi-lo)*u(g)*u(g))*n,v=.4+.6*u(g);int R=(int)(r*1.5);for(int b=-R;b<=R;b++)for(int a=-R;a<=R;a++){double d=std::sqrt(double(a*a+b*b))/r;int X=(int)(x*n)+a,Y=(int)(y*n)+b;d+=(value(X*.03,Y*.03,1<<20,1<<20,seed+i)-.5)*.7;float q=(float)(v*(1-step(.55,1.05,d)));float& p=f.at(X,Y);p=std::max(p,q);}}return f;}
inline double wob(double u,double v,int p,uint32_t s){return fbm(u,v,p,3,s)-.5;}
inline double stretch(double x,double k){return clamp01((x-.5)*k+.5);}
// 도장 벗겨지는 순서. 0에 가까운 자리부터 벗겨진다
inline double flakes(double u,double v,uint32_t s){double a=u+wob(u,v,18,s+5)*.03,b=v+wob(u,v,18,s+6)*.03;auto w=worley(a,b,46,46,s+7);auto w2=worley(a,b,118,118,s+8);return stretch(.40*fbm(a,b,9,6,s)+.30*fbm(a,b,60,4,s+1)+.13*w.id+.17*w2.id,1.8);}
struct Cellar{double fu,fv,id,d;int i,j;}; // 벽돌 쌓기: 칸 안 좌표, 칸 번호, 가장자리까지의 거리(미터)
inline Cellar bond(double u,double v,int nx,int ny,double w,double h,double shift,uint32_t s,double jag){
    Cellar c;double y=v*ny;c.j=(int)std::floor(y);c.fv=y-c.j;double x=u*nx+(c.j&1)*shift;c.i=(int)std::floor(x);c.fu=x-c.i;c.i=tex::wrap(c.i,nx);c.id=hash(c.i,c.j,s);c.d=std::min(std::min(c.fu,1-c.fu)*w,std::min(c.fv,1-c.fv)*h)+jag*(fbm(u,v,nx*7,ny*4,3,s+3)-.5);return c;
}

inline Out make(int layer,int n){
    const double S=info(layer).size;const uint32_t s=1000u+layer*977u;auto grey=[](double k){return Rgb{k,k,k};};
    switch(layer){
    case Lane:{ // 바닥과 벽에 칠한 페인트. 닳으면 콘크리트나 아스팔트가 드러난다(SurfaceArrays.cs가 따로 표시한다)
        Field a=scratches(n,s,420,.01,.12,1.6),k=cracks(n,s,8,110,1.6);return bake(n,S,[=](double u,double v,int x,int y){double m=fbm(u,v,4,6,s),f=fbm(u,v,210,3,s+1),q=std::max(a.get(x,y),k.get(x,y));auto w=worley(u,v,150,150,s+2);Px p;p.c=grey(1+.22*(m-.5)+.12*(f-.5)-.12*step(.5,.8,fbm(u,v,8,6,s+3)));p.rough=.62+.16*(m-.5)+.1*(f-.5);p.h=.0003*f-.0005*q;p.mask=stretch(.40*fbm(u,v,11,6,s+4)+.35*fbm(u,v,70,4,s+5)+.25*w.id,1.6)-.4*q;return p;});}
    case Paint:{Field a=scratches(n,s,520,.004,.05,1.1),b=scratches(n,s+1,46,.05,.22,1.3);return bake(n,S,[=](double u,double v,int x,int y){double m=fbm(u,v,4,6,s),f=fbm(u,v,190,3,s+1),sm=step(.52,.8,fbm(u,v,9,6,s+2)),q=std::max(a.get(x,y),b.get(x,y));Px p;p.c=grey(1+.16*(m-.5)+.07*(f-.5)-.13*sm+.10*q);p.rough=.40+.16*(m-.5)+.2*sm+.16*q+.05*(f-.5);p.h=.0004*fbm(u,v,130,3,s+3)+.004*fbm(u,v,3,2,s+4)-.0003*q;p.mask=flakes(u,v,s+10)-.45*q;return p;});}
    case Steel:{Field a=scratches(n,s,900,.01,.12,.9);return bake(n,S,[=](double u,double v,int x,int y){double br=fbm(u,v,6,700,2,s),m=fbm(u,v,5,6,s+1),st=step(.55,.78,fbm(u,v,7,6,s+2)),q=a.get(x,y);Px p;double k=1+.13*(br-.5)+.22*(m-.5)-.28*st+.22*q;p.c={k,k*(1-.03*st),k*(1-.09*st)};p.rough=.33+.16*br+.18*(m-.5)+.26*st-.08*q;p.h=.00012*br+.0015*fbm(u,v,4,3,s+3)-.0002*q;return p;});}
    case Galv:{return bake(n,S,[=](double u,double v,int,int){double a=u+wob(u,v,30,s)*.02,b=v+wob(u,v,30,s+1)*.02;auto w=worley(a,b,30,30,s+2);auto w2=worley(a,b,71,71,s+3);double m=fbm(u,v,4,6,s+4),wr=step(.6,.82,fbm(u,v,11,6,s+5)),dr=step(.55,.9,fbm(u,v,26,3,4,s+6));Px p;double k=.84+.2*w.id+.08*w2.id+.2*(m-.5)+.18*wr-.2*dr;p.c={k,k,k*(1-.05*dr)};p.rough=.36+.16*w.id+.3*wr+.15*dr;p.h=.0001*w.id+.002*fbm(u,v,3,3,s+7)+.0002*wr;return p;});}
    case Rust:{return bake(n,S,[=](double u,double v,int,int){double a=u+wob(u,v,7,s)*.05,b=v+wob(u,v,7,s+1)*.05,m=fbm(a,b,5,7,s+2),f=fbm(u,v,60,5,s+3),dr=fbm(u,v,40,7,4,s+4);auto w=worley(a,b,34,34,s+5);double fl=step(.05,.4,w.f2-w.f1);Rgb c=tex::mix(lin(0x2B1E1A),lin(0x573526),step(.28,.62,m));c=tex::mix(c,lin(0x8C5630),step(.54,.82,m*.55+f*.45)*.8);c=tex::mix(c,lin(0x64402C),.35*step(.45,.75,dr));Px p;p.c=c*(.75+.5*f);p.rough=.82+.14*f;p.h=.0016*f+.0009*fl*step(.4,.6,m)+.003*m;return p;});}
    case Conc:case Form:{
        Field k=cracks(n,s,layer==Conc?5:3,90,1.6);Field sm=blots(n,s+4,layer==Conc?16:10,.01,.06);return bake(n,S,[=](double u,double v,int x,int y){
            double m=fbm(u,v,3,7,s,.55),f=fbm(u,v,150,4,s+1),ag=worley(u,v,330,330,s+2,1).id,cl=fbm(u,v,17,5,s+3);auto w=worley(u,v,96,96,s+5,1);double r=.05+.16*hash((int)(w.id*9999),3,s),pit=(w.id<.45?1:0)*(1-step(r*.7,r,w.f1)),cr=k.get(x,y),wet=step(.5,.75,fbm(u,v,5,6,s+6));
            double t=1+.34*(m-.5)+.14*(f-.5)+.10*(ag-.5)+.14*(cl-.5)-.34*pit-.45*cr-.14*wet-.16*sm.get(x,y);double h=.0025*m+.0006*f-.0022*pit-.0012*cr;double rough=.86+.1*(f-.5)-.16*wet;
            if(layer==Form){double pu=u*2,pv=v*2;int i=(int)pu,j=(int)pv;double fu=pu-i,fv=pv-j,e=std::min(std::min(fu,1-fu),std::min(fv,1-fv))*2.4;double seam=1-step(.002,.007,e),fin=step(.006,.010,e)*(1-step(.012,.02,e));double id=hash(i,j,s+8);h+=.0022*(id-.5)-.003*seam+.0014*fin*fbm(u,v,40,3,s+9);t*=1+.13*(id-.5)-.25*seam;
                double tu=std::abs(std::abs(fu-.5)-.3)*2.4,tv=std::abs(std::abs(fv-.5)-.3)*2.4,d=std::sqrt(tu*tu+tv*tv),hole=1-step(.017,.022,d);h-=.012*hole;t*=1-.62*hole;double run=(1-step(.012,.05,tu))*step(.2,.24,std::fmod(fv+.0,1.))*step(.42,.7,fbm(u,v,60,5,4,s+11));t*=1-.18*run*fbm(u,v,30,2,4,s+12);
                double dr=step(.5,.85,fbm(u,v,44,3,5,s+13));t*=1-.16*dr;double grain=fbm(u,v,3,260,3,s+14);h+=.0005*grain;t*=1+.06*(grain-.5);}
            Px p;p.c={t*1.01,t,t*.985};p.rough=rough;p.h=h;return p;});}
    case Slab:{
        Field k=cracks(n,s,7,120,1.5),oil=blots(n,s+1,22,.004,.035),sc=scratches(n,s+2,420,.005,.07,1);Field tr(n);std::mt19937 g(s);std::uniform_real_distribution<double> q(0,1);
        for(int i=0;i<9;i++){double cx=q(g),cy=q(g),r=.25+q(g)*.9,a0=q(g)*6.28,arc=.25+.5*q(g),w=11+6*q(g),v=.18+.4*q(g);int N=60;for(int pair=0;pair<2;pair++)for(int j=0;j<N;j++){double a=a0+arc*j/N,b=a0+arc*(j+1)/N,R=r+pair*.052;tr.line(cx+std::cos(a)*R,cy+std::sin(a)*R,cx+std::cos(b)*R,cy+std::sin(b)*R,w,v*std::sin(3.14*(j+.5)/N));}}
        return bake(n,S,[=](double u,double v,int x,int y){double m=fbm(u,v,3,7,s+3),f=fbm(u,v,230,3,s+4),tw=fbm(u+wob(u,v,6,s+5)*.1,v,11,7,s+6),pol=step(.42,.72,fbm(u,v,6,6,s+7)),fu=std::abs(u*2-std::round(u*2))*3,fv=std::abs(v*2-std::round(v*2))*3,e=std::min(fu,fv),j=1-step(.004,.008,e),lip=1-step(.008,.05,e);double o=oil.get(x,y),c=k.get(x,y),q=sc.get(x,y),t=tr.get(x,y)*(.45+.55*fbm(u,v,120,2,s+8)),id=hash((int)(u*2),(int)(v*2),s+9);
            Px p;double z=1+.26*(m-.5)+.10*(f-.5)+.16*(tw-.5)+.09*(id-.5)-.55*j-.10*lip*tw-.38*t-.42*o-.4*c+.10*q;p.c={z,z*(1-.01*o),z*(1-.05*o)};p.rough=.60-.24*pol+.12*(tw-.5)+.06*(f-.5)+.22*j+.14*q-.18*o+.10*t;p.h=.0014*m+.00025*f-.006*j-.0012*c-.0003*q+.0012*(id-.5);return p;});}
    case Plaster:{Field k=cracks(n,s,9,110,1.4);return bake(n,S,[=](double u,double v,int x,int y){double m=fbm(u,v,3,6,s),tr=fbm(u+wob(u,v,9,s+1)*.08,v+wob(u,v,9,s+2)*.08,24,5,s+3),f=fbm(u,v,240,3,s+4),dr=step(.52,.86,fbm(u,v,38,2,5,s+5)),fall=step(.71,.75,fbm(u,v,5,6,s+6)),c=k.get(x,y);Px p;double z=1+.18*(m-.5)+.08*(f-.5)+.06*(tr-.5)-.20*dr-.35*c-.36*fall;p.c={z,z*(1-.01*dr),z*(1-.04*dr)};p.rough=.88+.08*(f-.5);p.h=.0028*tr+.0006*f-.0014*c-.007*fall+.002*fall*fbm(u,v,60,4,s+7);return p;});}
    case Corrug:{Field a=scratches(n,s,160,.004,.06,1);return bake(n,S,[=](double u,double v,int x,int y){
        double r=u*10,fr=r-std::floor(r),d=std::abs(fr-.5)*2;double top=step(.32,.56,d);double h=.028*top;double e=v*S,lap=1-step(.0,.006,e);h+=.0015*step(.0,.004,e)*(1-step(.02,.5,e));int rib=(int)r;
        double sx=(fr-.5)*.2,b1=std::sqrt(sx*sx+(e-.06)*(e-.06)),b2=std::sqrt(sx*sx+(e-1.06)*(e-1.06)),b=std::min(b1,b2),bolt=1-step(.011,.014,b),wash=1-step(.018,.021,b);if(rib%2){bolt=wash=0;b=9;}h+=.006*bolt+.0015*wash;
        double by=b1<b2?e-.06:e-1.06;if(by<0||rib%2)by=9;double run=(rib%2?0:1)*(1-step(.004,.022,std::abs(sx+.006*wob(u,v,30,s+8))))*(1-step(.02,.55,by))*fbm(u,v,40,6,4,s+9);
        double m=fbm(u,v,3,6,s+1),dr=step(.5,.85,fbm(u,v,50,2,5,s+2)),f=fbm(u,v,160,3,s+3),q=a.get(x,y);Px p;double z=1+.15*(m-.5)+.06*(f-.5)-.17*dr-.14*(1-top)-.4*lap-.4*run+.06*q;p.c={z,z*(1-.22*run),z*(1-.4*run)};p.rough=.48+.16*dr+.1*(m-.5)+.2*run;p.h=h+.0012*fbm(u,v,6,3,s+4);p.mask=flakes(u,v,s+10)-.30*run-.3*q+.05;return p;});}
    case Panel:{Field a=scratches(n,s,380,.004,.05,1.1);return bake(n,S,[=](double u,double v,int x,int y){
        double pu=u*2,pv=v*2;int i=(int)pu,j=(int)pv;double fu=(pu-i)*2,fv=(pv-j)*2,ex=std::min(fu,2-fu),ey=std::min(fv,2-fv),e=std::min(ex,ey),id=hash(i,j,s);double seam=1-step(.003,.0065,e),fl=step(.0065,.009,e)*(1-step(.055,.058,e));
        double bu=std::fmod(fu,.25)-.125,bv=std::fmod(fv,.25)-.125,d1=std::sqrt((ex-.032)*(ex-.032)+bv*bv),d2=std::sqrt((ey-.032)*(ey-.032)+bu*bu),d=std::min(d1,d2),bolt=1-step(.0095,.0125,d),ring=1-step(.012,.017,d);
        double m=fbm(u,v,4,6,s+1),f=fbm(u,v,170,3,s+2),dr=step(.52,.86,fbm(u,v,42,2,5,s+3)),sm=step(.55,.8,fbm(u,v,8,6,s+4)),q=a.get(x,y),dent=fbm(u,v,5,3,s+5);double grime=(1-step(.006,.05,e))*fbm(u,v,20,4,s+6);
        Px p;double z=1+.09*(id-.5)+.14*(m-.5)+.06*(f-.5)-.62*seam-.15*dr-.10*sm-.28*grime-.18*(ring-bolt)+.09*q;p.c={z,z*(1-.03*grime),z*(1-.07*grime)};p.rough=.42+.18*(m-.5)+.18*sm+.14*dr+.2*grime+.14*q;p.h=.0018*(id-.5)-.007*seam+.0022*fl+.0045*bolt+.006*dent+.0003*fbm(u,v,120,3,s+7)-.0003*q;p.mask=flakes(u,v,s+10)-.35*q-.12*(1-step(.0,.03,std::abs(e-.03)))+.03;return p;});}
    case Tread:{Field a=scratches(n,s,240,.01,.12,1.2);return bake(n,S,[=](double u,double v,int x,int y){double P=20,gu=u*P,gv=v*P;double best=0;for(int k=0;k<2;k++){double x0=gu+k*.5,y0=gv+k*.5;double fx=x0-std::floor(x0)-.5,fy=y0-std::floor(y0)-.5;double q=(k?1:-1)*.7071,A=fx*.7071+fy*q,B=-fx*q+fy*.7071;double L=.36,W=.085*(1-(A*A)/(L*L));if(std::abs(A)<L)best=std::max(best,1-step(W*.45,W,std::abs(B)));}
        double m=fbm(u,v,4,6,s),f=fbm(u,v,200,3,s+1),dirt=step(.42,.75,fbm(u,v,7,6,s+2))*(1-best),q=a.get(x,y);Px p;double z=1+.15*(m-.5)+.08*(f-.5)+.18*best-.45*dirt+.14*q;p.c={z,z*(1-.04*dirt),z*(1-.12*dirt)};p.rough=.40-.12*best+.42*dirt+.08*(f-.5);p.h=.0024*best+.0002*f-.0002*q;return p;});}
    case Brick:{return bake(n,S,[=](double u,double v,int,int){auto c=bond(u,v,8,24,.24,.08,.5,s,.006);double k=step(.0045,.0085,c.d),f=fbm(u,v,150,4,s+4),m=fbm(u,v,3,6,s+5),wn=fbm(u,v,40,4,s+6),sp=step(.74,.8,fbm(u,v,26,5,s+7)+(c.id-.5)*.12)*k,dr=step(.55,.9,fbm(u,v,30,2,5,s+8));
        double t=.66+.62*c.id+(c.id<.10?-.22:0),hu=hash(c.i,c.j,s+9)-.5;Px p;double z=t*(1+.30*(f-.5)+.2*(wn-.5)+.2*(m-.5)-.25*sp-.16*dr);p.c={z*(1+.10*hu),z,z*(1-.12*hu)};if(k<1){double g=1+.3*(f-.5)-.2*dr;p.c=tex::mix(grey(g),p.c,k);}p.mask=1-k;p.rough=.88+.08*(f-.5);p.h=.0075*step(.002,.013,c.d)+.0012*f*k+.0012*wn-.004*sp+(c.id-.5)*.0022*k;return p;});}
    case Block:{return bake(n,S,[=](double u,double v,int,int){auto c=bond(u,v,4,8,.8,.4,.5,s,.007);double k=step(.005,.010,c.d),f=fbm(u,v,130,4,s+4),m=fbm(u,v,3,6,s+5),wn=fbm(u,v,22,6,s+6),dr=step(.52,.88,fbm(u,v,34,2,5,s+8));auto w=worley(u,v,80,80,s+7,1);double pit=(w.id<.25?1:0)*(1-step(.08,.2,w.f1));Px p;double z=(.88+.24*c.id)*(1+.18*(f-.5)+.22*(wn-.5)+.16*(m-.5)-.22*pit-.2*dr);double hu=hash(c.i,c.j,s+9)-.5;p.c={z*(1+.04*hu),z,z*(1-.05*hu)};if(k<1)p.c=tex::mix(grey(.95-.2*dr),p.c,k);p.mask=1-k;p.rough=.84+.1*(f-.5);p.h=.010*step(.003,.02,c.d)+.0016*wn+.0005*f-.002*pit+(c.id-.5)*.002;return p;});}
    case Asphalt:{Field k=cracks(n,s,9,170,2.2),seal=cracks(n,s+1,3,150,9),oil=blots(n,s+2,18,.004,.03);Field tr(n);std::mt19937 g(s);std::uniform_real_distribution<double> q(0,1);for(int i=0;i<4;i++){double x=q(g),b=q(g)*.06-.03;for(int j=0;j<40;j++)tr.line(x+b*std::sin(j*.157),j/40.,x+b*std::sin((j+1)*.157),(j+1)/40.,34,.35+.3*q(g));}Field tr2=tr.blur(12);
        return bake(n,S,[=](double u,double v,int x,int y){auto a=worley(u,v,210,210,s+3,1),b=worley(u,v,400,400,s+4,1);double m=fbm(u,v,3,7,s+5),f=fbm(u,v,300,2,s+6),wear=step(.35,.75,fbm(u,v,6,6,s+7));double st=(1-step(.22,.52,a.f1))*(.4+.6*wear),s2=(1-step(.2,.5,b.f1))*.7;double c=k.get(x,y),se=seal.get(x,y)>.35?1:0,o=oil.get(x,y),t=tr2.get(x,y);
            double z=.72+.95*st*(a.id-.25)+.38*s2*(b.id-.3)+.42*(m-.5)+.10*(f-.5)-.45*c-.16*t-.3*o;z=lerp(z,.34+.08*f,se);Px p;p.c={z*1.01,z,z*.99};p.rough=lerp(.90-.10*st*a.id-.12*t,.42,se)-.15*o;p.h=(.0022*st*(.5+.5*a.id)+.0010*s2)*(1-se)-.005*c+.0016*se+.003*m;return p;});}
    case Paver:{Field k=cracks(n,s,6,60,1.6);return bake(n,S,[=](double u,double v,int x,int y){auto c=bond(u,v,4,4,.6,.6,0,s,.006);double f=fbm(u,v,190,3,s+4),m=fbm(u,v,3,6,s+5),wn=fbm(u,v,17,6,s+6),ch=step(.60,.70,fbm(u,v,44,5,s+7))*(1-step(.008,.030,c.d)),j=step(.003,.007,c.d-.006*ch),gum=(worley(u,v,26,26,s+8,1).f1<.10)?1:0,cr=k.get(x,y);double tx=(hash(c.i,c.j,s+9)-.5)*.006,ty=(hash(c.i,c.j,s+10)-.5)*.006;Px p;double z=(.88+.24*c.id)*(1+.16*(f-.5)+.2*(wn-.5)+.18*(m-.5)-.3*cr-.2*gum-.12*ch);p.c={z,z,z*.985};if(j<1)p.c=tex::mix(grey(.62),p.c,j);p.mask=(1-j)*.9;p.rough=.80+.1*(f-.5)+.05*(wn-.5);p.h=.007*step(.002,.010,c.d-.008*ch)+(c.fu-.5)*tx+(c.fv-.5)*ty+.0006*f-.001*cr;return p;});}
    case Setts:{return bake(n,S,[=](double u,double v,int,int){auto c=bond(u,v,14,16,.114,.1,.5,s,.010);double k=step(.003,.012,c.d),f=fbm(u,v,150,4,s+4),m=fbm(u,v,3,6,s+5);double dome=std::sqrt(clamp01(c.d/.017));Px p;double z=(.72+.56*c.id)*(1+.22*(f-.5)+.2*(m-.5));double hu=hash(c.i,c.j,s+9)-.5;p.c={z*(1+.08*hu),z,z*(1-.08*hu)};if(k<1)p.c=tex::mix(grey(.55),p.c,k);p.mask=1-k;p.rough=.72+.14*(f-.5)+.2*(1-k);p.h=.011*dome+.0022*f+.002*wob(u,v,60,s+12)+(c.id-.5)*.004*k;return p;});}
    case Gravel:{return bake(n,S,[=](double u,double v,int,int){double a=u+wob(u,v,30,s)*.012,b=v+wob(u,v,30,s+1)*.012;auto w=worley(a,b,46,46,s+2),q=worley(a,b,104,104,s+3),r=worley(a,b,230,230,s+4);double big=(w.id>.35?1:0)*(1-step(.30,.50,w.f1)),mid=(1-step(.28,.5,q.f1)),small=1-step(.25,.5,r.f1);double h=std::max(std::max(big*(.030-.05*w.f1*w.f1),mid*(.012-.02*q.f1*q.f1)),small*.004);double id=big>.3?w.id:mid>.3?q.id:r.id,f=fbm(u,v,200,3,s+5),m=fbm(u,v,3,5,s+6);double low=step(.0,.010,h);Px p;double z=(.55+.8*id)*(1+.2*(f-.5)+.2*(m-.5))*lerp(.42,1,low);double hu=hash((int)(id*9999),1,s)-.5;p.c={z*(1+.12*hu),z,z*(1-.14*hu)};p.rough=.86+.1*(f-.5);p.h=h+.0006*f;return p;});}
    case Earth:{Field k=cracks(n,s,16,70,2.4);return bake(n,S,[=](double u,double v,int x,int y){double a=u+wob(u,v,6,s)*.06,b=v+wob(u,v,6,s+1)*.06,m=fbm(a,b,3,8,s+2,.55),c=fbm(a,b,34,6,s+3),f=fbm(u,v,260,3,s+4);auto w=worley(u,v,58,58,s+5,1);double pr=.05+.22*hash((int)(w.id*99999),5,s),peb=(w.id<.30?1:0)*(1-step(pr*.55,pr,w.f1+.10*(fbm(u,v,150,2,s+9)-.5))),wet=step(.52,.7,m),cr=k.get(x,y)*(1-wet);Px p;double z=1+.5*(m-.5)*-1+.42*(c-.5)+.2*(f-.5)+.35*peb-.38*cr-.18*wet;p.c={z,z*(1-.02*wet),z*(1-.05*(1-wet))};p.rough=.94-.26*wet;p.h=.022*m+.010*c+.001*f+.006*peb-.006*cr;return p;});}
    case Sand:{return bake(n,S,[=](double u,double v,int,int){double w=wob(u,v,3,s)*1.1+wob(u,v,9,s+1)*.28,am=step(.35,.62,fbm(u,v,3,4,s+2)),ph=(v*24+w*4.2)*6.28318,r=.5+.5*std::sin(ph),rp=std::pow(r,1.6),m=fbm(u,v,3,7,s+3),f=fbm(u,v,480,2,s+4),g=hash((int)(u*2048),(int)(v*2048),s+5);auto q=worley(u,v,70,70,s+6,1);double pr=.04+.17*hash((int)(q.id*99999),5,s),peb=(q.id<.09?1:0)*(1-step(pr*.55,pr,q.f1+.10*(fbm(u,v,170,2,s+9)-.5)));Px p;double z=1+.22*(m-.5)+.10*(f-.5)+.10*(g-.5)+.10*(rp-.5)*am-.25*peb;p.c={z,z*(1-.01),z*(1-.03)};p.rough=.93-.05*g;p.h=.011*rp*am+.02*m+.0006*f+.006*peb;return p;});}
    case Rock:{Field k=cracks(n,s,20,120,2.2);return bake(n,S,[=](double u,double v,int x,int y){double a=u+wob(u,v,4,s)*.10,b=v+wob(u,v,4,s+1)*.10;double st=fbm(a,b,2,30,5,s+2),st2=fbm(a,b,3,90,3,s+3),m=fbm(a,b,4,8,s+4,.56),rg=1-std::abs(2*fbm(a,b,7,6,s+5)-1);auto w=worley(a,b,9,13,s+6);double fac=w.id*.6+.4*clamp01(w.f2-w.f1),f=fbm(u,v,240,3,s+7),cr=k.get(x,y);Px p;double z=.62+.5*st+.22*(st2-.5)+.5*(m-.5)+.2*(rg-.5)+.12*(f-.5)-.45*cr;double hu=st-.5;p.c={z*(1+.12*hu),z,z*(1-.12*hu)};p.rough=.90+.06*(f-.5);p.h=.09*m+.055*st+.018*st2+.05*fac+.03*rg+.0015*f-.035*cr;return p;},.8);}
    case Snow:{return bake(n,S,[=](double u,double v,int,int){double m=fbm(u,v,3,6,s),d=fbm(u+wob(u,v,5,s+1)*.1,v,9,22,5,s+2),f=fbm(u,v,420,2,s+3),g=hash((int)(u*2048),(int)(v*2048),s+4);Px p;double z=1+.05*(m-.5)+.05*(d-.5)+.03*(g-.5);p.c={z*.995,z,z*1.01};p.rough=.72-.30*(g>.985?1:0)+.1*(f-.5);p.h=.03*m+.012*d+.0010*f;return p;});}
    case Roof:{Field k=cracks(n,s,4,80,1.8);return bake(n,S,[=](double u,double v,int x,int y){double r=v*4,fr=r-std::floor(r),e=fr*1.0,lap=1-step(.0,.012,e),bub=step(.70,.8,fbm(u,v,14,4,s+1)),m=fbm(u,v,3,7,s+2),f=fbm(u,v,420,2,s+3),g=hash((int)(u*1024),(int)(v*1024),s+4),pond=step(.5,.72,fbm(u,v,4,6,s+5)),id=hash((int)r,(int)(u*2+.5*((int)r&1)),s+6),cr=k.get(x,y);double eu=std::abs(u*2+.5*((int)r&1)-std::round(u*2+.5*((int)r&1)))*2;double js=1-step(.0,.012,eu);Px p;double z=.9+.12*(id-.5)+.28*(m-.5)+.22*(g-.5)+.1*(f-.5)-.4*std::max(lap,js*.8)+.20*pond*(m-.2)-.3*cr;p.c=grey(z);p.rough=.93-.25*pond+.06*(f-.5);p.h=.004*step(0,.02,e)*(1-step(.02,1,e))+.004*bub+.001*f+.0008*g-.002*cr+.002*m;return p;});}
    case Wood:{return bake(n,S,[=](double u,double v,int,int){double r=v*12;int j=(int)r;double fr=r-j,e=std::min(fr,1-fr)*.2,uu=u+hash(j,1,s)*1;double jx=hash(j,2,s),eu=std::abs(u-jx);eu=std::min(eu,1-eu)*2.4;double gap=1-step(.002,.005,std::min(e,eu+.0));double warp=fbm(uu,v,3,24,4,s+1);double gr=fbm(uu,v+warp*.012,6,380,4,s+2),ring=.5+.5*std::sin((warp*26+fr*5)*6.283),f=fbm(uu,v,24,700,2,s+3),id=hash(j,(int)(u>jx),s+4),m=fbm(u,v,4,5,s+5);double nx=std::min(eu-.04,9.),nl=std::sqrt(nx*nx+(std::abs(fr-.5)-.28)*.2*(std::abs(fr-.5)-.28)*.2),nail=1-step(.004,.006,nl);Px p;double z=(.72+.5*id)*(1+.42*(gr-.5)+.22*(ring-.5)*.6+.12*(f-.5)+.2*(m-.5))*(1-.75*gap)*(1-.5*nail);p.c={z*(1+.05*(id-.5)),z,z*(1-.08*(id-.5))};p.rough=.80+.1*(gr-.5);p.h=-.010*gap+.0016*gr+.0005*f+(id-.5)*.002+.001*nail;return p;});}
    case Canvas:{return bake(n,S,[=](double u,double v,int,int){double w=.5+.5*std::sin(u*6.28318*256),q=.5+.5*std::sin(v*6.28318*256);int i=(int)(u*256),j=(int)(v*256);double wv=((i+j)&1)?w:q,fold=fbm(u+wob(u,v,3,s)*.3,v,4,9,6,s+1),m=fbm(u,v,3,6,s+2),f=fbm(u,v,200,3,s+3),st=step(.55,.8,fbm(u,v,5,6,s+4));Px p;double z=1+.14*(wv-.5)+.16*(m-.5)+.10*(f-.5)-.20*st+.10*(fold-.5);p.c={z,z,z*(1-.05*st)};p.rough=.92;p.h=.0004*wv+.010*fold+.002*m;return p;});}
    case Rubber:{Field a=scratches(n,s,160,.01,.08,1.4);return bake(n,S,[=](double u,double v,int x,int y){double m=fbm(u,v,4,6,s),f=fbm(u,v,300,3,s+1),d=step(.5,.8,fbm(u,v,7,6,s+2)),q=a.get(x,y);Px p;double z=1+.2*(m-.5)+.2*(f-.5)+.55*d*f+.35*q;p.c={z,z*(1-.02*d),z*(1-.06*d)};p.rough=.72+.16*d+.08*(f-.5);p.h=.0004*f+.0012*m-.0003*q;return p;});}
    case Glass:{Field a=scratches(n,s,60,.01,.1,.8);return bake(n,S,[=](double u,double v,int x,int y){double d=step(.45,.85,fbm(u,v,5,7,s)),dr=step(.55,.9,fbm(u,v,60,3,4,s+1)),f=fbm(u,v,240,2,s+2),q=a.get(x,y);Px p;double z=1+.7*d*f+.5*dr*f;p.c={z,z,z};p.rough=.05+.24*d*f+.20*dr*f+.15*q;p.h=.0011*fbm(u,v,3,3,s+3);return p;});}
    case Needle:{Field a(n),id(n);std::mt19937 g(s);std::uniform_real_distribution<double> q(0,1);for(int i=0;i<30000;i++){double x=q(g),y=q(g),d=q(g)*6.283,l=.010+.012*q(g);a.line(x,y,x+std::cos(d)*l,y+std::sin(d)*l,4.2,.15+.85*i/30000.);}return bake(n,S,[=](double u,double v,int x,int y){double h=a.get(x,y),m=fbm(u,v,5,5,s+1),f=fbm(u,v,90,3,s+2);Px p;double z=(.18+1.25*h)*(1+.4*(m-.5)+.3*(f-.5));p.c={z*(.9+.25*f),z,z*.85};p.rough=.72;p.h=.02*h;return p;});}
    }
    return bake(n,S,[](double,double,int,int){return Px{};});
}
// 층마다 두 장을 그대로 적고, Unity가 배열로 묶는다. 만든 뒤에는 지워도 된다(다시 만들 수 있다)
inline void generate(const fs::path& out,int n=2048,const string& only=""){
    fs::create_directories(out);std::ostringstream ix;ix<<"index,name,size,metal,painted,pixels\n";
    for(int k=0;k<Count;k++){auto& i=info(k);ix<<k<<","<<i.name<<","<<i.size<<","<<i.metal<<","<<(i.painted?1:0)<<","<<n<<"\n";if(!only.empty()&&only!=i.name)continue;Out o=make(k,n);string base=(k<10?"0":"")+std::to_string(k)+"_"+i.name;write_file(out/(base+"_A.raw"),o.a);write_file(out/(base+"_B.raw"),o.b);std::cout<<base<<"\n"<<std::flush;}
    string t=ix.str();write_file(out/"index.csv",Bytes(t.begin(),t.end()));
}
} // namespace surf
