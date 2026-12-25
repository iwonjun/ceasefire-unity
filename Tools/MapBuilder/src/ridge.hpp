#pragma once
// 능선 R-4(능선 중계소)의 세 상태. Ridge_M03 해 질 녘 탈환, Ridge_M04 비 오는 밤의 호송로, Ridge_M11 눈 속의 송출.
// 충돌은 data/maps/Ridge.csv의 solid 줄을 숫자 그대로 쓰고, 새로 놓은 물건의 충돌만 더한다.
#include "ridge_props.hpp"

namespace ridge {
inline double heading(P3 a,P3 b){P3 d=b-a;return std::atan2(-d.x,-d.z)*180/PI;} // 앞(-z)이 a에서 b를 보게 하는 yaw
// 길을 부드럽게 잇는 띠. u가 폭 전체, v가 길이. 높이는 점의 y를 따른다
inline Pts smooth(const Pts& c,double step=5){Pts o;for(size_t i=0;i+1<c.size();i++){P3 a=i?c[i-1]:c[0]*2-c[1],b=c[i],d=c[i+1],e=i+2<c.size()?c[i+2]:c[i+1]*2-c[i];int n=std::max(1,(int)(len(d-b)/step));for(int k=0;k<n;k++){double t=double(k)/n;o.push_back((b*2+(d-a)*t+(a*2-b*5+d*4-e)*(t*t)+(b*3-a-d*3+e)*(t*t*t))*.5);}}o.push_back(c.back());return o;}
inline void ribbon(Mk& m,const Pts& p,double w,double y,uint32_t seed,double fray=.5){nature::strip(m,m.sheet,p,w+2.4,{{-1,y-.24,1},{-.82,y-.06,.75},{-.62,y,.32},{-.5,y-.045,.05},{-.36,y-.03,.1},{-.2,y+.03,.42},{0,y+.05,.58},{.2,y+.03,.42},{.36,y-.03,.1},{.5,y-.045,.05},{.62,y,.32},{.82,y-.06,.75},{1,y-.24,1}},seed,fray);}
// 드러난 암반. 가장자리는 모래에 묻힌다
inline void patch(Mk& m,double cx,double cz,double rx,double rz,double y,uint32_t seed){
    Rng r(seed);const int n=26;const kit::Skin sk=*m.skinOf(m.sheet);double ph=r.uniform(0,6),pq=r.uniform(0,6);static const double T[]={0,.35,.6,.8,1},H[]={.10,.12,.07,.02,-.12},A[]={.05,.1,.25,.6,1};unsigned o=(unsigned)m.v.size();
    for(int q=0;q<5;q++)for(int i=0;i<n;i++){double a=2*PI*i/n,k=T[q]*(1-.3*(.5+.3*std::sin(a*3+ph)+.2*std::sin(a*5+pq)));Vertex v{};double h=q&&q<4?r.uniform(-.035,.035):0;v.p=V(cx+rx*k*std::cos(a),y+H[q]+h,cz+rz*k*std::sin(a));v.n=V(unit(P3{std::cos(a)*(q>2?.12:.02),1,std::sin(a)*(q>2?.12:.02)}));v.col=Mk::rgba(sk.tint,.1);v.ex[0]=(float)sk.layer;v.ex[1]=8;v.ex[2]=1;v.ex[3]=(float)A[q];m.v.push_back(v);}
    for(int q=0;q<4;q++)for(int i=0;i<n;i++){unsigned a=o+q*n+i,b=o+q*n+(i+1)%n,c=b+n,d=a+n;m.f.insert(m.f.end(),{a,c,d});if(q)m.f.insert(m.f.end(),{a,b,c});}
}
// 낮은 모래 언덕(발이 걸리지 않는 높이)
inline void mound(Mk& m,double cx,double cz,double rx,double rz,double h,double yaw,uint32_t seed){Rng r(seed);const int S=30,K=7;auto P=[&](int q,int i){double t=double(q)/K,a=2*PI*i/S,g=1+.18*std::sin(a*2+seed);P3 p=rotY(yaw)*P3{std::cos(a)*rx*t*g,0,std::sin(a)*rz*t*g};return P3{cx+p.x,h*(.5+.5*std::cos(PI*t))-.03,cz+p.z};};auto N=[&](int q,int i){P3 u=P(std::min(q+1,K),i)-P(std::max(q-1,0),i+(q==0?S/2:0)),w=P(std::max(q,1),i+1)-P(std::max(q,1),i-1);P3 n=unit(cross(w,u));return n.y<0?-n:n;};double s=m.rep;for(int q=0;q<K;q++)for(int i=0;i<S;i++){Pts p;vector<P3> n;auto add=[&](int a,int b){p.push_back(P(a,b));n.push_back(a==0?P3{0,1,0}:N(a,b));};add(q,i);add(q+1,i);add(q+1,i+1);if(q)add(q,i+1);vector<std::array<double,2>> uv;for(auto& e:p)uv.push_back({e.x/s,-e.z/s});m.add(p,uv,n);}}

struct Map{
    fs::path data;Library& lib;vector<Row> R;vector<Group> G;
    vector<Mk> land,rocks,far,fixed;vector<Row> extra;Pts roads;Mk tuft[3]={grass("RDG_GrassA",7,16,1),grass("RDG_GrassB",9,20,2),grass("RDG_GrassC",5,10,3)};
    Map(const fs::path& d,Library& l):data(d),lib(l),R(rows(d/"maps"/"Ridge.csv")),G(groups(R)){terrain();cliffs();backdrop();boulders();}
    static double ramp_end(P3 p){return std::clamp(24*(202-std::abs(p.x))/70,.0,24.);}
    static double ramp_side(P3 p){return std::clamp(24*(94-std::abs(p.z))/72,.0,24.);}
    template<class F>static void along(Mk& m,P3 a,P3 b,F f){P3 d=b-a;double L=len(d);m.push(a,std::atan2(-d.z,d.x)*180/PI);f(L);m.pop();}

