#pragma once
#include "rig.hpp"
void Rig::body(){
    double a=at("ArmR").y,w=heavy?2.14:green?1.69:red?1.31:1.55;
    double h=at("HipR").y;
    start("Core");
    plate({0,(h+a)/2,0},{w*1.17,a-h,1.29},black,.83);
    plate({0,a-.25,0},{w*1.48,1.69,heavy?2.42:1.82},red?accent:base,1.28);
    plate({0,a-.46,heavy?-1.2:-.94},{w*.54,1.35,.42},red?base:green?0x43503b:base,1.52,{0,0,-.16});
    if(green){
        plate({-.89,a+.285,-1.26},{.62,.36,.11},base);
        mark07({-.89,a+.285,-1.325},.67);
    }
    if(model==RX)plate({0,a,-1.2},{1.35,.117,.075},light);
    if(heavy){
        rod({0,5.08,0},{0,5.44,0},1.54,iron);
        rod({0,5.14,0},{0,5.23,0},1.58,steel);
    }
    for(int s:{-1,1}){
        V p(s*w*.59,a-.21,heavy?-1.02:-.81);
        plate(p,{w*.66,1.43,.77},red?black:base,1.11,{s*.14,0,-.24});
        grille(p+V(s*.11,-.02,-.44),heavy?.81:.55,.55);
        piston({s*w*.44,h+.39,-.67},{s*w*.54,a-.93,-.68},.147);
        for(int j:{-1,1})rod(p+V(.26*j,.48,-.48),p+V(.26*j,.48,-.52),.039,steel,0,8);
    }
    // Ribbed lower torso and raised neck protection, fixed to the core.
    for(int i=0;i<3;i++){
        double t=(a-h-1.48)/3;
        plate({0,h+.47+t*(i+.5),0},{w*1.23,t*.78,1.37},i==1?iron:black,.91);
    }
    plate({0,a+.51,0},{w*1.44,.43,1.55},base,.86);
    if(heavy){
        plate({0,7.65,-.21},{2.78,.83,1.93},base,.83);
        plate({0,7.97,-.29},{2.31,.22,1.89},accent);
    }
    start("Head");
    double y=height-(heavy?.51:red?.71:.95);
    double z=heavy?-.53:red?-.53:-.26;
    rod({0,a+.27,z},{0,y, z},.42,iron);
    plate({0,y,z},{heavy?1.63:1.29,heavy?1.02:1.13,1.28},base,.88,{0,0,.08},.29);
    plate({0,y+(heavy?.28:.16),z-.49},{1.24,.18,.69},base,.92);
    for(int s:{-1,1})rod({s*.52,y,z},{s*.704,y,z},.23,iron);
    plate({0,y-.07,z-.57},{1.17,.47,.31},black,1.03);
    if(heavy)plate({0,y-.44,z},{2.08,.31,1.63},accent,1.08);
    else{
        plate({0,y-.35,z-.68},{.38,.42,.28},iron,1.26);
        if(red)rod({.29,y+.2,z},{.92,height-.016,z},.105,black,.0203);
        else {
            rod({-.56,y,z},{-.56,height,z},.036,iron);
            plate({.6,y+.02,z-.43},{.34,.39,.46},iron);
            rod({.6,y+.02,z-.66},{.6,y+.02,z-.72},.118,light);
        }
    }
    start("HeadLight");
    if(heavy)for(int j=-1;j<=1;j++)rod({.35*j,y,z-.73},{.35*j,y,z-.79},j?.113:.164,light);
    else plate({0,y-.03,z-.733},{.94,.14,.063},light,1.11);
    start("Legs");
    plate({0,h+.18,0},{w*1.5,.86,1.5},iron,1.1);
    for(int s:{-1,1}){
        plate({s*w*.49,h+.07,-.85},{w*.78,1.03,.46},green?accent:base,.74,{-.09*s,0,.26});
        plate({s*w*.91,h,0},{.52,1.07,1.44},green?accent:base,.85,{-.19*s,0,.03});
        if(model==RX)for(double dz:{-.32,.21})plate({s*w*1.09,h,dz},{.18,.61,.27},yellow);
        if(!red)for(int j=0;j<(heavy?2:1);j++)jet({s*(.58+.44*j),h-.2,.67},{0,-1,.35},.19);
    }
    for(int s:{-1,1})plate({s*w*.51,h+.06,.84},{w*.77,.91,.36},green?accent:base,.87,{0,0,-.21});
    start("Back");
    plate({0,a-.24,1.14},{2.35,1.95,.95},iron);
    for(int s:{-1,1}){
        if(green){
            rod({s*.81,a-.44,1.53},{s*.81,a+1.56,1.53},.49,base);
            for(double u:{-.22,1.23})rod({s*.81,a+u,1.53},{s*.81,a+u+.14,1.53},.525,black);
            jet({s*.55,a-.9,1.51},{0,-.55,1},.42);
        }
        if(heavy){
            for(int k=0;k<8;k++)plate({s*(.67+k*.225),a-.12+.064*k,1.46},{.202,.41,.46},k%2?steel:iron);
        }
    }
    if(heavy)rod({-.81,a-.1,1.68},{.81,a-.1,1.68},.84,iron);
    if(!green)for(int s:{-1,1}){
        start(s<0?"VentL":"VentR");
        double b=heavy?5.84:a-.75;
        jet({s*.56,b,1.56},{0,-.14,1},.45);
        if(red)jet({s*.56,b+.93,1.56},{0,0,1},.45);
        if(model==RX){
            plate({s*.92,a+.11,1.64},{.61,1.65,.34},base);
            for(int j=0;j<7;j++)plate({s*.92,a-.51+j*.2,1.83},{.49,.08,.14},steel);
            jet({s*.87,b-.49,1.36},{0,-1,1},.21);
        }
    }
}
