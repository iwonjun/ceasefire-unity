"""data.py로 지시서(README_KO.md)와 화면을 만든다. python build.py"""
import html, itertools, os, re, sys, urllib.parse
from data import MECHS, AVOID
sys.stdout.reconfigure(encoding='utf8'); HERE = os.path.dirname(os.path.abspath(__file__)); DST = 'C:/Users/lee09/Documents/Codex/2026-12-28/new-chat/outputs'
RULE = ['**새로 시작한다.** 앞서 만든 그림과 건담 도감 시트는 첨부하지 않고 참고하지도 않는다.', '**세 작품에서 원리를 하나씩만 가져와 섞는다.** 겉모양이 아니라 비율, 구조, 움직임, 분위기를 가져온다. 어느 한 작품의 기체로 알아보이면 실패다.', '**「더할 개성」이 가장 먼저 눈에 들어와야 한다.** 참고 작품보다 이것이 우선이다.', '**실루엣부터 정한다.** 검게 칠해도 다른 11종과 구분되어야 한다.', '**팔 둘, 다리 둘로 서고 걷는다.** 받침다리와 날개판은 덧붙인 장비로 다룬다. 게임의 움직임에 쓰기 위해서다.', '**지정하지 않은 세부는 역할에 맞게 정한다.** 기능 없는 장식은 넣지 않는다.']
BAN = '피할 것: ' + ', '.join(AVOID) + '.'
SIL = '아래 12종의 전신 실루엣을 한 장에 그려 줘. 가로 6칸, 세로 2줄, 흰 배경에 검은색으로만 채운 정면 모습이고 칸마다 이름을 적는다. R-7은 다른 기체보다 세 배 크다는 것을 작은 비교 표시로 나타낸다. 안쪽 선은 그리지 않는다. 서로 비슷해 보이는 둘이 있으면 더 다르게 고친다.\n\n' + '\n'.join(f"- {m['id']} {m['name']}: {m['shape']}. {m['form']}." for m in MECHS)
HERO = '방금 고른 설정화의 기체를 그대로 써서 대표 일러스트를 한 장 그려 줘. 비스듬한 앞모습, 전신, 「더할 개성」이 가장 잘 드러나는 순간. 배경은 옅은 회색으로 비우고 글자와 로고는 넣지 않는다.'
def prompt(m):
    r = '\n'.join(f'- {a}의 {b}: {c}' for a, b, c in m['refs'])
    return f"""새 메카 「{m['id']} {m['name']}」의 설정화를 그려 줘. 한마디로 「{m['shape']}」이다.

역할: {m['role']}.
실루엣: {m['form']}.

참고할 다른 메카 (원리만 하나씩 가져와 섞는다)
{r}
함께 볼 실물: {m['real']}.

더할 개성 (가장 중요): {m['idea']}.
색: {m['color']}.

세 참고 가운데 어느 하나로 알아보이지 않는 새 디자인이어야 한다. 팔 둘, 다리 둘로 서고 걷는다. 지정하지 않은 세부는 역할에 맞게 정한다.
{BAN}

그림 형식: 같은 기체를 앞, 뒤, 왼쪽, 오른쪽에서 본 네 방향 설정화 한 장. 가로 16:9, 흰 배경, 원근 없음, 같은 키, 전신. 선이 또렷한 메카닉 설정화 그림체. 글자, 로고, 배경, 사람은 넣지 않는다."""
STEP = ['**실루엣 12종**을 먼저 한 장으로 뽑아 서로 달라 보이는지 확인한다.', '기체 프롬프트를 하나씩 쓴다. **그림은 첨부하지 않는다.** 건담 시트나 지난 그림을 넣으면 다시 비슷해진다.', '후보를 여러 장 볼 때는 끝에 `같은 개성을 지키고 실루엣이 서로 다른 후보 3장`을 덧붙인다.', '마음에 드는 설정화를 고른 뒤 대표 일러스트를 뽑는다.']
L = ['# 「정전」 기체 12종 디자인 지시서 v3', '', '지난 결과는 건담 기체와 너무 닮았고, 12종이 모두 같은 몸이라 서로도 비슷했다. 이번에는 기체마다 서로 다른 메카 작품 셋을 섞고 고유한 개성을 하나씩 더해 새로 디자인한다.', '', '## 모든 기체에 적용할 규칙', ''] + [f'{i}. {x}' for i, x in enumerate(RULE, 1)] + ['', BAN, '', '## 순서', ''] + [f'{i}. {x}' for i, x in enumerate(STEP, 1)] + ['', '## 한눈에 보기', '', '| 기체 | 한마디 | 참고할 메카 | 색 |', '| --- | --- | --- | --- |']
L += [f"| **{m['id']}** {m['name']} | {m['shape']} | " + ', '.join(f'{b}({a})' for a, b, _ in m['refs']) + f" | {m['color']} |" for m in MECHS]
L += ['', '## 실루엣 12종', '', '```text', SIL, '```', '']
for n, m in enumerate(MECHS, 1): L += [f"## {n}. {m['id']} {m['name']}: {m['shape']}", '', '```text', prompt(m), '```', '']
L += ['## 대표 일러스트', '', '```text', HERO, '```', '']; ALL = '\n'.join(L)
open(HERE + '/README_KO.md', 'w', encoding='utf8', newline='\n').write(ALL)
e = html.escape; md = lambda t: re.sub(r'\*\*(.+?)\*\*', r'<b>\1</b>', re.sub(r'`(.+?)`', r'<code>\1</code>', e(t))); box = lambda t, l: f'<div class=copy><div class=bar><span>{l}</span><button type=button>복사</button></div><pre>{e(t)}</pre></div>'
find = lambda a, b: 'https://www.google.com/search?udm=2&q=' + urllib.parse.quote(f'{a} {b} 메카')
H = ['''<!doctype html><html lang=ko><meta charset=utf-8><meta name=viewport content="width=device-width,initial-scale=1"><title>정전 기체 12종 디자인 지시서 v3</title><style>
*{box-sizing:border-box}html{scroll-behavior:smooth;scroll-padding-top:64px}body{margin:0;background:#f3f3f1;color:#23262a;font:16px/1.65 'Malgun Gothic',sans-serif;word-break:keep-all}main,header{max-width:1040px;margin:auto;padding:28px 24px}h1{font-size:30px;line-height:1.3;margin:0 0 8px}h2{font-size:25px;margin:0 0 6px;line-height:1.35}h2 span{color:#9a4a00}p{margin:8px 0}nav{position:sticky;top:0;z-index:2;background:#23262a;padding:8px 16px;display:flex;gap:4px;overflow-x:auto;justify-content:safe center}nav a{color:#fff;text-decoration:none;padding:6px 10px;border-radius:5px;white-space:nowrap;font-size:14px}nav a:hover{background:#4a4f55}
section{background:#fff;border:1px solid #dcdcd8;border-radius:8px;padding:26px;margin:0 0 26px}.idea{background:#fff3df;border-radius:6px;padding:14px 16px;margin:16px 0;font-size:17px}.refs{display:grid;grid-template-columns:repeat(3,1fr);gap:14px;margin:16px 0}.ref{border:1px solid #dcdcd8;border-radius:6px;padding:14px}.ref small{color:#666;display:block}.ref a{font-size:14px;color:#235888}
.copy{border:1px solid #cfd2d6;border-radius:6px;margin:14px 0 0;overflow:hidden}.bar{display:flex;justify-content:space-between;align-items:center;background:#eceef0;padding:6px 8px 6px 14px;font-weight:bold;font-size:14px}button{font:bold 14px 'Malgun Gothic',sans-serif;background:#23262a;color:#fff;border:0;border-radius:5px;padding:7px 18px;cursor:pointer}button:hover{background:#9a4a00}button:focus-visible,a:focus-visible{outline:3px solid #ff9b3d}pre{margin:0;padding:14px;white-space:pre-wrap;font:14px/1.7 'Malgun Gothic',sans-serif;max-height:360px;overflow:auto}table{border-collapse:collapse;width:100%;font-size:14px}td,th{border-bottom:1px solid #dcdcd8;padding:8px;text-align:left;vertical-align:top}.wrap{overflow-x:auto}code{background:#eceef0;padding:1px 5px;border-radius:3px}li{margin:4px 0}
@media(max-width:720px){.refs{grid-template-columns:1fr}section{padding:16px}main,header{padding:18px 12px}nav{justify-content:start}table{min-width:680px}}</style>''',
 '<header><h1>「정전」 기체 12종 디자인 지시서 v3</h1><p>기체마다 서로 다른 메카 작품 셋을 섞고, 이야기에서 가져온 개성을 하나씩 더했습니다.</p></header><nav>' + ''.join(f"<a href='#{m['id']}'>{m['id']}</a>" for m in MECHS) + '</nav><main>',
 '<section><h2>쓰는 순서</h2><ol>' + ''.join(f'<li>{md(x)}</li>' for x in STEP) + '</ol>' + box(ALL, '지시서 전체 (Codex에 한 번에 붙여 넣을 때)') + box(SIL, '실루엣 12종') + box(HERO, '대표 일러스트') + '</section>',
 '<section><h2>한눈에 보기</h2><div class=wrap><table><tr><th>기체<th>한마디<th>참고할 메카<th>색</tr>' + ''.join(f"<tr><td><a href='#{m['id']}'><b>{m['id']}</b></a> {m['name']}<td><b>{m['shape']}</b><td>{', '.join(b for _, b, _ in m['refs'])}<td>{m['color']}</tr>" for m in MECHS) + '</table></div></section>']