    void terrain(){
        Mk s("RDG_Ground","RDG_Gravel_T",26),g("RDG_GroundTop","RDG_Gravel_T",26),t("RDG_Tracks","RDG_Road_T",26),d("RDG_Drifts","RDG_Sand_T",44),k("RDG_Talus","RDG_Rock_T",14),b("RDG_Bedrock","RDG_Rock_T",34);
        // 자갈이 드러난 자리. 나머지는 모래가 덮는다
        struct Spot{double x,z,a,b;};vector<Spot> stony{{0,-150,120,44},{-150,-166,34,26},{150,-166,34,26},{0,142,108,58}};for(int e:{-1,1})for(auto& q:{Spot{206,0,34,60},{99,0,26,72},{60,-96,26,22},{60,98,26,20},{118,166,30,24},{165,-64,26,20},{166,62,24,20}})stony.push_back({q.x*e,q.z,q.a,q.b});
        using nature::fbm3;using nature::noise3;auto bare=[&](double x,double z){double m=0,w=.55*(fbm3({x/19,0,z/19},4,5)-.5);for(auto& q:stony)m=std::max(m,1-nature::smooth(.6,1.06,std::hypot((x-q.x)/q.a,(z-q.z)/q.b)+w));return m;};
        nature::sheet(s,"RDG_Gravel_T",-310,-220,310,220,2.2,[](double x,double z){return .01-.34*fbm3({x/13,0,z/13},3,8);},[&](double x,double z){double m=bare(x,z);return 1-m*(.62+.75*(fbm3({x/8,2,z/8},3,12)-.35));});
        // 능선 윗면과 경사로 면. 가장자리는 바위 턱 뒤로 내려앉는다
        auto rim=[](double e){return -1.1*(1-nature::smooth(.2,2.7,e));};auto rough=[](double x,double z){return .02-.10*fbm3({x/7,1,z/7},3,9);};auto dusty=[](double x,double z){return .22+1.1*(fbm3({x/12,4,z/12},3,14)-.38);};
        nature::sheet(g,"RDG_Gravel_T",-131.8,-22,131.8,22,1.6,[&](double x,double z){double e=1e9;if(std::abs(std::abs(x)-60)>9.6)e=std::min(e,22-std::abs(z));if(std::abs(z)>12.4)e=std::min(e,132-std::abs(x));return 24.02+rough(x,z)+rim(e+1.2*(noise3({x/3,0,z/3},4)-.5));},dusty);
        for(int e:{-1,1}){double a=e*131.6,c=e*203.;nature::sheet(g,"RDG_Gravel_T",std::min(a,c),-13,std::max(a,c),13,1.6,[&](double x,double z){return ramp_end({x,0,0})+.02+rough(x,z)+rim(13-std::abs(z)+1.2*(noise3({x/3,0,z/3},4)-.5));},dusty);
            for(int f:{-1,1}){double p=f*21.4,q=f*95.;nature::sheet(g,"RDG_Gravel_T",e*60-10,std::min(p,q),e*60+10,std::max(p,q),1.6,[&](double x,double z){return ramp_side({0,0,z})+.02+rough(x,z)+rim(10-std::abs(x-e*60)+1.2*(noise3({x/3,0,z/3},4)-.5));},dusty);}}
        Rng r(41);for(int i=0;i<26;i++){double x=r.uniform(-124,124),z=r.uniform(-15,15);patch(b,x,z,r.uniform(3,8),r.uniform(2,4.5),24+i*.002,100+i);}for(int i=0;i<44;i++){double x=r.uniform(-280,280),z=r.uniform(-190,190);if(std::abs(z)<30&&std::abs(x)<208)continue;if(std::abs(x)<60&&z>100&&z<178)continue;if(std::abs(x)>214&&std::abs(z)<70)continue;if(std::abs(std::abs(x)-60)<14&&std::abs(z)<98)continue;patch(b,x,z,r.uniform(4,11),r.uniform(3,7),-.02+i*.001,160+i);}
        // 다져진 길. 풀이 길 위에 나지 않게 자리를 적어 둔다
        auto road=[&](Mk& m,const Pts& c,double w,double y,uint32_t seed,double fray=.5){ribbon(m,c,w,y,seed,fray);for(auto& e:c)roads.push_back(e);};
        for(int e:{-1,1}){
            road(t,smooth({{e*220.,0,-34},{e*231.,0,-70},{e*226.,0,-100},{e*160.,0,-125},{e*80.,0,-138},{e*42.,0,-138},{e*4.,0,-134}}),10,.036,1+e);
            road(t,smooth({{e*219.,0,0},{e*212.,0,0},{e*203.,0,0}}),11,.05,3+e);road(t,{{e*202.4,.02,0},{e*185.,5.83,0},{e*160.,14.4,0},{e*131.8,24.04,0}},9.4,.06,5+e);road(t,{{e*132.,24,0},{e*110.,24,1},{e*80.,24,-1.5},{e*56.,24,0},{e*30.,24,1.2},{e*14.,24,0}},9.4,.055,7+e);
            for(int f:{-1,1}){road(t,{{e*60.,.02,f*94.4},{e*60.,8,f*70.},{e*60.,16,f*46.},{e*60.,24.02,f*21.8}},8.4,.05,20+e+f*2);road(t,{{e*60.,24,f*22.},{e*60.,24,f*12.},{e*58.,24,f*3.}},8,.06,30+e+f*2);road(t,smooth({{e*60.,0,f*93.},{e*64.,0,f*101.},{e*80.,0,f*102.},{e*100.,0,f*94.}}),8,.044,40+e+f*2);}
            road(t,smooth({{e*112.,0,-128},{e*105.,0,-95},{e*99.,0,-60},{e*99.,0,-20},{e*99.,0,20},{e*99.,0,60},{e*105.,0,95},{e*108.,0,104}}),9,.028,50+e);road(t,smooth({{e*208.,0,-6},{e*184.,0,-30},{e*150.,0,-40},{e*120.,0,-52},{e*106.,0,-80}}),7.5,.04,60+e);road(t,smooth({{e*208.,0,6},{e*184.,0,30},{e*150.,0,40},{e*120.,0,52},{e*106.,0,80}}),7.5,.04,70+e);}
        road(t,smooth(convoy()),14.5,.062,90,.35);road(t,smooth({{0,0,94},{0,0,104},{0,0,111}}),12,.05,91);
        // 벽 밑의 모래와 부스러기
        Rng q(8);int n=0;auto foot=[&](P3 a,P3 c,bool rub=true){n++;along(d,a,c,[&](double L){drift(d,0,L,n,q.uniform(.7,1.5),q.uniform(2.4,3.6));});if(rub)along(k,a,c,[&](double L){talus(k,1,L-1,n+50);});};
        for(int e:{-1,1}){foot({-49,0,e*22.},{49,0,e*22.});if(e<0){}}
        for(auto& w:vector<std::array<P3,2>>{{P3{49,0,-22},P3{-49,0,-22}},{P3{-71,0,-22},P3{-87,0,-22}},{P3{87,0,-22},P3{71,0,-22}},{P3{-87,0,22},P3{-71,0,22}},{P3{71,0,22},P3{87,0,22}},{P3{-49,0,22},P3{49,0,22}},{P3{-111,0,-22},P3{-131,0,-22}},{P3{131,0,-22},P3{111,0,-22}},{P3{-131,0,22},P3{-111,0,22}},{P3{111,0,22},P3{131,0,22}},
            {P3{-190,0,13},P3{-133,0,13}},{P3{133,0,13},P3{190,0,13}},{P3{-133,0,-13},P3{-190,0,-13}},{P3{190,0,-13},P3{133,0,-13}}})foot(w[0],w[1]);
        for(double x:{-60.,60.})for(int f:{-1,1}){if(f<0){foot({x+10,0,-23},{x+10,0,-84});foot({x-10,0,-84},{x-10,0,-23});}else{foot({x+10,0,84},{x+10,0,23});foot({x-10,0,23},{x-10,0,84});}}
        for(int e:{-1,1}){foot({e*88.,0,e*21.},{e*88.,0,-e*21.},false);foot({e*110.,0,-e*21.},{e*110.,0,e*21.},false);}
        foot({-288,0,-201},{288,0,-201});foot({288,0,201},{-288,0,201});foot({291,0,-198},{291,0,-66});foot({291,0,68},{291,0,103});foot({291,0,133},{291,0,198});foot({-291,0,198},{-291,0,133});foot({-291,0,103},{-291,0,68});foot({-291,0,-66},{-291,0,-198});
        struct M{double x,z,a,b,h,y;};for(auto& w:{M{-176,-98,26,13,.5,20},{176,-98,26,13,.5,-20},{-196,92,24,12,.5,-15},{196,92,24,12,.5,15},{-262,-150,26,20,.9,10},{262,-150,26,20,.9,-10},{-250,170,30,16,.9,5},{250,170,30,16,.9,-5},{-140,-190,34,9,.8,2},{140,-190,34,9,.8,-2},{-30,-64,17,11,.45,30},{30,-64,17,11,.45,-30},{-24,48,20,12,.45,-10},{24,48,20,12,.45,10},{-160,184,34,12,.9,0},{160,184,34,12,.9,0},{-140,72,16,9,.45,25},{140,72,16,9,.45,-25},{-128,-46,14,7,.35,-20},{128,-46,14,7,.35,20}})mound(d,w.x,w.z,w.a,w.b,w.h,w.y,(uint32_t)(w.x+400));
        for(auto& w:R)if(w.name=="G_Pebbles")chip(k,w.p,w.s*1.15,w.yaw,r);
        for(int i=0;i<260;i++){double x=r.uniform(-286,286),z=r.uniform(-196,196),a=r.uniform(.3,1.1);if(std::abs(x)<205&&std::abs(z)<24)continue;if(std::abs(x)<54&&z>106&&z<174)continue;if(std::abs(std::abs(x)-60)<11&&std::abs(z)<96)continue;chip(k,{x,a*.2,z},{a*1.3,a*.8,a},r.uniform(0,360),r);}
        for(int i=0;i<60;i++){int e=r.random()<.5?-1:1;double x=r.uniform(-128,128),a=r.uniform(.3,.9);chip(k,{x,24+a*.2,e*r.uniform(17.5,20.8)},{a*1.4,a*.8,a},r.uniform(0,360),r);}
        rub(k,.62,77);land={s,g,t,b,d,k};
    }
    static Pts convoy(){return{{-291,0,118},{-262,0,118},{-232,0,113},{-196,0,117},{-160,0,121},{-112,0,108},{-62,0,101.5},{-28,0,97},{0,0,95.5},{28,0,97},{62,0,101.5},{112,0,108},{160,0,121},{196,0,117},{232,0,113},{262,0,118},{291,0,118}};}

