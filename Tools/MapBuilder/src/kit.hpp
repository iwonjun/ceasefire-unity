#pragma once
// 전장 맵 네 곳이 같이 쓰는 형상 도구. 단위는 스터드, +Y가 위, 앞이 -Z. 면은 바깥에서 볼 때 반시계 방향이다.
// City_v1, Factory_v1의 kit.py를 옮긴 것이라 같은 입력이면 같은 정점이 나온다.
#pragma clang diagnostic ignored "-Wc++20-extensions"
#include "skins.hpp"
#include <functional>
#include <initializer_list>

namespace kit {
using std::string; using std::vector;
constexpr double PI=3.14159265358979323846;
inline double rad(double d){return d*PI/180;}

struct P3{
    double x=0,y=0,z=0;
    P3 operator+(const P3& p)const{return{x+p.x,y+p.y,z+p.z};}
    P3 operator-(const P3& p)const{return{x-p.x,y-p.y,z-p.z};}
    P3 operator-()const{return{-x,-y,-z};}
    P3 operator*(double k)const{return{x*k,y*k,z*k};}
    double at(int i)const{return i==0?x:i==1?y:z;}
    double& at(int i){return i==0?x:i==1?y:z;}
    operator V()const{return V(x,y,z);}
};
inline double dot(const P3& a,const P3& b){return a.x*b.x+a.y*b.y+a.z*b.z;}
inline P3 cross(const P3& a,const P3& b){return{a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x};}
inline double len(const P3& a){return std::sqrt(dot(a,a));}
inline P3 unit(const P3& a){double l=len(a);return l<1e-12?P3{0,1,0}:a*(1/l);}
inline P3 mix(const P3& a,const P3& b,double t){return a+(b-a)*t;}

struct M3{
    P3 a{1,0,0},b{0,1,0},c{0,0,1}; // 열벡터
    P3 operator*(const P3& p)const{return a*p.x+b*p.y+c*p.z;}
    M3 operator*(const M3& m)const{return{*this*m.a,*this*m.b,*this*m.c};}
};
inline M3 rotY(double d){double k=std::cos(rad(d)),s=std::sin(rad(d));return{{k,0,-s},{0,1,0},{s,0,k}};}
inline M3 rotX(double d){double k=std::cos(rad(d)),s=std::sin(rad(d));return{{1,0,0},{0,k,s},{0,-s,k}};}
inline M3 rotZ(double d){double k=std::cos(rad(d)),s=std::sin(rad(d));return{{k,s,0},{-s,k,0},{0,0,1}};}

// Python random.Random과 같은 수열. 옮긴 맵을 원본과 정점까지 비교하려고 쓴다
struct Rng{
    uint32_t mt[624]; int ix=625;
    void init(uint32_t s){mt[0]=s;for(ix=1;ix<624;ix++)mt[ix]=1812433253u*(mt[ix-1]^(mt[ix-1]>>30))+ix;}
    explicit Rng(uint32_t seed){
        init(19650218u);int i=1,j=0;
        for(int k=624;k;k--){mt[i]=(mt[i]^((mt[i-1]^(mt[i-1]>>30))*1664525u))+seed+j;i++;j=0;if(i>=624){mt[0]=mt[623];i=1;}}
        for(int k=623;k;k--){mt[i]=(mt[i]^((mt[i-1]^(mt[i-1]>>30))*1566083941u))-i;i++;if(i>=624){mt[0]=mt[623];i=1;}}
        mt[0]=0x80000000u;ix=624;
    }
    uint32_t next(){
        if(ix>=624){for(int k=0;k<624;k++){uint32_t y=(mt[k]&0x80000000u)|(mt[(k+1)%624]&0x7fffffffu);mt[k]=mt[(k+397)%624]^(y>>1)^((y&1)?0x9908b0dfu:0);}ix=0;}
        uint32_t y=mt[ix++];y^=y>>11;y^=(y<<7)&0x9d2c5680u;y^=(y<<15)&0xefc60000u;return y^(y>>18);
    }
    double random(){uint32_t a=next()>>5,b=next()>>6;return(a*67108864.0+b)*(1.0/9007199254740992.0);}
    double uniform(double a,double b){return a+(b-a)*random();}
    int below(int n){int k=0;while((n>>k)>0)k++;uint32_t r;do r=next()>>(32-k);while((int)r>=n);return(int)r;}
    template<class T>const T& choice(const vector<T>& v){return v[below((int)v.size())];}
    int weighted(std::initializer_list<double> w){double t=0;for(double x:w)t+=x;double r=random()*t,c=0;int i=0,n=(int)w.size();for(double x:w){c+=x;if(r<c||i==n-1)return i;i++;}return n-1;}
};

// 텍스처 칸. 1024 화소 장에서의 자리와 그 칸이 뜻하는 실제 크기(스터드)
struct Cell{double x=0,y=0,w=0,h=0,sw=0,sh=0;};
inline Cell cell(double x,double y,double w,double h,double sw=0,double sh=0){return{x,y,w,h,sw?sw:w/16,sh?sh:h/16};}
using Cells=std::map<string,Cell>;
struct Book{ // 맵 하나의 텍스처 묶음
    string prefix;                   // CTY, FAC 등. 재질 이름은 <prefix>_<장 이름>
    std::map<string,Cells> sheets;
    Cells pal;                       // 단색 조각
    std::set<string> tiled;
    Skins skin;                      // 실사 재질로 바꿀 이름. 여기 없는 칸(간판, 창문)만 그림으로 남는다
    void palette(const string& names){std::istringstream is(names);string k;for(int i=0;is>>k;i++)pal[k]=cell(i%32*32+10,960+i/32*32+10,12,12);}
};

struct Bx{double bevel=0; /* 0: 크기에 맞춰 정한다, 음수: 깎지 않는다 */ const char* skip="";string top={},side={};std::map<string,string> faces={};};
struct Cy{char axis='y';double r2=-1;const char* caps="+-";bool smooth=true;double a0=0,arc=360;};
struct Axes{P3 o,u,v;};
using Pts=vector<P3>;
inline bool has(const char* list,const string& k){string s=string(",")+list+",";return s.find(","+k+",")!=string::npos;}

// 메시 하나. 텍스처 장 하나만 쓴다. 이름에 _Neon이 있으면 빛나는 재질이 된다
struct Mk{
    string name; const Book* book=nullptr; string sheet; const Cells* cells=nullptr;
    vector<Vertex> v; vector<unsigned> f; vector<std::pair<M3,P3>> st{{M3{},P3{}}};
    double rep=0; // 0보다 크면 장 전체를 rep 스터드마다 되풀이한다(바위, 흙)
    static constexpr double N=1024;
    Mk(string n,const Book& b,string s):name(std::move(n)),book(&b),sheet(std::move(s)),cells(&b.sheets.at(sheet)){}
    // 되풀이 텍스처용. material은 재질 이름 그대로
    Mk(string n,string material,double size):name(std::move(n)),sheet(std::move(material)),rep(size){}
    string texture()const{return book?book->prefix.empty()?sheet:book->prefix+"_"+sheet:sheet;}
    bool empty()const{return f.empty();}

