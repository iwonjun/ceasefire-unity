#pragma once
#include "rig.hpp"
void Rig::legs(int s,string l){
    V h=start("Hip"+l),k=at("Knee"+l),a=at("Ankle"+l);
    double w=heavy?1.56:green?1.27:red?.97:1.13;
    rod(h,k,w*.4,black);
    plate((h+k)*.5,{w,h.y-k.y,1.21},red?iron:base,1.08,V(h.x-k.x,0,h.z-k.z));
    start("Knee"+l);
    rod(k-V(w*.61,0,0),k+V(w*.61,0,0),.43,iron);
    rod(k+V(s*w*.61,0,0),k+V(s*w*.65,0,0),.32,steel);
    plate(k+V(0,0,-.54),{w*.91,.87,.65},red?base:accent,red?.48:1.05,{0,0,-.18});
    V mid=(a+k)*.5;double len=k.y-a.y;
    plate(mid,{w*1.31,len-.08,1.58},base,heavy?.93:.69,V(k.x-a.x,0,k.z-a.z));
    plate(mid+V(0,0,-.79),{w*.74,len*.75,.29},model==RX?accent:base,.77,V(k.x-a.x,0,k.z-a.z)*.75);
    for(int t:{-1,1}){
        V off(w*.25*t,0,.79);
        piston(a+off,k+off,.108);
        if(!heavy&&!red)plate(mid+V(0,len*.15*t,.88),{.79,.51,.42},iron);
        if(!heavy&&!red)plate(mid+V(0,len*.15*t,1.11),{.63,.33,.1},black);
    }
    if(red)jet(mid+V(s*.47,0,.26),{s*1.,.08,.38},.355);
    start("Ankle"+l);
    V f(a.x,0,red?-.11:a.z);
    rod(a-V(w*.53,0,0),a+V(w*.53,0,0),.37,steel);
    rod(a,f+V(0,.48,0),w*.35,iron);
    if(red){
        plate((a+f)*.5+V(0,.36,0),{.85,1.49,1.11},base,1.13,{0,0,.93});
        for(int t:{-1,1})piston(f+V(.43*t,.46,0),a+V(.43*t,0,0),.095);
    }
    plate(f+V(0,.83,.09),{w*1.16,.45,1.38},base,.8);
    Color shoe=green?accent:base;
    plate(f+V(0,.18,-.26),{w*1.33,.36,2.41},black);
    plate(f+V(0,.53,-.33),{w*1.29,.59,2.27},shoe,.86,{0,0,.37});
    for(int t=-1;t<=1;t++)plate(f+V(w*.38*t,.44,-1.07),{w*.36,.48,.97},model==RX&&t==0?accent:shoe,.83,{0,0,.19});
    if(heavy){
        jet(f+V(0,.68,.79),{0,0,1},.42);
        for(int j=0;j<9;j++)plate(f+V(0,.17,-1.34+.27*j),{w*1.37,.28,.205},iron);
    }
}
void Rig::arms(int s,string l){
    V u=start("Arm"+l),e=at("Elbow"+l),r=at("Wrist"+l);
    double w=heavy?1.29:green?1.06:.94;
    rod(u,e,.31*w,black);
    plate((u+e)*.5,{w*.78,(u.y-e.y)*.74,.78},iron,.94,V(u.x-e.x,0,u.z-e.z)*.74);
    piston(u+V(0,0,-.39),e+V(0,0,-.39),.16);
    start("Shoulder"+l);
    V p=u+V(s*(green?.83:heavy?.27:.49),.05,0);
    Color shell=red||heavy?base:accent;
    plate(p,{heavy?2.02:1.96,heavy?1.74:1.57,1.96},shell,red?1.11:.93,{s*(red?.49:.13),0,0});
    for(int t:{-1,1}){
        V v=p+V(.56*t,.53,-.984);
        rod(v,v+V(0,0,-.04),.046,steel,0,8);
    }
    if(red){
        plate(p+V(s*.26,.71,0),{1.72,.38,1.42},base,.73,{s*.49,.0,0});
    }
    if(green)grille(p+V(0,0,-1),.95,.43);
    if(model==RX){
        for(double dy:{-.41,.36})plate(p+V(0,dy,-.98),{1.34,.078,.13},iron);
        if(s>0)mark07(p+V(0,0,-1.002),1.16);
        if(s<0)plate(p+V(0,0,-1.01),{.29,1.23,.045},yellow,1,{-.73,0,0});
        jet(p+V(s*.68,-.52,.75),{0,-1,.7},.18);
    }
    if(heavy||red){
        V c=p+V(0,0,-.98);
        rod(c+V(0,0,.11),c-V(0,0,.19),heavy?.74:.59,black,0,8);
        int n=heavy?6:4;
        for(int j=0;j<n;j++){
            double t=6.28318530718*(j+.5)/n;
            V v=c+V(cos(t),sin(t),0)*(heavy?.47:.335),d(0,0,heavy?-2.58:-.28);
            rod(v,v+d,.172,steel);
            rod(v+d,v+d+V(0,0,-.027),.128,black);
        }
        if(heavy)for(double z:{-.58,-2.27})rod(c+V(0,0,z),c+V(0,0,z-.18),.69,iron);
    }
    start("Elbow"+l);
    rod(e-V(.46,0,0),e+V(.46,0,0),.32,steel);
    V mid=(e+r)*.5;
    plate(mid,{w*.93,e.y-r.y,1.05},base,1.14,V(e.x-r.x,0,e.z-r.z));
    plate(mid+V(0,0,-.52),{w*.74,1.03,.21},heavy?iron:base,.77,V(e.x-r.x,0,e.z-r.z)*.56);
    if(model==RX)rod(r+V(s*.38,0,0),r+V(s*.56,0,0),.155,light);
    if(red&&s==1){
        for(int j:{-1,1}){
            V a=mid+V(.56*j*.36,0,-.66);
            rod(a,a+V(.04,-1.92,-.58),.155,iron);
            rod(a,a+V(0,-.52,-.16),.19,brass);
        }
    }
    if(red&&s==-1){
        V c=mid+V(-.43,-.44,-.83);
        plate(c,{.83,3.54,.62},base,1.65,{-.15,0,-.14});
        plate(c+V(0,0,-.31),{.64,3.27,.12},black,1.74,{-.15,0,-.13});
    }
    start("Wrist"+l);
    plate(r+V(0,-.32,0),{.74,.69,.67},iron);
    int count=green?3:4;
    for(int j=0;j<count;j++){
        V v=r+V(0,-.84,(j-(count-1)*.5)*.184);
        plate(v,{.29,.48,.168},black,.9,{s*.11,0,0});
        plate(v+V(-s*.14,-.24,0),{.39,.19,.16},iron);
    }
    plate(r+V(-s*.32,-.51,-.31),{.24,.51,.24},black);
}