    void cliffs(){
        Stone s("RDG_Ridge"),b("RDG_Canyon",44);uint32_t seed=11;
        auto wall=[&](const Pts& p,double y0=0,double y1=24,double cap=2.4,std::function<double(P3)> top={}){Wall w;w.seed=seed+=7;w.y0=y0;w.y1=y1;w.cap=cap;w.top=top;if(y1-y0<20&&!top)w.over=.3;cliff(s,p,w);};
        for(int e:{-1,1}){ // 끝 덩어리와 가운데 덩어리
            auto P=[&](Pts p){if(e>0){for(auto& a:p)a=P3{-a.x,a.y,-a.z};}return p;}; // 180도 돌리면 안팎이 그대로다
            wall(P({{-132,0,11.5},{-132,0,22},{-110,0,22},{-110,0,-22},{-132,0,-22},{-132,0,-11.5}}));wall(P({{-68.5,0,-22},{-88,0,-22},{-88,0,22},{-68.5,0,22}}));wall(P({{-51.5,0,22},{51.5,0,22}}));
            for(int f:{-1,1})wall(f>0?Pts{{e*99.-12,0,22},{e*99.+12,0,22}}:Pts{{e*99.+12,0,-22},{e*99.-12,0,-22}},18,24,2.4);
            wall(P({{-202.5,0,13},{-130.5,0,13}}),0,24,2.2,ramp_end);wall(P({{-130.5,0,-13},{-202.5,0,-13}}),0,24,2.2,ramp_end);
            for(double x:{-60.,60.}){if(e<0)wall({{x+10,0,-20.5},{x+10,0,-94.5}},0,24,2.2,ramp_side),wall({{x-10,0,-94.5},{x-10,0,-20.5}},0,24,2.2,ramp_side);else wall({{x-10,0,20.5},{x-10,0,94.5}},0,24,2.2,ramp_side),wall({{x+10,0,94.5},{x+10,0,20.5}},0,24,2.2,ramp_side);}
            {double x0=e*99.-11.6;for(int i=0;i<8;i++)for(int a=0;a<4;a++)s.a.add({{x0+5.8*a,18,-22+5.5*i},{x0+5.8*(a+1),18,-22+5.5*i},{x0+5.8*(a+1),18,-16.5+5.5*i},{x0+5.8*a,18,-16.5+5.5*i}},vector<std::array<double,2>>(4),{{0,-1,0}});}}
        auto top=[](P3 p){double u=(p.x+420)/840,v=(p.z+420)/840,n=tex::fbm(u,v,17,5,77),k=tex::clamp01((n-.3)*2.3),h=p.x<-240?29.5+5*k:32+30*k;return h*.5+std::round(h/6.5)*6.5*.5;};
        canyon(b,{{-291,0,107},{-291,0,-201},{291,0,-201},{291,0,107}},70,21,top);canyon(b,{{291,0,129},{291,0,201},{-291,0,201},{-291,0,129}},70,22,top);
        for(int e:{-1,1}){Wall w;w.seed=900+e;w.y0=22;w.y1=44;w.top=top;w.cap=26;w.lo=-2;w.hi=-.4;w.over=.4;cliff(b,e<0?Pts{{-291,0,134},{-291,0,102}}:Pts{{291,0,102},{291,0,134}},w);}
        nature::weather(s.a,0,{.cell=1.25,.amp=.62,.strata=4.2,.ledge=.55,.crack=.6,.flat=.5,.seed=5,.tone=.3,.sand=.75,.foot=0});nature::weather(b.a,0,{.cell=2.5,.amp=.75,.strata=4.4,.ledge=.62,.crack=.9,.flat=1.2,.seed=6,.tone=.34,.scale=1.7,.sand=.8,.foot=0});
        rocks={s.a,b.a};
    }
    void boulders(){
        Stone s("RDG_Rocks",26);Rng r(63);Mk k("RDG_RockChips","RDG_Rock_T",14);
        for(auto& w:R)if(w.solid&&(w.name.rfind("Rocks_",0)==0||(w.name=="Ridge"&&w.s.x<7))){boulder(s,w.p,w.s,w.yaw,r,w.s.y>8?1.15:.9);int n=w.p.y>24?3:6;double y=w.p.y-w.s.y/2;for(int i=0;i<n;i++){double a=r.uniform(0,360),z=r.uniform(.45,1.5),d=std::max(w.s.x,w.s.z)*.5+r.uniform(.2,1.6);chip(k,{w.p.x+std::cos(rad(a))*d,y+z*.2,w.p.z+std::sin(rad(a))*d},{z*1.3,z*.8,z},a,r);}}
        // 무더기 둘레에 낮은 조각과 모래를 붙여 상자 윤곽을 깬다. 조각마다 제 충돌이 있다
        Mk d("RDG_RockSand","RDG_Sand_T",44);Rng q(207);for(auto& g:G)if(g.name.rfind("Rocks_",0)==0){double big=0;for(auto& w:g.parts)big=std::max(big,w.s.y);mound(d,g.c.x,g.c.z,g.s.x*.5+3.2,g.s.z*.5+3.2,std::min(.95,big*.09),q.uniform(0,90),(uint32_t)(g.c.x+600));
            int n=big>9?5:big>6?4:3;double a0=q.uniform(0,360);for(int i=0;i<n;i++){auto& w=g.parts[q.below((int)g.parts.size())];double a=a0+360./n*i+q.uniform(-30,30),t=std::clamp(big*q.uniform(.24,.62),1.8,7.);P3 z{t*q.uniform(.9,1.5),t,t*q.uniform(.8,1.3)};P3 dir{std::cos(rad(a)),0,std::sin(rad(a))};
                double reach=0;for(auto& o:g.parts){P3 l=rotY(-o.yaw)*dir;double e=1e9;if(std::abs(l.x)>1e-6)e=std::min(e,o.s.x/2/std::abs(l.x));if(std::abs(l.z)>1e-6)e=std::min(e,o.s.z/2/std::abs(l.z));if(&o==&w)reach=e;}
                P3 c{w.p.x+dir.x*(reach+z.x*.28),t/2-.15,w.p.z+dir.z*(reach+z.x*.28)};double yaw=q.uniform(0,360);boulder(s,c,z,yaw,q,1.2);extra.push_back({g.name+"_Side","B","Rock",c,z,yaw,true});
                for(int j=0;j<3;j++){double b=a+q.uniform(-50,50),v=q.uniform(.5,1.3);chip(k,{c.x+std::cos(rad(b))*(z.x*.6+v),v*.22,c.z+std::sin(rad(b))*(z.x*.6+v)},{v*1.4,v*.8,v},b,q);}}}
        rub(k,.5,78);fixed=s.all();fixed.push_back(k);fixed.push_back(d);
    }
    void backdrop(){
        Mk o("RDG_Outer","RDG_Sand_T",120);auto ring=[&](double a,double b,double c,double d){for(auto& q:{std::array<double,4>{-b,-d,b,-c},{-b,c,b,d},{-b,-c,-a,c},{a,-c,b,c}})o.floor(q[0],q[1],q[2],q[3],29.5,"");};ring(330,1500,240,1400);far.push_back(o);
        const char* n[]={"RDG_MesaA","RDG_MesaB","RDG_MesaC"};for(int i=0;i<3;i++){Stone s(n[i],60);mesa(s,i==1?46:70,i==2?44:52,i==1?92:74,40+i*3,20);for(auto& m:s.all())far.push_back(m);}
        const char* f[]={"RDG_MesaD","RDG_MesaE","RDG_MesaF"};for(int i=0;i<3;i++){Stone s(f[i],i==2?150:100,"RDG_Far_T");mesa(s,i==0?120:i==1?90:230,i==0?80:i==1?96:130,i==0?120:i==1?165:190,70+i*5,i==2?18:20);for(auto& m:s.all())far.push_back(m);}
    }

