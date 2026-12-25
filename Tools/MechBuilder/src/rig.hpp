#pragma once
#include "shape.hpp"
enum Model { RX, B1, R21, R22 };
struct Rig:Shapes {
    Model model;
    bool heavy,red,green;
    double height;
    Color base,accent,light;
    map<string,V> joints;
    string key(string j)const{
        string prefix=green?"MK_":"MK2_",suffix=green?"_Heavy_01":"";
        if(j=="HeadLight")return prefix+"Head"+suffix+"_Neon";
        if(j.rfind("Vent",0)==0)return prefix+"Back_"+j;
        for(string s:{"Hip","Knee","Ankle"})if(j.rfind(s,0)==0)return prefix+"Legs"+suffix+"_"+j;
        if(j.rfind("Elbow",0)==0||j.rfind("Wrist",0)==0)return prefix+"Arm"+j.back()+suffix+"_"+j;
        return prefix+j+suffix;
    }
    V at(string j)const{return joints.at(key(j));}
    V start(string j){V p=at(j);part(key(j),p);return p;}
    Rig(Model id,fs::path art):model(id),heavy(id==R22),red(id==R21),green(id==B1) {
        height=green?10.4:red?9.2:heavy?9:9.6;
        base=green?0x75845d:red?0x9e2036:heavy?0x44505f:0x303239;
        accent=green?0x70503d:red?0x24242e:heavy?0xbd8839:0x8a2636;
        light=green?0x42e5ef:id==RX?0xff3455:0xff9a20;
        if(green||id==RX){
            auto b=read_file(art/(green?"B1/B1_R08.glb":"B2/B2_R04.glb"));
            uint32_t n;require(b.size()>20,"GLB header");memcpy(&n,&b[12],4);
            require(n<=b.size()-20,"GLB JSON size");
            auto glb=Json::parse(b.begin()+20,b.begin()+20+n);
            for(auto& node:glb.at("nodes")){
                auto& p=node.at("translation");
                joints[node.at("name").get<string>()]={p[0].get<double>(),p[1].get<double>(),p[2].get<double>()};
            }
        } else {
            auto put=[&](string name,V a,V b){joints[key(name)]=red?a:b;};
            put("Core",{0,5.9,0},{0,5.2,0});
            put("Head",{0,8,-.7},{0,7.4,-.5});
            joints[key("HeadLight")]=at("Head");
            put("Legs",{0,5.36,0},{0,4.55,0});
            put("Back",{0,7,.8},{0,6.5,1});
            for(int s:{-1,1}){
                string l=s<0?"L":"R";
                put("Hip"+l,{s*.72,5.1,0},{s*1.25,4.3,0});
                put("Knee"+l,{s*.95,3.9,-.75},{s*1.5,2.9,-.1});
                put("Ankle"+l,{s*.95,1.9,.95},{s*1.55,.95,0});
                put("Arm"+l,{s*1.45,7.4,0},{s*2.3,6.8,0});
                put("Elbow"+l,{s*1.85,5.95,.1},{s*3.0,5.2,.1});
                put("Wrist"+l,{s*1.95,4.4,-.3},{s*3.1,3.6,-.3});
                joints[key("Shoulder"+l)]=at("Arm"+l);
                put("Vent"+l,{s*.56,7,1.45},{s*.51,5.8,1.8});
            }
        }
    }
    void body();
    void legs(int s,string l);
    void arms(int s,string l);
};

