#pragma once
// 이어 붙여도 표가 나지 않는 바닥·바위 텍스처를 C++로 그린다. 색, 높이(노멀), 거칠기, 금속성을 함께 낸다.
#include "core.hpp"
#include <functional>
#include <thread>

namespace tex {
using std::string; using std::vector;
inline double clamp01(double x){return x<0?0:x>1?1:x;}
inline double lerp(double a,double b,double t){return a+(b-a)*t;}
inline double step(double a,double b,double x){double t=clamp01((x-a)/(b-a));return t*t*(3-2*t);}
inline uint32_t mixbits(uint32_t x){x^=x>>16;x*=0x7feb352du;x^=x>>15;x*=0x846ca68bu;x^=x>>16;return x;}
inline double hash(int x,int y,uint32_t s){return mixbits((uint32_t)x*374761393u+(uint32_t)y*668265263u+s*2246822519u)/4294967296.0;}
inline int wrap(int a,int n){a%=n;return a<0?a+n:a;}
// 0~1. p칸마다 되풀이한다
inline double value(double x,double y,int px,int py,uint32_t s){
    int i=(int)std::floor(x),j=(int)std::floor(y);double u=x-i,v=y-j;u=u*u*u*(u*(u*6-15)+10);v=v*v*v*(v*(v*6-15)+10);
    auto h=[&](int a,int b){return hash(wrap(i+a,px),wrap(j+b,py),s);};return lerp(lerp(h(0,0),h(1,0),u),lerp(h(0,1),h(1,1),u),v);
}
// u, v는 0~1. 첫 옥타브가 px x py칸
inline double fbm(double u,double v,int px,int py,int oct,uint32_t s,double gain=.5){double a=1,t=0,r=0;for(int k=0;k<oct;k++){r+=a*value(u*px,v*py,px,py,s+k*131);t+=a;a*=gain;px*=2;py*=2;}return r/t;}
inline double fbm(double u,double v,int p,int oct,uint32_t s,double gain=.5){return fbm(u,v,p,p,oct,s,gain);}
struct Cellular{double f1,f2,id;};
inline Cellular worley(double u,double v,int px,int py,uint32_t s,double jitter=.9){
    double x=u*px,y=v*py;int i=(int)std::floor(x),j=(int)std::floor(y);Cellular c{9,9,0};
    for(int b=-1;b<=1;b++)for(int a=-1;a<=1;a++){int p=wrap(i+a,px),q=wrap(j+b,py);double dx=i+a+.5+jitter*(hash(p,q,s)-.5)-x,dy=j+b+.5+jitter*(hash(p,q,s+7)-.5)-y,d=std::sqrt(dx*dx+dy*dy);if(d<c.f1){c.f2=c.f1;c.f1=d;c.id=hash(p,q,s+19);}else if(d<c.f2)c.f2=d;}
    return c;
}
struct Rgb{double r,g,b;Rgb operator*(double k)const{return{r*k,g*k,b*k};}Rgb operator+(Rgb o)const{return{r+o.r,g+o.g,b+o.b};}};
inline Rgb hex(unsigned c){return{double(c>>16&255),double(c>>8&255),double(c&255)};}
inline Rgb mix(Rgb a,Rgb b,double t){return a*(1-t)+b*t;}
struct Texel{Rgb c;double h=0,rough=.9,metal=0;}; // h는 화소 단위 높이
using Shade=std::function<Texel(double,double)>;

// 압축은 하지 않는다(저장 블록). 어차피 유니티가 다시 압축한다
inline Bytes png(int w,int h,int ch,const vector<unsigned char>& px){
    using namespace binary;Bytes b{137,80,78,71,13,10,26,10},head;big(head,w);big(head,h);head.insert(head.end(),{8,(unsigned char)(ch==3?2:0),0,0,0});chunk(b,"IHDR",head);
    Bytes raw;raw.reserve((size_t)h*(w*ch+1));for(int y=0;y<h;y++){raw.push_back(0);raw.insert(raw.end(),px.begin()+(size_t)y*w*ch,px.begin()+(size_t)(y+1)*w*ch);}
    Bytes z{120,1};uint32_t a=1,s=0;for(size_t i=0;i<raw.size();i+=65535){size_t n=std::min<size_t>(65535,raw.size()-i);z.push_back(i+n>=raw.size());z.push_back(n&255);z.push_back(n>>8);z.push_back(~n&255);z.push_back((~n>>8)&255);z.insert(z.end(),raw.begin()+i,raw.begin()+i+n);}
    for(unsigned char c:raw){a=(a+c)%65521;s=(s+a)%65521;}big(z,(s<<16)|a);chunk(b,"IDAT",z);chunk(b,"IEND",{});return b;
}
struct Set{Bytes color,normal,rough,metal;};
// n x n 장 하나. wrap이면 가장자리 노멀도 이어진다
inline Set paint(int n,const Shade& f,double strength=1,bool wrapped=true){
    vector<Texel> t((size_t)n*n);int k=std::max(1u,std::min(6u,std::thread::hardware_concurrency()/2));vector<std::thread> job;
    for(int w=0;w<k;w++)job.emplace_back([&,w]{for(int y=w;y<n;y+=k)for(int x=0;x<n;x++)t[(size_t)y*n+x]=f((x+.5)/n,(y+.5)/n);});for(auto& j:job)j.join();
    vector<unsigned char> c,nm,r,m;auto q=[](double v){return(unsigned char)std::lround(std::max(0.,std::min(255.,v)));};
    auto H=[&](int x,int y){if(wrapped){x=wrap(x,n);y=wrap(y,n);}else{x=std::max(0,std::min(n-1,x));y=std::max(0,std::min(n-1,y));}return t[(size_t)y*n+x].h;};
    for(int y=0;y<n;y++)for(int x=0;x<n;x++){auto& a=t[(size_t)y*n+x];c.insert(c.end(),{q(a.c.r),q(a.c.g),q(a.c.b)});double gx=(H(x+1,y)-H(x-1,y))/2*strength,gy=(H(x,y+1)-H(x,y-1))/2*strength,l=std::sqrt(gx*gx+gy*gy+1);nm.insert(nm.end(),{q(127.5-gx/l*127.5),q(127.5+gy/l*127.5),q(127.5+127.5/l)});r.push_back(q(a.rough*255));m.push_back(q(a.metal*255));}
    return{png(n,n,3,c),png(n,n,3,nm),png(n,n,1,r),png(n,n,1,m)};
}
inline void write(const fs::path& dir,const string& id,const Set& s){write_file(dir/(id+"_Color.png"),s.color);write_file(dir/(id+"_Normal.png"),s.normal);write_file(dir/(id+"_Rough.png"),s.rough);write_file(dir/(id+"_Metal.png"),s.metal);}
} // namespace tex
