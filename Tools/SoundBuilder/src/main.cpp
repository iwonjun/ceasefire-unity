// 임시 효과음 합성기. 녹음이나 남의 소리를 쓰지 않고 파형을 직접 계산한다.
#include <algorithm>
#include <array>
#include <cmath>
#include <cstdint>
#include <filesystem>
#include <fstream>
#include <functional>
#include <iostream>
#include <random>
#include <string>
#include <vector>
namespace fs=std::filesystem;
constexpr int RATE=44100; constexpr double TAU=6.283185307179586;
using Buf=std::vector<double>;
struct Noise { std::mt19937 g; explicit Noise(unsigned s):g(s){} double operator()(){ return std::uniform_real_distribution<double>(-1,1)(g); } };
struct Low { double y=0; double operator()(double x,double hz){ double a=1-std::exp(-TAU*hz/RATE); y+=a*(x-y); return y; } };
struct Band { Low a,b; double operator()(double x,double lo,double hi){ return a(x,hi)-b(x,lo); } };
struct Osc { double p=0; double sin(double hz){ p+=hz/RATE; return std::sin(TAU*p); } double saw(double hz){ p+=hz/RATE; return 2*(p-std::floor(p+0.5)); } double sq(double hz){ return sin(hz)>0?1:-1; } };
static double dec(double t,double k){ return std::exp(-t*k); }
static double ramp(double t,double a){ return std::clamp(t/a,0.0,1.0); }
static Buf make(double sec,const std::function<double(double)>& f){ Buf b(size_t(sec*RATE)); for(size_t i=0;i<b.size();i++) b[i]=f(double(i)/RATE); return b; }
// 끝과 처음을 겹쳐 이음매 없는 반복음으로 만든다
static Buf loop(Buf b,double fade){ size_t n=size_t(fade*RATE), m=b.size()-n; for(size_t i=0;i<n;i++){ double k=double(i)/n; b[i]=b[i]*std::sqrt(k)+b[m+i]*std::sqrt(1-k);} b.resize(m); return b; }
static Buf echo(Buf b,double delay,double gain,int times){ size_t d=size_t(delay*RATE), n=b.size(); b.resize(n+d*times,0); Buf src=b; for(int k=1;k<=times;k++) for(size_t i=0;i<n;i++) b[i+d*k]+=src[i]*std::pow(gain,k); return b; }
// 넓은 곳에서 울리는 꼬리. 또박또박 되풀이되는 메아리 대신, 흩어진 잡음과 겹쳐 셈해 천천히 어두워지며 사라진다
static Buf tail(const Buf& b,double sec,double gain,double hz,unsigned seed){
    size_t m=size_t(sec*RATE); Buf ir(m); Noise n(seed); Low a,c; for(size_t i=0;i<m;i++){ double t=double(i)/RATE; ir[i]=c(a(n(),hz*std::exp(-t*1.6)+160),hz)*std::exp(-t*4.2/sec)*ramp(t-0.012,0.03); } double e=0; for(double x:ir) e+=x*x; e=1/std::sqrt(e+1e-12);
    Buf o(b.size()+m,0); double p=0,w=0; for(size_t i=0;i<b.size();i++){ p=std::max(p,std::abs(b[i])); double x=b[i]*e; if(std::abs(x)<1e-7) continue; for(size_t k=0;k<m;k++) o[i+k]+=x*ir[k]; } for(double x:o) w=std::max(w,std::abs(x)); for(double& x:o) x*=gain*p/(w+1e-9); for(size_t i=0;i<b.size();i++) o[i]+=b[i]; return o;
}
static void save(const fs::path& dir,const std::string& name,Buf b,double peak=0.85,bool fadeOut=true){
    if(fadeOut){ size_t n=std::min<size_t>(b.size(),RATE/100); for(size_t i=0;i<n;i++) b[b.size()-1-i]*=double(i)/n; }
    double m=1e-9; for(double x:b) m=std::max(m,std::abs(x));
    std::ofstream f(dir/(name+".wav"),std::ios::binary);
    auto w32=[&](uint32_t x){f.write((char*)&x,4);}; auto w16=[&](uint16_t x){f.write((char*)&x,2);};
    uint32_t bytes=uint32_t(b.size()*2); f.write("RIFF",4);w32(36+bytes);f.write("WAVEfmt ",8);w32(16);w16(1);w16(1);w32(RATE);w32(RATE*2);w16(2);w16(16);f.write("data",4);w32(bytes);
    for(double x:b) w16(uint16_t(int16_t(std::clamp(x/m*peak,-1.0,1.0)*32767)));
    std::cout<<name<<" "<<double(b.size())/RATE<<"s\n";
}
// 확성기 방송. 알아들을 수 있는 말은 아니고, 말의 높낮이와 박자만 흉내 낸다. 글은 자막이 맡는다
struct Reson { double y1=0,y2=0; double operator()(double x,double hz,double bw){ double r=std::exp(-M_PI_*bw/RATE), c=2*r*std::cos(TAU*hz/RATE); double y=(1-r)*x*2+c*y1-r*r*y2; y2=y1; y1=y; return y; } static constexpr double M_PI_=3.14159265358979; };
struct Syl { double at,len,hz,f1,f2,hiss; };
static std::vector<Syl> speech(unsigned seed,double sec,double hz,double pace,double heat){
    static const double V[][2]={{780,1250},{520,1850},{330,2250},{500,900},{340,800},{600,1500}}; std::mt19937 g(seed); auto u=[&](double a,double b){ return std::uniform_real_distribution<double>(a,b)(g); }; std::vector<Syl> all; double t=0.15;
    while(t<sec-1.6){ int n=int(u(5,10)); for(int i=0;i<n&&t<sec-0.5;i++){ double k=double(i)/n, len=(i==n-1?1.9:u(0.8,1.15))/pace; int v=int(u(0,5.99)); double lift=1+heat*(0.30*std::exp(-std::pow((k-0.15)/0.22,2))-0.16*k)+u(-0.04,0.04); all.push_back({t,len*0.92,hz*lift,V[v][0],V[v][1],u(0,1)<0.55?u(0.3,1):0}); t+=len; } t+=u(0.32,0.7); } return all;
}
static Buf speaker(unsigned seed,double sec,double hz,double pace,double heat,double lo,double hi,double body){
    auto all=speech(seed,sec,hz,pace,heat); Noise n(seed+7); Reson a,b,c; Band air,horn,horn2; Low soft; double ph=0,f=hz,f1=600,f2=1400; size_t i=0;
    Buf v=make(sec,[&](double t){ while(i+1<all.size()&&t>=all[i+1].at) i++; auto& s=all[i]; double x=t-s.at,e=x<0||x>s.len?0:ramp(x,0.022)*std::min(1.0,(s.len-x)/0.045); f+=(s.hz*(1-0.05*x/s.len)-f)*0.0009; f1+=(s.f1*body-f1)*0.0016; f2+=(s.f2*body-f2)*0.0016; ph+=f*(1+0.004*std::sin(TAU*5.3*t))/RATE; double saw=soft(2*(ph-std::floor(ph+0.5)),3200); double hiss=x>=0&&x<0.055?air(n(),1700,5200)*s.hiss*std::sin(x/0.055*3.14159)*1.6:0;
        return std::tanh((a(saw,f1,90)*1.0+b(saw,f2,130)*0.75+c(saw,2700*body,220)*0.35)*e*6+hiss); });
    Buf o=make(sec,[&](double t){ size_t k=std::min(v.size()-1,size_t(t*RATE)); double x=horn2(horn(v[k],lo,hi),lo,hi); return std::tanh(x*3.2)*0.7+n()*0.004+std::sin(TAU*120*t)*0.006; }); // 좁은 나팔과 넘치는 앰프
    Buf w=o; const double at[]={0.19,0.41,0.73}, g[]={0.42,0.26,0.13}; for(int k=0;k<3;k++){ size_t d=size_t(at[k]*RATE); Low l; for(size_t j=0;j<o.size();j++) w[(j+d)%o.size()]+=l(o[j],2300-500*k)*g[k]; } return w; // 골짜기에 되울린다. 끝이 처음으로 이어진다
}
int main(int argc,char** argv){
    fs::path out=argc>1?argv[1]:"generated"; fs::create_directories(out);
    // 큰 기체 소리: 높은 딱 소리보다 낮은 몸통 울림과 긴 꼬리를 앞세운다
    { Osc a,b,c; Noise n(1); Band f; Low l; save(out,"beam_fire",tail(make(0.95,[&](double t){ double hz=1100*dec(t,8)+120; return (a.saw(hz)*0.4+b.sin(hz*0.5)*0.8)*dec(t,6)*ramp(t,0.003)+f(n(),700,4600)*dec(t,20)*1.0+l(n(),210)*dec(t,6.5)*4.2+c.sin(74*dec(t,5)+30)*dec(t,4.6)*1.7; }),1.3,0.36,2600,200)); }
    { Osc a,c; Noise n(2); Band f; Low l; save(out,"beam_hit",make(0.75,[&](double t){ return f(n(),500,4200)*dec(t,14)+l(n(),240)*dec(t,8)*3.4+c.sin(66*dec(t,6)+34)*dec(t,7)*1.2+(std::sin(TAU*318*t)+0.6*std::sin(TAU*487*t)+0.4*std::sin(TAU*811*t))*dec(t,11)*0.3+a.sin(420*dec(t,14)+90)*dec(t,12)*0.4; })); }
    // 기관단총: 한 발은 짧고 단단하게(이어 쏘면 겹친다), 탄창 빼기, 끼우고 노리쇠 당기기, 버린 총이 땅에 부딪히기
    { Osc a; Noise n(90),m(91); Band f,g; Low l; save(out,"smg_fire",tail(make(0.24,[&](double t){ double u=std::max(0.0,t-0.045); return f(n(),500,6800)*dec(t,52)*1.5+l(n(),340)*dec(t,24)*3.4+a.sin(150*dec(t,16)+52)*dec(t,22)*1.3+(t>0.045?g(m(),2200,6800)*dec(u,90)*0.35:0); }),0.5,0.2,2600,210)); }
    { Osc a; Noise n(92); Band f; Low l; save(out,"smg_unload",make(0.6,[&](double t){ double v=f(n(),1500,6200)*(dec(std::abs(t-0.05),80)+0.35*(t>0.09&&t<0.26))+a.sq(210)*dec(std::abs(t-0.05),70)*0.4; double u=t-0.34; if(u>0) v+=l(n(),420)*dec(u,20)*2.4+std::sin(TAU*340*u)*dec(u,22)*0.4; return v; }),0.7); }
    { Osc a,b; Noise n(93); Band f; Low l; save(out,"smg_load",make(0.7,[&](double t){ double v=l(n(),520)*dec(std::abs(t-0.05),42)*2.6+a.sq(170)*dec(std::abs(t-0.05),60)*0.5; for(double w:{0.27,0.42}){ double u=t-w; v+=f(n(),1400,6800)*dec(std::abs(u),70)*0.9+b.sq(w<0.3?260:220)*dec(std::abs(u),75)*0.3; } return v; }),0.75); }
    { Noise n(94); Band f; Low l; save(out,"smg_drop",tail(make(1.3,[&](double t){ double v=f(n(),700,3600)*dec(std::abs(t-0.04),45)*0.5; for(int i=0;i<4;i++){ double u=t-0.62-0.13*i+0.012*i*i; if(u>0) v+=(l(n(),380)*dec(u,17)*3.2+(std::sin(TAU*(412+77*i)*u)+0.6*std::sin(TAU*(937+61*i)*u))*dec(u,13)*0.55)*(1-0.22*i); } return v; }),0.7,0.22,2400,211),0.8); }
    // 바주카: 둔한 폭음 뒤에 멀어지는 분사음
    { Noise n(3),m(4); Band f; Low l; save(out,"pod_fire",tail(make(1.1,[&](double t){ double u=std::max(0.0,t-0.05); return l(n(),240)*dec(t,9)*4.2+std::sin(TAU*(88*dec(t,7)+36)*t)*dec(t,8)*1.2+f(m(),700*dec(t,1.2)+260,4200*dec(t,1.4)+900)*ramp(u,0.05)*dec(u,3.2)*0.85; }),1.2,0.32,1800,201)); }
    { Osc a,b; Noise n(4); Band f; Low l; save(out,"saber_swing",make(0.85,[&](double t){ double e=std::pow(std::sin(3.14159*std::clamp(t/0.72,0.0,1.0)),2); return (a.saw(74+52*e)*0.4+b.saw(111+70*e)*0.28)*e+f(n(),380+600*e,1700+1500*e)*e*e*0.9+l(n(),160)*e*2.2; })); }
    { Osc a; Noise n(5); Band f; Low l; save(out,"saber_hit",tail(make(1.1,[&](double t){ return f(n(),1200,7800)*dec(t,7)*(0.6+0.4*std::sin(TAU*39*t))+l(n(),220)*dec(t,5.5)*4.4+std::sin(TAU*(58*dec(t,4)+28)*t)*dec(t,5)*1.7+a.saw(170)*dec(t,12)*0.4; }),1.0,0.34,3200,202)); }
    { Noise n(6); Band f; Low l; save(out,"gun_fire",tail(make(0.5,[&](double t){ return f(n(),300,7000)*dec(t,26)*1.4+l(n(),260)*dec(t,10)*3.0+std::sin(TAU*(95*dec(t,8)+38)*t)*dec(t,11); }),1.1,0.34,2400,203)); }
    { Noise n(7); Low l; Band f; save(out,"cannon_fire",tail(make(0.9,[&](double t){ return l(n(),190)*dec(t,5)*5+f(n(),400,5200)*dec(t,20)*1.1+std::sin(TAU*(70*dec(t,5)+30)*t)*dec(t,5)*1.4; }),1.6,0.42,1500,204)); }
    { Noise n(8); Band f; save(out,"missile_fire",make(0.9,[&](double t){ return f(n(),500+900*t,2600+2200*t)*ramp(t,0.03)*dec(t,3.4); })); }
    { Noise n(9); Low l; Band f; save(out,"explosion",tail(make(1.5,[&](double t){ return l(n(),320*dec(t,2)+70)*dec(t,3.2)*5+f(n(),900,5200)*dec(t,9)*0.7+std::sin(TAU*(58*dec(t,3)+26)*t)*dec(t,3.6)*1.1; }),2.2,0.5,1300,205)); }
    // 걸음: 발이 닿기 직전의 유압 소리, 땅이 눌리는 낮은 울림, 뒤늦게 덜컹이는 장갑판
    for(int k=0;k<3;k++){ Noise n(20+k); Low l; Band f,h; save(out,"step_"+std::to_string(k+1),make(0.95,[&](double t){ double u=std::max(0.0,t-0.03); double v=l(n(),125+15*k)*dec(u,7.5)*ramp(t-0.03,0.004)*5.2+std::sin(TAU*((52-4*k)*dec(u,5)+24)*u)*dec(u,7)*1.7+f(n(),900,3000)*dec(u,34)*(t>0.03)*0.5; for(int i=0;i<3;i++){ double w=t-0.13-0.055*i-0.012*k; if(w>0) v+=(std::sin(TAU*(236+61*i+27*k)*w)+0.5*std::sin(TAU*(547+90*i)*w))*dec(w,24)*(0.26-0.06*i); } double s=t-0.3; if(s>0) v+=h(n(),1500,5200)*ramp(s,0.05)*dec(s,8)*0.16; return v; }),0.85); }
    { Noise n(30); Low l; Band f; save(out,"land",tail(make(1.3,[&](double t){ double v=l(n(),140)*dec(t,4.8)*6+std::sin(TAU*(48*dec(t,4)+24)*t)*dec(t,4.6)*2+f(n(),700,3200)*dec(t,14)*0.7; for(int i=0;i<4;i++){ double w=t-0.1-0.07*i; if(w>0) v+=std::sin(TAU*(205+73*i)*w)*dec(w,18)*(0.4-0.07*i); } return v; }),1.0,0.28,1100,206)); }
    { Noise n(46); Low l; Band f; save(out,"fall",tail(make(1.9,[&](double t){ double v=l(n(),120)*dec(t,3)*7+std::sin(TAU*(44*dec(t,3)+22)*t)*dec(t,3)*2.2+f(n(),500,2800)*dec(t,8)*0.9; for(int i=0;i<7;i++){ double w=t-0.12-0.11*i-0.01*i*i; if(w>0) v+=(std::sin(TAU*(180+57*((i*3)%5))*w)+0.4*std::sin(TAU*(431+88*i)*w))*dec(w,13)*0.4; } return v; }),1.4,0.32,1200,207)); }
    { Noise n(31); Band f; Low l; save(out,"dash",make(1.15,[&](double t){ double b=std::max(0.0,t-0.07); double on=t>0.07; return f(n(),900,3600)*dec(std::abs(t-0.03),60)*0.5+on*(f(n(),180+420*dec(b,4),1200+3000*dec(b,5))*ramp(b,0.01)*dec(b,3.6)+l(n(),170)*dec(b,4)*4.4+std::sin(TAU*(62*dec(b,4)+30)*b)*dec(b,4.4)*1.5); })); }
    { Noise n(47); Band f; Low l; save(out,"boost_start",make(1.0,[&](double t){ return f(n(),200+300*ramp(t,0.3),1100+2400*dec(t,3))*ramp(t,0.05)*dec(t,3.2)+l(n(),150)*ramp(t,0.02)*dec(t,3.6)*4+std::sin(TAU*(40+18*ramp(t,0.3))*t)*dec(t,4)*1.1; }),0.8); }
    { Noise n(48),m(49); Band f,g; Low l; save(out,"skid_loop",loop(make(2.2,[&](double t){ double rough=0.6+0.4*std::sin(TAU*23*t+3*std::sin(TAU*3.1*t)); return f(n(),900,3400)*rough*0.8+g(m(),2600,6200)*0.35+l(n(),150)*2.4*rough+std::sin(TAU*(690+30*std::sin(TAU*7*t))*t)*0.05; }),0.4),0.6,false); }
    { Osc a,b,c; Noise n(50); Band f; save(out,"servo_loop",loop(make(2.0,[&](double t){ double w=1+0.02*std::sin(TAU*6*t); return a.saw(96*w)*0.32+b.sin(288*w)*0.28+c.sin(436*w)*0.12+f(n(),700,2400)*0.35; }),0.3),0.45,false); }
    { Noise n(32); Band f; Low l; save(out,"boost_loop",loop(make(2.5,[&](double t){ return f(n(),110,900)*0.8+l(n(),95)*3.6+std::sin(TAU*52*t)*0.22+std::sin(TAU*78*t)*0.1; }),0.5),0.7,false); }
    { Noise n(33); Band f; Osc a; save(out,"vent_open",make(1.0,[&](double t){ double clack=dec(std::abs(t-0.06),70)+0.7*dec(std::abs(t-0.17),80); return f(n(),1400,8200)*ramp(t-0.1,0.08)*dec(std::max(0.0,t-0.2),3.4)+a.sq(160)*clack*0.5; })); }
    { Noise n(34); Band f; save(out,"vent_loop",loop(make(2.4,[&](double t){ return f(n(),1800,7000)*(0.7+0.3*std::sin(TAU*5*t)); }),0.4),0.45,false); }
    { Osc a; Noise n(35); Band f; save(out,"vent_close",make(0.3,[&](double t){ return a.sq(190*dec(t,6))*dec(t,28)*0.7+f(n(),900,4200)*dec(t,40); })); }
    { Osc a,b; save(out,"overheat",loop(make(1.4,[&](double t){ double g=std::fmod(t,0.35)<0.2?1:0; return (a.sq(740)*0.4+b.sin(1480)*0.3)*g; }),0.0001),0.5,false); }
    { Osc a; save(out,"lock",make(0.32,[&](double t){ double g=std::fmod(t,0.11)<0.06?1:0; return a.sin(1180)*g*dec(t,2); }),0.55); }
    { Osc a,b; save(out,"ready",make(0.22,[&](double t){ return (a.sin(880)+b.sin(1320)*(t>0.08))*dec(t,12); }),0.4); }
    { Noise n(36); Band f; Low l; save(out,"part_break",tail(make(0.9,[&](double t){ double v=f(n(),700,6400)*dec(t,8)+l(n(),240)*dec(t,8)*3; for(int i=0;i<6;i++){ double u=t-0.05-i*0.07-0.012*i*i; if(u>0) v+=std::sin(TAU*(1500+370*((i*5)%7))*u)*dec(u,26)*0.35; } return v; }),1.1,0.32,2800,208)); }
    { Osc a,b; Noise n(37); Low l; save(out,"mech_stop",make(2.0,[&](double t){ double hz=210*dec(t,1.7)+18; return (a.saw(hz)*0.4+b.sin(hz*0.5)*0.8)*dec(t,1.5)+l(n(),130)*(t>1.1?dec(t-1.1,7)*6:0); })); }
    { Osc a,b; Noise n(38); Band f; save(out,"generator_loop",loop(make(3.0,[&](double t){ double p=std::pow(std::max(0.0,std::sin(TAU*13*t)),3); return a.sin(52)*0.8+b.saw(104)*0.12+f(n(),120,900)*(0.25+0.6*p); }),0.4),0.6,false); }
    { Noise n(39),m(40); Band f; Low l,s; save(out,"rain_loop",loop(make(8.0,[&](double t){ double drop=m(); drop=std::abs(drop)>0.9985?drop:0; return f(n(),1300,9000)*(0.42+0.05*std::sin(TAU*0.25*t))+l(n(),240)*0.35+s(drop,5200)*4; }),1.0),0.5,false); }
    { Noise n(41); Low l; Osc a,b; save(out,"hangar_loop",loop(make(8.0,[&](double t){ return l(n(),210)*1.4+a.sin(60)*0.11+b.sin(119.3)*0.05*(1+std::sin(TAU*0.25*t)); }),1.0),0.4,false); }
    // 돌진과 명중: 쇳덩이가 부딪는 소리, 전기가 튀는 소리, 맞힌 것을 알리는 짧은 소리 셋
    // 팔이나 다리가 떨어질 때만 나는 긴 쇳소리. 장갑이나 약점에 맞은 소리와 헷갈리지 않게 높고 맑다
    { Noise n(37); Band f; save(out,"part_ring",tail(make(1.0,[&](double t){ double v=f(n(),2600,8200)*dec(t,42)*1.6; const double hz[]={913,1471,2203,3187}; for(int i=0;i<4;i++) v+=std::sin(TAU*hz[i]*t)*dec(t,4.2+2.1*i)*(0.9-0.17*i)*ramp(t,0.002); double u=t-0.21; if(u>0) for(int i=0;i<3;i++) v+=std::sin(TAU*(1033+617*i)*u)*dec(u,9+3*i)*0.4; return v; }),1.2,0.3,3600,218)); }
    { Noise n(61); Band f; Low l; save(out,"ram_hit",tail(make(1.0,[&](double t){ double v=l(n(),200)*dec(t,7)*6.5+std::sin(TAU*(70*dec(t,6)+30)*t)*dec(t,6)*2.2+f(n(),600,4200)*dec(t,18)*1.5; for(int i=0;i<5;i++) v+=std::sin(TAU*(163+91*i+7*i*i)*t)*dec(t,9+2*i)*0.4; return v; }),1.4,0.36,1900,210)); }
    { Noise n(62),m(63); Band f; Osc a; save(out,"stun",make(1.5,[&](double t){ double z=std::pow(std::max(0.0,std::sin(TAU*(9+4*std::sin(TAU*1.3*t))*t)),4); return (f(n(),1600,7600)*0.9+a.saw(118)*0.35)*(z+0.25*dec(t,9))*dec(t,2.1)+f(m(),2200,6000)*dec(t,30)*0.4; }),0.6); }
    { Noise n(64); Band f; Osc a; save(out,"hit_tick",make(0.09,[&](double t){ return f(n(),1500,6200)*dec(t,85)*1.2+a.sin(1150)*dec(t,60)*0.55; }),0.5); }
    { Noise n(65); Band f; Osc a,b; save(out,"hit_head",make(0.26,[&](double t){ return f(n(),2200,8200)*dec(t,70)+a.sin(1760)*dec(t,20)*0.7+b.sin(2637)*dec(t,26)*0.4; }),0.55); }
    { Noise n(66); Low l; Osc a,b; save(out,"hit_down",make(0.5,[&](double t){ double u=t-0.08; return l(n(),420)*dec(t,20)*3+a.sin(587)*dec(t,16)*0.6+(u>0?b.sin(392)*dec(u,9)*0.9:0); }),0.6); }
    { Osc a; save(out,"ui_move",make(0.06,[&](double t){ return a.sin(620)*dec(t,60); }),0.3); }
    { Osc a,b; save(out,"ui_ok",make(0.2,[&](double t){ return a.sin(t<0.06?660:990)*dec(t,16)+b.sin(1980)*dec(t,40)*0.2; }),0.4); }
    { Osc a; save(out,"text",make(0.028,[&](double t){ return a.sin(480)*dec(t,130); }),0.18); }
    { Noise n(42); Band f; Osc a; save(out,"radio",make(0.2,[&](double t){ return f(n(),900,3200)*dec(t,16)*0.8+a.sin(1400)*(t<0.045?1:0)*0.35; }),0.32); }
    { Noise n(61),c(62); Band f,g; Low w; save(out,"static_loop",loop(make(7.0,[&](double t){ double e=0.55+0.45*w(c(),3)*22; double k=c(); k=std::abs(k)>0.9996?k*1.6:0; return f(n(),1100,3000)*std::clamp(e,0.15,1.0)+g(k,1500,5200); }),1.0),0.3,false); } // 재밍이 낀 무전의 잡음
    { Noise n(63); Band f; Low l; save(out,"knock",make(1.1,[&](double t){ double y=0; for(double at:{0.0,0.26,0.52}){ double c=t-at; if(c>0) y+=(std::sin(TAU*(150*dec(c,30)+118)*c)*dec(c,34)+0.5*std::sin(TAU*410*c)*dec(c,70)); } return y+l(f(n(),200,1800),900)*0.02; }),0.5); } // 나무 문을 세 번 두드린다
    { Noise n(43); Band f; Low l; save(out,"hurt",make(0.75,[&](double t){ return l(n(),300)*dec(t,8)*5+f(n(),900,4200)*dec(t,20)+std::sin(TAU*(60*dec(t,5)+30)*t)*dec(t,7)*1.1+(std::sin(TAU*271*t)+0.5*std::sin(TAU*613*t))*dec(t,12)*0.3; }),0.8); }
    { Noise n(51); Band f; Low l; Osc a; save(out,"plug",make(0.42,[&](double t){ double c=t-0.09; return f(n(),1400,5200)*dec(t,26)*0.35+(c>0?f(n(),500,3600)*dec(c,60)*1.6+l(n(),300)*dec(c,24)*3+a.sin(190)*dec(c,34)*0.7:0); }),0.75); }
    { Noise n(52); Band f; save(out,"cable",make(0.5,[&](double t){ double e=std::sin(3.14159*std::clamp(t/0.46,0.0,1.0)); return f(n(),350+260*e,1500+700*e)*e*(0.6+0.4*std::sin(TAU*17*t)); }),0.4); }
    { Osc a,b; Noise n(44); Band f; save(out,"repair_loop",loop(make(2.4,[&](double t){ double g=std::fmod(t,0.6)<0.42?1:0.12; return f(n(),2400,9000)*g*0.5+a.saw(148)*0.1*g+b.sin(92)*0.2; }),0.3),0.4,false); }
    { Osc a; Noise n(45); Band f; save(out,"coolant",make(0.9,[&](double t){ return f(n(),2600,9500)*ramp(t,0.05)*dec(t,3.8)+a.sin(300+700*t)*dec(t,5)*0.25; })); }
    // 6번 미션: 버스 엔진, 멀리서 난 총성, 신호를 찾는 소리, 빈 거리의 바람
    { Osc a,b,c; Noise n(53),m(54); Band f; Low l; save(out,"bus_loop",loop(make(3.2,[&](double t){ double knock=std::pow(std::max(0.0,std::sin(TAU*11.5*t)),6); double w=1+0.012*std::sin(TAU*1.7*t); return a.saw(46*w)*0.30+b.sin(23*w)*0.55+c.sin(92*w)*0.22+f(n(),260,1500)*(0.18+0.75*knock)+l(m(),110)*2.2; }),0.4),0.6,false); }
    { Noise n(55); Band f; Low l; save(out,"shot_far",echo(make(0.9,[&](double t){ return f(n(),180,1500)*dec(t,17)*0.9+l(n(),260)*dec(t,8)*3.6+std::sin(TAU*(74*dec(t,7)+34)*t)*dec(t,8)*0.8; }),0.34,0.36,4),0.8); }
    { Osc a,b; save(out,"signal",make(0.11,[&](double t){ return (a.sin(1560)+0.35*b.sin(3120))*ramp(t,0.004)*dec(t,30); }),0.4); }
    { Noise n(56),m(57); Band f; Low l; save(out,"wind_loop",loop(make(11.0,[&](double t){ double g=0.55+0.3*std::sin(TAU*t/5.0)+0.15*std::sin(TAU*t/2.5+1.3); return f(n(),180,420+520*g)*g*1.6+l(m(),120)*1.1; }),1.0),0.42,false); }
    // 7번 미션: 손으로 치는 종, 변압기의 울음, 차례로 붙는 계전기, 먼 함성, 숨소리, 정비고의 망치
    { Noise n(61); Band f; save(out,"bell",echo(make(4.6,[&](double t){ const double h[]={0.5,1,1.19,1.5,2,2.52,3.01,4.1},g[]={0.5,1,0.62,0.4,0.72,0.3,0.24,0.15},k[]={0.5,0.75,0.95,1.2,1.5,2.2,2.9,4.4}; double v=f(n(),900,4200)*dec(t,55)*0.8; for(int i=0;i<8;i++) v+=g[i]*dec(t,k[i])*std::sin(TAU*233*h[i]*t+0.05*i)*(1+0.06*std::sin(TAU*(0.7+0.2*i)*t)); return v; }),0.31,0.16,2),0.8); }
    { Osc a,b,c,d; Noise n(62); Low l; save(out,"hum_loop",loop(make(5.0,[&](double t){ double w=1+0.05*std::sin(TAU*0.6*t); return (a.sin(120)*0.9+b.sin(240)*0.42+c.sin(360)*0.16+d.sin(60)*0.5)*w+l(n(),180)*0.9; }),0.5),0.5,false); }
    { Osc a; Noise n(63); Band f; Low l; save(out,"relay",make(0.3,[&](double t){ return f(n(),1100,5200)*dec(t,70)+l(n(),260)*dec(t,30)*3.2+a.sin(120)*dec(t,9)*0.35; }),0.6); }
    { std::vector<Osc> v(26); std::mt19937 g(64); std::uniform_real_distribution<double> r(0,1); std::vector<std::array<double,4>> p; for(size_t i=0;i<v.size();i++) p.push_back({150+260*r(g),1.5*r(g)*r(g),1.6+2.4*r(g),4+3*r(g)}); Noise n(65); Band f,air,m1,m2;
      save(out,"cheer",echo(make(5.6,[&](double t){ double x=0; for(size_t i=0;i<v.size();i++){ double u=t-p[i][1]; if(u<=0) continue; double e=std::min(1.0,u*5)*std::exp(-std::max(0.0,u-p[i][2])*1.7); x+=v[i].saw(p[i][0]*(1+0.16*std::exp(-u*2.2)+0.012*std::sin(TAU*p[i][3]*t)))*e; } double e=ramp(t,0.5)*std::exp(-std::max(0.0,t-2.6)*0.95); return m1(x,520,980)*0.5+m2(x,1100,1900)*0.28+f(n(),500,1500)*e*1.1+air(n(),1800,3600)*e*0.2; }),0.27,0.3,3),0.6); }
    { Noise n(66),m(67); Band f,q; save(out,"breath",make(1.35,[&](double t){ double in=t<0.5?std::sin(3.14159*t/0.5):0,o=t>0.62?std::pow(std::sin(3.14159*std::clamp((t-0.62)/0.7,0.0,1.0)),1.4):0; return f(n(),1100,3600)*in*0.55+q(m(),420,1900)*o; }),0.5); }
    { Noise n(68); Band f; Low l; save(out,"hammer",echo(make(1.1,[&](double t){ return f(n(),700,5200)*dec(t,60)*1.1+l(n(),300)*dec(t,22)*3+(std::sin(TAU*742*t)*0.8+std::sin(TAU*1893*t)*0.45*dec(t,3)+std::sin(TAU*3120*t)*0.25*dec(t,6))*dec(t,9)*0.6; }),0.11,0.28,3),0.85); }
    // 기체 경보: 겨눔(짧은 삑, 쏠 때가 가까울수록 게임이 빨리 울린다), 유도탄, 가까이 붙은 적, 위험, 주의, 알림
    { Osc a,b; save(out,"tone_aim",make(0.06,[&](double t){ return (a.sin(1480)+0.35*b.sin(2960))*ramp(t,0.002)*(t<0.045?1:dec(t-0.045,300)); }),0.5); }
    { Osc a,b; save(out,"tone_missile",loop(make(0.96,[&](double t){ double hz=std::fmod(t,0.12)<0.06?1180:1560; return a.sin(hz)+0.3*b.sq(hz); }),0.0001),0.4,false); }
    { Osc a,b; save(out,"tone_near",make(0.3,[&](double t){ double u=std::fmod(t,0.15); double hz=700+4200*u; return (a.saw(hz)*0.4+b.sin(hz)*0.7)*ramp(u,0.006)*(u<0.12?1:dec(u-0.12,200)); }),0.5); }
    { Osc a,b; save(out,"tone_warning",make(0.42,[&](double t){ double u=std::fmod(t,0.14); return (a.sq(930)*0.35+b.sin(620)*0.8)*ramp(u,0.003)*(u<0.09?1:dec(u-0.09,160)); }),0.5); }
    { Osc a,b,c; save(out,"tone_caution",make(0.5,[&](double t){ double u=std::max(0.0,t-0.15); return (a.sin(988)+0.3*b.sin(1976))*ramp(t,0.003)*dec(t,9)+(t>0.15?c.sin(740)*ramp(u,0.003)*dec(u,8):0); }),0.5); }
    { Osc a,b; save(out,"tone_charge",make(0.26,[&](double t){ double hz=t<0.07?880:t<0.14?1108:1318; return (a.sin(hz)+0.25*b.sin(hz*2))*ramp(t,0.004)*dec(std::max(0.0,t-0.14),20); }),0.38); }
    { Osc a; save(out,"tone_low",make(0.24,[&](double t){ return a.sin(t<0.11?520:415)*ramp(t,0.004)*dec(std::max(0.0,t-0.11),16); }),0.38); }
    { Osc a,b; save(out,"tone_ok",make(0.34,[&](double t){ double u=std::max(0.0,t-0.1); return a.sin(784)*ramp(t,0.004)*dec(t,14)+(t>0.1?b.sin(1175)*ramp(u,0.004)*dec(u,13):0); }),0.4); }
    // RWR처럼: 새로 겨눈 총포(높음), 새로 겨눈 유도탄(낮음), 유도탄이 노리는 동안, 피할 순간, 발사, 쫓아오는 동안
    { Osc a,b; save(out,"tone_newgun",make(0.17,[&](double t){ double u=std::fmod(t,0.085),hz=t<0.085?1760:2350; return (a.sin(hz)+0.25*b.sin(hz*2))*ramp(u,0.002)*(u<0.06?1:dec(u-0.06,220)); }),0.5); }
    { Osc a,b; save(out,"tone_newsam",make(0.3,[&](double t){ double u=std::fmod(t,0.1),hz=t<0.1?820:t<0.2?690:580; return (a.sin(hz)*0.8+b.sq(hz)*0.25)*ramp(u,0.003)*(u<0.075?1:dec(u-0.075,200)); }),0.5); }
    { Osc a,b; save(out,"tone_sam",make(0.09,[&](double t){ return (a.sin(740)*0.8+b.sq(740)*0.22)*ramp(t,0.002)*(t<0.07?1:dec(t-0.07,250)); }),0.45); }
    { Osc a,b; save(out,"tone_evade",make(0.34,[&](double t){ return (a.sin(1480)+0.35*b.sin(2960))*ramp(t,0.002)*(t<0.3?1:dec(t-0.3,120)); }),0.45); }
    { Osc a,b; save(out,"tone_launch",make(0.38,[&](double t){ double hz=std::fmod(t,0.18)<0.09?980:1420; return (a.sin(hz)*0.8+b.sq(hz)*0.3)*ramp(t,0.003)*(t<0.34?1:dec(t-0.34,120)); }),0.45); }
    { Osc a,b; save(out,"tone_recycle",make(0.2,[&](double t){ double u=std::fmod(t,0.1),hz=t<0.1?980:1420; return (a.sin(hz)*0.8+b.sq(hz)*0.25)*ramp(u,0.002)*(u<0.06?1:dec(u-0.06,200)); }),0.42); }
    // 기본 무장: 다연장 미사일 한 발, 채프·플레어, 적을 찾는 동안, 하나 잡음, 다 잡음, 쏠 수 없음, 다시 채워짐, 유도탄을 끌어감
    { Osc a; Noise n(80),m(81); Band f,g; Low l; save(out,"swarm_fire",tail(make(0.75,[&](double t){ double u=std::max(0.0,t-0.03); return l(n(),320)*dec(t,26)*3.6+a.sin(120*dec(t,9)+46)*dec(t,14)*0.9+f(m(),900+2600*std::min(1.0,t*2.4),7200)*ramp(u,0.03)*dec(u,5.2)*0.9; }),0.7,0.22,2600,202)); }
    { Osc a; Noise n(82),m(83); Band f,g; Low l; save(out,"flare_fire",tail(make(1.5,[&](double t){ double pop=0; for(int k=0;k<6;k++){ double u=t-0.075*k; if(u>=0) pop+=dec(u,34)*ramp(u,0.001); } double u=std::max(0.0,t-0.08); return l(n(),420)*pop*3.2+f(n(),900,3800)*pop*0.8+g(m(),3000,9500)*ramp(u,0.08)*dec(u,2.6)*(0.45+0.12*std::sin(TAU*17*t)); }),0.8,0.2,3000,203)); }
    { Osc a,b; save(out,"tone_seek",loop(make(0.6,[&](double t){ double u=std::fmod(t,0.15); return (a.sin(620)*0.7+b.saw(310)*0.25)*ramp(u,0.004)*(u<0.06?1:dec(u-0.06,120)); }),0.0001),0.4,false); }
    { Osc a,b; save(out,"tone_lock",make(0.1,[&](double t){ return (a.sin(1245)+0.3*b.sin(2490))*ramp(t,0.002)*(t<0.06?1:dec(t-0.06,110)); }),0.45); }
    { Osc a,b; save(out,"tone_locked",make(0.36,[&](double t){ double hz=t<0.07?1245:1661; return (a.sin(hz)+0.3*b.sin(hz*2))*ramp(t,0.002)*(t<0.26?1:dec(t-0.26,60)); }),0.45); }
    { Osc a,b; save(out,"tone_deny",make(0.2,[&](double t){ double u=std::fmod(t,0.1); return (a.sq(196)*0.35+b.sin(196)*0.8)*ramp(u,0.003)*(u<0.06?1:dec(u-0.06,140)); }),0.42); }
    { Osc a,b,c; save(out,"tone_ready",make(0.36,[&](double t){ double u=std::max(0.0,t-0.09),w=std::max(0.0,t-0.18); return a.sin(659)*ramp(t,0.003)*dec(t,16)+(t>0.09?b.sin(988)*ramp(u,0.003)*dec(u,16):0)+(t>0.18?c.sin(1319)*ramp(w,0.003)*dec(w,14):0); }),0.4); }
    { Osc a,b; save(out,"tone_decoy",make(0.34,[&](double t){ double hz=1420*std::exp(-t*2.6)+380; return (a.sin(hz)+0.25*b.sin(hz*2))*ramp(t,0.003)*(t<0.2?1:dec(t-0.2,22)); }),0.45); }
    // 확성기: 하르벤은 빠르고 또렷한 목소리, 볼렌은 낮고 느린 목소리. 길이가 달라 겹칠 때마다 다르게 어긋난다
    save(out,"pa_harven",speaker(311,13.0,208,5.4,1.0,520,3300,1.12),0.6,false); save(out,"pa_volen",speaker(419,15.7,118,4.4,1.15,420,2700,0.94),0.6,false);
    { Noise n(321); Band f; Low l; Osc a,b; save(out,"pa_on",tail(make(1.35,[&](double t){ double v=l(n(),700)*dec(t,55)*3+f(n(),900,2600)*dec(t,30)*0.6; double e=std::pow(ramp(t-0.16,0.75),2.2)*(t<0.98?1:dec(t-0.98,38)); return v+(a.sin(1065+34*std::sin(TAU*0.8*t))*0.42+b.sin(2140+60*std::sin(TAU*0.8*t))*0.12)*e; }),0.7,0.22,1800,322),0.42); } // 전원이 들어오며 되먹임이 울다가 끊긴다
    // 버스 안의 다툼: 두꺼운 유리 너머로 두 목소리가 서로 말을 끊는다
    { Buf x=speaker(533,9.3,150,5.9,1.6,160,900,0.96),y=speaker(547,9.3,192,6.3,1.7,180,1000,1.08); Noise n(551); Low l,m; save(out,"quarrel_loop",make(9.3,[&](double t){ size_t k=std::min(x.size()-1,size_t(t*RATE)); double a=0.5+0.5*std::sin(TAU*t/3.1), b=0.5+0.5*std::sin(TAU*t/3.1+2.4); return m(x[k]*a+y[k]*b,620)+l(n(),160)*0.12; }),0.5,false); }
    // 콧노래: 입을 다문 목소리. 음과 음 사이가 미끄러지고, 마디마다 한 음이 틀린다(반음 남짓 낮거나 높다)
    { struct Note { double at,len,hz; }; const std::vector<std::vector<Note>> song={{{0,0.55,293.7},{0.6,0.3,329.6},{0.95,0.8,349.2},{1.8,0.8,307}},{{0,0.4,349.2},{0.45,0.4,392},{0.9,0.5,425},{1.45,1.1,392}},{{0,0.55,392},{0.6,0.5,349.2},{1.15,0.4,318},{1.6,1.0,293.7}},{{0,0.5,329.6},{0.55,0.5,349.2},{1.1,0.5,283},{1.7,1.3,293.7}}};
      for(size_t k=0;k<song.size();k++){ double ph=0,hz=song[k][0].hz; Noise n(70+unsigned(k)); Low mouth,mouth2; Band air; save(out,"hum_song_"+std::to_string(k+1),make(3.2,[&](double t){ double want=hz,e=0; for(auto& q:song[k]) if(t>=q.at&&t<q.at+q.len+0.12){ want=q.hz; double u=t-q.at; e=std::max(e,ramp(u,0.07)*std::clamp((q.len+0.12-u)/0.14,0.0,1.0)); }
        hz+=(want-hz)*(1-std::exp(-28.0/RATE)); double f=hz*(1+0.006*std::sin(TAU*5.1*t)*ramp(t,0.6)+0.003*std::sin(TAU*1.7*t+k)); ph+=f/RATE; double v=0; for(int h=1;h<=9;h++) v+=std::sin(TAU*ph*h)/std::pow(h,1.25); v=mouth2(mouth(v,620),900); return (v*1.5+air(n(),500,2400)*0.05)*e; }),0.5); } }
}
