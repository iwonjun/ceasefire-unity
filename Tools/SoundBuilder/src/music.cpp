// 배경 음악 작곡·합성기. 녹음이나 남의 음원을 쓰지 않고 악보와 악기를 코드로 만든다.
// 곡마다 길이가 고리로 이어진다: 음의 꼬리가 끝을 넘으면 처음에 더해져 이음매가 없다.
// 주제 가락은 카야의 콧노래(hum_song)를 제 음정으로 고친 것이다.
#include <algorithm>
#include <array>
#include <cmath>
#include <cstdint>
#include <filesystem>
#include <fstream>
#include <functional>
#include <iostream>
#include <map>
#include <random>
#include <string>
#include <vector>
namespace fs=std::filesystem;
constexpr int RATE=44100; constexpr double PI=3.141592653589793,TAU=2*PI;
static double hz(double midi){ return 440*std::pow(2,(midi-69)/12); }
struct Rng { std::mt19937 g; explicit Rng(unsigned s):g(s){} double operator()(){ return std::uniform_real_distribution<double>(-1,1)(g); } };
// 두 번 거른 저역 통과(12dB). 문턱을 소리 중에 움직인다
struct Low2 { double a=0,b=0; double operator()(double x,double f,double q=0.9){ double w=2*std::sin(PI*std::min(f,RATE*0.2)/RATE); a+=w*b; double h=x-a-b/q; b+=w*h; return a; } };
struct Low1 { double y=0; double operator()(double x,double f){ y+=(1-std::exp(-TAU*f/RATE))*(x-y); return y; } };

