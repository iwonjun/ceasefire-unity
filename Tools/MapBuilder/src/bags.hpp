#pragma once
// 피란민의 짐 그림 장(2048, 1m에 약 512화소). 여행 가방, 이불, 보따리, 물통, 종이 상자, 수레 널.
// 밑그림(납작한 색과 선)과 요철만 만든다. 낡은 표현은 이미지 AI가 그리고, 이름표의 글씨는 나중에 코드가 찍는다.
#include "props.hpp"

namespace bags {
using namespace props;
constexpr int SIDE=2048;
enum Kind{Front,Side,Quilt,Bundle,Can,Carton,Board};
struct Bag{string name;Kind kind;int x,y,w,h;double W,H;unsigned base;int look;};
inline const vector<Bag>& all(){static const vector<Bag> v=[]{vector<Bag> o;const char* n[]={"A","B","C","D"};unsigned c[]={0x7A4A30,0x34465E,0xA98B5C,0x4F5F48},q[]={0x8C6A58,0x5A6B7A,0x8A3E36,0x6E7358},b[]={0x8B7F66,0x71414A,0x4B5E6B,0xB0A284};
    for(int i=0;i<4;i++){o.push_back({string("Case")+n[i],Front,i*512,0,512,384,1,.75,c[i],i});o.push_back({string("CaseSide")+n[i],Side,i*512,384,512,192,1,.375,c[i],i});o.push_back({string("Quilt")+n[i],Quilt,i*512,576,512,704,1,1.375,q[i],i});o.push_back({string("Bundle")+n[i],Bundle,i*512,1280,512,384,1,.75,b[i],i});}
    o.push_back({"CanBlue",Can,0,1664,256,384,.5,.75,0x3F5F7C,0});o.push_back({"CanGreen",Can,256,1664,256,384,.5,.75,0x55624A,1});o.push_back({"Carton",Carton,512,1664,512,384,1,.75,0xA5835A,0});o.push_back({"CartBoard",Board,1024,1664,1024,384,2,.75,0x86694A,0});return o;}();return v;}
inline double box(double x,double y,double cx,double cy,double w,double h){return std::max(std::abs(x-cx)-w/2,std::abs(y-cy)-h/2);} // 네모까지의 거리. 안이 음수
// 밑그림의 한 점. h는 밀리미터
inline Px flat(const Bag& b,double x,double y){
    const double W=b.W,H=b.H;Rgb base=hex(b.base);Px p=flatly(base,0,.8);auto line=[&](double d,double w=.003,double k=.5){p.c=mix(p.c,dim(p.c,k),band(d,w));};
    auto part=[&](double d,Rgb c,double up,double rough=.8,double metal=0){double a=1-tex::step(-.001,.001,d);p.c=mix(p.c,c,a);p.h=lerp(p.h,up,a);p.rough=lerp(p.rough,rough,a);p.metal=lerp(p.metal,metal,a);p.c=mix(p.c,dim(p.c,.55),band(d,.0018));};
    const double edge=std::min({x,W-x,y,H-y});
    switch(b.kind){
    case Front:case Side:{bool side=b.kind==Side;const Rgb steel=hex(0x8A8E90);
        if(b.look==0){line(edge-.022);for(double q:{-.27,.27}){part(std::abs(x-W/2-q)-.026,hex(0x4A2C1E),3);if(!side){part(box(x,y,W/2+q,.17,.075,.055),steel,5,.4,.8);part(box(x,y,W/2+q,.17,.04,.022),hex(0x4A2C1E),3);}}if(side)line(y-H/2,.003);else part(box(x,y,.80,.52,.15,.10),hex(0xC9BD9E),1,.9);}
        if(b.look==1){line(edge-.02);for(int i=0;i<2;i++)for(int j=0;j<(side?0:2);j++){double cx=i?W:0,cy=j?H:0;part(std::hypot(x-cx,y-cy)-.105,steel,2.5,.45,.8);}line(y-H/2,.004,.35);if(!side){part(box(x,y,W*.28,H/2,.08,.09),steel,4,.4,.8);part(box(x,y,W*.72,H/2,.08,.09),steel,4,.4,.8);}else for(double q:{0.,W})part(std::abs(x-q)-.05,steel,2.5,.45,.8);}
        if(b.look==2){line(edge-.03,.002);if(!side)line(y-.17,.0025);for(double q:{.30,.70})for(double k:{-.009,.009})part(std::abs(x-W*q-k)-.0065,hex(0xC8B78E),4,.95);if(!side){for(double k:{-.009,.009})part(std::abs(y-H*.52-k)-.0065,hex(0xC8B78E),6,.95);part(std::hypot(x-W*.5,y-H*.52)-.028,hex(0xC8B78E),10,.95);}}
        if(b.look==3){line(edge-.02);if(!side){part(box(x,y,W/2,H*.62,.70,.40),dim(base,1.12),4,.92);line(box(x,y,W/2,H*.62,.67,.37),.0016);part(std::abs(y-.13)-.008,hex(0x3A3C38),1,.6);part(box(x,y,.30,.52,.17,.13),hex(0x7B6A4A),6,.95);line(box(x,y,.30,.52,.15,.11),.0016);part(box(x,y,.70,.50,.15,.09),hex(0xC9BD9E),5,.9);}else part(std::abs(y-H/2)-.008,hex(0x3A3C38),1,.6);}
        break;}
    case Quilt:{p.rough=.95;static const unsigned c[]={0x8C6A58,0x6F7F88,0xB09A74,0x7A4A48,0x66705A,0xA8A08C};
        if(b.look==0){const double s=W/4;int i=std::min(3,(int)(x/s)),j=(int)(y/s);double u=std::fmod(x,s),v=std::fmod(y,s),d=std::min({u,v,s-u,s-v});p.c=hex(c[std::min(5,(int)(tex::hash(i,j,11)*6))]);p.h=9*tex::step(0,.05,d);line(d,.0022);line(d-.02,.0012,.75);}
        if(b.look==1){int k=(int)(y/H*11);p.c=k%4==1?hex(0xB9AE93):k%4==3?hex(0x3B4A58):base;line(std::fmod(y/H*11,1)*H/11,.0018,.7);part(.05-std::min(y,H-y),dim(base,.75),2,.95);}
        if(b.look==2){line(edge-.06,.0022);double u=std::fmod(x+y,.17),v=std::fmod(x-y+4,.17);if(edge>.06){line(std::min(u,.17-u),.0014,.7);line(std::min(v,.17-v),.0014,.7);p.h=5*tex::step(0,.04,std::min({u,.17-u,v,.17-v}));}part(box(x,y,W*.64,H*.36,.24,.20),hex(0x9C8F72),4,.95);line(box(x,y,W*.64,H*.36,.215,.175),.0016);}
        if(b.look==3){int k=((int)(x/W*6)%2)+((int)(y/H*8)%2);p.c=k==0?base:k==1?dim(base,.72):hex(0x3E4236);line(edge-.03,.002);}break;}
    case Bundle:{p.rough=.95;line(edge-.03,.002);
        if(b.look==1){double u=std::fmod(x,.125),v=std::fmod(y,.125);if(u<.03||v<.03)p.c=hex(0xA88A7C);if(u<.03&&v<.03)p.c=hex(0xC9B8A6);}
        if(b.look==2){part(box(x,y,W*.62,H*.45,.26,.22),hex(0x7F8C93),3,.95);line(box(x,y,W*.62,H*.45,.235,.195),.0016);}
        if(b.look==3){for(double q:{.12,.16,.88,.84})part(std::abs(x-W*q)-.008,hex(0x4E6076),0,.95);}break;}
    case Can:{p.rough=.55;line(edge-.03);p.h=-3*(1-tex::step(.028,.034,edge));double a=(x-W/2)/(W-.14),t=(y-H*.58)/(H-.32);if(std::abs(a)<.5&&std::abs(t)<.5){double d=std::min(std::abs(a-t),std::abs(a+t))*.35;p.c=mix(p.c,dim(p.c,.72),band(d,.014));p.h+=4*band(d,.014);}part(std::hypot(x-W*.73,y-.085)-.042,hex(0x25282B),8,.6);part(box(x,y,W*.36,.085,.18,.035),hex(0x25282B),-6,.8);break;}
    case Carton:{p.rough=.92;line(y-.17,.0022);part(std::abs(x-W/2)-.045,hex(0xBFA777),.5,.5);part(box(x,y,W*.22,H*.62,.20,.12),hex(0xD0C7B0),.4,.9);break;}
    case Board:{const int n=4;double bh=H/n;int i=std::min(n-1,(int)(y/bh));double c=std::fmod(y,bh),gap=std::min(c,bh-c);p.c=dim(base,.88+.07*(i*3%4));p.rough=.86;line(gap,.0025,.4);p.h=-4*(1-tex::step(.001,.006,gap));for(double q:{.12,.88}){part(std::abs(x-W*q)-.035,hex(0x4B4A48),3,.6,.7);part(std::hypot(x-W*q,c-bh/2)-.011,hex(0x77736C),6,.5,.7);}break;}
    }return p;
}
inline void generate(const fs::path& dir){
    const size_t n=(size_t)SIDE*SIDE;Sheet s;s.color.assign(n*3,60);s.normal.assign(n*3,128);s.rough.assign(n,220);s.metal.assign(n,0);auto q=[](double v){return(unsigned char)std::lround(std::max(0.,std::min(255.,v)));};string csv="name,x,y,w,h,metres_w,metres_h,base,kind\n";
    for(auto& b:all()){vector<float> hm((size_t)b.w*b.h);const int P=PAD/2;for(int y=0;y<b.h;y++)for(int x=0;x<b.w;x++){double mx=std::max(0.,std::min(b.W,(x+.5-P)/(b.w-2*P)*b.W)),my=std::max(0.,std::min(b.H,(y+.5-P)/(b.h-2*P)*b.H));Px p=flat(b,mx,my);size_t i=(size_t)(b.y+y)*SIDE+b.x+x;s.color[i*3]=q(p.c.r);s.color[i*3+1]=q(p.c.g);s.color[i*3+2]=q(p.c.b);s.rough[i]=q(p.rough*255);s.metal[i]=q(p.metal*255);hm[(size_t)y*b.w+x]=(float)p.h;}
        double k=(b.w-2*P)/b.W/1000;auto H=[&](int x,int y){return hm[(size_t)std::max(0,std::min(b.h-1,y))*b.w+std::max(0,std::min(b.w-1,x))];};for(int y=0;y<b.h;y++)for(int x=0;x<b.w;x++){double gx=std::max(-1.6,std::min(1.6,(H(x+1,y)-H(x-1,y))/2*k)),gy=std::max(-1.6,std::min(1.6,(H(x,y+1)-H(x,y-1))/2*k)),l=std::sqrt(gx*gx+gy*gy+1);size_t i=(size_t)(b.y+y)*SIDE+b.x+x;s.normal[i*3]=q(127.5-gx/l*127.5);s.normal[i*3+1]=q(127.5+gy/l*127.5);s.normal[i*3+2]=q(127.5+127.5/l);}
        char t[200];std::snprintf(t,200,"%s,%d,%d,%d,%d,%.3f,%.3f,%06X,%d\n",b.name.c_str(),b.x,b.y,b.w,b.h,b.W,b.H,b.base,(int)b.kind);csv+=t;}
    tex::write(dir,"BAG_Under",{tex::png(SIDE,SIDE,3,s.color),tex::png(SIDE,SIDE,3,s.normal),tex::png(SIDE,SIDE,1,s.rough),tex::png(SIDE,SIDE,1,s.metal)});write_file(dir/"BAG_Cells.csv",Bytes(csv.begin(),csv.end()));
}
} // namespace bags