    // 세 상태가 같이 쓰는 것
    void common(Layout& L,bool beaconOn){
        for(auto& m:land)L.put(m,{},0,"Ground");for(auto& m:rocks)L.put(m,{},0,"Ridge");for(auto& m:fixed)L.put(m,{},0,"Rocks");L.put(far[0],{},0,"Far");
        auto mesaAt=[&](int k,double x,double z,double yaw,double y=26){L.put(far[1+k],{x,y,z},yaw,"Far");};
        struct F{int k;double x,z,yaw;};for(auto& q:{F{0,-150,-330,10},{1,60,-350,40},{2,250,-340,80},{0,430,-190,120},{1,420,40,10},{2,440,240,200},{0,240,350,170},{1,30,372,90},{2,-170,350,20},{0,-450,300,60},{1,-520,-250,150},{2,-400,-330,300}})mesaAt(q.k,q.x,q.z,q.yaw,q.k==1?24:26);
        for(auto& q:{F{3,-380,-640,20},{4,-60,-720,0},{3,330,-690,160},{4,700,-420,30},{3,760,60,80},{4,690,470,120},{3,360,700,10},{4,-20,760,60},{3,-420,690,200},{4,-720,420,90},{3,-790,-40,100},{4,-700,-440,20}})mesaAt(q.k,q.x,q.z,q.yaw);
        for(auto& q:{F{5,-700,-1120,10},{5,120,-1240,0},{5,900,-1000,340},{5,1180,-80,80},{5,1020,820,30},{5,-150,1230,5},{5,-1000,860,330},{5,-1230,-120,95}})mesaAt(q.k,q.x,q.z,q.yaw);
        auto P=[&](const char* n){for(auto& r:R)if(r.name==n)return r;require(false,string("Missing row ")+n);return Row{};};
        // 북쪽 안테나
        struct D{const char* n;double R;uint32_t s;};for(auto& q:{D{"Dish_A",15,1},{"Dish_W",11,2},{"Dish_E",11,2},{"Dish_FarW",10,3},{"Dish_FarE",10,3}}){const Row* c=nullptr;for(auto& r:R)if(r.name==q.n&&r.shape=="CX"&&r.solid)c=&r;string id="RDG_Dish"+std::to_string((int)q.R);L.put(dish(id,q.R,q.s),c->p,c->yaw,q.n);L.put(stand(id+"_Stand",c->p.y,q.R),{c->p.x,0,c->p.z},c->yaw,q.n);}
        L.put(fallen("RDG_Fallen",5),{-85,0,-162},35,"Fallen_W");L.put(fallen("RDG_Fallen",5),{85,0,-162},205,"Fallen_E");
        L.put(shelter(0),{-24,0,-150},0,"Box");L.put(shelter(1),{24,0,-150},180,"Box");L.put(shelter(1),{-100,0,-150},0,"Box");L.put(shelter(0),{100,0,-150},180,"Box");for(int e:{-1,1})L.put(blast("RDG_Blast",8,8,3),{e*14.,0,-112},0,"A_Cover");
        // 능선 위
        L.put(tower(),{0,24,-16},0,"Relay");L.put(comms(),{0,24,16},0,"Relay");L.put(beacon_cage(),{0,71,-16},0,"Relay");if(!beaconOn)L.put(dead_beacon(),{0,71,-16},0,"Relay");for(auto& q:{std::array<double,2>{-100,18},{-70,-19},{100,18},{70,-19}})L.put(mast(),{q[0],24,q[1]},q[0]>0?20:-20,"Mast");
        for(int e:{-1,1}){for(int f:{-1,1}){L.put(bags("RDG_BagsA",12,5,3,1+(e==f)),{e*36.,24,f*13.},e*f>0?0:180,"Sandbags");L.put(bags("RDG_BagsB",8,5,3,4),{e*114.,24,f*12.},90,"Sandbags");}L.put(bags("RDG_BagsC",10,4,3,6),{e*30.,0,106},0,"Sandbags");L.put(bags("RDG_BagsC",10,4,3,6),{e*60.,0,162},90,"Sandbags");
            for(int f:{-1,1})L.put(portal(),{e*99.,0,f*22.4},f>0?0:180,"Tunnel");for(double z:{-14.,0.,14.})L.put(tunnel_rib(),{e*99.,0,z},0,"Tunnel");L.put(tunnel_lamp(),{e*99.,0,0},0,"Tunnel");
            Mk p=pole();for(int f:{-1,1})L.put(p,{e*230.,0,f*60.},e>0?0:180,"Poles");}
        // 전선
        Mk c=atl("RDG_Cables");for(int e:{-1,1}){cable(c,{e*3.,54,-16},{e*126.,37.8,-18},7,.06,"black",16);cable(c,{e*3.,53,-15},{e*126.,36.6,-18},7.6,.05,"black",16);c.beam({e*126.,24,-18},{e*126.,38,-18},1,"wood");c.box({e*126.,37.6,-18},{.5,.5,4.4},"woodD");c.beam({e*126.,36,-18},{e*131.,24,-18},.14,"steel");for(double z:{-1.4,1.4})for(int f:{-1,1})cable(c,{e*230.-.5*e,22.6,f*60+z*0.},{e*126.,37.8,-18+z},5+z,.05,"black",18);cable(c,{e*230.,22.6,-60},{e*230.,22.6,60},4,.05,"black",14);}
        for(int e:{-1,1})for(int f:{-1,1})cable(c,{e*2.6,69,-16+f*2.6},{e*22.,24.2,f<0?-19.5:-6.},1.2,.045,"steel",8);L.put(c,{},0,"Cables");
        // 남쪽 정비고
        L.put(hangar(),{0,0,140},0,"Hangar");L.put(hangar_floor(),{0,0,140},0,"Hangar");
        for(int e:{-1,1}){L.put(cube(0),{e*13.,0,120},e>0?0:90,"Hangar");L.put(cube(1),{e*13.,0,160},e>0?180:270,"Hangar");L.put(cube(0),{e*40.,0,151},e>0?90:180,"Hangar");L.put(burnt(),{e*40.,0,129},e*10.,"Hangar");L.put(slope_wreck(),{e*24.,0,152},e>0?270:90,"Hangar");L.put(engine(),{e*10.,0,126},e*30.,"Hangar");
            L.put(stump(),{e*40.,0,165},e*20-20,"Wreck");L.put(bus(),{e*112.,0,162},e>0?285:75,"Bus");L.put(tank_v(),{e*75.,0,182},e*20.,"Tanks");L.put(tank_h(),{e*20.,0,188},e>0?0:180,"Tanks");}
        // 본진과 경계의 격납문
        L.put(base(),{-252,0,0},0,"Base");L.put(base(),{252,0,0},180,"Base");L.put(gate(),{-291,0,118},90,"Gate");L.put(gate(),{291,0,118},270,"Gate");for(int e:{-1,1})for(int f:{-1,1})L.put(flood(),{e*222.,0,f*52.},e>0?90:270,"Lights");
        for(auto& q:{std::array<double,3>{-250,-300,30},{180,-300,350},{330,150,80},{-340,-60,100}})L.put(pylon(),{q[0],29,q[1]},q[2],"Far");L.put(dish("RDG_Dish15",15,1),{-60,62,-262},100,"Far");L.put(stand("RDG_Dish15_Stand",19,15),{-60,43,-262},100,"Far");
        solids(L);
    }
    void solids(Layout& L){
        for(auto& r:R)if(r.solid){string k="wall";if(r.name=="Boundary")k="player";else if(r.name=="G_Ground"||r.s.y<1.1&&r.p.y<1)k="floor";else if(r.shape=="W"&&r.s.y>20||r.name=="Ridge"&&r.s.x>15)k="deck";else if(r.s.y<=5)k="low";L.solid(r,k);}
        for(auto& r:extra)L.solid(r,r.s.y<=5?"low":"wall");
        for(int e:{-1,1}){L.solid("Wreck_Stump",{e*40.,5,165},{4.6,8,4},e*20-20,"wall");}
    }
    void brush(Layout& L,uint32_t seed,int n){
        Rng r(seed);int k=0,tries=0;while(k<n&&tries++<4000){double x=r.uniform(-282,282),z=r.uniform(-192,192);double ax=std::abs(x),az=std::abs(z);if(ax<206&&az<28)continue;if(ax>216&&az<68)continue;if(ax<58&&z>100&&z<176)continue;if(std::abs(ax-60)<16&&az<100)continue;if(std::abs(ax-99)<13)continue;if(z>86&&z<130&&r.random()<.93)continue;if(ax<30&&std::abs(z+135)<16)continue;if(az<170&&ax<270&&r.random()<.35)continue;bool on=false;for(auto& e:roads)on=on||(e.y<1&&std::hypot(e.x-x,e.z-z)<11.5);if(on)continue;L.put(tuft[r.below(3)],{x,0,z},r.uniform(0,360),"Grass");k++;}
        for(auto& q:{P3{-46,24,17},P3{52,24,-17},P3{-108,24,-17},P3{94,24,16}})L.put(tuft[2],q,q.x,"Grass");
    }
    void night_flood(Layout& L,int e,int f,bool on,double p,const string& c="#FFDDB0"){L.lamp("base",1,on,flood_on().name,{e*222.,0,f*52.},e>0?90:270,{e*221.,22,f*52.},{e*204.,0,f*34.},c,p,120,80);}

