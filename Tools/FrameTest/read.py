import csv,sys,statistics as st
d=sys.argv[1]; R=list(csv.DictReader(open(d+'/perf.csv',encoding='utf8')))
f=lambda r,k: float(r[k])
T=[r for r in R if r['variant']=='typical']
if T:
    print('--- field maps (2560x1440, five mechs in view, all lamps on)'); print(f"{'map':13}{'typical fps':>12}{'worst fps':>10}{'gpu':>7}{'ms99':>7}  worst place   (load s)")
    for t in T:
        w=max((r for r in R if r['scene']==t['scene'] and r['variant']=='base'),key=lambda r:f(r,'gpu')); print(f"{t['scene']:13}{1000/f(t,'gpu'):12.0f}{1000/f(w,'ms'):10.0f}{f(w,'gpu'):7.2f}{f(w,'ms99'):7.2f}  {w['view']}   ({f(t,'ms'):.1f})")
for r in R:
    if r['variant']=='note': print('!! disturbed:',r['scene'])
print('--- views (2560x1440)')
print(f"{'scene':7}{'view':10}{'fps':>6}{'ms':>7}{'ms95':>7}{'ms99':>7}{'gpu':>7}{'main':>7}{'rend':>7}")
for r in R:
    if r['variant']=='base' and r['scene'] in ('hangar','camp'): print(f"{r['scene']:7}{r['view']:10}{1000/f(r,'ms'):6.0f}{f(r,'ms'):7.2f}{f(r,'ms95'):7.2f}{f(r,'ms99'):7.2f}{f(r,'gpu'):7.2f}{f(r,'cpuMain'):7.2f}{f(r,'cpuRender'):7.2f}")
for sc in dict.fromkeys(r['scene'] for r in R):
    V=[r for r in R if r['scene']==sc]
    i=next((i for i,r in enumerate(V) if r['variant']=='1080p'),None)
    if i is None: continue
    V=V[i-1:]; V=[r for r in V if r['view']==V[0]['view']]
    B=st.median(f(r,'gpu') for r in V if r['variant'].startswith('base')); print(f"--- {sc} {V[0]['view']}: base gpu {B:.2f} ms ("+', '.join(r['gpu'] for r in V if r['variant'].startswith('base'))+')')
    for r in V:
        if not r['variant'].startswith('base'): print(f"  {r['variant']:18}{f(r,'gpu'):7.2f}  saves {B-f(r,'gpu'):6.2f}   frame {f(r,'ms'):6.2f}  main {f(r,'cpuMain'):5.2f} render {f(r,'cpuRender'):5.2f}")
try:
    b=list(csv.DictReader(open(d+'/battle.csv',encoding='utf8'))); shots=(5,15,25,35); b=[r for r in b if min(abs(f(r,'time')-t) for t in shots)>0.15]; m=sorted(f(r,'ms') for r in b); n=len(m); low=m[int(n*.99):]
    print(f"--- battle: {n} frames, avg {1000*n/sum(m):.0f} fps, 1% low {1000*len(low)/sum(low):.0f} fps, 99% {m[int(n*.99)]:.2f} ms, worst {m[-1]:.1f} ms, over 16.7 ms: {sum(x>16.7 for x in m)}")
except FileNotFoundError: print('no battle.csv')
try: print(open(d+'/WARNING.txt',encoding='utf8').read())
except FileNotFoundError: pass