for m in MECHS:
    H.append(f"<section id='{m['id']}'><h2>{m['id']} {m['name']}: <span>{m['shape']}</span></h2><p>{m['role']}.</p><div class=idea><b>더한 개성</b><br>{m['idea']}.</div><p><b>실루엣</b> {m['form']}.</p><div class=refs>" + ''.join(f"<div class=ref><b>{b}</b><small>{e(a)}</small>{c}<br><a href='{find(a, b)}' target=_blank rel=noopener>그림 찾아보기</a></div>" for a, b, c in m['refs']) + f"</div><p><b>함께 볼 실물</b> {m['real']}.</p>" + box(prompt(m), '프롬프트') + '</section>')
H.append('''</main><script>document.querySelectorAll('.copy button').forEach(b=>b.onclick=async()=>{const p=b.closest('.copy').querySelector('pre');let ok=true;try{await navigator.clipboard.writeText(p.textContent)}catch(e){const r=document.createRange();r.selectNodeContents(p);const g=getSelection();g.removeAllRanges();g.addRange(r);ok=document.execCommand('copy')}b.textContent=ok?'복사했습니다':'직접 복사해 주세요';setTimeout(()=>b.textContent='복사',1600)})</script></html>''')
open(DST + '/정전_기체_디자인_v3.html', 'w', encoding='utf8', newline='\n').write(''.join(H))
# 검사: 겹치는 참고, 한마디, 건담 이름, 빠진 항목
use = [b for m in MECHS for _, b, _ in m['refs']]; print('참고 기체', len(use), '겹침', {b for b in use if use.count(b) > 1})
print('실루엣이 가장 비슷한 쌍', sorted(((len(set(re.findall('[가-힣]{2,}', a['form'])) & set(re.findall('[가-힣]{2,}', b['form']))), a['id'], b['id']) for a, b in itertools.combinations(MECHS, 2)), reverse=True)[:3])
t = '\n'.join(prompt(m) for m in MECHS); print('건담 기체 이름', re.findall('자쿠|겔구그|짐 |구프|이프리트|캠퍼|돔 트로펜|자멜|걍|건담', t)); print([(m['id'], len(prompt(m))) for m in MECHS], len(ALL))