struct Bus { std::vector<double> L,R; explicit Bus(size_t n):L(n,0),R(n,0){} };
struct Song {
    std::string name; double bpm; int bars; double beat; size_t n; Bus dry,wet; Rng rng; double swing=0;
    Song(std::string s,double b,int k,unsigned seed):name(std::move(s)),bpm(b),bars(k),beat(60/b),n(size_t(k*4*60/b*RATE)),dry(n),wet(n),rng(seed){}
    /// 음 하나를 고리에 더한다. at은 박자, pan은 -1(왼쪽)~1, send는 울림으로 보내는 양
    void put(double at,double sec,double gain,double pan,double send,const std::function<std::array<double,2>(double)>& f){
        size_t s=size_t(std::max(0.0,at*beat+0.004*rng())*RATE), m=size_t(sec*RATE); double l=std::cos((pan+1)*PI/4)*1.2,r=std::sin((pan+1)*PI/4)*1.2;
        for(size_t i=0;i<m;i++){ auto v=f(double(i)/RATE); double end=std::min(1.0,double(m-i)/(RATE*0.01)); size_t k=(s+i)%n; double x=v[0]*gain*l*end,y=v[1]*gain*r*end; dry.L[k]+=x; dry.R[k]+=y; wet.L[k]+=x*send; wet.R[k]+=y*send; }
    }
    // ---- 악기
    void strings(double at,double len,double note,double v,double pan=0,double bright=5,double attack=0.35){
        double d=len*beat,f=hz(note); struct Saw{ double p,k; }; std::array<Saw,6> s; for(int i=0;i<6;i++) s[i]={(rng()+1)/2,1+0.0022*(i-2.5)+0.0006*rng()}; Low2 a,b; double ph=rng()*3;
        put(at,d+1.1,v*0.17,pan,0.55,[=](double t) mutable { double e=std::min(1.0,t/attack)*(t<d?1:std::exp(-(t-d)*4.2)),vib=1+0.0035*std::sin(TAU*5.3*t+ph)*std::min(1.0,t/0.9),x=0,y=0;
            for(int i=0;i<6;i++){ s[i].p+=f*s[i].k*vib/RATE; s[i].p-=std::floor(s[i].p); double w=2*s[i].p-1; (i%2?x:y)+=w; } double c=std::min(7000.0,f*bright*(0.55+0.45*e)+180); return std::array<double,2>{a(x,c)*e,b(y,c)*e}; });
    }
    void piano(double at,double note,double v,double pan=0,double len=4,double soft=1.7){
        double f=hz(note),d=std::min(6.0,len*beat+0.9); Rng q(unsigned(note*7+at*13)); struct P{ double w,g,k,ph; }; std::vector<P> p; for(int h=1;h<=14;h++){ double w=f*h*std::sqrt(1+0.00035*h*h); if(w>9000) break; p.push_back({w,1/std::pow(h,soft)*(h%7==0?0.4:1),(0.55+f/900)*(1+0.32*(h-1)),q()*PI}); } Low1 l; double stop=len*beat;
        put(at,d,v*0.34,pan,0.42,[=](double t) mutable { double x=0,y=0; for(auto& a:p){ double e=std::exp(-t*a.k)*0.7+std::exp(-t*a.k*0.28)*0.3; x+=a.g*e*std::sin(TAU*a.w*t+a.ph); y+=a.g*e*std::sin(TAU*a.w*1.0007*t+a.ph+0.4); } double hit=l(q(),1500)*std::exp(-t*70)*0.5,on=std::min(1.0,t/0.004)*(t<stop?1:std::exp(-(t-stop)*7)); return std::array<double,2>{(x+hit)*on,(y+hit)*on}; });
    }
    /// 뜯는 줄. drive가 크면 일그러진 낮은 줄이 된다
    void pluck(double at,double note,double v,double pan=0,double len=1,double damp=0.35,double drive=0,double send=0.25){
        double f=hz(note); double whole=RATE/f-damp*0.5-0.1; size_t size=std::max<size_t>(8,size_t(whole)); double part=whole-size+0.1,ap=(1-part)/(1+part),ax=0,ay=0; /* 한 표본보다 작은 길이까지 맞춰 음정이 어긋나지 않게 한다 */ std::vector<double> ring(size); Low1 s; for(auto& x:ring) x=s(rng(),drive>0?3800:5200)*2.2; size_t k=0; double last=0,keep=std::exp(-1/(f*(0.35+2.6*(1-damp)))); Low2 cab,cab2; double stop=len*beat; Low1 dc;
        put(at,std::min(4.0,stop+0.35),v*(drive>0?0.42:0.5),pan,send,[=](double t) mutable { double x=ring[k],y=(x*(1-damp*0.5)+last*damp*0.5)*keep; last=x; ay=ap*(y-ay)+ax; ax=y; ring[k]=ay; k=(k+1)%size; double g=t<stop?1:std::exp(-(t-stop)*26),o=x*g; if(drive>0){ o=std::tanh(o*drive); o=cab(o,3400,0.8); o-=dc(o,70); } return std::array<double,2>{o,cab2(o,drive>0?3900:6000)}; });
    }
    void brass(double at,double len,double note,double v,double pan=0,double bite=1){
        double d=len*beat,f=hz(note); std::array<double,4> p{0.1,0.4,0.7,0.2}; Low2 a,b;
        put(at,d+0.5,v*0.24,pan,0.5,[=](double t) mutable { double e=std::min(1.0,t/0.05)*(0.72+0.28*std::exp(-t*3))*(t<d?1:std::exp(-(t-d)*11)),x=0,y=0; for(int i=0;i<4;i++){ p[i]+=f*(1+0.0016*(i-1.5)+0.006*std::exp(-t*30))/RATE; p[i]-=std::floor(p[i]); (i%2?x:y)+=2*p[i]-1; } double c=std::min(6500.0,200+f*(1.6+5.2*bite*e*e)); return std::array<double,2>{std::tanh(a(x,c,1.1)*1.3)*e,std::tanh(b(y,c,1.1)*1.3)*e}; });
    }
    void bass(double at,double len,double note,double v,double bite=1){
        double d=len*beat,f=hz(note),p=0,q=0; Low2 l; put(at,d+0.14,v*0.5,0,0.04,[=](double t) mutable { p+=f/RATE; q+=f*1.004/RATE; double s=2*(p-std::floor(p+0.5)),u=2*(q-std::floor(q+0.5)); double e=std::min(1.0,t/0.006)*(t<d?1:std::exp(-(t-d)*40)); double o=std::tanh((l((s+u)*0.5,120+f*(2+9*bite*std::exp(-t*9)),1)+std::sin(TAU*p)*0.55)*1.25)*e; return std::array<double,2>{o,o}; });
    }
    /// 입을 다문 콧노래
    void hum(double at,double len,double from,double note,double v,double pan=0){
        double d=len*beat,f0=hz(from),f1=hz(note),ph=0; Low1 m,n2; Low2 air; Rng q(unsigned(at*31+note)); put(at,d+0.3,v*0.55,pan,0.6,[=](double t) mutable { double f=(f1+(f0-f1)*std::exp(-t*22))*(1+0.006*std::sin(TAU*5*t)*std::min(1.0,t/0.5)); ph+=f/RATE; double x=0; for(int h=1;h<=8;h++) x+=std::sin(TAU*ph*h)/std::pow(h,1.25); double e=std::min(1.0,t/0.08)*(t<d?1:std::exp(-(t-d)*14)); double o=(n2(m(x,620),900)*1.5+air(q(),1400)*0.03)*e; return std::array<double,2>{o,o}; });
    }
    // ---- 타악기
    void drum(double at,double v,double low=46,double pan=0,double k=5){ Low1 l; Rng q(unsigned(at*97+low)); double p=0; put(at,1.3,v*0.95,pan,0.28,[=](double t) mutable { p+=(low+low*2.1*std::exp(-t*32))/RATE; double o=std::sin(TAU*p)*std::exp(-t*k)+l(q(),900)*std::exp(-t*30)*1.5; return std::array<double,2>{o,o}; }); }
    void kick(double at,double v){ double p=0; Rng q(unsigned(at*53)); put(at,0.45,v*0.95,0,0.04,[=](double t) mutable { p+=(44+120*std::exp(-t*42))/RATE; double o=std::tanh(std::sin(TAU*p)*1.6)*std::exp(-t*8.5)+q()*std::exp(-t*300)*0.3; return std::array<double,2>{o,o}; }); }
    void snare(double at,double v,double pan=0.05,double k=15){ Rng q(unsigned(at*71)); Low1 l,h,h2; put(at,0.6,v*0.52,pan,0.3,[=](double t) mutable { double x=q(),y=q(); double body=std::sin(TAU*(185*t+2.2*(1-std::exp(-t*45))))*std::exp(-t*20)*0.75; double a=(l(x,7000)-h(x,1100))*std::exp(-t*k),b=(y-h2(y,1500))*std::exp(-t*k)*0.7; return std::array<double,2>{a+body,b+body}; }); }
    void hat(double at,double v,double pan=0.25,double k=60){ Rng q(unsigned(at*113+5)); Low1 h; put(at,0.25,v*0.36,pan,0.08,[=](double t) mutable { double x=q(); x-=h(x,7000); x*=std::exp(-t*k); return std::array<double,2>{x,x}; }); }
    /// 쇠를 치는 소리. 정비고와 요새기의 색깔이다
    void metal(double at,double f,double v,double pan=0,double k=5){ Rng q(unsigned(at*37+f)); Low1 l; put(at,1.8,v*0.2,pan,0.6,[=](double t) mutable { static const double r[]={1,1.47,2.09,2.76,3.42,4.61}; double x=0,y=0; for(int i=0;i<6;i++){ double e=std::exp(-t*k*(1+0.45*i))/(1+0.35*i); x+=e*std::sin(TAU*f*r[i]*t); y+=e*std::sin(TAU*f*r[i]*1.003*t+i); } double n=l(q(),5000)*std::exp(-t*90)*2; return std::array<double,2>{x+n,y+n}; }); }
    void swell(double at,double len,double v){ double d=len*beat; Rng q(unsigned(at*19+3)); Low2 a,b; put(at,d+0.6,v*0.3,0,0.4,[=](double t) mutable { double u=std::min(1.0,t/d),e=u*u*(t<d?1:std::exp(-(t-d)*9)),c=300+4200*u*u; double x=a(q(),c),y=b(q(),c); return std::array<double,2>{x*e,y*e}; }); }

