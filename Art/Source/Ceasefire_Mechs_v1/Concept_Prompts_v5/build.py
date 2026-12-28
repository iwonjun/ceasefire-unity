"""data.py로 지시서(README_KO.md)와 화면을 만든다. 먼저 sheets.py, 다음 python build.py"""
import base64, collections, html, io, os, re, sys
from PIL import Image
from data import MECHS, BASE, HEAD
from sheets import book, DST, OUT, full, trim, crop, head
sys.stdout.reconfigure(encoding='utf8'); HERE = os.path.dirname(os.path.abspath(__file__)); name = lambda i: book[i][2]
RO = lambda w: w + ('으로' if (ord(w[-1]) - 44032) % 28 not in (0, 8) else '로') if '가' <= w[-1] <= '힣' else w + '로'
STEP = ['Codex에서 **새 대화**를 연다. 지난 그림과 예전 시트는 넣지 않는다.', '**머리 12종**부터 뽑아 연방과 지온 두 계열이 마음에 드는지 본다.', '기체 하나를 골라 **시트 한 장**과 **「1. 부품 바꾸기」**를 함께 넣는다. 부품이 하나씩 바뀌는 과정이 한 장에 나온다.', '마음에 안 드는 부품은 **「부품 하나만 다시」**로 그 부품만 바꾼다.', '완성 칸이 마음에 들면 **「2. 완성 설정화」**를 보낸다.']
HEADS = '첨부한 안내 그림을 보고 MS 머리 12종을 한 장에 그려 줘. 윗줄은 연방 계열 5종, 아랫줄은 지온 계열 7종이다. 도안은 바이저의 모양과 위치만 알려 주는 것이니, 실제 그림은 건담 메카닉 설정화처럼 입체감 있고 세밀하게 그린다. 모두 비스듬한 앞모습, 흰 배경이고 이름만 작게 적는다.\n\n' + '\n\n'.join(f"{l} 계열 공통: {HEAD[l]}.\n" + '\n'.join(f"- {m['id']}: {m['visor']}." for m in MECHS if m['line'] == l) for l in HEAD)
REDO = '방금 그림에서 (어깨)만 다시 바꿔 줘. 나머지 부품과 자세는 그대로 둔다. 원하는 느낌: (여기에 적기)'
FINAL = '방금 그림의 7번 완성 기체를 네 방향 설정화로 그려 줘. 디자인은 바꾸지 않는다. 앞, 뒤, 왼쪽, 오른쪽을 한 장에 같은 키로 나란히 놓는다. 가로 16:9, 흰 배경, 원근 없음, 전신, 선이 또렷한 건담 메카닉 설정화 그림체. 글자, 로고, 사람은 넣지 않는다.'
HERO = '방금 완성한 기체로 대표 일러스트를 한 장 그려 줘. 디자인은 바꾸지 않는다. 비스듬한 앞모습, 전신, 건담 메카닉 일러스트 그림체, 옅은 회색 배경. 글자와 로고는 넣지 않는다.'
def prompt(m):
    b = BASE[m['line']][1]; swap = '\n'.join(f'{k}. {p}: 시트 {k}번 부품으로 바꾼다. {t}.' for k, (p, _, _, _, t) in enumerate(m['parts'], 2))
    return f"""「{m['id']} {m['name']}」를 만들자. {m['role']}.
테세우스의 배처럼 {b}에서 출발해 부품을 하나씩 갈아 끼우고, 끝에는 원래 부품이 하나도 남지 않게 한다.

첨부한 시트의 왼쪽이 출발 기체이고, 오른쪽이 갈아 끼울 부품이다. 교체 과정을 한 장에 가로 4칸, 세로 2줄로 그려 줘. 모든 칸은 같은 자세와 크기의 전신이다. 앞 칸에서 바꾼 부품은 그대로 두고, 새 부품을 하나만 더 바꾼다.

0. 출발: {b} 그대로.
1. 머리: {HEAD[m['line']]}. 이 기체의 바이저: {m['visor']}. 시트의 머리 도안은 바이저 모양만 알려 주는 것이니 투구는 세밀하게 새로 그린다.
{swap}
7. 완성: 색을 {RO(m['color'])} 통일한다. {m['own']}.

부품은 오려 붙이지 말고 옆 부품과 자연스럽게 이어지도록 선과 두께를 맞춘다. 7번은 출발한 {b}도, 부품을 빌려 온 어느 기체도 아니지만, 누가 봐도 {m['line']} 계열 MS로 보여야 한다. 왼쪽과 오른쪽은 기체 기준이다.
가로 16:9, 흰 배경, 선이 또렷한 건담 메카닉 설정화 그림체. 칸마다 번호만 작게 적고 다른 글자와 로고는 넣지 않는다."""
code = lambda h, t: [f'### {h}', '', '```text', t, '```', '']
L = ['# 「정전」 기체 12종 디자인 지시서 v5: 하나씩 갈아 끼우기', '', '테세우스의 배처럼 건담이나 자쿠에서 출발해 부품을 하나씩 바꾸고, 끝에는 전부 바뀐 새 기체를 만든다.', '', '- **연방 계열(건담에서 출발):** ' + ', '.join(m['id'] for m in MECHS if m['line'] == '연방') + f". {HEAD['연방']}.", '- **지온 계열(자쿠 II에서 출발):** ' + ', '.join(m['id'] for m in MECHS if m['line'] == '지온') + f". {HEAD['지온']}.", '', '## 순서', ''] + [f'{i}. {x}' for i, x in enumerate(STEP, 1)] + ['', f'시트 폴더: `{OUT}`', '', '## 부품을 빌려 온 기체', '', '| 기체 | 출발 | 어깨 | 가슴 | 팔 | 다리 | 등 |', '| --- | --- | --- | --- | --- | --- | --- |']
L += [f"| **{m['id']}** {m['name']} | {BASE[m['line']][1]} | " + ' | '.join(name(i) for _, i, *_ in m['parts']) + ' |' for m in MECHS] + ['', '## 함께 쓰는 프롬프트', ''] + code(f'머리 12종 (첨부: `{OUT}/머리_12종.png`)', HEADS) + code('부품 하나만 다시', REDO) + code('2. 완성 설정화', FINAL) + code('대표 일러스트', HERO) + ['## 1. 부품 바꾸기', '']
for m in MECHS: L += code(f"{m['id']} {m['name']} (첨부: `{OUT}/{m['id']}.png`)", prompt(m))
open(HERE + '/README_KO.md', 'w', encoding='utf8', newline='\n').write('\n'.join(L))
e = html.escape; md = lambda t: re.sub(r'\*\*(.+?)\*\*', r'<b>\1</b>', e(t)); box = lambda t, l: f'<div class=copy><div class=bar><span>{l}</span><button type=button>복사</button></div><pre>{e(t)}</pre></div>'
def img(t, n=330): b = io.BytesIO(); t = t.copy(); t.thumbnail((n, n)); t.save(b, 'WEBP', quality=84); return 'data:image/webp;base64,' + base64.b64encode(b.getvalue()).decode()
css = '''*{box-sizing:border-box}html{scroll-padding-top:64px}body{margin:0;background:#f3f3f1;color:#23262a;font:16px/1.6 'Malgun Gothic',sans-serif;word-break:keep-all}main,header{max-width:1180px;margin:auto;padding:28px 24px}h1{font-size:30px;line-height:1.3;margin:0 0 8px}h2{font-size:25px;margin:0 0 4px}nav{position:sticky;top:0;z-index:2;background:#23262a;padding:8px 16px;display:flex;gap:4px;overflow-x:auto;justify-content:safe center}nav a{color:#fff;text-decoration:none;padding:6px 10px;border-radius:5px;white-space:nowrap;font-size:14px}nav a:hover{background:#4a4f55}section{background:#fff;border:1px solid #dcdcd8;border-radius:8px;padding:26px;margin:0 0 26px}
.row{display:grid;grid-template-columns:repeat(4,1fr);gap:12px;margin:18px 0}.st{border:1px solid #dcdcd8;border-radius:6px;padding:12px;font-size:14px}.st img{height:170px;width:100%;object-fit:contain;display:block;margin:0 0 8px}.st b{color:#b43c00;font-size:16px;display:block}.st small{color:#666;display:block;font-size:13px}.st.a{background:#eef0f2}.st.z{background:#fff3df;display:flex;flex-direction:column;justify-content:center;font-size:15px}.wide{width:100%;border:1px solid #dcdcd8;border-radius:6px;margin-top:14px}.sheet{font-weight:bold;color:#235888}
.copy{border:1px solid #cfd2d6;border-radius:6px;margin:14px 0 0;overflow:hidden}.bar{display:flex;justify-content:space-between;align-items:center;background:#eceef0;padding:6px 8px 6px 14px;font-weight:bold;font-size:14px}button{font:bold 14px 'Malgun Gothic',sans-serif;background:#23262a;color:#fff;border:0;border-radius:5px;padding:7px 18px;cursor:pointer}button:hover{background:#b43c00}button:focus-visible,a:focus-visible{outline:3px solid #ff9b3d}pre{margin:0;padding:14px;white-space:pre-wrap;font:14px/1.7 'Malgun Gothic',sans-serif;max-height:300px;overflow:auto}li{margin:4px 0}@media(max-width:820px){.row{grid-template-columns:repeat(2,1fr)}section{padding:16px}main,header{padding:18px 12px}nav{justify-content:start}}'''
H = [f'<!doctype html><html lang=ko><meta charset=utf-8><meta name=viewport content="width=device-width,initial-scale=1"><title>정전 기체 12종 디자인 지시서 v5</title><style>{css}</style><header><h1>「정전」 기체 12종: 하나씩 갈아 끼우기</h1><p>건담이나 자쿠에서 출발해 부품을 하나씩 바꾸고, 끝에는 전부 바뀐 새 기체를 만듭니다.</p></header><nav><a href="#head">머리</a>' + ''.join(f"<a href='#{m['id']}'>{m['id']}</a>" for m in MECHS) + '</nav><main><section><h2>쓰는 순서</h2><ol>' + ''.join(f'<li>{md(x)}</li>' for x in STEP) + '</ol>' + box(REDO, '부품 하나만 다시') + box(FINAL, '2. 완성 설정화') + box(HERO, '대표 일러스트') + '</section>',
 f"<section id=head><h2>머리: 연방과 지온 두 계열</h2><p><b>연방</b> {HEAD['연방']}.</p><p><b>지온</b> {HEAD['지온']}.</p><img class=wide src='{img(Image.open(OUT + '/머리_12종.png').convert('RGB'), 1300)}' alt='머리 12종 바이저 안내'><p><a class=sheet href='첨부용_시트_v5/머리_12종.png' target=_blank>첨부용 그림 열기</a></p>" + box(HEADS, '머리 12종') + '</section>']
