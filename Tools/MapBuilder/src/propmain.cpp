// 소품 전용 그림 장과 시범 모양만 따로 만든다: propmain <출력> [mesh|bags]. 맵 생성기와 섞지 않아 다른 맵의 결과는 그대로다
#include <atomic>
#include "propmesh.hpp"
#include "bags.hpp"
int main(int c,char** v){try{if(c>2&&std::string(v[2])=="bags")bags::generate(v[1]);else props::generate(v[1],c<3);}catch(const std::exception& e){std::cerr<<e.what()<<"\n";return 1;}}
