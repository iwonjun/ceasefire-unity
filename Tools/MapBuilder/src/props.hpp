#pragma once
// 작은 소품의 전용 그림 장(4096, 1m에 512화소). 칸 나누기, 밑그림, C++로 그린 낡은 표현, 글씨를 여기서 정한다.
// 장은 2048 네 조각이다: 왼쪽 위 칠한 철, 오른쪽 위 탄약 상자, 왼쪽 아래 나무, 오른쪽 아래 고무와 천.
#include "parts.hpp"
#include <thread>

namespace props {
using namespace kit; using tex::Rgb; using tex::hex; using tex::clamp01; using tex::lerp;
constexpr int SIZE=4096,PAD=8; constexpr double PPM=512;
enum Kind{DrumSide,DrumTop,Bottle,ToolFront,ToolSide,AmmoFront,AmmoSide,AmmoTop,Strip,WoodFront,WoodSide,WoodTop,Plank,TyreSide,Tread,Cloth};
struct Item{string name;Kind kind;int x,y,w,h;double W,H;unsigned base;double age;uint32_t seed;}; // W, H는 실제 크기(미터)

inline const vector<Item>& items(){
    static const vector<Item> all=[]{vector<Item> v;uint32_t s=100;auto add=[&](string n,Kind k,int x,int y,int w,int h,double W,double H,unsigned c,double age){v.push_back({n,k,x,y,w,h,W,H,c,age,s+=37});};
        const char* d[4]={"Blue","Red","Green","Rust"};unsigned dc[4]={0x3E5A6E,0x8E2F28,0x4E5F4B,0x8E4A26};double da[4]={.42,.5,.38,.95};
        for(int i=0;i<4;i++){add(string("DrumSide")+d[i],DrumSide,i%2*1024,i/2*512,1024,512,1.79,.9,dc[i],da[i]);add(string("DrumTop")+d[i],DrumTop,i*512,1024,512,512,.6,.6,dc[i],da[i]);}
        add("BottleGrey",Bottle,0,1536,384,512,.72,1.45,0x5E7480,.4);add("BottleRed",Bottle,384,1536,384,512,.72,1.45,0x7A2F28,.45);add("ToolFront",ToolFront,768,1536,640,512,1,.9,0x8E2F28,.45);add("ToolSide",ToolSide,1408,1536,640,512,.55,.9,0x8E2F28,.45);
        unsigned ac[3]={0x545D43,0x545D43,0x5E6353};double aa[3]={.35,.55,.45};const int ax[4]={0,683,1366,2048};
        for(int i=0;i<3;i++){string c(1,char('A'+i));int x=2048+ax[i],w=ax[i+1]-ax[i];add("AmmoFront"+c,AmmoFront,x,0,w,512,1.33,1,ac[i],aa[i]);add("AmmoSide"+c,AmmoSide,x,512,w,512,1.33,1,ac[i],aa[i]);add("AmmoTop"+c,AmmoTop,x,1024,w,640,1.33,1.25,ac[i],aa[i]);}
        for(int i=0;i<4;i++)add("Strip"+std::to_string(i),Strip,2048,1664+i*96,2048,96,3.97,.08,i<3?0x545D43:0x5E6353,.45+.1*i);
        unsigned wc[3]={0xA08258,0x9A7A50,0x94805E};for(int i=0;i<3;i++){string c(1,char('A'+i));int x=ax[i],w=ax[i+1]-ax[i];add("WoodFront"+c,WoodFront,x,2048,w,512,.87,.65,wc[i],.35+.15*i);add("WoodSide"+c,WoodSide,x,2560,w,512,.82,.65,wc[i],.35+.15*i);add("WoodTop"+c,WoodTop,x,3072,w,512,.87,.82,wc[i],.4+.15*i);}
        for(int i=0;i<6;i++)add("Plank"+std::to_string(i),Plank,0,3584+(int)std::lround(i*512/6.),2048,(int)std::lround((i+1)*512/6.)-(int)std::lround(i*512/6.),3.97,.13,i%3==2?0x7E6A50:0x8A6C4B,.35+.09*i);
        add("TyreSideA",TyreSide,2048,2048,704,704,1.35,1.35,0x7E868A,.4);add("TyreSideB",TyreSide,2752,2048,704,704,1.35,1.35,0x545D43,.7);add("ClothSack",Cloth,3456,2048,640,704,1.2,1.32,0x8C7A5A,.6);
        add("TreadA",Tread,2048,2752,2048,256,4.24,.4,0x232425,.4);add("TreadB",Tread,2048,3008,2048,256,4.24,.4,0x232425,.8);add("ClothCanvas",Cloth,2048,3264,1024,832,1.97,1.6,0x6C6C54,.5);add("ClothTarp",Cloth,3072,3264,1024,832,1.97,1.6,0x4E5C66,.45);return v;}();return all;
}
inline const Book& book(){static const Book b=[]{Book o;Cells c;for(auto& i:items())c[i.name]=cell(i.x/4.,i.y/4.,i.w/4.,i.h/4.);o.prefix="";o.sheets["PRP"]=c;return o;}();return b;}

// ------------------------------------------------------------ 그리기
struct Px{Rgb c;double h=0,rough=.6,metal=0;}; // h는 밀리미터
struct Line{double x0,y0,x1,y1,w;}; struct Run{double x,y,l,w,k;};
struct Brush{ // 칸 하나에 쓰는 난수 자리. 화소마다 다시 만들지 않는다
    const Item& it;vector<Line> cuts;vector<Run> runs;vector<Run> knots;
    explicit Brush(const Item& i):it(i){Rng g(i.seed*7+3);auto U=[&](double a,double b){return g.uniform(a,b);};
        bool metal=i.kind<=Strip;if(metal&&i.kind!=Strip)for(int n=int(10+26*i.age),k=0;k<n;k++){double x=U(0,i.W),y=U(0,i.H),a=U(-.5,.5)+(g.random()<.3?1.4:0),l=.02+.14*std::pow(g.random(),2.2);cuts.push_back({x,y,x+std::cos(a)*l,y+std::sin(a)*l,U(.0008,.0024)});}
        if(i.kind==DrumSide||i.kind==Bottle||i.kind==ToolSide||i.kind==AmmoFront||i.kind==AmmoSide)for(int n=int(4+9*i.age*i.W),k=0;k<n;k++){double top=g.random()<.6||i.kind!=DrumSide?U(0,.05):.9*(1-(g.random()<.5?.655:.333))+.01;runs.push_back({U(0,i.W),top,U(.08,.5)*i.H,U(.006,.022),U(.35,1)});}
        if(i.kind==Plank)for(int k=0;k<6;k++)knots.push_back({U(.1,3.8),U(.02,.11),0,U(.008,.018),U(.5,1)});if(i.kind>=WoodFront&&i.kind<=WoodTop)for(int k=0;k<7;k++)knots.push_back({U(.1,i.W-.1),U(.03,i.H-.03),0,U(.007,.016),U(.5,1)});}
    double nz(double x,double y,double f,int oct,uint32_t s,double ax=1,double ay=1)const{int px=std::max(1,(int)std::lround(it.W*f*ax)),py=std::max(1,(int)std::lround(it.H*f*ay));return tex::fbm(x/it.W,y/it.H,px,py,oct,it.seed*31+s);}
};
inline double seg(double x,double y,const Line& l){double dx=l.x1-l.x0,dy=l.y1-l.y0,t=clamp01(((x-l.x0)*dx+(y-l.y0)*dy)/(dx*dx+dy*dy+1e-12));return std::hypot(x-l.x0-dx*t,y-l.y0-dy*t);}
inline double band(double d,double w,double soft=.0025){return 1-tex::step(w-soft,w+soft,std::abs(d));}
inline Rgb dim(Rgb a,double k){return{std::min(255.,a.r*k),std::min(255.,a.g*k),std::min(255.,a.b*k)};}

// 글씨. 언제나 코드가 마지막에 찍는다. 이미지 AI에는 맡기지 않는다. 0~1
inline double letters(const Item& it,double x,double y){
    if(it.kind!=AmmoFront&&it.kind!=DrumSide)return 0;double h=.085,cx=it.kind==AmmoFront?.385:.45,cy=it.kind==AmmoFront?.47:.45;const string s="RTC 07";double g=h/6,w=parts::textWidth(s,h),px=x-(cx-w/2),py=(cy+h/2)-y;if(px<-.02||px>w+.02||py<-.02||py>h+.02)return 0;
    double best=9,at=0;for(char c:s){if(c==' '){at+=g*3.4;continue;}std::istringstream is(parts::strokes().at(c));string q;while(is>>q){Line l{at+(q[0]-'0')*g,(q[1]-'0')*g,at+(q[2]-'0')*g,(q[3]-'0')*g,0};best=std::min(best,seg(px,py,l));}at+=g*5.6;}
    double a=1-tex::step(h*.075,h*.075+.0022,best);return a;
}

// 칠한 쇠. edge: 닳는 자리(0~1), cav: 오목한 자리(0~1), low: 바닥에서의 높이(미터, 크면 흙이 안 튄다)
inline Px iron(const Brush& b,double x,double y,Rgb base,double hs,double edge,double cav,double low,double grease,double ink){
    double age=b.it.age,big=b.nz(x,y,2.2,3,1),mid=b.nz(x,y,9,4,2),fine=b.nz(x,y,55,3,3),spot=.55*b.nz(x,y,17,4,4)+.45*b.nz(x,y,48,3,5);Px o;
    Rgb c=dim(base,lerp(.80,1.20,big)*lerp(.95,1.05,fine));double gray=(c.r+c.g+c.b)/3;c=mix(c,{gray*1.12,gray*1.12,gray*1.10},.16+.22*tex::step(.45,.7,big)); // 햇볕에 바랜 자리
    c=mix(c,{198,194,178},ink*.86);
    double T=.265+.15*(age-.4)+.215*edge,chip=1-tex::step(T-.012,T+.012,spot),halo=(1-tex::step(T,T+.07,spot))*(1-chip);
    for(auto& l:b.cuts){double d=seg(x,y,l);if(d<.004){double k=(1-tex::step(l.w*.5,l.w*.5+.0012,d))*tex::step(.34,.5,b.nz(x,y,30,2,9));chip=std::max(chip,k*.85);}}
    double drip=0;for(auto& r:b.runs){double t=(y-r.y)/r.l;if(t<0||t>1)continue;double wob=(b.nz(x*0+r.x,y,9,2,11)-.5)*.02,d=std::abs(x-r.x-wob)/(r.w*(1-.55*t));drip=std::max(drip,r.k*(1-tex::step(.35,1,d))*(1-t*t)*tex::step(0,.05,t+.01));}drip*=lerp(.55,1.1,b.nz(x,y,26,3,12));
    double old=clamp01(tex::step(.38,.6,b.nz(x,y,6,3,6))+(age-.45)*1.1);Rgb rust=mix(hex(0x382A21),hex(0x73513A),clamp01((mid-.3)*2.2)),steel=dim(hex(0x74777A),lerp(.8,1.15,fine));
    c=mix(c,mix(dim(c,.72),hex(0x5C4636),old),halo*.62);c=mix(c,mix(steel,rust,old),chip);c=mix(c,mix(dim(c,.62),hex(0x6B4128),.55),clamp01(drip)*.6);
    double scale=0;if(age>.8){scale=tex::step(.44,.56,.6*mid+.4*spot);c=mix(c,mix(rust,hex(0x8E5E3C),tex::step(.45,.65,fine)*.5),scale*.88);}
    double splash=clamp01(1-low/.22),dirt=clamp01(splash*splash*lerp(.4,1.5,mid)+cav*.75*lerp(.5,1.2,mid)+.18*tex::step(.5,.75,big));c=mix(c,hex(0x5B5143),dirt*.62);
    double oil=clamp01(grease);c=mix(c,dim(mix(c,hex(0x1A1714),.6),.75),oil*.85);
    o.c=c;o.h=hs-.55*chip+.35*halo*old+scale*(fine-.5)*1.6+(b.nz(x,y,4,2,8)-.5)*3.2*tex::step(.5,.7,big)+(fine-.5)*.10;o.metal=chip*(1-old)*.9*(1-scale);o.rough=lerp(lerp(.5,.66,big),lerp(.42,.88,old),chip);o.rough=lerp(o.rough,.9,std::max(dirt*.8,scale));o.rough=lerp(o.rough,.26,oil*.75);o.rough=lerp(o.rough,.75,drip*.5);return o;
}
// 나무판 하나. a는 결 방향, c는 결을 가로지르는 방향(미터), id는 판 번호
inline Px timber(const Brush& b,double x,double y,double a,double c,uint32_t id,Rgb base,double hs,double cav,double rustNail,double streak,double low){
    double r1=tex::hash(id,3,b.it.seed),r2=tex::hash(id,8,b.it.seed),age=b.it.age,knot=0,push=0;for(auto& k:b.knots){double dx=(a-k.x),dy=(c-k.y),d=std::hypot(dx*.55,dy);knot=std::max(knot,(1-tex::step(k.w*.7,k.w*1.25,d))*k.k);push+=(dy<0?-1:1)*k.w*.8*std::exp(-d*d/(k.w*k.w*5));}
    auto noise=[&](double fa,double fc,int oct,uint32_t s){return tex::fbm(a*.25+r1,(c-push)*.25+r2,std::max(1,(int)(4*fa)),(int)(4*fc),oct,b.it.seed*31+s+id*17);};double wide=noise(1.2,14,3,40),grain=noise(3,120,3,41),ring=.5+.5*std::sin((c-push)*520+wide*16+noise(.8,5,2,42)*9),fine=noise(9,420,2,43);
    double v=lerp(.74,1.18,r1)*lerp(.82,1.16,wide)*(1-.20*tex::step(.55,.95,ring))*lerp(.88,1.1,grain);Rgb o=dim(base,v);double g=(o.r+o.g+o.b)/3;o=mix(o,{g*1.02,g*1.0,g*.95},clamp01(.12+age*.55*r2+.35*(b.nz(x,y,3,3,44)-.4))); // 비바람에 잿빛이 된 판
    double check=tex::step(.60,.66,noise(1.6,90,2,45))*tex::step(.45,.6,noise(1.1,7,2,46))*age;o=mix(o,dim(o,.38),check*.8);o=mix(o,hex(0x4A3220),knot*.72);
    double scuff=tex::step(.56,.68,b.nz(x,y,11,4,47))*.35*age;o=mix(o,dim(base,1.25),scuff);double wet=tex::step(.5,.68,b.nz(x,y,2.4,4,48));o=mix(o,dim(o,.70),wet*.45);o=mix(o,hex(0x5A3420),clamp01(streak)*.62);o=mix(o,dim(o,.30),cav);o=mix(o,hex(0x5B4530),clamp01(1-low/.12)*.35*lerp(.4,1.3,b.nz(x,y,12,3,49)));
    Px p;p.h=hs+(grain-.5)*.8-.35*tex::step(.55,.95,ring)-check*1.4+knot*.5+(fine-.5)*.15;p.rough=lerp(.78,.9,wide);p.c=o;if(rustNail>0){p.c=mix(p.c,mix(hex(0x3B2A22),hex(0x7A4A2E),b.nz(x,y,60,2,50)),rustNail);p.metal=.25*rustNail;p.rough=lerp(p.rough,.75,rustNail);}return p;
}
inline Px flatly(Rgb c,double h,double rough,double metal=0){Px p;p.c=c;p.h=h;p.rough=rough;p.metal=metal;return p;}

// 칸 안의 한 점. x, y는 왼쪽 위에서 잰 미터. aged가 거짓이면 밑그림(납작한 색과 이음매만)
inline Px shade(const Brush& b,double x,double y,bool aged,bool ink=true){
    const Item& it=b.it;const double W=it.W,H=it.H;Rgb base=hex(it.base);auto near=[](double d,double r){return std::exp(-std::abs(d)/r);};double hs=0,edge=0,cav=0,low=9,grease=0,line=0;double word=ink?letters(it,x,y):0;
    switch(it.kind){
    case DrumSide:{double up=H-y;for(double r:{.3,.59}){double d=up-r;hs+=0;edge=std::max(edge,near(d,.011));cav=std::max(cav,.8*band(d+.028,.006,.006));line=std::max(line,band(std::abs(d)-.02,.003));}edge=std::max({edge,near(y,.013),near(up,.020)});cav=std::max(cav,.8*band(y-.034,.006,.006));line=std::max(line,band(y-.03,.003));line=std::max(line,band(up-.03,.003));double sx=x-W*.5;hs+=1.2*band(sx,.004,.003);line=std::max(line,.7*band(std::abs(sx)-.005,.0015));low=up;break;}
    case DrumTop:{double dx=x-W/2,dy=y-H/2,r=std::hypot(dx,dy);edge=std::max(near(r-.292,.009),.55*near(r-.262,.006));hs+=-5*tex::step(.274,.262,r)*0;cav=.9*band(r-.268,.007,.007);line=band(r-.272,.003);double b1=std::hypot(dx-.15,dy-.05),b2=std::hypot(dx+.16,dy+.06);line=std::max({line,band(b1-.042,.0025),band(b2-.027,.0025)});hs+=1.5*(1-tex::step(.040,.046,b1))+1.2*(1-tex::step(.025,.030,b2));
        if(aged){edge=std::max(edge,.7*near(std::max(0.,b1-.04),.01));double w=(b.nz(x,y,9,3,70)-.5)*.10;grease=(1-tex::step(.05,.12,b1+w))*.9;double q=std::hypot(dx+.05,dy-.08)+w;cav=std::max(cav,.55*band(q-.13,.006,.012)+.28*(1-tex::step(.11,.135,q)));}break;}
    case Bottle:{double up=H-y;edge=std::max(near(up,.02),.8*near(y-.16,.02));low=up;line=std::max(band(y-.26,.003),band(y-.33,.003));if(y>.26&&y<.33)base=hex(0xC9C5B6);hs+=0;cav=.6*band(y-.055,.012,.01);break;}
    case ToolFront:{double up=(H-y)*2;static const double cut[6]={.12,.54,.88,1.16,1.44,1.72};for(double q:cut){double d=(up-q)*.5;cav=std::max(cav,band(d,.004,.003));edge=std::max(edge,.7*near(std::abs(d)-.007,.006));hs-=2.5*band(d,.004,.003);line=std::max(line,band(d,.004));}for(int i=0;i<5;i++){double q=cut[i]+(cut[i+1]-cut[i])*.66,d=(up-q)*.5;edge=std::max(edge,.75*near(d,.022)*(1-tex::step(.16,.42,std::abs(x-W/2))));}edge=std::max({edge,.8*near(x,.006),.8*near(W-x,.006)});low=(H-y)+.12;break;}
    case ToolSide:{double up=H-y;edge=std::max({near(x,.008),near(W-x,.008),near(y,.008),near(up,.010)});double hy=y-.15;for(double q:{-.2,.2})edge=std::max(edge,.8*near(std::hypot(x-W/2-q,hy),.03));edge=std::max(edge,.5*near(hy-.02,.03)*(1-tex::step(.12,.22,std::abs(x-W/2))));low=up+.12;break;}
    case AmmoFront:case AmmoSide:case AmmoTop:{double bx=std::min(x,W-x),by=std::min(y,H-y);double inset=std::min(bx,by);line=band(inset-.10,.003);hs+=-2.2*tex::step(.094,.108,inset);edge=.42*near(inset-.10,.007);cav=.55*band(inset-.112,.008,.007);
        if(it.kind==AmmoFront){for(double q:{-.28,.28})edge=std::max(edge,.95*near(std::max(0.,std::hypot((x-W/2-q*W)*1.1,y-.07)-.03),.030));low=H-y;for(double q:{.33,.67}){double d=y-H*q;if(inset>.13){hs+=1.6*band(d,.012,.010);line=std::max(line,.6*band(std::abs(d)-.014,.002));edge=std::max(edge,.35*near(d,.008));}}}
        else if(it.kind==AmmoSide){double q=std::hypot((x-W/2)*.55,y-H*.44);edge=std::max(edge,.95*near(std::max(0.,q-.06),.04));low=H-y;line=std::max(line,band(std::hypot(x-W/2,y-H*.44)-.18,.002)*.0);}
        else{cav=std::max(cav,aged?.6*tex::step(.55,.72,b.nz(x,y,3.4,4,71)):0);edge=std::max(edge,aged?.45*tex::step(.56,.7,b.nz(x,y,5,3,72)):0);edge=std::max(edge,.95*near(inset,.012));low=9;}break;}
    case Strip:{double d=std::min(y,H-y);edge=std::max(near(d,.007),.75*near(std::fmod(x,.66)-.33,.02));low=.3;break;}
    case WoodFront:case WoodSide:case WoodTop:{ // 가로 널 다섯 장에 세로 띠 둘
        const int n=5;double bh=H/n;int i=std::min(n-1,(int)(y/bh));double c=y-i*bh,gap=std::min(c,bh-c);bool top=it.kind==WoodTop;double lx=top?W*.2:.045,half=.042;double l=std::abs(x-lx),r=std::abs(x-(W-lx)),s=std::min(l,r);bool batten=s<half;double bedge=std::abs(s-half);uint32_t id=batten?(l<r?20:21):i;
        double nx=(l<r?lx:W-lx),ny=(i+.5)*bh,nail=0,streak=0;for(double q:{-.018,.018}){double e=q>0?.028:-.028,px=nx+q,py=ny+e;nail=std::max(nail,1-tex::step(.0042,.0062,std::hypot(x-px,y-py)));double t=(y-py)/(.035+.06*tex::hash(i*4+(q>0),e>0,it.seed));if(aged&&t>0&&t<1)streak=std::max(streak,(1-tex::step(.002,.008,std::abs(x-px+(b.nz(x,y,30,2,51)-.5)*.008)))*(1-t));}
        hs=batten?9*tex::step(0,.004,half-s):-4*(1-tex::step(.0015,.006,gap));cav=batten?0:std::max(.92*(1-tex::step(.0012,.0045,gap)),.45*(1-tex::step(0,.012,s-half)));line=std::max(band(gap,.0022),band(bedge,.002));low=top?9:H-y;
        bool broke=it.name.back()=='C'&&!top;double hole=0,torn=0;if(broke){double d=(W-x)*.8+(H-y)*1.1,j=aged?(b.nz(x,y,3,2,52,1,26)-.5)*.16:0;hole=1-tex::step(.150,.158,d+j);torn=(1-tex::step(.158,.20,d+j))*(1-hole);}
        if(!aged){Px p=flatly(dim(base,(batten?1.10:.90+.05*(i%3))),hs,.84);p.c=mix(p.c,dim(base,.45),line);p.c=mix(p.c,hex(0x4A3A30),nail);p.c=mix(p.c,hex(0x1E1914),hole);p.h-=16*hole;p.h+=.8*nail;return p;}
        Px p=batten?timber(b,x,y,y,x+(l<r?0:3),id,dim(base,1.04),hs+.8*nail,cav,nail,streak,low):timber(b,x,y,x,y,id,base,hs+.8*nail,cav,nail,streak,low);p.c=mix(p.c,dim(hex(0xB79A6C),lerp(.8,1.15,b.nz(x,y,2,3,53,1,40))),torn*.8);p.c=mix(p.c,hex(0x14110E),hole);p.h-=16*hole-2*torn;p.rough=lerp(p.rough,.95,hole);p.metal*=1-hole;return p;}
    case Plank:{double d=std::min(y,H-y);cav=std::max(.35*(1-tex::step(.001,.007,d)),.8*band(d,.002));hs=-2*(1-tex::step(0,.006,d));double nail=0,streak=0;for(int k=0;k<3;k++){double nx=.05+k*1.3;for(double e:{.35,.65})nail=std::max(nail,1-tex::step(.0042,.0062,std::hypot(x-nx,y-H*e)));streak=std::max(streak,.55*(1-tex::step(.01,.05,std::hypot(x-nx,(y-H*.5)*.6))));}
        if(!aged){Px p=flatly(dim(base,1),hs+.8*nail,.84);p.c=mix(p.c,dim(base,.6),band(d,.002));p.c=mix(p.c,hex(0x4A3A30),nail);return p;}return timber(b,x,y,x,y,30+(it.seed%97),base,hs+.8*nail,cav,nail,streak,9);}
    case TyreSide:{double dx=x-W/2,dy=y-H/2,q=std::hypot(dx,dy)/(W/2),an=std::atan2(dy,dx);if(q<.62){edge=.8*near((q-.605)*W/2,.008);cav=.8*band((q-.58)*W/2,.008,.008);line=std::max(band((q-.6)*W/2,.003),band((q-.3)*W/2,.003));hs=6*tex::step(.56,.60,q)-3*tex::step(.28,.33,q);low=.3;for(int i=0;i<6;i++){double a=2*PI*i/6,d=std::hypot(dx-std::cos(a)*.4*W/2,dy-std::sin(a)*.4*W/2);line=std::max(line,band(d-.02,.002));if(aged){grease=std::max(grease,.35*(1-tex::step(.02,.045,d)));edge=std::max(edge,.8*near(std::max(0.,d-.018),.008));}}break;}
        Rgb rub=hex(0x2A2A2A);double rings=0;for(double r:{.70,.735,.90,.925})rings=std::max(rings,band((q-r)*W/2,.004,.002));double rib=q>.93?.5+.5*std::cos(an*44):0;hs=2.4*rings+3*tex::step(.5,.75,rib)*(q>.93);if(!aged){Px p=flatly(mix(rub,hex(0x45453F),std::max(rings,.6*tex::step(.5,.75,rib)*(q>.93))),hs,.82);p.c=mix(p.c,hex(0x141414),band((q-.62)*W/2,.004));return p;}
        double n=b.nz(x,y,8,4,60),f=b.nz(x,y,60,3,61),crack=tex::step(.60,.66,tex::fbm(an/(2*PI)+.5,q,90,8,2,it.seed+62))*tex::step(.72,.8,q)*tex::step(.92,.88,q);Rgb c=dim(rub,lerp(.8,1.3,f));c=mix(c,{96,94,90},.22*tex::step(.4,.7,b.nz(x,y,3,3,63)));double mud=clamp01(tex::step(.60-.13*tex::step(.82,1,q)-.05*it.age,.82-.12*tex::step(.82,1,q),n+.08*f))*(.35+.5*it.age);mud=std::max(mud,.55*band((q-.64)*W/2,.010,.010)*n*2);c=mix(c,dim(hex(0x7A6B55),lerp(.75,1.15,f)),mud*.85);c=mix(c,{14,14,14},crack*.6*(1-mud));Px p;p.c=c;p.h=hs-1.2*crack+mud*1.8*f;p.rough=lerp(.78,.95,mud);return p;}
    case Tread:{double pitch=W/28,row=y<H/2?0:1,sx=x+(row?pitch*.5:0)+(row?-1:1)*(y-H/2)*.35,u=std::fmod(sx+W,pitch)/pitch,mid=std::abs(y-H/2);double lug=tex::step(.02,.07,std::min(u,.68-u)+.0)*tex::step(.010,.018,mid)*tex::step(0,.008,H/2-mid);hs=9*lug;Rgb rub=hex(0x262626);if(!aged){Px p=flatly(lug>.5?hex(0x34342F):hex(0x1C1C1B),hs,.84);return p;}
        double n=b.nz(x,y,7,4,64),f=b.nz(x,y,55,3,65);Rgb c=dim(rub,lerp(.85,1.45,f)*(1+.35*lug));double mud=clamp01((1-lug)*tex::step(.42,.70,n+it.age*.18)*.8+lug*tex::step(.60-.05*it.age,.76,n)*.45);c=mix(c,dim(hex(0x75674F),lerp(.7,1.15,f)),mud*.88);Px p;p.c=c;p.h=hs+mud*(1-lug)*4*n+f*.5;p.rough=lerp(.76,.95,mud);return p;}
    case Cloth:{double bx=std::min(x,W-x),by=std::min(y,H-y),d=std::min(bx,by);double hem=band(d-.045,.0018),cx=W*.68,cy=H*.36,pw=.13,ph=.10;double pd=std::max(std::abs(x-cx)-pw,std::abs(y-cy)-ph);bool patch=pd<0;double stitch=band(pd+.010,.0016)*(std::fmod(std::abs(x)+std::abs(y),.016)<.010);hs=(patch?1.6:0)-1.2*hem;if(!aged){Px p=flatly(dim(base,patch?1.14:1),hs,.93);p.c=mix(p.c,dim(base,.6),std::max({hem,band(pd,.0022),stitch*.8}));return p;}
        double fx=b.nz(x,y,2.6,3,66,1,.45),fy=b.nz(x,y,5,3,67),wv=.5+.25*std::sin(x*PI*2/.0085)+.25*std::sin(y*PI*2/.0085),f=b.nz(x,y,50,3,68);Rgb c=dim(base,(patch?1.12:1)*lerp(.72,1.24,fx)*lerp(.94,1.06,wv)*lerp(.92,1.08,f));double g=(c.r+c.g+c.b)/3;c=mix(c,{g*1.15,g*1.13,g*1.06},.35*tex::step(.5,.7,fy));
        double st=tex::step(.56,.74,b.nz(x,y,4.4,5,69));c=mix(c,dim(c,.66),st*.6);c=mix(c,hex(0x6A5B45),clamp01(1-(H-y)/.25)*.5*fy*2*it.age);c=mix(c,dim(base,1.45),.4*tex::step(.012,.0,d)*tex::step(.4,.6,f));c=mix(c,dim(c,.45),std::max(hem*.7,.6*band(pd,.0022)));c=mix(c,hex(0xB8AC8E),stitch*.6);Px p;p.c=c;p.h=hs+(fx-.5)*26+(fy-.5)*7+wv*.35;p.rough=lerp(.97,.86,st*.5);return p;}
    }
    if(!aged){Px p=flatly(mix(base,dim(base,.5),line),hs,.55);p.c=mix(p.c,{198,194,178},word*.9);return p;}
    Px p=iron(b,x,y,base,hs,clamp01(edge),clamp01(cav),low,grease,word);p.c=mix(p.c,dim(p.c,.42),clamp01(line)*.8);
    if(it.kind==AmmoFront&&it.name.back()!='B'){ // 찢긴 종이 딱지. 글자는 넣지 않고 줄만 남긴다
        double lx=x-(W*.76),ly=y-H*(it.name.back()=='C'?.60:.47),tw=.085,th=.055,e=std::max(std::abs(lx)-tw,std::abs(ly)-th)+(b.nz(x,y,28,3,73)-.5)*.022+(tex::hash(it.seed,5,1)>.5?1:-1)*lx*.10+ly*.12;double paper=1-tex::step(-.001,.0015,e);if(paper>0){Rgb c=dim(hex(0xB9AE93),lerp(.72,1.12,b.nz(x,y,13,4,74)));double row=std::abs(std::fmod(ly+1,.017)-.0085);if(row<.0022&&std::abs(lx)<tw*.75&&ly>-.03)c=mix(c,hex(0x5A5348),.55*tex::step(.4,.55,b.nz(x,y,70,2,75)));p.c=mix(p.c,c,paper*.95);p.h+=.3*paper;p.rough=lerp(p.rough,.92,paper);p.metal*=1-paper;}
    }
    return p;
}
struct Sheet{vector<unsigned char> color,normal,rough,metal;};
inline Sheet draw(bool aged,bool ink){
    const size_t n=(size_t)SIZE*SIZE;Sheet s;s.color.assign(n*3,60);s.normal.assign(n*3,128);s.rough.assign(n,220);s.metal.assign(n,0);for(size_t i=0;i<n;i++)s.normal[i*3+2]=255;vector<std::pair<int,int>> job;auto& all=items();vector<Brush> brush;for(auto& i:all)brush.emplace_back(i);vector<vector<float>> hm(all.size());for(size_t i=0;i<all.size();i++){hm[i].resize((size_t)all[i].w*all[i].h);for(int y=0;y<all[i].h;y+=16)job.push_back({(int)i,y});}
    auto q=[](double v){return(unsigned char)std::lround(std::max(0.,std::min(255.,v)));};int cores=std::max(1,std::min(10,(int)std::thread::hardware_concurrency()-4));
    auto run=[&](const std::function<void(int,int)>& f){std::atomic<size_t> at{0};vector<std::thread> t;for(int k=0;k<cores;k++)t.emplace_back([&]{for(size_t j;(j=at++)<job.size();)f(job[j].first,job[j].second);});for(auto& x:t)x.join();};
    run([&](int k,int y0){auto& it=all[k];for(int y=y0;y<std::min(it.h,y0+16);y++)for(int x=0;x<it.w;x++){double mx=(x+.5-PAD)/(it.w-2*PAD)*it.W,my=(y+.5-PAD)/(it.h-2*PAD)*it.H;if(it.kind!=DrumSide&&it.kind!=Bottle&&it.kind!=Tread)mx=std::max(0.,std::min(it.W,mx));else mx=std::fmod(mx+it.W,it.W);my=std::max(0.,std::min(it.H,my));Px p=shade(brush[k],mx,my,aged,ink);size_t i=(size_t)(it.y+y)*SIZE+it.x+x;s.color[i*3]=q(p.c.r);s.color[i*3+1]=q(p.c.g);s.color[i*3+2]=q(p.c.b);s.rough[i]=q(p.rough*255);s.metal[i]=q(p.metal*255);hm[k][(size_t)y*it.w+x]=(float)p.h;}});
    run([&](int k,int y0){auto& it=all[k];double sx=(it.w-2*PAD)/it.W/1000,sy=(it.h-2*PAD)/it.H/1000;auto H=[&](int x,int y){return hm[k][(size_t)std::max(0,std::min(it.h-1,y))*it.w+std::max(0,std::min(it.w-1,x))];};for(int y=y0;y<std::min(it.h,y0+16);y++)for(int x=0;x<it.w;x++){double gx=(H(x+1,y)-H(x-1,y))/2*sx,gy=(H(x,y+1)-H(x,y-1))/2*sy;gx=std::max(-1.6,std::min(1.6,gx));gy=std::max(-1.6,std::min(1.6,gy));double l=std::sqrt(gx*gx+gy*gy+1);size_t i=(size_t)(it.y+y)*SIZE+it.x+x;s.normal[i*3]=q(127.5-gx/l*127.5);s.normal[i*3+1]=q(127.5+gy/l*127.5);s.normal[i*3+2]=q(127.5+127.5/l);}});
    return s;
}
} // namespace props