for m in MECHS:
    i, b = BASE[m['line']]; c = [f"<div class='st a'><img src='{img(trim(full(i)))}' alt='{b}'><b>0. 출발</b>{b}</div>", f"<div class=st><img src='{img(head(m))}' alt='바이저 안내'><b>1. 머리</b>{m['visor']}.</div>"]
    c += [f"<div class=st><img src='{img(crop(n, g, x))}' alt='{e(name(n))}의 {p}'><b>{k}. {p}</b><small>{e(name(n))}에서</small>{t}.</div>" for k, (p, n, g, x, t) in enumerate(m['parts'], 2)] + [f"<div class='st z'><b>7. 완성</b>{m['own']}.<small>{m['color']}</small></div>"]
    H.append(f"<section id='{m['id']}'><h2>{m['id']} {m['name']}</h2>{m['role']}. <b>{m['line']} 계열</b><div class=row>{''.join(c)}</div><a class=sheet href='첨부용_시트_v5/{m['id']}.png' target=_blank>첨부용 시트 열기</a>" + box(prompt(m), '1. 부품 바꾸기') + '</section>')
H.append('''</main><script>document.querySelectorAll('.copy button').forEach(b=>b.onclick=async()=>{const p=b.closest('.copy').querySelector('pre');let ok=true;try{await navigator.clipboard.writeText(p.textContent)}catch(e){const r=document.createRange();r.selectNodeContents(p);const g=getSelection();g.removeAllRanges();g.addRange(r);ok=document.execCommand('copy')}b.textContent=ok?'복사했습니다':'직접 복사해 주세요';setTimeout(()=>b.textContent='복사',1600)})</script></html>''')
open(DST + '/정전_기체_디자인_v5.html', 'w', encoding='utf8', newline='\n').write(''.join(H))
use = collections.Counter((p, i) for m in MECHS for p, i, *_ in m['parts']); print('같은 부품을 두 번 쓴 곳', [(p, name(i)) for (p, i), n in use.items() if n > 1], '한 기체가 같은 데서 둘', [m['id'] for m in MECHS if len({i for _, i, *_ in m['parts']}) < 5])
print([(m['id'], len(prompt(m)), os.path.exists(f"{OUT}/{m['id']}.png")) for m in MECHS]); print(prompt(MECHS[0]))
