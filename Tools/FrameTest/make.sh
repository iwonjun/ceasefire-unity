#!/bin/bash
# 사용: Tools/FrameTest/make.sh   프레임을 잴 실행 파일을 만든다. 게임은 실행하지 않는다.
# 원본은 고치지 않는다. 옆 폴더 CFPerf에 사본을 두고 거기에만 측정 코드를 넣어 CFPerf/Build/Perf에 만든다.
set -e; H="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$H/../.." && pwd)"; W="$(dirname "$R")/CFPerf"
if tasklist | grep -qiE "^unity.exe"; then echo "Unity가 켜져 있다. 끝난 뒤에 다시 한다."; exit 9; fi
mkdir -p "$W/Unity/Logs"; robocopy "$(cygpath -w "$R/Unity")" "$(cygpath -w "$W/Unity")" //E //MT:16 //NFL //NDL //NJH //NJS //NP //XD Logs Temp ScriptAssemblies Bee PlayerDataCache BurstCache //XF ArtifactDB-lock SourceAssetDB-lock ilpp.pid || [ $? -lt 8 ]
cp "$R/unity.sh" "$W/"; cp "$H/PerfRun.cs" "$H/PerfFields.cs" "$W/Unity/Assets/Game/Scripts/Core/"; cp "$H/PerfBuild.cs" "$W/Unity/Assets/Game/Editor/"
python - "$(cygpath -m "$W")/Unity/Assets/Game/Shaders/Surface.hlsl" <<'P'
import sys
p=sys.argv[1]; s=open(p,encoding='utf8',newline='').read(); a="    SurfaceOut o; int layer = (int)(i.ex.x + 0.5)"; assert s.count(a)==1, "Shade()의 첫 줄이 바뀌었다"
s=s.replace(a,"    SurfaceOut o; UNITY_BRANCH if (_SurfDebug < -0.5) { o.albedo = i.tint.rgb * _BaseColor.rgb; o.emission = i.tint.rgb * _Glow; o.metal = 0; o.rough = 0.6; o.ao = i.ex.z; o.n = normalize(i.n); return o; } // 무늬 없는 표면: 무늬에 드는 시간을 잴 때만\n    int layer = (int)(i.ex.x + 0.5)"); open(p,'w',encoding='utf8',newline='').write(s)
P
cd "$W"; ./unity.sh import -quit; ./unity.sh perf -quit -executeMethod Ceasefire.EditorTools.PerfBuild.Make
# 전장 맵을 만들 때 정한 시점
cd "$R/Art/Generated/Field"; python - "$(cygpath -m "$W")/Build/Perf/views.csv" <<'P'
import glob,json,sys
with open(sys.argv[1],'w',encoding='utf8',newline='\n') as o:
    for p in sorted(glob.glob('*.json')):
        for v in json.load(open(p,encoding='utf8'))['look']['views']: o.write(';'.join([p[:-5],v['name']]+[str(x) for x in v['from']+v['to']]+[str(v.get('fov',65))])+'\n')
P
