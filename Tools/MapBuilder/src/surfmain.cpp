// 표면 재질만 따로 만든다. 맵을 고칠 때마다 다시 그리지 않으려고 나눴다: surfmain <출력> [이름]
#include "surfaces.hpp"
int main(int c,char** v){try{surf::generate(v[1],2048,c>2?v[2]:"");}catch(const std::exception& e){std::cerr<<e.what()<<"\n";return 1;}}