    // ---- 화음
    void chord(double at,double len,const std::vector<double>& c,double v,double bright=5,double attack=0.35){ for(size_t i=0;i<c.size();i++) strings(at,len,c[i],v,(c.size()>1?-0.6+1.2*i/(c.size()-1):0),bright,attack); }
    void save(const fs::path& dir,double room,double gain,double peak){
        // 울림: 빗살 여덟과 전역 통과 넷. 고리를 두 번 돌려 끝의 울림이 처음으로 이어지게 한다
        struct Comb{ std::vector<double> b; size_t i=0; double y=0; double operator()(double x,double fb,double damp){ double o=b[i]; y=o*(1-damp)+y*damp; b[i]=x+y*fb; i=(i+1)%b.size(); return o; } }; struct All{ std::vector<double> b; size_t i=0; double operator()(double x){ double o=b[i]; double r=o-x; b[i]=x+o*0.5; i=(i+1)%b.size(); return r; } };
        const int cs[]={1557,1617,1491,1422,1277,1356,1188,1116},as[]={225,556,441,341}; std::array<std::vector<Comb>,2> c; std::array<std::vector<All>,2> a; for(int s=0;s<2;s++){ for(int k:cs) c[s].push_back({std::vector<double>(k+23*s,0)}); for(int k:as) a[s].push_back({std::vector<double>(k+23*s,0)}); }
        std::vector<double> L(n),R(n); std::array<Low1,2> cut; for(int turn=0;turn<2;turn++) for(size_t i=0;i<n;i++) for(int s=0;s<2;s++){ double x=(s?wet.R:wet.L)[i]*0.6+(s?wet.L:wet.R)[i]*0.25; x-=cut[s](x,160); double o=0; for(auto& k:c[s]) o+=k(x,room,0.28); for(auto& k:a[s]) o=k(o); (s?R:L)[i]=(s?dry.R:dry.L)[i]+o*0.16; }
        // 누르고 다듬는다. 큰 소리를 부드럽게 눌러 총성 밑에서도 고르게 들린다
        double rms=0; for(size_t i=0;i<n;i++) rms+=L[i]*L[i]+R[i]*R[i]; rms=std::sqrt(rms/(2*n)); double g=gain/rms,m=0; for(auto* v:{&L,&R}) for(auto& x:*v){ x=std::tanh(x*g); m=std::max(m,std::abs(x)); }
        std::ofstream f(dir/(name+".wav"),std::ios::binary); auto w32=[&](uint32_t x){f.write((char*)&x,4);}; auto w16=[&](uint16_t x){f.write((char*)&x,2);}; uint32_t bytes=uint32_t(n*4); f.write("RIFF",4);w32(36+bytes);f.write("WAVEfmt ",8);w32(16);w16(1);w16(2);w32(RATE);w32(RATE*4);w16(4);w16(16);f.write("data",4);w32(bytes);
        for(size_t i=0;i<n;i++){ w16(uint16_t(int16_t(L[i]/m*peak*32767))); w16(uint16_t(int16_t(R[i]/m*peak*32767))); } std::cout<<name<<" "<<double(n)/RATE<<"s\n";
    }
};
// D단조의 화음(가운데 음역). 이름: 구성음
static const std::map<std::string,std::vector<double>> C={{"Dm",{50,57,62,65}},{"F",{53,57,60,65}},{"Gm",{55,58,62,67}},{"A",{52,57,61,64}},{"Bb",{53,58,62,65}},{"C",{52,55,60,64}},{"Am",{52,57,60,64}},{"D",{50,57,62,66}},{"G",{55,59,62,67}},{"Bbm7",{53,57,58,62}},{"Dsus",{50,57,62,64}},{"Eb",{51,55,58,63}},{"Asus",{52,57,62,64}},{"Fmaj",{53,57,60,64}}};
static const std::map<std::string,int> ROOT={{"Dm",38},{"F",41},{"Gm",43},{"A",45},{"Bb",46},{"C",48},{"Am",45},{"D",38},{"G",43},{"Bbm7",46},{"Dsus",38},{"Eb",39},{"Asus",45},{"Fmaj",41}};
struct N { double at,len,note; };
// 콧노래의 가락 네 마디: 레 미 파 미 / 파 솔 라 솔 / 솔 파 미 레 / 미 파 도# 레
static const std::vector<N> THEME={{0,1,62},{1,.5,64},{1.5,1.5,65},{3,1,64},{4,.75,65},{4.75,.75,67},{5.5,1,69},{6.5,1.5,67},{8,1,67},{9,1,65},{10,.75,64},{10.75,1.25,62},{12,1,64},{13,1,65},{14,1,61},{15,1,62}};
static const std::vector<N> ANSWER={{0,1.5,69},{1.5,.5,70},{2,2,69},{4,1,67},{5,1,65},{6,2,64},{8,1.5,65},{9.5,.5,67},{10,1,65},{11,1,62},{12,2,64},{14,2,61}};
static void sing(Song& s,double at,const std::vector<N>& tune,double up,const std::function<void(double,double,double,double)>& f,double stretch=1){ double last=tune[0].note+up; for(auto& q:tune){ f(at+q.at*stretch,q.len*stretch,last,q.note+up); last=q.note+up; } (void)s; }

