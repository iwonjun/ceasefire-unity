#pragma once
// 전용 그림 장을 쓰는 소품의 모양. 크기와 자리는 parts.hpp, hangar.hpp의 것과 같다.
#include "props.hpp"

namespace props {
using UV=vector<std::array<double,2>>; using S=string;
struct Face{Cell c;double k,ax,ay,ou,ov;std::array<double,2> at(double a,double b)const{return{(ou+a*ax)/1024,(ov-b*ay)/1024};}}; // a, b: 면의 왼쪽 아래에서 잰 스터드
inline Cell in(const S& n){Cell c=book().sheets.at("PRP").at(n);return{c.x+2,c.y+2,c.w-4,c.h-4,0,0};}
inline Face fill(const S& n,double w,double h){Cell c=in(n);return{c,0,c.w/w,c.h/h,c.x,c.y+c.h};}
inline Face crop(const S& n,double w,double h){Cell c=in(n);double s=std::min({c.w/w,c.h/h,64.});return{c,0,s,s,c.x+c.w/2-w/2*s,c.y+c.h/2+h/2*s};} // 늘이지 않고 가운데를 쓴다
inline Face strip(const S& n,double w,double h,double off){Cell c=in(n);double s=std::min(64.,c.w/w);return{c,0,s,c.h/h,c.x+off*std::max(0.,c.w-w*s),c.y+c.h};}
// 모서리를 깎은 상자. pick(면 번호, 폭, 높이)이 그 면의 그림 자리를 준다. 면: 0 +x, 1 -x, 2 +y, 3 -y, 4 +z, 5 -z
inline void box(Mk& m,P3 c,P3 s,double b,const std::function<Face(int,double,double)>& pick){
    static const P3 N[6]={{1,0,0},{-1,0,0},{0,1,0},{0,-1,0},{0,0,1},{0,0,-1}},U[6]={{0,0,-1},{0,0,1},{1,0,0},{1,0,0},{1,0,0},{-1,0,0}},W[6]={{0,1,0},{0,1,0},{0,0,-1},{0,0,1},{0,1,0},{0,1,0}};auto size=[&](P3 d){return std::abs(d.x)*s.x+std::abs(d.y)*s.y+std::abs(d.z)*s.z;};
    for(int i=0;i<6;i++){double w=size(U[i]),h=size(W[i]),d=size(N[i]);Face f=pick(i,w,h);auto P=[&](double a,double v,double drop){return c+N[i]*(d/2-drop)+U[i]*(a-w/2)+W[i]*(v-h/2);};m.put({P(b,b,0),P(w-b,b,0),P(w-b,h-b,0),P(b,h-b,0)},{N[i]},nullptr,[&]{static thread_local UV t;t={f.at(b,b),f.at(w-b,b),f.at(w-b,h-b),f.at(b,h-b)};return &t;}(),nullptr,nullptr);if(b<=0)continue;
        // 깎은 모서리의 절반씩을 양쪽 면이 맡는다. 노멀이 가운데서 만나 둥글게 보인다
        double e=b*.5;P3 bl=unit(N[i]-U[i]-W[i]),br=unit(N[i]+U[i]-W[i]),tr=unit(N[i]+U[i]+W[i]),tl=unit(N[i]-U[i]+W[i]);auto Q=[&](double a0,double b0,double a1,double b1,double a2,double b2,double a3,double b3,P3 n0,P3 n1){UV t={f.at(a0,b0),f.at(a1,b1),f.at(a2,b2),f.at(a3,b3)};m.put({P(a0,b0,e),P(a1,b1,e),P(a2,b2,0),P(a3,b3,0)},{n0,n1,N[i],N[i]},nullptr,&t,nullptr,nullptr);};
        Q(e,e,w-e,e,w-b,b,b,b,bl,br);Q(w-e,e,w-e,h-e,w-b,h-b,w-b,b,br,tr);Q(w-e,h-e,e,h-e,b,h-b,w-b,h-b,tr,tl);Q(e,h-e,e,e,b,b,b,h-b,tl,bl);}
    if(b>0)for(int x:{0,1})for(int y:{2,3})for(int z:{4,5}){double e=b*.5;auto v=[&](double kx,double ky,double kz){return c+N[x]*(s.x/2-kx)+N[y]*(s.y/2-ky)+N[z]*(s.z/2-kz);};P3 n=unit(N[x]+N[y]+N[z]);Face f=pick(z,s.x,s.y);UV t={f.at(e,e),f.at(e,e),f.at(e,e)};m.put({v(e,e,e),v(b,e,e),v(e,e,b)},{n},nullptr,&t,nullptr,nullptr);}
}
// 회전체. uv(마디, 0이면 아래 1이면 위, 각도 비율, 반지름 방향, 점)
inline void lathe(Mk& m,P3 c,const vector<std::array<double,2>>& q,char axis,double spin,int seg,const std::function<std::array<double,2>(size_t,size_t,double,double)>& uv){
    P3 U,W,D;if(axis=='y'){U={1,0,0};W={0,0,1};D={0,1,0};}else{U={0,1,0};W={0,0,1};D={1,0,0};}size_t n=q.size();vector<std::array<double,2>> fn;for(size_t i=0;i+1<n;i++){double dr=q[i+1][0]-q[i][0],dy=q[i+1][1]-q[i][1],l=std::max(1e-9,std::hypot(dr,dy));fn.push_back({dy/l,-dr/l});}
    auto N=[&](size_t f,size_t v){auto a=fn[f];size_t g=v==f?(f?f-1:f):(f+1<fn.size()?f+1:f);if(g!=f&&a[0]*fn[g][0]+a[1]*fn[g][1]>.55){a[0]+=fn[g][0];a[1]+=fn[g][1];double l=std::hypot(a[0],a[1]);a[0]/=l;a[1]/=l;}return a;};
    for(size_t f=0;f+1<n;f++){auto n0=N(f,f),n1=N(f,f+1);for(int i=0;i<seg;i++){double ta=(double)i/seg,tb=(double)(i+1)/seg,a=rad(spin)+2*PI*ta,b=rad(spin)+2*PI*tb;P3 da=U*std::cos(a)+W*std::sin(a),db=U*std::cos(b)+W*std::sin(b);auto P=[&](P3 d,size_t v){return c+d*q[v][0]+D*q[v][1];};auto M=[&](P3 d,std::array<double,2> z){return unit(d*z[0]+D*z[1]);};
        Pts p;vector<P3> nn;UV t;auto put=[&](P3 d,size_t v,std::array<double,2> z,double at){p.push_back(P(d,v));nn.push_back(M(d,z));t.push_back(uv(f,v,at,2*PI*at));};put(da,f,n0,ta);if(q[f][0]>1e-6)put(db,f,n0,tb);put(db,f+1,n1,tb);if(q[f+1][0]>1e-6)put(da,f+1,n1,ta);m.put(p,nn,nullptr,&t,nullptr,nullptr);}}
}
inline std::array<double,2> disc(const S& n,double r,double R,double a){Cell c=in(n);return{(c.x+c.w/2+std::cos(a)*r/R*c.w/2)/1024,(c.y+c.h/2+std::sin(a)*r/R*c.h/2)/1024};}
inline void drum(Mk& m,P3 p,const S& t,double spin=0){
    static const vector<std::array<double,2>> q={{.0,.03},{.54,.03},{.58,0},{.6,.04},{.57,.08},{.57,.56},{.6,.6},{.57,.64},{.57,1.14},{.6,1.18},{.57,1.22},{.57,1.72},{.6,1.76},{.58,1.8},{.54,1.76},{0,1.74}};Cell c=in("DrumSide"+t);
    lathe(m,p,q,'y',spin,44,[&](size_t f,size_t v,double at,double a)->std::array<double,2>{if(f<2||f>=13)return disc("DrumTop"+t,q[v][0],.6,a);return{(c.x+c.w*(1-at))/1024,(c.y+c.h*(1-q[v][1]/1.8))/1024};});AT(m,p,-spin){m.cyl({.3,1.76,.1},.07,.06,parts::STEEL,10);m.cyl({-.32,1.75,-.12},.04,.05,parts::STEEL,8);}
}
inline void bottle(Mk& m,P3 p,const S& t,double spin=0,double h=2.9){
    const vector<std::array<double,2>> q={{0,.02},{.2,0},{.23,.05},{.23,h*.8},{.21,h*.87},{.14,h*.94},{.07,h*.97},{.07,h}};Cell c=in(t);lathe(m,p,q,'y',spin,28,[&](size_t,size_t v,double at,double)->std::array<double,2>{return{(c.x+c.w*(1-at))/1024,(c.y+c.h*(1-q[v][1]/h))/1024};});parts::turn(m,p+P3{0,h,0},{{0,0},{.1,0},{.11,.22},{.08,.3},{0,.32}},"Paint 5A3A2A r.3");
}
inline Face board(int id,double w,double h,double off){return strip("Plank"+std::to_string(id%6),std::max(w,h),std::min(w,h),off);}
inline Face turned(Face f,double w){Face g=f;return g;}
// 긴 부재. 면마다 긴 쪽이 결을 따라가게 놓는다. 세로로 긴 면은 그림을 돌려야 해서 따로 그린다
inline void beam(Mk& m,P3 c,P3 s,double b,const S& cell,double off){
    // 가장 긴 축이 x가 되게 틀을 돌린다
    int ax=s.x>=s.y&&s.x>=s.z?0:s.y>=s.z?1:2;M3 r=ax==0?M3{}:ax==1?rotZ(90):rotY(90);P3 t=ax==0?s:ax==1?P3{s.y,s.x,s.z}:P3{s.z,s.y,s.x};m.push(c,r);box(m,{0,0,0},t,b,[&](int i,double w,double h){return i<2?strip(cell,w,h,off):strip(cell,w,h,off);});m.pop();
}
inline void pallet(Mk& m,P3 p,double yaw,double w=2.4,double d=2.0,int id=0){int k=id;auto next=[&]{k++;return std::pair<S,double>{"Plank"+std::to_string(k%6),tex::hash(k,3,9)};};AT(m,p,yaw){for(int i:{-1,0,1}){auto [n,o]=next();beam(m,{i*(w/2-.1),.12,0},{.2,.2,d},.012,n,o);}for(int i=0;i<6;i++){double z=-d/2+.13+i*(d-.26)/5;auto [n,o]=next();beam(m,{0,.25,z},{w,.05,.24},.008,n,o);if(i%2==0){auto [a,e]=next();beam(m,{0,.03,z},{w,.05,.2},0,a,e);}}}}
inline void crate(Mk& m,P3 p,double yaw,P3 s,char look,int id=0){
    S L(1,look);int k=id*5;auto rib=[&](P3 c,P3 z){k++;beam(m,c,z,.015,look=='C'?"Strip3":"Strip"+std::to_string(k%3),tex::hash(k,5,4));};AT(m,p,yaw){
        box(m,{0,s.y/2+.08,0},{s.x-.08,s.y-.16,s.z-.08},.02,[&](int i,double w,double h){return i<2?crop("AmmoSide"+L,w,h):i<4?fill("AmmoTop"+L,w,h):crop("AmmoFront"+(i==5&&look!='C'?S(1,look=='A'?'B':'A'):L),w,h);});
        for(int y:{0,1})for(int e:{1,-1}){rib({0,.12+y*(s.y-.2),e*(s.z/2-.03)},{s.x,.16,.1});rib({e*(s.x/2-.03),.12+y*(s.y-.2),0},{.1,.16,s.z-.1});}int n=std::max(1,(int)(s.x/1.4));for(int i=0;i<=n;i++)for(int e:{1,-1})rib({-s.x/2+.1+(s.x-.2)*i/n,s.y/2,e*(s.z/2-.01)},{.16,s.y-.1,.1});
        for(int e:{1,-1}){m.hose({{e*(s.x/2+.02),s.y*.6,-.3},{e*(s.x/2+.14),s.y*.55,-.3},{e*(s.x/2+.14),s.y*.55,.3},{e*(s.x/2+.02),s.y*.6,.3}},.03,parts::STEEL,.05);m.box({e*s.x*.28,s.y-.12,s.z/2+.05},{.2,.24,.06},parts::STEEL,{.bevel=.01});}}
}
inline void chest(Mk& m,P3 p,double yaw,P3 s,char look){S L(1,look);AT(m,p,yaw){box(m,{0,s.y/2,0},{s.x,s.y,s.z},.02,[&](int i,double w,double h){return i<2?fill("WoodSide"+L,w,h):i<4?fill("WoodTop"+L,w,h):fill("WoodFront"+L,w,h);});}}
inline void tyre(Mk& m,P3 p,double r,double w,char axis,const S& t,double spin=0){
    P3 o=p-(axis=='x'?P3{w/2,0,0}:P3{0,w/2,0});const vector<std::array<double,2>> q={{r*.62,.02},{r*.8,0},{r*.95,w*.06},{r,w*.18},{r,w*.82},{r*.95,w*.94},{r*.8,w},{r*.62,w-.02}},h={{0,w*.35},{r*.3,w*.32},{r*.5,w*.2},{r*.62,w*.08},{r*.64,w*.5},{r*.62,w*.92},{r*.5,w*.8},{r*.3,w*.68},{0,w*.65}};Cell c=in("Tread"+t);
    lathe(m,o,q,axis,spin,48,[&](size_t f,size_t v,double at,double a)->std::array<double,2>{if(f<2||f>4)return disc("TyreSide"+t,q[v][0],r,a);double y=(q[v][1]-w*.06)/(w*.88);return{(c.x+c.w*at)/1024,(c.y+c.h*(1-y))/1024};});lathe(m,o,h,axis,spin,32,[&](size_t,size_t v,double,double a){return disc("TyreSide"+t,std::min(q[0][0],h[v][0]),r,a);});
    P3 d=axis=='x'?P3{1,0,0}:P3{0,1,0};for(int i=0;i<22;i++){double a=2*PI*i/22;P3 e=axis=='x'?P3{0,std::cos(a),std::sin(a)}:P3{std::cos(a),0,std::sin(a)};for(int f:{1,-1}){m.push(p+e*r+d*(f*w*.24),m.along(d,e));box(m,{0,0,0},{r*.17,.07,w*.42},0,[&](int,double ww,double hh){return crop("Tread"+t,ww,hh);});m.pop();}}for(int i=0;i<6;i++){double a=2*PI*i/6;P3 e=axis=='x'?P3{0,std::cos(a),std::sin(a)}:P3{std::cos(a),0,std::sin(a)};for(int f:{1,-1})m.bolt(p+e*r*.4+d*(f*w*.24),d*f,.05);}
}
inline void toolbox(Mk& m,P3 p,double yaw){AT(m,p,yaw){for(int x:{-1,1})for(int z:{-1,1}){m.cyl({x*.8,.14,z*.4},.14,.08,parts::BLACK,14,{.axis='x'});m.box({x*.8,.25,z*.4},{.12,.12,.16},parts::STEEL,{.bevel=-1});}auto side=[&](int i,double w,double h){return i==4?fill("ToolFront",w,h):fill("ToolSide",w,h);};box(m,{0,1.2,0},{2,1.8,1.1},.03,side);m.box({0,2.13,0},{2.04,.05,1.14},parts::BLACK,{.bevel=.01});double y=.42;
    for(double h:{.42,.34,.28,.28,.28}){double y0=y;box(m,{0,y+h/2,.555},{1.86,h-.04,.04},.012,[&](int i,double w,double hh){Face f=fill("ToolFront",2,1.8);f.ou+=.07*f.ax;f.ov-=(y0+.02-.3)*f.ay;if(i!=4){f=fill("ToolSide",w,hh);}return f;});m.hose({{-.7,y+h*.66,.58},{-.7,y+h*.66,.64},{.7,y+h*.66,.64},{.7,y+h*.66,.58}},.018,parts::STEEL,.03);y+=h;}m.hose({{1.0,1.8,-.4},{1.16,1.8,-.4},{1.16,1.8,.4},{1.0,1.8,.4}},.035,parts::STEEL,.08);}}
// 접어 쌓은 천. parts::pillow와 같은 모양에 그림을 위에서 씌운다
inline void fold(Mk& m,P3 c,P3 s,const S& t,uint32_t seed,double sq=.35,double lump=.05){
    const int nu=28,nv=12;auto pw=[](double a,double e){return(a<0?-1:1)*std::pow(std::abs(a),e);};auto P=[&](int i,int j){double a=2*PI*(i%nu)/nu,b=PI*(j/(double)nv-.5);double cb=pw(std::cos(b),sq),sb=pw(std::sin(b),sq*1.3);P3 q{cb*pw(std::cos(a),sq),sb,cb*pw(std::sin(a),sq)};double f=1+lump*2*(tex::value((i%nu)*.37+3,j*.53+1,1<<16,1<<16,seed)-.5)+lump*(tex::value((i%nu)*1.1,j*1.3,1<<16,1<<16,seed+7)-.5);return P3{c.x+q.x*s.x/2*f,c.y+q.y*s.y/2*f,c.z+q.z*s.z/2*f};};
    auto N=[&](int i,int j){P3 a=P(i+1,j)-P(i+nu-1,j),b=P(i,std::min(nv,j+1))-P(i,std::max(0,j-1));if(j==0)return P3{0,-1,0};if(j==nv)return P3{0,1,0};P3 n=cross(b,a);if(dot(n,P(i,j)-c)<0)n=-n;return unit(n);};Cell k=in(t);double R=std::max(s.x,s.z)/2+s.y,sc=std::min({64.,k.w/2/R,k.h/2/R});
    auto T=[&](int i,int j)->std::array<double,2>{P3 p=P(i,j)-c;double top=s.y/2-p.y,l=std::max(1e-6,std::hypot(p.x,p.z)),e=(l+top*.9)/l;return{(k.x+k.w/2+p.x*e*sc)/1024,(k.y+k.h/2+p.z*e*sc)/1024};};
    for(int j=0;j<nv;j++)for(int i=0;i<nu;i++){Pts p;vector<P3> n;UV u;auto add=[&](int a,int b){p.push_back(P(a,b));n.push_back(N(a,b));u.push_back(T(a,b));};if(j==0){add(i,0);add(i+1,1);add(i,1);}else if(j==nv-1){add(i,j);add(i+1,j);add(i,nv);}else{add(i,j);add(i+1,j);add(i+1,j+1);add(i,j+1);}m.put(p,n,nullptr,&u,nullptr,nullptr);}
}

// ------------------------------------------------------------ 시범 묶음
struct Prop{Scene& s;Mk m;Prop(Scene& s,const S& n):s(s),m(n,book(),"PRP"){}~Prop(){if(m.empty())return;for(auto& v:m.v)if(v.ex[1]==1)v.ex[1]=9;Mesh& t=s.mesh(m.name);t.vertices=m.v;t.indices=m.f;t.surf=true;if(m.pictures)t.texture="PRP";}}; // 방식 9: 이미 낡게 그린 그림
inline void set(Scene& s,const S& name,int k){ // HGR_Crates와 같은 자리, 같은 크기. k마다 돌려 놓기만 다르다
    Prop q(s,name);Mk& m=q.m;const char a=k%2?'B':'A',b=k%2?'A':'B';pallet(m,{0,0,0},0,5.4,4.6,k*3);crate(m,{-1.2,.28,-.9},0,{2.7,1.9,2.2},a,k*4);crate(m,{1.45,.28,-.9},0,{2.3,1.9,2.2},b,k*4+1);crate(m,{-1.0,.28,1.3},2,{3.0,1.5,1.9},'C',k*4+2);crate(m,{-.4,2.2,-.9},-7,{3.0,1.7,2.1},b,k*4+3);chest(m,{1.6,.30,1.3},k==1?180:0,{1.7,1.32,1.6},"ABC"[k%3]);
    for(double x:{-1.6,.6}){Pts p={{x,.3,-2.05},{x,2.2,-2.08},{x+.05,4.0,-1.98},{x+.05,4.0,.2},{x,2.2,.3}};m.hose(p,.03,"Canvas C08A2A",.05);}drum(m,{4.2,0,-1.2},"Blue",k*77);drum(m,{4.3,0,.3},"Blue",k*77+150);drum(m,{5.5,0,-.6},"Rust",k*101+40);bottle(m,{4.4,0,1.7},"BottleGrey",k*60);
}
template<class D,class C,class W>inline void row(Mk& m,D drum,C crate,W wood){for(int i=0;i<4;i++){drum(P3{-7.6+i*1.5,0,0},i);crate(P3{-.2+i*3.1,0,0},i);}for(int i=0;i<3;i++)wood(P3{-7+i*2.1,0,2.6},i);}
inline void generate(const fs::path& dir,bool pictures){
    if(pictures){auto save=[&](const S& n,const Sheet& s,bool all){tex::write(dir,n,{tex::png(SIZE,SIZE,3,s.color),tex::png(SIZE,SIZE,3,s.normal),tex::png(SIZE,SIZE,1,s.rough),tex::png(SIZE,SIZE,1,s.metal)});};save("PRP",draw(true,true),true);save("PRP_Under",draw(false,false),true);
        vector<unsigned char> t((size_t)SIZE*SIZE,0);for(auto& i:items())for(int y=0;y<i.h;y++)for(int x=0;x<i.w;x++)t[(size_t)(i.y+y)*SIZE+i.x+x]=(unsigned char)std::lround(255*letters(i,(x+.5-PAD)/(i.w-2*PAD)*i.W,(y+.5-PAD)/(i.h-2*PAD)*i.H));write_file(dir/"PRP_Text.png",tex::png(SIZE,SIZE,1,t));}
    S csv="name,x,y,w,h,metres_w,metres_h,base,kind\n";for(auto& i:items()){char b[200];std::snprintf(b,200,"%s,%d,%d,%d,%d,%.3f,%.3f,%06X,%d\n",i.name.c_str(),i.x,i.y,i.w,i.h,i.W,i.H,i.base,(int)i.kind);csv+=b;}write_file(dir/"PRP_Cells.csv",Bytes(csv.begin(),csv.end()));
    Scene s;for(int k=0;k<3;k++)set(s,"PRP_Set"+std::to_string(k),k);
    {Prop q(s,"PRP_Row");row(q.m,[&](P3 p,int i){drum(q.m,p,"Blue",i*97);},[&](P3 p,int i){crate(q.m,p,i%2*180,{2.7,1.9,2.2},'A',i);},[&](P3 p,int i){chest(q.m,p,0,{1.7,1.32,1.6},"ABC"[i]);});tyre(q.m,{.6,.35,3},1.35,.7,'y',"A");tyre(q.m,{.7,1.07,3},1.35,.7,'y',"B",40);toolbox(q.m,{3.4,0,2.6},0);fold(q.m,{6.2,.35,2.8},{2.4,.7,1.8},"ClothCanvas",5);fold(q.m,{6.2,.95,2.8},{2.1,.55,1.6},"ClothTarp",8);fold(q.m,{8.8,.55,2.9},{1.5,1.1,1.1},"ClothSack",11,.6,.09);bottle(q.m,{10.2,0,2.6},"BottleRed",0);drum(q.m,{-9.4,0,0},"Red",30);drum(q.m,{-9.4,0,1.6},"Green",80);drum(q.m,{-9.4,0,3.2},"Rust",10);}
    {Prop q(s,"OLD_Row");Mk& m=q.m;row(m,[&](P3 p,int){parts::drum(m,p,"Paint 3E5A6E r.5");},[&](P3 p,int i){parts::crate(m,p,i%2*180,{2.7,1.9,2.2});},[&](P3 p,int){m.box(p+P3{0,.65,0},{1.7,1.3,1.6},"Wood A08258 x.4",{.bevel=.02});m.box(p+P3{0,1.32,0},{1.74,.05,1.64},"Wood 8A6C4B x.4",{.bevel=-1});});parts::tyre(m,{.6,.35,3},1.35,.7,'y');parts::tyre(m,{.7,1.07,3},1.35,.7,'y',"Paint 545D43 r.4");parts::toolbox(m,{3.4,0,2.6},0);parts::pillow(m,{6.2,.35,2.8},{2.4,.7,1.8},"Canvas 6C6C54",5,.35);parts::pillow(m,{6.2,.95,2.8},{2.1,.55,1.6},"Canvas 4E5C66",8,.35);parts::pillow(m,{8.8,.55,2.9},{1.5,1.1,1.1},"Canvas 8C7A5A",11,.6,.09);parts::bottle(m,{10.2,0,2.6},"Paint 7A2F28 r.3");parts::drum(m,{-9.4,0,0},parts::RED);parts::drum(m,{-9.4,0,1.6},parts::GREEN);parts::drum(m,{-9.4,0,3.2},"Paint 8E4A26 r.6");}
    s.save(dir/"Props.glb");
}
} // namespace props
