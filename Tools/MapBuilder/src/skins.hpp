#pragma once
// 예전 그림 칸 이름을 실사 재질로 바꾸는 표. 이름 → 재질 층, 바탕색, 되풀이 배율, 녹(0~1)
#include "surfaces.hpp"

namespace kit {
using std::string; using std::vector;
struct Skin{int layer=surf::Paint;uint32_t tint=0x808080;double scale=1,rust=.25;bool world=false;}; // world: 월드 좌표로 투영한다(넓은 바닥, 바위)
using Skins=std::map<string,Skin>;
inline int layerOf(const string& n){for(int k=0;k<surf::Count;k++)if(n==surf::info(k).name)return k;throw std::runtime_error("Unknown surface "+n);}
// "이름 층 색 [x배율] [r녹] [w]" 를 쉼표로 이어 적는다. 층을 = 로 쓰면 앞의 것과 같다
inline void skins(Skins& to,const string& spec){
    std::istringstream all(spec);string item,last="Paint";while(std::getline(all,item,',')){std::istringstream is(item);string n,l,c,x;if(!(is>>n>>l>>c))continue;if(l=="=")l=last;last=l;Skin s;s.layer=layerOf(l);s.tint=(uint32_t)std::stoul(c,nullptr,16);s.rust=s.layer==surf::Paint||s.layer==surf::Corrug||s.layer==surf::Panel?.35:.2;while(is>>x){if(x[0]=='x')s.scale=std::stod(x.substr(1));else if(x[0]=='r')s.rust=std::stod(x.substr(1));else if(x[0]=='w')s.world=true;}to[n]=s;}
}
// "Paint 5B6A74 r.5" 처럼 재질을 그 자리에서 적은 이름
inline const Skin& inlineSkin(const string& spec){static Skins memo;auto i=memo.find(spec);if(i!=memo.end())return i->second;Skins t;skins(t,"x "+spec);if(!t.count("x"))throw std::runtime_error("Bad surface "+spec);return memo[spec]=t.at("x");}
// 되풀이 재질(맵이 직접 만든 _T 장)의 짝
inline const char* SHEET_SKINS=
 "RDG_Rock_T Rock A88E70 w,RDG_RockD_T Rock 86745F w,RDG_Sand_T Sand BFA680 w,RDG_Gravel_T Gravel A08F75 w,RDG_Road_T Earth 8E7C62 w,RDG_Conc_T Form 9E9A8F,RDG_Metal_T Corrug 868B8A r.7,RDG_Rust_T Rust FFFFFF,RDG_Dish_T Panel C4C2B8 r.5,RDG_Far_T Rock 8D8F92 x4 w,RDG_Straw_T Needle B39A64,RDG_Bag_T Canvas 8F8061 w,RDG_Snow_T Snow DDE4EA w,"
 "PLT_Shell_T Form AAA9A2,PLT_Wall_T Form 9F9F98,PLT_Fill_T Corrug 74786F x.5,PLT_Floor_T Slab 8C8C86 w,PLT_Glow_T Paint FFA640,PLT_Gravel_T Gravel 878174 w,PLT_Panel_T Panel A0A4A4,PLT_Pipe_T Galv A6A9A7 w,PLT_Road_T Asphalt 5C5F61 w,PLT_Rust_T Rust FFFFFF,PLT_Soil_T Earth 6E624F w,PLT_Water_T Glass 1D2F33 w,"
 "CMP_Earth_T Earth 6C5F4C w,CMP_Tarp_T Canvas 5F6350";
inline Skins& sheetSkins(){static Skins s=[]{Skins t;skins(t,SHEET_SKINS);return t;}();return s;}
inline const char* CITY_SKINS=
 "brickA Brick 9A6350,brickB Brick AE9474,stone Block AFA692,panel Form A0A19D,plaster Plaster C4B69B,roofing Roof 66696A,corrA Corrug 8296A2,corrB Corrug 93583F,"
 "asphalt Asphalt 5C5E60 w,walk Paver A09F99 w,plaza Paver AFA48F x1.5 w,dirtg Earth 82705A w,slab Slab 9A9A96 w,cover Panel 6E7376 x.5,tread Tread 7B8084,planks Wood 8D6E4C x.6,armor Panel 666B52 x.5,"
 "leafA_ Needle 5F7A3E,leafB_ Needle 4C6B33,leafC_ Needle 74904C,worn Conc BFBDB4,tarpc Canvas 75735A,"
 "white Paint CFCEC7,offwhite Paint B8B5A9,stone1 Conc AFA692,stoneD Conc 8B8577,conc Conc 9E9E99,concD Conc 767774,concL Conc AAAAA3,dark Paint 35383D,frame Paint 464B51,frameL Paint 717880,steel Galv 9AA0A5,black Paint 1E2023,glass Glass 26333B,glassL Glass 45565F,roof Roof 66696A,roofD Roof 505355,"
 "brick Conc 966552,brickD Conc 684639,tan Plaster B29B7C,cream Plaster BFB398,sage Paint 87957F,slate Paint 5E6B76,navy Paint 35434F,wine Paint 743C38,rust Rust FFFFFF,rustD Rust B8B0A8,wood Wood 96744F,woodD Wood 654C36,caution Paint D9982E r.5,orange Paint BC6C30 r.5,crane Paint C99632 r.5,red Paint 99413A,"
 "olive Paint 666C52,oliveD Paint 494F3D,oliveL Paint 7D8364,sand Canvas A3946F,sandD Canvas 83765B,tarp Canvas 74735A,tire Rubber 232425,hub Steel 7E8488,busA Paint BE9540,busB Paint 56758A,busW Paint CDCCC4,lampOff Glass C9C2AE,leafA Needle 5F7A3E,leafB Needle 4C6B33,leafC Needle 74904C,bark Wood 5E4A39 x.5,soil Earth 5E4E3D,dirt Earth 82705A,hedge Needle 506B3E,"
 "copper Paint 648A79 r0,gold Steel C39C55,clock Paint E4DFD0,paint Asphalt C9C7BE x1 w,paintY Asphalt C69A3C w,asph Asphalt 616466 w,asphD Asphalt 505356 w,curb Conc A19E95,warm Paint FFE6C2,amber Paint FFA640,signG Paint 43695A,signB Paint 415D7A,plum Paint 604A5F,stoneP Block AFA692";
inline const char* FACTORY_SKINS=
 "corrA Corrug 879298,corrB Corrug 7E4B34 r.6,corrC Corrug 6A7F78 r.5,plate Panel 5F4F48 r.8,brick_ Brick 87594A,panel Form 9C9D97,fire_ Brick A98556 x1.15,roofing Corrug 646B70 x1.2,slab Slab 8C8D86 w,asphalt Asphalt 5B5E61 w,floorp Tread 70767B w,pave Setts 77675A w,ballast Gravel 7D756B w,tread Tread 767C81,cover Panel 7E8486 x.5,planks Wood 85674A x.6,grating Tread 4A4F53,armor Panel 7F868B x.5,coilw Steel A4ABB0,lagw Galv A9A79E,brickw Brick 87594A,stripe1 Paint DDA33A,tarpc Canvas 6F6E58,worn Conc BFBDB4,"
 "white Paint CBCAC1,offwhite Paint B5B2A6,conc Conc 97978F,concD Conc 70716C,concL Conc A7A69D,dark Paint 33363A,black Paint 1D1F21,frame Paint 454A4F,frameL Paint 6D747B,steel Galv 99A0A5,soot Rust 5E4A42 r.9,sootD Rust 40342E r.9,oxide Paint 7E4F37 r.8,oxideD Paint 5B3B2B r.8,rust Rust FFFFFF,side Corrug 879298,sideD Paint 636D74,sage Paint 6C7D77,sageD Paint 4E5D58,sageL Paint 889891,"
 "crane Paint C3912E r.5,craneD Paint 8B6826 r.5,caution Paint D2972F r.5,orange Paint B2693A r.5,red Paint 92463B,redD Paint 6D352E,blue Paint 4B6781,blueD Paint 35495F,green Paint 596F52,greenD Paint 414F3C,pipe Paint 84614F r.6,pipeL Paint A08069 r.6,lag Galv B5B2A8,lagD Galv 8E8B82,brass Steel C2A057,brick Conc 85594A,brickD Conc 5F3F36,fire Conc A8855E,fireD Conc 81644A,stone Conc 9C9688,glass Glass 28343B,glassL Glass 4B5C64,"
 "wood Wood 8F7050,woodD Wood 614C39,tarp Canvas 6D6D58,tire Rubber 232425,hub Steel 7E8488,coil Steel A2A9AE,coilD Steel 7F868C,paint Slab C6C4BA w,paintY Slab C2963A w,asph Asphalt 5D6063 w,asphD Asphalt 4D5053 w,slag Gravel 463F3A,gravel Gravel 7D756B,roof Roof 656C6F,warm Paint FFE6C2,molten Paint FF8A2B,amber Paint FFA640,signG Paint 43695A,signB Paint 415D7A,lamp Paint EADFC8";
// CAMP 07의 색 이름(modules.hpp Cell과 같은 순서)
inline const Skin& campSkin(int cell){static const vector<Skin> t=[]{Skins s;skins(s,"Navy Paint 303B45,White Paint CDCEC8,Orange Paint CB6A25 r.45,Panel Panel 969A98 x.75,Slate Paint 57656F,Dark Paint 23292E,Tile Slab 878986 w,Blue Paint 47596A,Concrete Form 969791 x.7,Iron Steel 6A7074,Cream Paint FFE6C2,Amber Paint FFA640,Moss Panel 6F7768 x.6,WornTile Slab 7E807D w,Pale Panel B2B6B2 x.7,Grill Tread 4B5155");vector<Skin> v;for(const char* n:{"Navy","White","Orange","Panel","Slate","Dark","Tile","Blue","Concrete","Iron","Cream","Amber","Moss","WornTile","Pale","Grill"})v.push_back(s.at(n));return v;}();return t.at(cell);}
}
