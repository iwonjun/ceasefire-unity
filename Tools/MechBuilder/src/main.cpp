#include "body.hpp"
#include "limbs.hpp"
int main(int argc,char**argv){
    try{
        fs::path art=argc>1?argv[1]:"../../Art/Generated";
        const string names[]={"RX-02","B1","R-21","R-22"};
        for(Model id:{RX,B1,R21,R22}){
            Rig r(id,art);
            r.body();
            for(int s:{-1,1}){
                string side=s<0?"L":"R";
                r.legs(s,side);
                r.arms(s,side);
            }
            require(r.pivots.size()==(id==B1?19:21),"Joint count");
            r.save(art/"Mechs"/(names[id]+".glb"),r.height);
        }
    }catch(const exception& e){cerr<<e.what()<<"\n";return 1;}
}