    void push(P3 pos,double yaw=0){auto [R,T]=st.back();st.push_back({R*rotY(yaw),T+R*pos});}
    void push(P3 pos,const M3& m){auto [R,T]=st.back();st.push_back({R*m,T+R*pos});}
    void pushFrame(double cx,double cz,double yaw,double d){P3 o=rotY(yaw)*P3{0,0,d};push({cx+o.x,0,cz+o.z},yaw);}
    void pop(){st.pop_back();}
    P3 world(P3 p)const{auto& [R,T]=st.back();return R*p+T;}

    std::pair<Cell,bool> tex(const string& t)const{
        auto i=cells->find(t); if(i!=cells->end())return{i->second,book->tiled.count(t)>0};
        auto j=book->pal.find(t); require(j!=book->pal.end()&&sheet!="GND","Unknown texture "+t+" on "+sheet+" in "+name); return{j->second,false};
    }
    // ---- 재질. 면마다 재질 층, 바탕색, 실제 크기 좌표를 정점에 적는다
    double wear=.12,ao=1,rust=-1; int lod=0; // wear: 바탕 닳음, rust: 0 이상이면 표의 녹 값을 대신한다, lod 1이면 모서리를 깎지 않는다(먼 것)
    bool pictures=false; // 그림 장을 쓰는 면이 하나라도 있는가
    const Skin* skinOf(const string& t)const{if(t.find(' ')!=string::npos)return &inlineSkin(t);if(rep>0){auto& m=sheetSkins();auto i=m.find(sheet);require(i!=m.end(),"No surface for "+sheet);return &i->second;}auto i=book->skin.find(t);return i==book->skin.end()?nullptr:&i->second;}
    // 그림 좌표가 어느 칸인지 되짚는다. 칸 이름 없이 add를 부르는 코드가 있어서 필요하다
    const Skin* skinAt(double u,double v)const{if(rep>0)return skinOf(sheet);double x=u*N,y=v*N;auto in=[&](const Cell& c){return x>=c.x&&x<=c.x+c.w&&y>=c.y&&y<=c.y+c.h;};for(auto& [n,c]:*cells)if(in(c))return skinOf(n);for(auto& [n,c]:book->pal)if(x>=c.x-10&&x<=c.x+22&&y>=c.y-10&&y<=c.y+22)return skinOf(n);return nullptr;}
    static uint32_t rgba(uint32_t c,double w){return(c>>16&255)|(c>>8&255)<<8|(c&255)<<16|(uint32_t)std::lround(tex::clamp01(w)*255)<<24;}
    // 면의 방향에 맞춘 실제 크기 좌표(미터). 세로 면은 위아래가 t다
    static std::array<double,2> flat(const P3& p,const P3& n){P3 U,W;if(std::abs(n.y)>.999){U={1,0,0};W={0,0,-1};}else{U=unit(cross({0,1,0},n));W=cross(n,U);}return{dot(p,U)*.5,-dot(p,W)*.5};}
    void put(const Pts& p,const vector<P3>& n,const Skin* k,const vector<std::array<double,2>>* pic,const vector<std::array<double,2>>* st,const vector<double>* w){
        P3 g;for(size_t i=1;i+1<p.size();i++)g=g+cross(p[i]-p[0],p[i+1]-p[0]);P3 m;for(auto& a:n)m=m+a;bool back=dot(g,m)<0;P3 fn=unit(back?-g:g);auto& [R,T]=st_();unsigned b=(unsigned)v.size();size_t q=p.size();static const Skin plain{surf::Paint,0xffffff,1,.2,false};const Skin& s=k?*k:plain;double size=surf::info(s.layer).size*s.scale;if(!k)pictures=true;
        for(size_t z=0;z<q;z++){size_t i=back?q-1-z:z;Vertex o;o.p=V(R*p[i]+T);o.n=V(R*(n.size()==1?n[0]:n[i]));if(pic){o.u=(float)(*pic)[i][0];o.v=(float)(*pic)[i][1];}else o.u=o.v=0;auto c=st?(*st)[i]:flat(p[i],fn);o.s=(float)(c[0]/size);o.t=(float)(c[1]/size);o.col=rgba(s.tint,w?std::max(wear,(*w)[i]):wear);o.ex[0]=(float)s.layer;o.ex[1]=k?(s.world?2.f:0.f):1.f;o.ex[2]=(float)ao;o.ex[3]=(float)(rust>=0?rust:s.rust);v.push_back(o);}
        for(unsigned i=1;i+1<q;i++){f.push_back(b);f.push_back(b+i);f.push_back(b+i+1);}
    }
    std::pair<M3,P3>& st_(){return st.back();}
    void add(Pts p,vector<std::array<double,2>> uv,vector<P3> n){
        double a=0,b=0;for(auto& q:uv){a+=q[0];b+=q[1];}const Skin* k=skinAt(a/uv.size(),b/uv.size());if(rep>0){for(auto& q:uv){q[0]*=rep*.5;q[1]*=rep*.5;}put(p,n,k,nullptr,&uv,nullptr);}else if(k&&n.size()>1){Skin w=*k;w.world=true;put(p,n,&w,nullptr,nullptr,nullptr);} /* 둥근 면은 세 방향 투영이라야 이음이 없다 */ else put(p,n,k,&uv,nullptr,nullptr);
    }
    // 볼록한 면 하나. 변마다 이웃 면의 노멀을 주면 그쪽으로 둥글려 보이고 닳는다
    void face(const Pts& P,P3 n,const Skin* k,const vector<P3>& side,double w){
        size_t q=P.size();double small=1e9;for(size_t i=0;i<q;i++){P3 e=unit(P[(i+1)%q]-P[i]),in=cross(n,e);double d=0;for(auto& x:P)d=std::max(d,std::abs(dot(x-P[i],in)));small=std::min(small,d);}
        w=std::min(w,small*.28);if(lod||w<.012){vector<double> c(q,.4);put(P,{n},k,nullptr,nullptr,&c);return;}
        Pts I;for(size_t i=0;i<q;i++){P3 a=unit(P[(i+1)%q]-P[i]),b=unit(P[i]-P[(i+q-1)%q]);double wa=len(side[i])>.1?w:0,wb=len(side[(i+q-1)%q])>.1?w:0;P3 na=cross(n,a),nb=cross(n,b);if(dot(na,(P[(i+2)%q]-P[i]))<0){na=-na;nb=-nb;}double d=dot(na,nb),det=1-d*d;if(det<1e-6){I.push_back(P[i]+na*wa);continue;}double x=(wa-wb*d)/det,y=(wb-wa*d)/det;I.push_back(P[i]+na*x+nb*y);}
        put(I,{n},k,nullptr,nullptr,nullptr);vector<P3> c;for(size_t i=0;i<q;i++)c.push_back(unit(n+side[i]+side[(i+q-1)%q]));
        for(size_t i=0;i<q;i++){if(len(side[i])<.1&&len(side[(i+1)%q])<.1&&len(side[(i+q-1)%q])<.1)continue;size_t j=(i+1)%q;vector<double> e={len(side[i])>.1||len(side[(i+q-1)%q])>.1?1.:0.,len(side[i])>.1||len(side[j])>.1?1.:0.,0,0};if(len(side[i])<.1){if(len(I[i]-P[i])<1e-6&&len(I[j]-P[j])<1e-6)continue;}put({P[i],P[j],I[j],I[i]},{c[i],c[j],n,n},k,nullptr,nullptr,&e);}
    }
    struct Q{double x,y;};
    static vector<Q> clip(const vector<Q>& s,int ax,double val,int keep){
        vector<Q> out;auto g=[&](const Q& q){return((ax?q.y:q.x)-val)*keep;};
        for(size_t i=0;i<s.size();i++){Q a=s[i],b=s[(i+1)%s.size()];double da=g(a),db=g(b);if(da>=-1e-9)out.push_back(a);if((da>1e-9&&db<-1e-9)||(da<-1e-9&&db>1e-9)){double t=da/(da-db);out.push_back({a.x+(b.x-a.x)*t,a.y+(b.y-a.y)*t});}}
        return out;
    }
    // 평면 다각형. 타일 재질은 축을 따라 격자로 잘라 칸 안에 가둔다
    void poly(Pts P,const string& t,P3 n={},const Axes* axes=nullptr,double ox=0,double oy=0,bool flip=false){
        if(len(n)<1e-9)n=unit(cross(P[1]-P[0],P[2]-P[0]));
        Axes A; if(axes)A=*axes; else{P3 U=unit(P[1]-P[0]);A={P[0],U,cross(n,U)};}
        P3 o=A.o+n*dot(P[0]-A.o,n); vector<Q> q; for(auto& p:P)q.push_back({dot(p-o,A.u),dot(p-o,A.v)});
        if(rep>0){vector<std::array<double,2>> uv;for(auto& a:q)uv.push_back({(a.x+ox)*.5,-(a.y+oy)*.5});put(P,{n},skinOf(sheet),nullptr,&uv,nullptr);return;}
        if(auto k=skinOf(t)){put(P,{n},k,nullptr,nullptr,nullptr);return;}
        auto [c,tiled]=tex(t);
        if(!tiled){
            double a0=1e18,b0=1e18,a1=-1e18,b1=-1e18;for(auto& a:q){a0=std::min(a0,a.x);a1=std::max(a1,a.x);b0=std::min(b0,a.y);b1=std::max(b1,a.y);}
            double w=a1-a0,h=b1-b0;if(w==0)w=1;if(h==0)h=1;vector<std::array<double,2>> uv;
            for(auto& a:q){double k=(a.x-a0)/w;if(flip)k=1-k;uv.push_back({(c.x+.6+(c.w-1.2)*k)/N,(c.y+.6+(c.h-1.2)*(1-(a.y-b0)/h))/N});}
            add(P,uv,{n});return;
        }
        double lx=1e18,hx=-1e18;for(auto& a:q){a.x+=ox;a.y+=oy;lx=std::min(lx,a.x);hx=std::max(hx,a.x);}
        for(int i=(int)std::floor(lx/c.sw+1e-6);i<(int)std::ceil(hx/c.sw-1e-6);i++){
            auto col=clip(clip(q,0,i*c.sw,1),0,(i+1)*c.sw,-1);if(col.size()<3)continue;
            double ly=1e18,hy=-1e18;for(auto& a:col){ly=std::min(ly,a.y);hy=std::max(hy,a.y);}
            for(int j=(int)std::floor(ly/c.sh+1e-6);j<(int)std::ceil(hy/c.sh-1e-6);j++){
                auto z=clip(clip(col,1,j*c.sh,1),1,(j+1)*c.sh,-1);if(z.size()<3)continue;
                Pts pp;vector<std::array<double,2>> uv;double area=0;
                for(size_t k=0;k<z.size();k++){auto& a=z[k];auto& b=z[(k+1)%z.size()];area+=a.x*b.y-b.x*a.y;pp.push_back(o+A.u*(a.x-ox)+A.v*(a.y-oy));uv.push_back({(c.x+.5+(c.w-1)*(a.x/c.sw-i))/N,(c.y+.5+(c.h-1)*(1-(a.y/c.sh-j)))/N});}
                if(std::abs(area)>1e-6)add(pp,uv,{n});
            }
        }
    }
    // xy 평면(바깥 +z)의 직사각형. 왼쪽 아래가 (x, y)
    void rect(double x,double y,double w,double h,const string& t,double z=0,double ox=NAN,double oy=NAN){
        Axes A{{x,y,z},{1,0,0},{0,1,0}};poly({{x,y,z},{x+w,y,z},{x+w,y+h,z},{x,y+h,z}},t,{0,0,1},&A,std::isnan(ox)?x+512:ox,std::isnan(oy)?y:oy);
    }
    void floor(double x0,double z0,double x1,double z1,double y,const string& t,double ox=NAN,double oy=NAN){
        Axes A{{x0,y,z1},{1,0,0},{0,0,-1}};poly({{x0,y,z1},{x1,y,z1},{x1,y,z0},{x0,y,z0}},t,{0,1,0},&A,std::isnan(ox)?x0+1024:ox,std::isnan(oy)?1024-z1:oy);
    }
    // 상자. bevel이 있으면 모서리를 깎고 큰 면의 노멀을 유지한다. skip="-y,+z"처럼 안 보이는 면을 뺀다
    void box(P3 c,P3 size,const string& t,Bx o={}){
        P3 h=size*.5;double thin=std::min(size.x,std::min(size.y,size.z)),b=o.bevel>0?o.bevel:o.bevel<0||lod||thin<.10?0:std::min(.075,std::max(.014,thin*.09));if(b>thin*.45)b=thin*.45;static const char* F[6]={"+x","-x","+y","-y","+z","-z"};bool out[6];for(int k=0;k<6;k++)out[k]=!has(o.skip,F[k]);
        auto on=[&](int a,int sg){return out[a*2+(sg<0)];};
        for(int k=0;k<6;k++){
            if(!out[k])continue;int a=k/2,sg=k%2?-1:1;int u=a==0?2:0,w=a==1?2:1;
            int su=a==0?-sg:a==1?1:sg,sv=a==1&&sg>0?-1:1;P3 U,W,Nn;U.at(u)=su;W.at(w)=sv;Nn.at(a)=sg;
            auto e=[&](int axis,int sign){return h.at(axis)-(b&&on(axis,sign)?b:0);};
            double u0=-e(u,-su),u1=e(u,su),v0=-e(w,-sv),v1=e(w,sv);Pts P;for(auto pq:{Q{u0,v0},Q{u1,v0},Q{u1,v1},Q{u0,v1}})P.push_back(c+Nn*h.at(a)+U*pq.x+W*pq.y);
            auto fi=o.faces.find(F[k]);string tt=fi!=o.faces.end()?fi->second:k==2&&!o.top.empty()?o.top:t;if(auto sk=skinOf(tt)){auto nb=[&](int axis,double sgn){P3 x;if(b&&on(axis,sgn>0?1:-1))x.at(axis)=sgn>0?1:-1;return x;};vector<P3> sd={nb(w,-sv),nb(u,su),nb(w,sv),nb(u,-su)};if(b)faceFlat(P,Nn,sk,sd);else put(P,{Nn},sk,nullptr,nullptr,nullptr);continue;}Axes A{P[0],U,W};poly(P,tt,Nn,&A,dot(P[0],U)+1024,dot(P[0],W)+(a!=1?0:1024));
        }
        if(!b)return;
        string nm=o.side.empty()?t:o.side;const Skin* ek=skinOf(nm);if(!ek){static const Skin trim{surf::Paint,0x5C6266,1,.35,false};ek=&trim;}
        auto add=[&](const Pts& q,const vector<P3>& ns){vector<double> c(q.size(),1.);put(q,ns,ek,nullptr,nullptr,&c);};
        auto E=[](int i){P3 p;p.at(i)=1;return p;};
        for(int i=0;i<3;i++){int a1=i,a2=(i+1)%3,a3=(i+2)%3;for(int s1:{1,-1})for(int s2:{1,-1}){
            if(!(on(a1,s1)&&on(a2,s2)))continue;
            P3 n1=E(a1)*s1,n2=E(a2)*s2;double lo=-(h.at(a3)-(on(a3,-1)?b:0)),hi=h.at(a3)-(on(a3,1)?b:0);P3 p1=n1*h.at(a1)+n2*(h.at(a2)-b),p2=n2*h.at(a2)+n1*(h.at(a1)-b);
            Pts q={c+p1+E(a3)*lo,c+p1+E(a3)*hi,c+p2+E(a3)*hi,c+p2+E(a3)*lo};vector<P3> ns={n1,n1,n2,n2};
            if(dot(cross(q[1]-q[0],q[2]-q[0]),n1+n2)<0){std::reverse(q.begin(),q.end());std::reverse(ns.begin(),ns.end());}
            add(q,ns);}}
        for(int sx:{1,-1})for(int sy:{1,-1})for(int sz:{1,-1}){
            if(!(on(0,sx)&&on(1,sy)&&on(2,sz)))continue;
            P3 S{(double)sx,(double)sy,(double)sz};Pts q;vector<P3> ns;for(int a=0;a<3;a++){P3 d;for(int k=0;k<3;k++)d.at(k)=S.at(k)*(h.at(k)-(k==a?0:b));q.push_back(c+d);ns.push_back(E(a)*S.at(a));}
            if(dot(cross(q[1]-q[0],q[2]-q[0]),S)<0){std::reverse(q.begin(),q.end());std::reverse(ns.begin(),ns.end());}
            add(q,ns);
        }
    }
    // 깎인 모서리를 가진 상자의 면. 노멀은 그대로 두고 테두리만 닳게 한다
    void faceFlat(const Pts& P,P3 n,const Skin* k,const vector<P3>& side){
        double a=len(P[1]-P[0]),b=len(P[3]-P[0]),w=std::min(.13,std::min(a,b)*.3);if(w<.03){vector<double> c(4,.55);put(P,{n},k,nullptr,nullptr,&c);return;}P3 U=unit(P[1]-P[0]),W=unit(P[3]-P[0]);bool e[4];for(int i=0;i<4;i++)e[i]=len(side[i])>.1;
        Pts I={P[0]+U*(e[3]?w:0)+W*(e[0]?w:0),P[1]-U*(e[1]?w:0)+W*(e[0]?w:0),P[2]-U*(e[1]?w:0)-W*(e[2]?w:0),P[3]+U*(e[3]?w:0)-W*(e[2]?w:0)};put(I,{n},k,nullptr,nullptr,nullptr);
        for(int i=0;i<4;i++){if(!e[i])continue;int j=(i+1)%4;vector<double> c={1,1,0,0};put({P[i],P[j],I[j],I[i]},{n},k,nullptr,nullptr,&c);}
    }
    // 원기둥/원뿔대. axis 방향으로 길이 h, 가운데 c
    void cyl(P3 c,double r,double h,const string& t,int seg=12,Cy o={}){
        double r2=o.r2<0?r:o.r2;if(o.smooth&&!lod){double R=std::max(r,r2)*.5;int need=(int)std::ceil(PI/std::sqrt(2*.0035/std::max(R,.004)));seg=std::max(seg,(int)std::ceil(std::min(64,std::max(8,need))*std::min(1.,o.arc/360)));}P3 U,W,D;if(o.axis=='y'){U={1,0,0};W={0,0,-1};D={0,1,0};}else if(o.axis=='x'){U={0,0,-1};W={0,1,0};D={1,0,0};}else{U={1,0,0};W={0,1,0};D={0,0,1};}
        const Skin* sk=skinOf(t);Cell tc;bool tiled=false;if(rep<=0&&!sk){auto q=tex(t);tc=q.first;tiled=q.second;}bool full=o.arc>=360;string caps=o.caps;
        double rim=sk&&!lod&&std::max(r,r2)>.09?std::min(.055,std::min(std::max(r,r2)*.12,std::abs(h)*.2)):0;bool capA=caps.find('-')!=string::npos&&r>.09,capB=caps.find('+')!=string::npos&&r2>.09;double ea=capA?rim:0,eb=capB?rim:0;
        vector<P3> d;for(int i=0;i<=seg;i++){double a=rad(o.a0+o.arc*i/seg);d.push_back(U*std::cos(a)+W*std::sin(a));}
        double sl=(r-r2)/h;auto sn=[&](const P3& x){return(x+D*sl)*(1/std::sqrt(1+sl*sl));};
        for(int i=0;i<seg;i++){
            Pts q={c-D*(h/2)+d[i]*r,c-D*(h/2)+d[i+1]*r,c+D*(h/2)+d[i+1]*r2,c+D*(h/2)+d[i]*r2};
            vector<P3> ns;if(o.smooth)ns={sn(d[i]),sn(d[i+1]),sn(d[i+1]),sn(d[i])};else ns={unit(d[i]+d[i+1])};
            if(sk){ // 옆면을 테두리까지 나눠 닳음을 준다
                double R=std::max(r,r2),s0=rad(o.a0+o.arc*i/seg)*R*.5,s1=rad(o.a0+o.arc*(i+1)/seg)*R*.5;struct K{double y,r,w;P3 a,b;};auto at=[&](double y){return r+(r2-r)*y/h;};P3 n0=ns[0],n1=ns.size()>1?ns[1]:ns[0];vector<K> k;double band=std::min(.2,std::abs(h)*.25);
                if(ea>0){P3 d0=-D;k.push_back({0,at(0)-ea,1,unit(n0*.35+d0),unit(n1*.35+d0)});k.push_back({ea,at(ea),1,unit(n0+d0*.35),unit(n1+d0*.35)});if(h>.5)k.push_back({ea+band,at(ea+band),0,n0,n1});}else k.push_back({0,r,0,n0,n1});
                if(eb>0){if(h>.5)k.push_back({h-eb-band,at(h-eb-band),0,n0,n1});k.push_back({h-eb,at(h-eb),1,unit(n0+D*.35),unit(n1+D*.35)});k.push_back({h,at(h)-eb,1,unit(n0*.35+D),unit(n1*.35+D)});}else k.push_back({h,r2,0,n0,n1});
                for(size_t z=0;z+1<k.size();z++){auto&A=k[z];auto&B=k[z+1];if(A.r<1e-6&&B.r<1e-6)continue;P3 cA=c+D*(A.y-h/2),cB=c+D*(B.y-h/2);Pts qq={cA+d[i]*A.r,cA+d[i+1]*A.r,cB+d[i+1]*B.r,cB+d[i]*B.r};vector<std::array<double,2>> tt={{s0,-A.y*.5},{s1,-A.y*.5},{s1,-B.y*.5},{s0,-B.y*.5}};vector<double> ww={A.w,A.w,B.w,B.w};vector<P3> nn=o.smooth?vector<P3>{A.a,A.b,B.b,B.a}:ns;if(o.axis!='y')for(auto& e:tt)std::swap(e[0],e[1]);put(qq,nn,sk,nullptr,&tt,&ww);}
                continue;}
            double g=tiled?std::min(1.,2*PI*std::max(r,r2)/tc.sw):1;double u0=g*i/seg,u1=g*(i+1)/seg;
            auto X=[&](double k){return(tc.x+.5+(tc.w-1)*k)/N;};auto Y=[&](double k){return(tc.y+.5+(tc.h-1)*k)/N;};
            add(q,{{X(u0),Y(1)},{X(u1),Y(1)},{X(u1),Y(0)},{X(u0),Y(0)}},ns);
        }
        for(int sg:{1,-1}){double rr=(sg>0?r2:r)-(sg>0?eb:ea);if(caps.find(sg>0?'+':'-')==string::npos||rr<=1e-6)continue;
            Pts p;for(int i=0;i<(full?seg:seg+1);i++)p.push_back(c+D*(h/2*sg)+d[i]*rr);if(sg<0)std::reverse(p.begin(),p.end());poly(p,t,D*sg);}
    }
    // 두 점을 잇는 네모 막대(끝면 없음)
    void beam(P3 p,P3 q,double t,const string& nm,double t2=0){
        P3 W=q-p;double L=len(W);if(L<1e-9)return;W=W*(1/L);P3 A=std::abs(W.y)<.9?P3{0,1,0}:P3{1,0,0};P3 U=unit(cross(A,W)),Vv=cross(W,U);double a=t/2,b=(t2?t2:t)/2;
        struct S{P3 n,m;double x,y;};
        for(auto& s:{S{U,Vv,a,b},S{Vv,-U,b,a},S{-U,-Vv,a,b},S{-Vv,U,b,a}}){
            Pts P={p+s.n*s.x-s.m*s.y,q+s.n*s.x-s.m*s.y,q+s.n*s.x+s.m*s.y,p+s.n*s.x+s.m*s.y};if(dot(cross(W,s.m),s.n)<0)std::reverse(P.begin(),P.end());if(auto k=skinOf(nm)){P3 X=unit(P[1]-P[0]);bool along=std::abs(dot(X,W))>.5;P3 lo=along?dot(cross(s.n,X),s.m)>0?-s.m:s.m:P3{},hi=along?-lo:P3{};vector<P3> sd=along?vector<P3>{lo,{},hi,{}}:vector<P3>{{},dot(X,s.m)>0?s.m:-s.m,{},dot(X,s.m)>0?-s.m:s.m};face(P,s.n,k,sd,.10);}else poly(P,nm,s.n);}
    }
    // yz 평면의 볼록 단면(z, y 목록)을 x로 폭 w만큼 뽑는다
    void prism(vector<std::array<double,2>> prof,double w,const string& nm,bool ends=true,const string& end=""){
        double ar=0;size_t k=prof.size();for(size_t i=0;i<k;i++){auto&a=prof[i];auto&b=prof[(i+1)%k];ar+=a[0]*b[1]-b[0]*a[1];}
        if(ar>0)std::reverse(prof.begin()+1,prof.end());
        for(size_t i=0;i<k;i++){auto [z0,y0]=prof[i];auto [z1,y1]=prof[(i+1)%k];Pts P={{-w/2,y0,z0},{-w/2,y1,z1},{w/2,y1,z1},{w/2,y0,z0}};P3 n=cross(P[1]-P[0],P[2]-P[0]);if(len(n)<1e-9)continue;n=unit(n);
            P3 U{1,0,0},Vv=cross(n,U);if(Vv.y<-1e-6){U=-U;Vv=-Vv;}Axes A{P[0],U,Vv};poly(P,nm,n,&A,1024+dot(P[0],U),1024+dot(P[0],Vv));}
        if(!ends)return;string e=end.empty()?nm:end;
        for(int s:{1,-1}){Pts P;for(auto [z,y]:prof)P.push_back({s*w/2,y,z});P3 n{(double)s,0,0};if(s<0)std::reverse(P.begin(),P.end());if(dot(cross(P[1]-P[0],P[2]-P[0]),n)<=0)std::reverse(P.begin(),P.end());Axes A{{0,0,0},{0,0,(double)-s},{0,1,0}};poly(P,e,n,&A,1024,0);}
    }
    // 두 단면을 잇는 곡면(노멀을 주면 부드럽다)
    void quadn(Pts p,vector<P3> n,const string& t,double u0=0,double v0=0,double u1=1,double v1=1){
        if(rep>0){add(p,{{u0,v0},{u1,v0},{u1,v1},{u0,v1}},n);return;}
        if(t.find(' ')!=string::npos){Skin w=*skinOf(t);w.world=true;put(p,n,&w,nullptr,nullptr,nullptr);return;}
        Cell c=tex(t).first;auto X=[&](double k){return(c.x+.5+(c.w-1)*k)/N;};auto Y=[&](double k){return(c.y+.5+(c.h-1)*(1-k))/N;};add(p,{{X(u0),Y(v0)},{X(u1),Y(v0)},{X(u1),Y(v1)},{X(u0),Y(v1)}},n);
    }
    // ---- 사실적인 부품. 모두 사람 크기에 맞춘 실제 치수로 쓴다(1스터드 = 0.5m)
    // 점들을 지나는 관. 꺾이는 곳은 bend 반지름으로 둥글린다. sag가 있으면 두 점 사이가 처진다
    void hose(const Pts& c,double r,const string& t,double bend=-1,bool caps=true,int seg=0){
        if(c.size()<2)return;const Skin* k=skinOf(t);require(k,"Hose needs a surface "+t);if(bend<0)bend=r*3.2;Pts q{c[0]};
        for(size_t i=1;i+1<c.size();i++){P3 a=c[i-1]-c[i],b=c[i+1]-c[i];double la=len(a),lb=len(b);if(la<1e-6||lb<1e-6)continue;a=a*(1/la);b=b*(1/lb);double cs=std::max(-1.,std::min(1.,dot(a,b)));if(cs<-.9995){q.push_back(c[i]);continue;}double ang=PI-std::acos(cs),L=std::min({bend*std::tan(ang/2),la*.48,lb*.48});int n=std::max(2,(int)std::ceil(ang/rad(lod?30:13)));P3 p0=c[i]+a*L,p1=c[i]+b*L;for(int j=0;j<=n;j++){double s=(double)j/n;q.push_back(mix(mix(p0,c[i],s),mix(c[i],p1,s),s));}}
        q.push_back(c.back());if(!seg)seg=lod?6:std::min(28,std::max(8,(int)std::ceil(PI/std::sqrt(2*.003/std::max(r*.5,.004)))));
        size_t n=q.size();P3 s;vector<vector<P3>> ring(n);vector<double> at(n);double size=surf::info(k->layer).size*k->scale;(void)size;double turn=2*PI*r*.5;
        for(size_t i=0;i<n;i++){P3 d=unit(q[std::min(i+1,n-1)]-q[i?i-1:0]);if(!i)s=unit(cross(d,std::abs(d.y)>.9?P3{1,0,0}:P3{0,1,0}));else s=unit(s-d*dot(s,d));P3 e=cross(s,d);at[i]=i?at[i-1]+len(q[i]-q[i-1])*.5:0;for(int j=0;j<=seg;j++){double g=2*PI*j/seg;ring[i].push_back(s*std::cos(g)+e*std::sin(g));}}
        for(size_t i=1;i<n;i++)for(int j=0;j<seg;j++){auto&A=ring[i-1];auto&B=ring[i];vector<std::array<double,2>> st={{turn*j/seg,at[i-1]},{turn*(j+1)/seg,at[i-1]},{turn*(j+1)/seg,at[i]},{turn*j/seg,at[i]}};put({q[i-1]+A[j]*r,q[i-1]+A[j+1]*r,q[i]+B[j+1]*r,q[i]+B[j]*r},{A[j],A[j+1],B[j+1],B[j]},k,nullptr,&st,nullptr);}
        if(caps)for(int e:{0,1}){size_t i=e?n-1:0;P3 d=unit(e?q[n-1]-q[n-2]:q[0]-q[1]);Pts p;for(int j=0;j<seg;j++)p.push_back(q[i]+ring[i][j]*r);put(p,{d},k,nullptr,nullptr,nullptr);}
    }
    // 두 점 사이로 처지는 전선
    void cable(P3 a,P3 b,double sag,double r,const string& t,int n=10){Pts p;for(int i=0;i<=n;i++){double s=(double)i/n;P3 q=mix(a,b,s);q.y-=sag*4*s*(1-s);p.push_back(q);}hose(p,r,t,r*8,false,std::max(5,lod?5:7));}
    // 단면이 있는 강재. a에서 b로 뻗고 up이 웨브 방향이다
    M3 along(P3 d,P3 up)const{d=unit(d);P3 x=cross(up,d);if(len(x)<1e-6)x=cross(P3{1,0,0},d);x=unit(x);return{x,cross(d,x),d};}
    void ibeam(P3 a,P3 b,double h,double w,double t,const string& m,P3 up={0,1,0}){double L=len(b-a);push((a+b)*.5,along(b-a,up));for(int s:{1,-1})box({0,s*(h-t)/2,0},{w,t,L},m,{.bevel=.03});box({0,0,0},{t*.7,h-2*t,L},m,{.bevel=-1,.skip="top,bot"});pop();}
    void channel(P3 a,P3 b,double h,double w,double t,const string& m,P3 up={0,1,0}){double L=len(b-a);push((a+b)*.5,along(b-a,up));for(int s:{1,-1})box({t*.4,s*(h-t)/2,0},{w,t,L},m,{.bevel=.025});box({-w/2+t/2,0,0},{t,h,L},m,{.bevel=.025});pop();}
    void angle(P3 a,P3 b,double w,double t,const string& m,P3 up={0,1,0}){double L=len(b-a);push((a+b)*.5,along(b-a,up));box({0,-w/2+t/2,0},{w,t,L},m,{.bevel=-1});box({-w/2+t/2,0,0},{t,w,L},m,{.bevel=-1});pop();}
    // 육각 볼트 머리. n은 바깥 방향
    void bolt(P3 p,P3 n,double r,const string& m="Steel 7C8286"){push(p,along(n,std::abs(n.y)>.9?P3{1,0,0}:P3{0,1,0}));cyl({0,0,r*.12},r*1.35,r*.24,m,lod?8:12,{.axis='z',.caps="+"});cyl({0,0,r*.24+r*.38},r,r*.76,m,6,{.axis='z',.caps="+",.smooth=false});pop();}
    void bolts(P3 a,P3 b,int n,P3 dir,double r,const string& m="Steel 7C8286"){for(int i=0;i<n;i++)bolt(mix(a,b,n==1?.5:(double)i/(n-1)),dir,r,m);}
    // 난간. 점을 따라 기둥 간격 약 1.5m, 높이 1.1m, 가운데 대와 발막이
    void rail(const Pts& c,const string& m,double h=2.2,double gap=3,bool toe=true){for(size_t i=0;i+1<c.size();i++){P3 a=c[i],b=c[i+1];int n=std::max(1,(int)std::lround(len(b-a)/gap));for(int j=i?1:0;j<=n;j++){P3 p=mix(a,b,(double)j/n);hose({p,p+P3{0,h,0}},.048,m,0,false,8);box(p+P3{0,.02,0},{.24,.04,.24},m,{.bevel=-1});}if(toe){push((a+b)*.5+P3{0,.12,0},along(b-a,{0,1,0}));box({0,0,0},{.03,.2,len(b-a)},m,{.bevel=-1});pop();}}
        for(double y:{h,h*.52}){Pts q;for(auto& p:c)q.push_back(p+P3{0,y,0});hose(q,.05,m,.2);}}
    // 사다리. 밑점, 높이, 앞 방향으로 발판 간격 0.3m. 높으면 등받이 울을 단다
    void ladder(P3 p,double h,P3 out,const string& m,bool cage=false){P3 s=unit(cross({0,1,0},out))*.46;for(int e:{1,-1})hose({p+s*e,p+s*e+P3{0,h,0}},.05,m,0,true,8);int n=(int)(h/.6);for(int i=1;i<=n;i++)hose({p+s+P3{0,i*.6-.2,0},p-s+P3{0,i*.6-.2,0}},.034,m,0,false,6);
        if(cage){for(double y=4.4;y<h+.1;y+=1.8){Pts q;for(int i=0;i<=8;i++){double a=PI*i/8;q.push_back(p+s*std::cos(a)*1.5+out*(std::sin(a)*1.4)+P3{0,y,0});}hose(q,.03,m,0,false,5);}for(int i=1;i<8;i+=2){double a=PI*i/8;P3 q=p+s*std::cos(a)*1.5+out*(std::sin(a)*1.4);hose({q+P3{0,4.4,0},q+P3{0,h,0}},.024,m,0,false,5);}}}
    // 전선 받침대: 사다리꼴 받침과 그 위의 전선 묶음
    void tray(P3 a,P3 b,double w,int wires,uint32_t seed,const string& m="Galv 9BA1A5"){double L=len(b-a);Rng g(seed);push((a+b)*.5,along(b-a,{0,1,0}));for(int e:{1,-1}){box({e*w/2,0,0},{.04,.2,L},m,{.bevel=-1});}int n=std::max(2,(int)(L/.6));if(!lod)for(int i=0;i<n;i++)box({0,-.07,-L/2+L*(i+.5)/n},{w,.03,.08},m,{.bevel=-1});
        static const char* col[]={"Rubber 1F2123","Rubber 26282B","Rubber 191A1C","Rubber 5A3A22","Rubber 22303C"};double x=-w/2+.1;for(int i=0;i<wires&&x<w/2-.05;i++){double r=g.uniform(.035,.085);x+=r;Pts p;int k=std::max(2,(int)(L/3));double wob=g.uniform(0,6);for(int j=0;j<=k;j++)p.push_back({x+.05*std::sin(wob+j*1.3),-.05+r+.02*std::sin(wob*2+j*2.1),-L/2+L*j/k});hose(p,r,col[g.below(5)],1,false,7);x+=r+.012;}pop();}
    void append(const Mk& m){pictures|=m.pictures;unsigned b=(unsigned)v.size();v.insert(v.end(),m.v.begin(),m.v.end());for(unsigned i:m.f)f.push_back(i+b);}
    Mk mirrored(const string& n)const{Mk r=*this;r.name=n;for(auto& a:r.v){a.p.x=-a.p.x;a.n.x=-a.n.x;}for(size_t i=0;i<r.f.size();i+=3)std::swap(r.f[i+1],r.f[i+2]);return r;}
};
// AT(m, {x,y,z}, yaw) { ... }  FRAME(m, cx, cz, yaw, d) { ... }: 안에서는 옮겨진 좌표계로 그린다. 안에서 return, break를 쓰지 않는다
#define AT(m,...) for(int k_=((m).push(__VA_ARGS__),1);k_;k_=((m).pop(),0))
#define FRAME(m,...) for(int k_=((m).pushFrame(__VA_ARGS__),1);k_;k_=((m).pop(),0))

// ------------------------------------------------------------ 배치표
struct Row{string name,shape,mat;P3 p,s;double yaw=0;bool solid=false;};
inline vector<Row> rows(const fs::path& csv){
    std::ifstream f(csv);require(bool(f),"Cannot read "+csv.string());string line;std::getline(f,line);vector<Row> r;
    while(std::getline(f,line)){if(line.empty())continue;std::replace(line.begin(),line.end(),',',' ');std::istringstream is(line);Row a;int c;is>>a.name>>a.shape>>a.p.x>>a.p.y>>a.p.z>>a.s.x>>a.s.y>>a.s.z>>a.yaw>>a.mat>>c;require(bool(is),"Bad row "+line);a.solid=c==1;r.push_back(a);}
    return r;
}
struct Group{string name;vector<Row> parts;P3 c,s;};
// 같은 이름끼리 묶고 겉 상자를 낸다. 팀 불빛과 보이지 않는 경계는 뺀다
inline vector<Group> groups(const vector<Row>& rs){
    vector<Group> g;std::map<string,size_t> at;
    for(auto& r:rs){if(r.name.rfind("Team",0)==0||r.name=="Boundary")continue;if(!at.count(r.name)){at[r.name]=g.size();g.push_back({r.name,{},{},{}});}g[at[r.name]].parts.push_back(r);}
    for(auto& a:g){P3 lo{1e9,1e9,1e9},hi{-1e9,-1e9,-1e9};for(auto& r:a.parts){double c=std::abs(std::cos(rad(r.yaw))),s=std::abs(std::sin(rad(r.yaw)));P3 e{r.s.x*c+r.s.z*s,r.s.y,r.s.x*s+r.s.z*c};for(int i=0;i<3;i++){lo.at(i)=std::min(lo.at(i),r.p.at(i)-e.at(i)/2);hi.at(i)=std::max(hi.at(i),r.p.at(i)+e.at(i)/2);}}a.c=(lo+hi)*.5;a.s=hi-lo;}
    return g;
}

// ------------------------------------------------------------ 모음과 저장
// 메시 도서관. 상태마다 다른 배치가 한 도서관을 같이 쓴다
struct Library{
    Scene scene;
    void add(const Mk& m){if(m.empty()||scene.meshes.count(m.name))return;Mesh& t=scene.mesh(m.name);t.vertices=m.v;t.indices=m.f;t.surf=true;t.texture=m.pictures?m.texture():"";}
    void image(const string& id,const Bytes& png){scene.images[id]=png;}
};
// look: 하늘·빛·날씨. 유니티(FieldScenes.cs)와 preview.py가 읽는다. 각도의 yaw는 방위(0 북 -Z, 90 동 +X, 180 남, 270 서)로 "그쪽에 있다"는 뜻이다
//  sky{high,low,ground,glow 색, glowYaw, glowPower, clouds 0~1, cloudColor, stars 0~1, sunSize}  sun{color,power,pitch 높이각,yaw,shadow 0~1}
//  ambient[하늘,옆,땅 색]  fog{color,density(유니티 단위, 0.002 맑음 ~ 0.012 짙음)}  exposure, contrast, saturation, tint, bloom
//  wet 0~1(젖은 바닥), snow 0~1(위를 보는 면에 쌓인 눈), weather none|rain|snow  views[{name,from,to,fov}] 확인용 시점(스터드)
// 상태 하나(장면 하나)의 배치. 유니티가 읽는 것은 이 JSON과 도서관 GLB뿐이다
struct Layout{
    Library* lib; Json nodes=Json::array(),solids=Json::array(),points=Json::object(),lights=Json::array(),lamps=Json::array(),look=Json::object();
    explicit Layout(Library& l):lib(&l){}
    void put(const Mk& m,P3 p={},double yaw=0,const string& tag=""){if(m.empty())return;lib->add(m);node(m.name,p,yaw,tag);}
    void put(const vector<Mk>& ms,P3 p={},double yaw=0,const string& tag=""){for(auto& m:ms)put(m,p,yaw,tag);}
    void node(const string& mesh,P3 p,double yaw,const string& tag=""){require(lib->scene.meshes.count(mesh)>0,"Unknown mesh "+mesh);yaw=std::fmod(yaw,360);if(yaw<0)yaw+=360;Json j={{"mesh",mesh},{"pos",V(p).json()},{"yaw",yaw}};if(!tag.empty())j["tag"]=tag;nodes.push_back(j);}
    // shape: B 상자, W 쐐기(+Z 쪽이 높다), C 선 원기둥, CX 누운 원기둥(x축). kind: wall, low, floor, fence, deck, player
    void solid(const string& name,P3 p,P3 s,double yaw=0,const string& kind="wall",const string& shape="B"){require(s.x>0&&s.y>0&&s.z>0,"Bad collider "+name);Json j={{"name",name},{"pos",V(p).json()},{"size",V(s).json()},{"yaw",yaw},{"kind",kind}};if(shape!="B")j["shape"]=shape;solids.push_back(j);}
    void solid(const Row& r,const string& kind="wall"){solid(r.name,r.p,r.s,r.yaw,kind,r.shape);}
    void point(const string& name,P3 p,double yaw=0){points[name].push_back({{"pos",V(p).json()},{"yaw",yaw}});}
    Json light(const string& kind,P3 p,P3 aim,const string& color,double power,double range,double angle,bool shadow)const{return{{"kind",kind},{"pos",V(p).json()},{"aim",V(aim).json()},{"color",color},{"power",power},{"range",range},{"angle",angle},{"shadow",shadow}};}
    void spot(P3 p,P3 aim,const string& color,double power,double range,double angle,bool shadow=false){lights.push_back(light("spot",p,aim,color,power,range,angle,shadow));}
    void bulb(P3 p,const string& color,double power,double range){lights.push_back(light("point",p,{},color,power,range,0,false));}
    // 차례로 켜지는 등. group마다 order 순서로 켠다. on은 장면이 시작할 때의 상태. mesh는 켜졌을 때만 빛나는 메시
    void lamp(const string& group,int order,bool on,const string& mesh,P3 p,double yaw,P3 at,P3 aim,const string& color,double power,double range,double angle){
        require(lib->scene.meshes.count(mesh)>0,"Unknown lamp "+mesh);Json j={{"group",group},{"order",order},{"on",on},{"mesh",mesh},{"pos",V(p).json()},{"yaw",yaw}};j["light"]=light(angle>0?"spot":"point",at,aim,color,power,range,angle,false);lamps.push_back(j);
    }
    size_t triangles()const{size_t n=0;for(auto& a:nodes)n+=lib->scene.meshes.at(a["mesh"].get<string>()).indices.size()/3;return n;}
    void save(const fs::path& file,const string& title){
        Json j={{"name",title},{"unit",0.5},{"look",look},{"nodes",nodes},{"solids",solids},{"points",points},{"lights",lights},{"lamps",lamps}};string s=j.dump(1,' ');write_file(file,Bytes(s.begin(),s.end()));
        std::cout<<file.filename().string()<<","<<nodes.size()<<" nodes,"<<solids.size()<<" solids,"<<lights.size()<<" lights,"<<lamps.size()<<" lamps,"<<triangles()<<" triangles\n";
    }
};
} // namespace kit