int main(int argc,char** argv){
    fs::path out=argc>1?argv[1]:"generated"; fs::create_directories(out); std::string only=argc>2?argv[2]:""; auto want=[&](const char* n){ return only.empty()||only==n; };
    if(want("music_title")){ Song s("music_title",64,16,1); std::vector<std::string> p={"Dm","F","Gm","A","Dm","Bb","Gm","A","Bb","C","Dm","Am","Bb","Gm","A","Dm"};
        for(int b=0;b<16;b++){ double t=b*4; s.chord(t,4,C.at(p[b]),b<4?0.45:0.62,b<8?3.5:4.6,1.1); s.strings(t,4,ROOT.at(p[b]),0.7,0,4,0.8); if(b>=4) for(int i=0;i<4;i++) s.piano(t+i,C.at(p[b])[size_t((i*2+1)%4)]+12*(i==2),0.3,0.35-0.2*i,2,2.1); if(b%4==0) s.drum(t,0.35,40,0,2.4); }
        sing(s,0,THEME,12,[&](double a,double l,double,double n){ s.piano(a,n,0.62,-0.1,l+0.6); }); sing(s,16,THEME,0,[&](double a,double l,double f,double n){ s.hum(a,l,f,n,0.27,0.1); s.piano(a,n+12,0.34,-0.15,l+0.5); }); sing(s,32,ANSWER,12,[&](double a,double l,double,double n){ s.strings(a,l,n,0.7,0.15,5,0.14); s.piano(a,n,0.4,-0.1,l+0.4); }); for(double x:{52.0,54.0}) s.metal(x,520,0.18,0.5,3); s.save(out,0.86,0.16,0.62); }
    if(want("music_hangar")){ Song s("music_hangar",72,24,2); std::vector<std::string> p={"Dm","Bb","F","C","Dm","Bb","Gm","Am","Bb","C","Am","Dm","Gm","Bb","C","C","Dm","F","Gm","A","Bb","Gm","Asus","A"};
        for(int b=0;b<24;b++){ double t=b*4; auto& c=C.at(p[b]); s.chord(t,4,c,0.36,2.8,1.4); s.strings(t,4,ROOT.at(p[b]),0.5,0,3,1); int o[]={0,2,1,3,2,1,3,2}; for(int i=0;i<8;i++) if(b<16||i%2==0) s.piano(t+i*0.5,c[size_t(o[(i+b)%8])]+12*((i+b)%5==3),0.26+0.1*(i==0),-0.4+0.11*i,1.5,2.2); if(b%8==7) s.metal(t+2.5,700,0.12,0.6,4); if(b%4==0&&b>=8) s.pluck(t,ROOT.at(p[b])+12,0.35,-0.3,4,0.3); }
        for(auto q:std::vector<N>{{32,2,69},{34,1,67},{35,1,64},{36,3,65},{40,2,67},{42,1,69},{43,1,72},{44,4,69}}) s.piano(q.at,q.note,0.5,0.1,q.len+0.5); sing(s,64,THEME,0,[&](double a,double l,double,double n){ s.piano(a,n+12,0.5,0.05,l+0.5); s.strings(a,l,n,0.35,-0.2,3.4,0.2); }); s.save(out,0.85,0.15,0.55); }
    if(want("music_talk")){ Song s("music_talk",84,16,3); std::vector<std::string> p={"F","C","Dm","Bb","F","C","Bb","C","Dm","Am","Bb","F","Gm","Bb","C","C"};
        for(int b=0;b<16;b++){ double t=b*4; auto& c=C.at(p[b]); int o[]={0,1,2,3,2,1,2,1}; for(int i=0;i<8;i++) s.pluck(t+i*0.5+(i%2)*0.04,c[size_t(o[i])]+(i==3?12:0),i==0?0.62:0.4,-0.35+0.08*i,1.3,0.28); s.pluck(t,ROOT.at(p[b])-0+0,0.6,0,3.4,0.4); if(b>=8) s.chord(t,4,c,0.24,2.6,1.2); if(b%2) s.hat(t+2,0.22,0.3,30); }
        for(auto q:std::vector<N>{{0,1.5,69},{1.5,.5,72},{2,2,69},{4,3,67},{8,1.5,65},{9.5,.5,69},{10,2,65},{12,3,62},{16,1.5,69},{17.5,.5,72},{18,2,74},{20,3,72},{24,1,70},{25,1,69},{26,2,65},{28,3,67},{40,2,70},{42,2,69},{44,3,65},{48,2,67},{50,2,70},{52,2,69},{54,2,65},{56,6,67}}) s.piano(q.at,q.note,0.42,0.15,q.len+0.4,2.0); s.save(out,0.80,0.15,0.55); }
    if(want("music_tension")){ Song s("music_tension",88,20,4); std::vector<std::string> p={"Dm","Dm","Eb","Dm","Dm","Bb","Eb","A","Gm","Gm","Dm","Eb","Dm","Dm","Bb","A","Dm","Eb","Gm","A"};
        for(int b=0;b<20;b++){ double t=b*4; int r=ROOT.at(p[b]); s.strings(t,4,r,0.7,-0.2,3.2,0.9); s.strings(t,4,r+7,0.34,0.4,2.6,1.4); s.strings(t,4,C.at(p[b])[3],0.24+0.1*(b%4==3),0,2.4,1.8); for(int i=0;i<8;i++) s.bass(t+i*0.5,0.24,r-0,i%4==0?0.42:0.26,0.25); s.drum(t,0.5,42,-0.1,3.6); if(b%2) s.drum(t+2.75,0.26,50,0.2,6); for(int i=0;i<8;i++) s.hat(t+i*0.5,i%2?0.6:0.3,0.35-0.1*(i%3),90); if(b%4==2){ s.metal(t+1.5,410,0.24,-0.6,3); s.metal(t+3.25,560,0.14,0.6,4); } if(b%4==3) s.swell(t+2,2,0.4); }
        for(double at:{16.0,48.0}) for(auto q:std::vector<N>{{0,2,62},{2,2,63},{4,3,62},{8,2,65},{10,2,63},{12,3,61}}) s.piano(at+q.at,q.note+12,0.3,0.3,q.len+1,1.9); s.save(out,0.84,0.16,0.6); }
    auto kit=[](Song& s,double t,int b,double v,bool half){ // 한 마디의 북
        if(half){ s.kick(t,0.9*v); s.kick(t+2.75,0.7*v); s.snare(t+2,0.9*v); } else { s.kick(t,0.95*v); s.kick(t+1.5,0.6*v); s.kick(t+2,0.9*v); if(b%2) s.kick(t+3.5,0.6*v); s.snare(t+1,0.85*v); s.snare(t+3,0.9*v); }
        for(int i=0;i<8;i++) s.hat(t+i*0.5,(i%2?0.75:0.45)*v,0.3,i%2?34:70); if(b%4==3){ for(int i=0;i<4;i++) s.snare(t+3+i*0.25,(0.35+0.15*i)*v,-0.2+0.12*i,22); s.drum(t+3.5,0.6*v,58,-0.4,7); s.drum(t+3.75,0.7*v,50,0.3,6); } };
    if(want("music_battle")){ Song s("music_battle",120,32,5); std::vector<std::string> p={"Dm","Dm","Bb","C","Dm","Dm","Gm","A","Dm","Dm","Bb","C","Dm","Dm","Gm","A","Bb","C","Dm","Dm","Bb","C","A","A","Dm","F","Gm","A","Dm","Bb","Gm","A"};
        for(int b=0;b<32;b++){ double t=b*4; auto& c=C.at(p[b]); int r=ROOT.at(p[b]); if(r>43) r-=12; bool calm=b>=16&&b<20; int hit[]={0,3,6,8,11,14}; for(int i=0;i<16;i++){ bool on=std::find(std::begin(hit),std::end(hit),i)!=std::end(hit); if(!calm||on) s.pluck(t+i*0.25,r+(on?0:0)+(i==14?(b%2?1:12):0),on?0.62:0.3,i%2?0.28:-0.28,on?0.24:0.14,0.55,2.6,0.08); } for(int i=0;i<8;i++) s.bass(t+i*0.5,0.42,r-(r>40?0:0),i%2?0.36:0.5,0.6);
            if(!calm) kit(s,t,b,b<8?0.8:1,false); else { s.drum(t,0.9,44); s.drum(t+1.5,0.6,52,0.3); s.drum(t+3,0.7,48,-0.3); if(b==19) s.swell(t,4,0.8); } if(b>=8) s.chord(t,4,c,0.42,4.2,0.2); if(b%8==0){ s.drum(t,1.0,40,0,2.6); s.hat(t,1.2,-0.2,5); s.metal(t,330,0.4,0.4,3); }
            if(b>=8&&b<16){ s.brass(t,0.4,c[1],0.55,-0.2); s.brass(t+1.5,0.4,c[1],0.45,-0.2); s.brass(t+3,0.8,c[2],0.5,-0.2); } if(b>=16) for(int i=0;i<8;i++) s.strings(t+i*0.5,0.4,c[size_t((i*3)%4)]+12,0.34,0.4-0.1*i,6,0.03); }
        for(auto q:std::vector<N>{{64,3,70},{67,1,72},{68,3,72},{71,1,74},{72,6,69},{80,3,70},{83,1,74},{84,3,76},{87,1,72},{88,7,73}}) s.brass(q.at,q.len,q.note-12,0.62,0.15,0.9); sing(s,96,THEME,0,[&](double a,double l,double,double n){ s.brass(a,l*0.95,n,0.7,0.1,1); s.strings(a,l,n+12,0.6,-0.2,6,0.05); }); s.save(out,0.74,0.22,0.56); }
    if(want("music_duel")){ Song s("music_duel",142,32,6); std::vector<std::string> p={"Dm","Dm","Eb","Dm","Dm","Dm","Gm","A","Dm","F","Gm","A","Dm","F","Gm","A","Bb","Bb","C","C","Am","Am","Dm","Dm","Gm","Gm","Eb","Eb","A","A","A","A"};
        for(int b=0;b<32;b++){ double t=b*4; auto& c=C.at(p[b]); int r=ROOT.at(p[b]); if(r>43) r-=12; int o[]={0,2,3,2,1,2,3,2,0,2,3,1,2,3,2,1}; bool stop=b>=28; for(int i=0;i<16;i++) if(!stop||i<4||i==8) s.strings(t+i*0.25,0.2,c[size_t(o[i])]+12,i%4==0?0.52:0.34,-0.45,7,0.012); for(int i=0;i<8;i++) if(!stop||i%4==0) s.pluck(t+i*0.5,r,i%4==0?0.62:0.42,i%2?0.3:-0.3,0.4,0.5,3,0.08); for(int i=0;i<4;i++) s.bass(t+i,0.8,r,0.5,0.7);
            if(!stop) kit(s,t,b,b<4?0.6:1,false); else { for(int i=0;i<4;i++) s.drum(t+i,0.5+0.12*(b-28)+0.05*i,46+4*(i%2),i%2?0.3:-0.3,5); if(b>=30) for(int i=0;i<8;i++) s.snare(t+i*0.5,0.25+0.06*i+0.1*(b-30),0,20); } if(b%4==0){ s.drum(t,1.05,42,0,2.8); s.hat(t,1.1,-0.3,5); } if(b==31) s.swell(t,4,0.9);
            if(b>=16) s.chord(t,4,c,0.4,4.4,0.12); if(b<8&&b%2==1){ s.brass(t+2,0.3,c[0],0.6,-0.1,1.1); s.brass(t+2.5,0.3,c[0],0.55,-0.1,1.1); s.brass(t+3,0.9,c[1],0.65,-0.1,1.1); } }
        sing(s,32,THEME,0,[&](double a,double l,double,double n){ s.brass(a,l*0.92,n,0.72,0.12,1.1); }); sing(s,48,THEME,12,[&](double a,double l,double,double n){ s.strings(a,l,n,0.85,0.2,7,0.04); s.brass(a,l*0.92,n-12,0.6,0.1,1); }); for(auto q:std::vector<N>{{64,3,74},{67,5,77},{72,3,76},{75,5,79},{80,3,72},{83,5,76},{88,8,74},{96,3,70},{99,5,74},{104,3,75},{107,5,79},{112,8,76}}) s.strings(q.at,q.len,q.note,0.8,0.2,6,0.08); s.save(out,0.72,0.23,0.60); }
    if(want("music_fortress")){ Song s("music_fortress",90,24,7); std::vector<std::string> p={"Dm","Dm","Eb","Eb","Dm","Dm","Gm","A","Dm","Dm","Eb","Eb","Bb","C","A","A","Dm","F","Gm","A","Dm","Bb","Eb","A"};
        for(int b=0;b<24;b++){ double t=b*4; auto& c=C.at(p[b]); int r=ROOT.at(p[b]); if(r>43) r-=12; s.brass(t,1.7,r,0.85,-0.2,0.9); s.brass(t,1.7,r+7,0.6,0.25,0.8); s.brass(t+2,0.8,r,0.7,-0.2,0.9); s.brass(t+3,0.8,r+1,0.7,0.2,0.9); for(int i=0;i<16;i++) s.pluck(t+i*0.25,r,i%4==0?0.6:i%2?0.24:0.34,i%2?0.35:-0.35,0.16,0.6,3.4,0.06); kit(s,t,b,0.95,true); s.drum(t,1.1,36,0,2.4); s.drum(t+3.5,0.7,44,0.4,5); s.metal(t+1,196,0.5,-0.5,2.6); s.metal(t+3,233,0.42,0.5,3); if(b>=8) s.chord(t,4,c,0.5,3.8,0.3); if(b%8==7) s.swell(t,4,0.7); }
        for(auto q:std::vector<N>{{32,3,62},{35,1,63},{36,4,62},{40,3,63},{43,1,65},{44,4,63},{48,3,65},{51,1,67},{52,4,67},{56,4,69},{60,4,73}}) s.strings(q.at,q.len,q.note+12,0.8,0.1,6,0.1); sing(s,64,THEME,0,[&](double a,double l,double,double n){ s.brass(a,l*0.95,n,0.75,0.1,0.9); s.brass(a,l*0.95,n-12,0.6,-0.2,0.8); s.strings(a,l,n+12,0.55,0.3,6,0.06); }); for(auto q:std::vector<N>{{80,3,69},{83,1,70},{84,4,69},{88,4,67},{92,4,73}}) s.strings(q.at,q.len,q.note,0.8,0.1,6,0.1); s.save(out,0.80,0.23,0.58); }
    if(want("music_sorrow")){ Song s("music_sorrow",78,24,8); std::vector<std::string> p={"Dm","Bb","Gm","A","Dm","Bb","C","F","Gm","Dm","Bb","A","Dm","F","Gm","A","Bb","C","Am","Dm","Gm","Bb","Asus","A"};
        for(int b=0;b<24;b++){ double t=b*4; auto& c=C.at(p[b]); int r=ROOT.at(p[b]); s.chord(t,4,c,0.55,4,0.5); s.strings(t,4,r,0.7,0,4,0.4); s.strings(t,4,r-12+(r<41?12:0),0.4,0,3,0.4); for(int i=0;i<8;i++) s.strings(t+i*0.5,0.35,c[size_t((i*2+i/4)%4)]+12,0.2,-0.4,4.5,0.04); s.drum(t,0.75,42,0,3.2); s.drum(t+1.5,0.4,50,0.25,6); s.drum(t+2.5,0.5,46,-0.25,5); if(b>=8){ for(double x:{1.0,3.0}) s.snare(t+x,0.32,0.1,18); for(int i=0;i<8;i++) s.hat(t+i*0.5,0.22,0.3,70); } if(b%8==7) s.swell(t+1,3,0.5); }
        for(auto q:std::vector<N>{{0,3,69},{3,1,70},{4,3,74},{7,1,72},{8,2,70},{10,2,67},{12,4,69},{16,3,69},{19,1,70},{20,3,74},{23,1,77},{24,4,76},{28,4,72},{32,2,70},{34,2,74},{36,4,69},{40,2,65},{42,2,67},{44,4,64},{64,3,74},{67,1,77},{68,4,76},{72,2,72},{74,2,76},{76,4,74},{80,3,70},{83,1,74},{84,4,74},{88,4,74},{92,4,73}}) s.strings(q.at,q.len,q.note,0.8,0.1,5.5,0.16); sing(s,48,THEME,12,[&](double a,double l,double,double n){ s.strings(a,l,n,0.75,0.15,5.5,0.1); s.piano(a,n,0.42,-0.15,l+0.4); s.brass(a,l*0.95,n-12,0.4,0,0.5); }); s.save(out,0.84,0.20,0.56); }
    if(want("music_end")){ Song s("music_end",66,28,9); std::vector<std::string> p={"Dm","F","Gm","A","Dm","Bb","C","F","Dm","F","Gm","A","Bb","C","Am","Dm","Gm","Bb","C","A","D","G","D","A","Bb","C","D","D"};
        for(int b=0;b<28;b++){ double t=b*4; auto& c=C.at(p[b]); int r=ROOT.at(p[b]); if(b>=4){ s.chord(t,4,c,b<16?0.42:0.62,b<16?3.2:4.6,0.9); s.strings(t,4,r,0.6,0,4,0.7); } int o[]={0,1,2,3,2,1}; for(int i=0;i<4;i++) s.piano(t+i,i==0?r+0:c[size_t(o[i+1])],i==0?0.42:0.28,-0.3+0.15*i,2.4,2.1); if(b>=12) for(int i=0;i<4;i++) s.piano(t+i+0.5,c[size_t(o[(i+2)%6])]+12,0.2,0.3-0.1*i,1.4,2.2); if(b>=16&&b<24){ s.drum(t,0.55,42,0,2.6); s.drum(t+2,0.35,46,0.1,4); } }
        sing(s,0,THEME,12,[&](double a,double l,double,double n){ s.piano(a,n,0.6,0.05,l+0.6); }); sing(s,32,THEME,0,[&](double a,double l,double f,double n){ s.hum(a,l,f,n,0.3,0); s.piano(a,n+12,0.3,0.1,l+0.5); }); sing(s,48,ANSWER,12,[&](double a,double l,double,double n){ s.strings(a,l,n,0.7,0.1,5.2,0.14); });
        for(auto q:std::vector<N>{{64,2,74},{66,1,72},{67,1,70},{68,3,74},{71,1,77},{72,3,76},{75,1,74},{76,4,73},{80,1,74},{81,.5,76},{81.5,1.5,78},{83,1,76},{84,.75,79},{84.75,.75,78},{85.5,1,76},{86.5,1.5,74},{88,2,81},{90,2,78},{92,4,76},{96,2,77},{98,2,74},{100,2,76},{102,2,79},{104,7,78}}) s.strings(q.at,q.len,q.note,0.85,0.1,5.6,0.12); for(auto q:std::vector<N>{{80,1,62},{81,.5,64},{81.5,1.5,66},{83,1,64},{88,2,69},{90,2,66}}) s.hum(q.at,q.len,q.note,q.note,0.22,-0.2); s.save(out,0.87,0.17,0.64); }
}