    // ------------------------------------------------------------ M03 능선의 불빛
    void m03(const fs::path& file){
        Layout L(lib);common(L,false);lib.add(beacon());lib.add(flood_on());lib.add(tunnel_on());lib.add(comms_glow());brush(L,5,120);
        L.point("start",{-226,.6,0},270);L.point("goal",{0,24,0},0);for(auto& p:{P3{-18,24,0},P3{18,24,0},P3{-8,24,-6},P3{10,24,6}})L.point("hold",p,p.x<0?90:270);
        for(auto& p:{P3{-84,24,6},P3{-26,24,8},P3{26,24,-6},P3{78,24,4},P3{0,24,6},P3{-60,0,-104},P3{0,0,-128},P3{99,0,-50}})L.point("enemy",p,p.y>1?90:180);
        for(auto& p:{P3{-80,0,-134},P3{-104,0,-126},P3{0,0,-150},P3{80,0,-134},P3{104,0,-126}})L.point("wave1",p,180);for(auto& p:{P3{208,.02,0},P3{214,.02,12},P3{232,0,-95},P3{232,0,95},P3{160,0,121},P3{105,0,95}})L.point("wave2",p,90);
        L.lamp("beacon",1,false,"RDG_Beacon_Neon",{0,71,-16},0,{0,71.5,-16},{},"#FFB040",420,90,0);L.lamp("beacon",2,false,"RDG_Comms_Neon",{0,24,16},0,{0,29,7},{},"#FFD9A8",120,34,0);
        for(int e:{-1,1}){L.lamp("tunnel",1,true,"RDG_TunnelLamp_Neon",{e*99.,0,0},0,{e*99.,16,0},{},"#FFCE94",190,46,0);for(int f:{-1,1})night_flood(L,e,f,false,1300);}
        L.bulb({0,14,112},"#FFC890",120,44);L.bulb({-40,13,140},"#FFB070",90,36);
        L.look={{"sky",{{"high","#4F6288"},{"low","#E9B183"},{"ground","#6E5B4A"},{"glow","#FF9A52"},{"glowYaw",257},{"glowPower",1.1},{"clouds",.42},{"cloudColor","#D99A7E"},{"stars",0},{"sunSize",1.3}}},{"sun",{{"color","#FFB272"},{"power",2.3},{"pitch",14},{"yaw",257},{"shadow",.92}}},{"ambient",{"#939AAE","#A8917F","#655648"}},{"fog",{{"color","#D3A283"},{"density",.0032}}},{"exposure",0.46},{"contrast",10},{"saturation",-18},{"tint","#FFF5EA"},{"bloom",.55},{"wet",0},{"snow",0},{"weather","none"}};
        L.look["views"]={view("ridge_west",{-186,33,0},{0,42,0}),view("relay",{-52,34,6},{0,46,-10}),view("dishes",{-40,9.5,-100},{10,16,-176}),view("hangar",{4,9.5,84},{0,9,140}),view("tunnel",{-99,9.5,64},{-99,9,0}),view("ridge_wall",{26,9.5,62},{-14,14,20}),view("tower_foot",{22,33,8},{-4,40,-18}),view("overview",{-190,96,190},{0,14,0},52)};L.save(file,"Ridge_M03");
    }
    // ------------------------------------------------------------ M04 검은 화물
    void m04(const fs::path& file){
        Layout L(lib);common(L,false);lib.add(beacon());lib.add(flood_on());lib.add(tunnel_on());lib.add(roadlamp_on());brush(L,6,110);auto C=smooth(convoy(),2);
        vector<double> s{0};for(size_t i=1;i<C.size();i++)s.push_back(s.back()+len(C[i]-C[i-1]));auto at=[&](double d){size_t i=1;while(i+1<C.size()&&s[i]<d)i++;return mix(C[i-1],C[i],std::clamp((d-s[i-1])/(s[i]-s[i-1]),0.,1.));};auto side=[&](double d,double k){P3 a=at(d-1),b=at(d+1),n=unit(P3{-(b.z-a.z),0,b.x-a.x});return at(d)+n*k;};
        for(double d:{98.,72.,46.,20.})L.point("convoy",at(d),heading(at(d),at(d+4)));for(double d=120;d<s.back()-14;d+=30)L.point("route",at(d),heading(at(d),at(d+4)));L.point("route",at(s.back()-12),270);
        for(auto& p:{P3{-84,24,12},P3{34,24,8},P3{84,24,12},P3{-150,0,84},P3{-72,0,136},P3{72,0,136},P3{150,0,84},P3{0,0,72}})L.point("ambush",p,p.z>120?0:180);L.point("start",{-84,24,6},180);L.point("goal",at(s.back()-20),270);
        Mk ps=post();for(double d=12;d<s.back()-8;d+=15)for(int e:{-1,1}){P3 p=side(d,e*8.9);if(std::abs(std::abs(p.x)-60)<11&&p.z<96)continue;if(std::abs(std::abs(p.x)-30)<7&&p.z>103)continue;if(std::abs(p.x)<9&&p.z>100)continue;L.put(ps,p,heading(at(d),at(d+4)),"RoadPosts");}
        // 등은 여섯 곳뿐이다. 나머지는 어둠
        Mk rl=roadlamp();int o=0;for(auto& q:{std::array<double,2>{64,-1},{168,1},{222,1},{350,1},{418,-1},{520,1}}){double d=q[0];P3 p=side(d,q[1]*10.6),c=at(d);double yaw=heading(p,c)+180;L.put(rl,p,yaw,"RoadLamps");L.solid("RoadLamp",{p.x,7,p.z},{1.2,14,1.2},yaw,"wall");P3 h=p+unit(c-p)*3.2+P3{0,13.9,0};bool on=o!=3;L.lamp("road",o+1,on,"RDG_RoadLamp_Neon",p,yaw,h,{h.x+(c.x-p.x)*.12,0,h.z+(c.z-p.z)*.12},"#FFC98A",1150,46,104);o++;}
        for(int e:{-1,1}){L.lamp("tunnel",1,e<0,"RDG_TunnelLamp_Neon",{e*99.,0,0},0,{e*99.,16,0},{},"#FFCE94",150,40,0);L.bulb({e*284.,16,118},"#FFC07A",260,46);for(int f:{-1,1})night_flood(L,e,f,false,1300);}
        L.lamp("beacon",1,false,"RDG_Beacon_Neon",{0,71,-16},0,{0,71.5,-16},{},"#FFB040",420,90,0);L.bulb({0,13.5,106},"#FFC48C",220,46);L.bulb({-38,13,142},"#FFB070",110,38);
        L.look={{"sky",{{"high","#111923"},{"low","#2D3946"},{"ground","#14181D"},{"glow","#37485A"},{"glowYaw",150},{"glowPower",.35},{"clouds",.95},{"cloudColor","#232E3A"},{"stars",0},{"sunSize",0}}},{"sun",{{"color","#A3B6D0"},{"power",.62},{"pitch",46},{"yaw",150},{"shadow",.75}}},{"ambient",{"#46566A","#35414F","#20262C"}},{"fog",{{"color","#26313D"},{"density",.0058}}},{"exposure",1.6},{"contrast",10},{"saturation",-20},{"tint","#E4EEFF"},{"bloom",.9},{"wet",.8},{"snow",0},{"weather","rain"}};
        L.look["views"]={view("ambush_ridge",{-84,33.5,14},{-60,2,100}),view("convoy_start",{-196,9.5,132},{-262,6,116}),view("road_west",{-176,9.5,121},{-100,5,106}),view("road_mid",{-52,9.5,100},{40,6,98}),view("road_east",{120,9.5,110},{230,7,114}),view("hangar_side",{-74,9.5,130},{0,8,100}),view("tunnel",{-99,9.5,-56},{-99,9,10}),view("overview",{-120,100,220},{0,4,80},56)};L.save(file,"Ridge_M04");
    }
    // ------------------------------------------------------------ M11 송출
    void m11(const fs::path& file){
        Layout L(lib);common(L,true);lib.add(flood_on());brush(L,7,60);L.put(beacon(),{0,71,-16},0,"Relay");L.put(comms_glow(),{0,24,16},0,"Relay");L.bulb({0,71.5,-16},"#FFB040",300,80);L.bulb({0,29,8},"#FFD9A8",130,30);
        // 송출 장비: 탑 옆 콘솔 트레일러, 발전기, 이동 접시, 케이블 드럼
        struct E{P3 p;double yaw;P3 s;};L.put(trailer(),{17,24,-14},0,"Transmit");L.put(trailer_glow(),{17,24,-14},0,"Transmit");L.solid("Transmit_Trailer",{17,27.5,-14},{13.8,7,5.8},0,"wall");L.put(generator(),{-15,24,-14.5},0,"Transmit");L.solid("Transmit_Generator",{-15,26.6,-14.5},{8.6,5.2,5},0,"wall");
        L.put(field_dish(),{-17,24,14},200,"Transmit");L.solid("Transmit_Dish",{-17,27,14},{3.4,6,3.4},0,"wall");L.put(reel(),{9,24,-9.2},75,"Transmit");L.solid("Transmit_Reel",{9,25.6,-9.2},{2.4,3.2,3.2},75,"low");L.put(reel(),{-8.4,24,-13},100,"Transmit");L.solid("Transmit_Reel",{-8.4,25.6,-13},{2.4,3.2,3.2},100,"low");L.put(case_stack(),{26.6,24,-13},15,"Transmit");L.solid("Transmit_Cases",{26.9,25.3,-13},{4.4,2.6,2.2},15,"low");L.put(case_stack(),{12,24,16},190,"Transmit");L.solid("Transmit_Cases",{11.6,25.3,16},{4.4,2.6,2.2},190,"low");
        Mk c=atl("RDG_TransmitCables");ground_cable(c,{{10.4,24,-14},{7,24,-15.5},{4.2,24,-14.6},{2,24,-15}},.22);ground_cable(c,{{10.4,24,-13},{8,24,-11},{5,24,-11.4},{2,24,-13.6}},.16);ground_cable(c,{{-10.8,24,-14},{-7,24,-16},{-4.4,24,-16.8},{-1.6,24,-16.4}},.2);ground_cable(c,{{-11,24,-12.4},{-6,24,-9.6},{4,24,-9},{10.6,24,-11}},.17);ground_cable(c,{{-15.4,24,13},{-11,24,8.6},{-5,24,9.4},{-3,24,11.6}},.17);L.put(c,{},0,"Transmit");
        L.spot({17,31.5,-10.6},{17,24,-4},"#DCE6F2",120,30,110);L.bulb({17,28.5,-10},"#BFD4E8",26,18);
        L.point("goal",{13,24,-3},180);L.point("start",{0,24,4},0);for(auto& p:{P3{-60,24,0},P3{60,24,0},P3{0,24,6}})L.point("hold",p,p.x<0?90:270);
        for(auto& p:{P3{-226,.6,0},P3{-206,0,0},P3{-132,24,0},P3{-60,24,0},P3{-26,24,0}})L.point("routeA",p,270);for(auto& p:{P3{232,0,-95},P3{160,0,-125},P3{105,0,-95},P3{60,0,-101},P3{60,24,-24},P3{60,24,0},P3{28,24,0}})L.point("routeB",p,90);
        for(auto& p:{P3{-232,.6,0},P3{-236,.6,14},P3{-236,.6,-14},P3{-246,.6,6}})L.point("waveA",p,270);for(auto& p:{P3{236,0,-98},P3{226,0,-108},P3{244,0,-108},P3{234,0,-118}})L.point("waveB",p,90);
        // 바람에 몰린 눈: 북서풍이 벽의 남쪽과 동쪽에 쌓는다
        Mk d("RDG_SnowDrift","RDG_Snow_T",38);int n=300;auto foot=[&](P3 a,P3 b,double h,double w){n++;along(d,a,b,[&](double Lz){drift(d,0,Lz,n,h,w,38);});};
        foot({-49,0,22},{49,0,22},2,5.4);foot({-87,0,22},{-71,0,22},1.8,4.6);foot({71,0,22},{87,0,22},1.8,4.6);foot({-131,0,22},{-111,0,22},1.8,4.6);foot({111,0,22},{131,0,22},1.8,4.6);foot({-190,0,13},{-133,0,13},1.7,4.6);foot({133,0,13},{190,0,13},1.7,4.6);for(double x:{-50.,70.}){foot({x,0,-23},{x,0,-84},1.6,4.4);foot({x,0,84},{x,0,23},1.6,4.4);}
        foot({-288,0,-201},{288,0,-201},2.4,6.4);foot({-291,0,-66},{-291,0,-198},2.4,6);foot({-51,0,171.4},{-12,0,171.4},1.6,4.2);foot({12,0,171.4},{51,0,171.4},1.6,4.2);foot({53,0,127},{53,0,111},1.5,4);foot({53,0,169},{53,0,153},1.5,4);foot({-7,24,20.3},{7,24,20.3},.9,1.6);foot({-41,24,-11.3},{-31,24,-11.3},1.2,2.6);foot({31,24,-11.3},{41,24,-11.3},1.2,2.6);foot({-20,24,-11.8},{-11,24,-11.8},.7,2);
        for(auto& q:{std::array<double,6>{-14,-2,15,8,.5,20},{0,0,10,8,.7,0},{12,3,13,7,.5,-15}})mound(d,q[0],140+q[1],q[2],q[3],q[4],q[5],(uint32_t)(q[0]+60));struct M{double x,z,a,b,h,y;};for(auto& w:{M{-140,-90,22,9,.7,-30},{136,-104,20,9,.7,30},{-30,-120,13,7,.4,20},{34,-128,14,7,.4,-20},{-210,110,20,10,.7,10},{206,96,20,10,.7,-20},{-20,66,18,9,.5,-25},{30,70,16,8,.5,15},{-130,150,20,9,.8,-10},{140,150,20,9,.8,20}})mound(d,w.x,w.z,w.a,w.b,w.h,w.y,(uint32_t)(w.x+500));
        L.put(d,{},0,"Snow");for(int e:{-1,1})for(int f:{-1,1})night_flood(L,e,f,false,1100,"#E8EEF5");
        L.look={{"sky",{{"high","#7C8897"},{"low","#AEB7C0"},{"ground","#7F868D"},{"glow","#C3C8CC"},{"glowYaw",200},{"glowPower",.25},{"clouds",.95},{"cloudColor","#9AA4AF"},{"stars",0},{"sunSize",0}}},{"sun",{{"color","#D3DDE8"},{"power",.62},{"pitch",34},{"yaw",205},{"shadow",.45}}},{"ambient",{"#8C99A8","#7D8791","#676C71"}},{"fog",{{"color","#A3AEB8"},{"density",.0068}}},{"exposure",0.42},{"contrast",6},{"saturation",-18},{"tint","#EDF3FF"},{"bloom",.4},{"wet",.15},{"snow",.85},{"weather","snow"}};
        L.look["views"]={view("transmit",{-6,33,2},{16,28,-15}),view("relay",{-50,34,4},{0,40,-10}),view("routeA",{-30,34,0},{-150,20,0}),view("routeB",{52,33.5,-14},{66,4,-104}),view("east_ramp",{36,33.5,4},{130,24,0}),view("dishes",{-40,9.5,-104},{10,16,-176}),view("hangar",{0,9.5,86},{0,9,140}),view("overview",{170,92,-170},{0,18,0},52)};L.save(file,"Ridge_M11");
    }
    static Json view(const string& n,P3 a,P3 b,double fov=62){return{{"name",n},{"from",V(a).json()},{"to",V(b).json()},{"fov",fov}};}
};

inline void generate(const fs::path& data,const fs::path& out){
    Library lib;const fs::path F=out/"Field";for(const char* s:{"WALL","ATL"})for(auto& k:{std::pair<const char*,const char*>{"Color",""},{"Normal","_Normal"}})lib.image(string("FAC_")+s+k.second,read_file(data/"factory"/(string(s)+"_"+k.first+".png")));
    Map m(data,lib);m.m03(F/"Ridge_M03.json");m.m04(F/"Ridge_M04.json");m.m11(F/"Ridge_M11.json");lib.scene.save(F/"Ridge.glb");
}
} // namespace ridge
