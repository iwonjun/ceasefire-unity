#pragma once
// 5번 미션 「남의 기체」의 전장(CAMP 07 야간)과 정비고 실내를 배치한다.
// 모양은 GLB, 자리와 충돌은 JSON으로 나눠 낸다. 단위는 스터드이며 Unity 쪽에서 0.5를 곱한다.
#include "modules.hpp"
#include "camp_kit.hpp"
#include "wiring.hpp"

namespace mission05 {
using std::string;

struct Layout {
    Json nodes=Json::array(), solids=Json::array(), points=Json::object(), lights=Json::array();
    std::set<string> known;
    void learn(const Scene& s) { for (auto& [k,m] : s.meshes) known.insert(k); }
    // 이름이 같은 모듈의 부속(_Neon, _Mark 등)까지 함께 놓는다
    void put(const string& key, V p, double yaw=0) {
        bool any=false;
        for (const char* tail : {"","_Neon","_Mark","_Pal","_Pal_Neon","_Glass","_Floor","_Cut","_part2","_part3","_part4"}) if (known.count(key+tail)) {
            nodes.push_back({{"mesh",key+tail},{"pos",p.json()},{"yaw",yaw}}); any=true;
        }
        require(any,"Unknown module "+key);
    }
    void solid(const string& name, V p, V size, double yaw=0, const string& kind="wall") {
        require(size.x>0&&size.y>0&&size.z>0,"Bad collider "+name);
        solids.push_back({{"name",name},{"pos",p.json()},{"size",size.json()},{"yaw",yaw},{"kind",kind}});
    }
    void point(const string& name, V p, double yaw=0) { points[name].push_back({{"pos",p.json()},{"yaw",yaw}}); }
    void lamp(const string& kind, V p, V aim, const string& color, double power, double range, double angle, bool shadow=false) {
        lights.push_back({{"kind",kind},{"pos",p.json()},{"aim",aim.json()},{"color",color},{"power",power},{"range",range},{"angle",angle},{"shadow",shadow}});
    }
    void save(const fs::path& p, const string& name) const {
        Json j={{"name",name},{"unit",0.5},{"nodes",nodes},{"solids",solids},{"points",points},{"lights",lights}};
        string s=j.dump(1,' '); write_file(p,Bytes(s.begin(),s.end()));
        std::cout<<p.filename().string()<<","<<nodes.size()<<" nodes,"<<solids.size()<<" solids,"<<lights.size()<<" lights\n";
    }
};

inline void battlefield(const fs::path& data, const fs::path& out, const Scene& modulesScene) {
    using namespace modules;
    Layout L;
    L.learn(modulesScene);
    // 훈련장 배치를 그대로 읽되 북문 자리와 훈련용 표적, 가속 구간은 뺀다
    std::ifstream f(data/"training"/"Placement.csv"); string row; std::getline(f,row);
    int kept=0, dropped=0;
    while (std::getline(f,row)) {
        if (row.empty()||row[0]=='#') continue;
        std::replace(row.begin(),row.end(),',',' ');
        std::istringstream is(row); string k; V p; double yaw; is>>k>>p.x>>p.y>>p.z>>yaw;
        const bool north=std::abs(p.z+270)<0.1;
        bool skip = (north && k.rfind("TRN_Wall_Panel",0)==0 && std::abs(p.x)<16)
                 || (north && k=="TRN_Wall_Post" && std::abs(p.x)<21)
                 || (k=="TRN_Berm" && std::abs(p.x)<11)
                 || k=="TRN_TargetFrame" || k.rfind("TRN_Speed",0)==0 || k=="TRN_Course" || k=="TRN_Decal_Boost" || k.rfind("TRN_Firing",0)==0
                 || (k=="TRN_Hangar" && p.z<-300 && std::abs(p.x)<1);
        if (skip) { dropped++; continue; }
        camp::place(k,[&](const string& n){return L.known.count(n)>0;},[&](const string& n){L.nodes.push_back({{"mesh",n},{"pos",p.json()},{"yaw",yaw}});}); kept++;
    }
    std::cout<<"camp placement kept "<<kept<<" dropped "<<dropped<<"\n";

    // ---- 충돌: 훈련장과 같은 상자에서 북문만 연다
    L.solid("Floor",{0,-2,-120},{184,4,308},0,"floor");
    L.solid("FloorNorth",{0,-2.5,-324},{50,5,100},0,"floor");
    L.solid("WallSouth",{0,15,32},{188,60,4});
    L.solid("WallNorthW",{-56,15,-272},{70,60,4}); L.solid("WallNorthE",{56,15,-272},{70,60,4});
    L.solid("WallWest",{-92,15,-120},{4,60,308}); L.solid("WallEast",{92,15,-120},{4,60,308});
    L.solid("RoadWest",{-27,5,-324},{4,30,100},0,"fence"); L.solid("RoadEast",{27,5,-324},{4,30,100},0,"fence"); L.solid("RoadEnd",{0,5,-376},{60,30,4},0,"fence");
    L.solid("GateLine",{0,30,-271},{44,80,2},0,"player"); // 플레이어만 막는다
    L.solid("LaunchW",{-28,18,14},{5,36,5}); L.solid("LaunchE",{28,18,14},{5,36,5});
    L.solid("Platform",{55,9,-130},{34,18,34},0,"deck");
    L.solid("BermW",{-40,7,-258},{40,14,10}); L.solid("BermE",{40,7,-258},{40,14,10});
    L.solid("RepairBay",{-83,12,-110},{14,24,36}); L.solid("Ammo",{84,5,-178},{12,10,24}); L.solid("Pole",{-72,12,-180},{1.5,24,1.5});

    // ---- 무너진 북문
    const V gateAt(0,0,-270);
    L.put("CMP_Gate",gateAt); L.put("CMP_Road",gateAt+V(0,-0.02,-1));
    L.solid("GateW",{-22.5,17,-270},{6,34,9}); L.solid("GateE",{22.5,17,-270},{6,34,9});
    L.solid("GateRubbleW",{-17,1.6,-269},{7,3.2,13},0,"low"); L.solid("GateRubbleE",{17,1.6,-269},{7,3.2,13},0,"low");
    L.solid("GateLeaf",{-9.5,1.3,-255},{19,2.2,26},0,"low");
    L.solid("GateBeam",{12,28,-269.4},{19,6,6});
    L.solid("GateBeamW",{-13,32,-270},{18,5,6});

    // ---- 지킬 것과 엄폐물
    L.put("CMP_Generator",{0,0,-104}); L.solid("Generator",{0.4,5.5,-104},{21,11,9.6},0,"generator");
    struct Prop{const char* key; V p; double yaw; V size; double cy;};
    const Prop props[]={
        {"CMP_ContainerA",{-36,0,-176},9,{16.4,7.3,7.3},3.65},{"CMP_ContainerB",{-35.5,7.2,-176.4},4,{16.4,7.3,7.3},3.65},
        {"CMP_ContainerA",{-49,0,-168},82,{16.4,7.3,7.3},3.65},
        {"CMP_ContainerB",{30,0,-186},-28,{16.4,7.3,7.3},3.65},{"CMP_ContainerA",{62,0,-214},86,{16.4,7.3,7.3},3.65},
        {"CMP_ContainerB",{72,0,-206},80,{16.4,7.3,7.3},3.65},{"CMP_ContainerA",{-70,0,-226},12,{16.4,7.3,7.3},3.65},
        {"CMP_Barrier",{-13,0,-146},4,{11,4.4,3},2.2},{"CMP_Barrier",{12,0,-143},-7,{11,4.4,3},2.2},
        {"CMP_Barrier",{-3,0,-204},-10,{11,4.4,3},2.2},{"CMP_Barrier",{-54,0,-208},22,{11,4.4,3},2.2},
        {"CMP_Barrier",{40,0,-226},14,{11,4.4,3},2.2},{"CMP_Barrier",{26,0,-88},76,{11,4.4,3},2.2},{"CMP_Barrier",{-28,0,-64},-12,{11,4.4,3},2.2},
        {"CMP_Sandbag",{-18,0,-121},-8,{12.4,4,2.8},2},{"CMP_Sandbag",{18,0,-121},8,{12.4,4,2.8},2},{"CMP_Sandbag",{-24,0,-98},88,{12.4,4,2.8},2},
        {"CMP_Truck",{-52,0,-78},152,{8,9,23.6},4.5},
    };
    int n=0;
    for (auto& q : props) {
        L.put(q.key,q.p,q.yaw);
        L.solid(string(q.key)+"_"+std::to_string(++n),q.p+V(0,q.cy,0),q.size,q.yaw,q.size.y<5?"low":"wall");
    }
    L.put("CMP_RepairZone",{-60,0,-110});

    // ---- 바깥
    L.put("ENV_Terrain",{}); for (int i=0;i<6;i++) L.put("ENV_Forest"+std::to_string(i),{});
    std::mt19937 rng(77); auto rnd=[&](double lo,double hi){ return lo+(hi-lo)*std::uniform_real_distribution<double>(0,1)(rng); };
    int trees=0;
    for (int i=0;i<2000&&trees<230;i++) {
        double a=rnd(0,6.283), r=rnd(170,560), x=std::cos(a)*r, z=-130+std::sin(a)*r*1.15;
        if (std::abs(x)<142&&std::abs(z+130)<235) continue;
        if (std::abs(x)<44&&z<-250) continue;
        double y=camp::height(x,z); if (y>95) continue;
        L.put(i%2?"ENV_PineA":"ENV_PineB",{x,y-0.5,z},rnd(0,360)); trees++;
    }

    // ---- 자리
    L.point("start",{0,0.5,0},0);
    L.point("goal",{0,0,-134},0);
    L.point("generator",{0,5.5,-104});
    L.point("repair",{-60,0,-110});
    L.point("ally",{55,18.4,-130},0);
    for (V p : {V(-10,0,-318),V(9,0,-326),V(0,0,-350)}) L.point("wave1",p,180);
    for (V p : {V(-11,0,-316),V(11,0,-318),V(0,0,-334),V(6,0,-356)}) L.point("wave2",p,180);
    for (V p : {V(-30,0,-205),V(28,0,-210),V(0,0,-226),V(-58,0,-190),V(58,0,-186)}) L.point("hold",p,180);

    // ---- 조명. 비 오는 밤이라 투광등과 비상등만 켜져 있다
    const V mast[]={{-98,52,-60},{98,52,-60},{-98,52,-130},{98,52,-130},{-98,52,-200},{98,52,-200}};
    for (int i=0;i<6;i++) {
        const bool out_=(i==3); // 발전기가 약해 한 기는 꺼져 있다
        V p=mast[i]; double side=p.x<0?1:-1;
        if (!out_) L.lamp("spot",{p.x+side*3,50,p.z},{p.x+side*82,0,p.z-6},i%2?"#FFE2B8":"#D7E6FF",i==1?2200:2900,230,74,i==0||i==5);
    }
    L.lamp("spot",{0,36,-262},{0,0,-222},"#FFB765",1300,130,92,true);
    L.lamp("point",{-22.5,30.5,-264},{},"#FF7A3C",120,46,0);
    L.lamp("point",{0,13,-94},{},"#FFC070",85,50,0); L.lamp("point",{0,13,-114},{},"#FFC070",85,50,0);
    L.lamp("point",{12.5,6.2,-104},{},"#6FF5C8",70,30,0);
    L.lamp("point",{-68,17,-110},{},"#BFE9FF",260,64,0); L.lamp("point",{-60,3,-110},{},"#6FF5C8",80,38,0);
    L.lamp("point",{0,32,18},{},"#FFD9A8",260,72,0); L.lamp("point",{55,24,-114},{},"#8FD0FF",110,44,0);
    L.lamp("point",{84,30,-55},{},"#FFD9A8",200,60,0);
    L.lamp("point",{-40,22,-196},{},"#BFD4FF",300,80,0); L.lamp("point",{42,22,-206},{},"#FFD2A0",300,80,0); // 싸움이 벌어지는 북쪽 마당
    L.lamp("spot",{-8,16,-366},{0,0,-296},"#CFE0FF",1100,170,66);
    L.save(out/"Camp07.json","CAMP 07");
}

inline void hangarStage(const fs::path& out, const Scene& s) {
    Layout L; L.learn(s);
    L.put("HGR_Room",{}); L.put("HGR_Crane",{}); L.put("HGR_Clutter",{});
    L.put("HGR_Cradle",{0,0,-20}); L.put("HGR_Cradle",{-30,0,-22},0); L.put("HGR_Cradle",{30,0,-22},0);
    L.put("HGR_Bench",{-36,0,8},90); L.put("HGR_Bench",{15,0,-37},0); L.put("HGR_Bench",{-15,0,-37},0);
    L.put("HGR_Terminal",{39,0,6},-78);
    L.put("HGR_Crates",{30,0,14},-20); L.put("HGR_Crates",{-25,0,20},35); L.put("HGR_Crates",{41,0,-8},80);
    for (V p : {V(0,38,-8),V(-30,38,-8),V(30,38,-8),V(-15,38,14),V(15,38,14)}) L.put("HGR_Lamp",p);
    L.point("b2",{0,0.65,-20},180); L.point("b1a",{-30,0.65,-22},180); L.point("b1b",{30,0.65,-22},180);
    L.point("camera",{13,6.4,17},0); L.point("look",{-1,8.2,-20},0);
    L.lamp("spot",{0,29,-6},{0,3,-19},"#FFE3BD",760,70,80,true); L.lamp("spot",{-30,29,-8},{-30,2,-20},"#DCE6F5",470,64,76); L.lamp("spot",{30,29,-8},{30,2,-20},"#DCE6F5",420,64,76);
    L.lamp("spot",{-15,29,14},{-15,0,14},"#FFD9A8",620,60,96); L.lamp("spot",{15,29,14},{15,0,14},"#FFD9A8",560,60,96,true);
    L.lamp("spot",{16,24,24},{0,8,-20},"#DCE8FF",900,90,44);
    L.lamp("point",{36,11,5},{},"#4FD6E8",22,26,0); L.lamp("point",{0,15,-34},{},"#FF9A4A",60,44,0); L.lamp("point",{-36,22,-20},{},"#A9C4E6",70,60,0);
    // 좌석 아래 배선반. 정비고 아래 45m에 따로 두고 그 장면에서만 비춘다
    const V W(0,-90,0); L.put("WIR_Bay",W);
    L.put("WIR_Plug",W); L.put("WIR_Cable",W); L.put("WIR_Jaw",W); L.put("WIR_Pivot",W); L.put("WIR_Lamp",W+V(0,wiring::SOCKET_Y+2.34,0.05));
    L.lamp("spot",W+V(-5.5,4.2,13),W+V(0.4,-0.4,0.4),"#FFE2B8",46,40,58,true); L.lamp("spot",W+V(9,1.5,9),W+V(0,0,1),"#7FC4E8",15,34,70); L.lamp("point",W+V(-9,-2.5,5),{},"#FF9A4A",3,22,0); L.lamp("point",W+V(3,3.2,6),{},"#BFD4F0",1.6,22,0);
    L.save(out/"Hangar.json","정비고");
}

inline void generate(const fs::path& data, const fs::path& out) {
    Scene outside, inside;
    for (Scene* s : {&outside,&inside}) for (string t : {"TRM","ATL"}) for (string e : {"","_Normal","_MR"}) {
        auto p=data/"training"/(t+e+".png"); if (fs::exists(p)) s->images[t+e]=read_file(p);
    }
    camp::library(outside); camp::repairZone(outside); hangar::library(inside); wiring::bay(inside); wiring::moving(inside);
    outside.save(out/"Mission05.glb"); inside.save(out/"Hangar.glb");
    battlefield(data,out,outside); hangarStage(out,inside);
}
} // namespace mission05
