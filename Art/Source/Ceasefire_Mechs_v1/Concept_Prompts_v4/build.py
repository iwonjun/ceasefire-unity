"""data.py로 지시서(README_KO.md)와 화면을 만든다. 먼저 sheets.py, 다음 python build.py"""
import base64, collections, html, io, os, re, sys
from PIL import Image
from data import MECHS, NATION, HEADS
from sheets import book, DST, OUT
sys.stdout.reconfigure(encoding='utf8'); HERE = os.path.dirname(os.path.abspath(__file__)); name = lambda i: book[i][2]
RULE = ['**누가 봐도 건담 세계의 MS로 보여야 한다.** 우주세기 MS의 비율, 관절, 장갑 나눔, 메카닉 설정화 그림체를 따른다. 다른 메카 작품의 느낌은 넣지 않는다.', '**계열이 다른 MS 셋을 섞는다.** 시트의 A, B, C에서 적힌 부분만 가져온다. 어느 하나를 그대로 그리거나 색만 바꾸지 않는다.', '**원작의 표식은 버리고 새 특징을 넣는다.** 시트의 회색 원은 머리를 일부러 가린 것이다. 원작 머리를 되살리지 말고 새 머리를 그린다.', '**같은 나라는 얼굴이 닮고, 몸은 기체마다 다르다.** 한눈에 하르벤과 볼렌이 구분되어야 한다.', '**팔 둘, 다리 둘의 MS 체형을 지킨다.**']
BAN = '넣지 않을 것: V자 안테나와 건담 얼굴, 짐의 고글 얼굴, 둥근 외눈, 자쿠의 어깨 가시와 주름 호스, 원작의 문양과 글자.'
STEP = ['Codex에서 **새 대화**를 연다. 지난 그림은 넣지 않는다.', '기체 하나를 골라 **첨부용 시트 한 장**과 **프롬프트**를 함께 넣는다.', '원작과 너무 닮게 나오면 아래 「너무 닮았을 때」를 이어서 보낸다.', '마음에 드는 설정화가 나오면 「대표 일러스트」를 이어서 보낸다.']
FIX = '방금 그림은 원작 MS와 너무 닮았다. 전체 비율과 MS다운 느낌은 유지하고, 머리, 어깨, 가슴, 등의 윤곽을 다시 디자인해 줘. 새로 넣으라고 한 특징과 「이 기체만의 특징」이 가장 먼저 눈에 들어와야 한다.'
HERO = '방금 고른 설정화의 기체를 그대로 써서 대표 일러스트를 한 장 그려 줘. 비스듬한 앞모습, 전신, 「이 기체만의 특징」이 잘 드러나는 자세. 건담 메카닉 일러스트 그림체, 옅은 회색 배경. 글자와 로고는 넣지 않는다.'
def prompt(m):
    face = '' if m['id'] in ('B1-P', 'B1-C', 'B1-I', 'R-7') else NATION.get(m['side'], '') + '.\n'
    mix = '\n'.join(f"- {'ABC'[k]}에서 {p}: {h}" for k, (_, p, h) in enumerate(m['mix'])); ch = '\n'.join(f'- {a} → {b}' for a, b in m['change'])
    return f"""우주세기 건담에 새로 등장하는 MS처럼 보이는 오리지널 기체 「{m['id']} {m['name']}」의 설정화를 그려 줘.
역할: {m['role']}.

첨부한 시트의 세 기체에서 적힌 부분만 가져와 하나로 섞는다.
{mix}

원작의 표식은 버리고 이렇게 바꾼다.
{ch}
{face}
이 기체만의 특징: {m['own']}.
색: {m['color']}.

시트의 회색 원은 머리를 가린 것이다. 원작 머리를 되살리지 말고 위의 새 머리를 그린다. 누가 봐도 건담 세계의 MS 같지만, A, B, C 중 어느 것도 아닌 새 기체여야 한다.
{BAN}

그림 형식: 같은 기체를 앞, 뒤, 왼쪽, 오른쪽에서 본 네 방향 설정화 한 장. 가로 16:9, 흰 배경, 원근 없음, 같은 키, 전신. 건담 메카닉 설정화처럼 선이 또렷한 그림체. 글자, 로고, 배경, 사람은 넣지 않는다."""
L = ['# 「정전」 기체 12종 디자인 지시서 v4', '', '건담과 자쿠를 비롯한 우주세기 MS에서 특징을 가져와 섞되, 원작 기체의 표절이 되지 않게 새로 디자인한다.', '', '## 규칙', ''] + [f'{i}. {x}' for i, x in enumerate(RULE, 1)] + ['', BAN, ''] + [f'- {v}.' for v in NATION.values()] + ['', '## 순서', ''] + [f'{i}. {x}' for i, x in enumerate(STEP, 1)]
L += ['', f'첨부용 시트 폴더: `{OUT}`', '', '## 섞는 MS', '', '| 기체 | A | B | C |', '| --- | --- | --- | --- |'] + [f"| **{m['id']}** {m['name']} | " + ' | '.join(f'{name(i)}: {p}' for i, p, _ in m['mix']) + ' |' for m in MECHS] + ['']
for n, m in enumerate(MECHS, 1): L += [f"## {n}. {m['id']} {m['name']}", '', f"첨부: `{OUT}/{m['id']}.png`", '', '```text', prompt(m), '```', '']
L += ['## 너무 닮았을 때', '', '```text', FIX, '```', '', '## 대표 일러스트', '', '```text', HERO, '```', '']; ALL = '\n'.join(L); open(HERE + '/README_KO.md', 'w', encoding='utf8', newline='\n').write(ALL)
e = html.escape; md = lambda t: re.sub(r'\*\*(.+?)\*\*', r'<b>\1</b>', e(t)); box = lambda t, l: f'<div class=copy><div class=bar><span>{l}</span><button type=button>복사</button></div><pre>{e(t)}</pre></div>'
def img(i): b = io.BytesIO(); t = Image.open(io.BytesIO(base64.b64decode(book[i][8].split(',')[-1]))).convert('RGBA'); t.thumbnail((300, 300)); t.save(b, 'WEBP', quality=82); return 'data:image/webp;base64,' + base64.b64encode(b.getvalue()).decode()
css = '''*{box-sizing:border-box}html{scroll-padding-top:64px}body{margin:0;background:#f3f3f1;color:#23262a;font:16px/1.65 'Malgun Gothic',sans-serif;word-break:keep-all}main,header{max-width:1040px;margin:auto;padding:28px 24px}h1{font-size:30px;line-height:1.3;margin:0 0 8px}h2{font-size:25px;margin:0 0 6px}h3{font-size:17px;margin:22px 0 8px}nav{position:sticky;top:0;z-index:2;background:#23262a;padding:8px 16px;display:flex;gap:4px;overflow-x:auto;justify-content:safe center}nav a{color:#fff;text-decoration:none;padding:6px 10px;border-radius:5px;white-space:nowrap;font-size:14px}nav a:hover{background:#4a4f55}section{background:#fff;border:1px solid #dcdcd8;border-radius:8px;padding:26px;margin:0 0 26px}
.mix{display:grid;grid-template-columns:repeat(3,1fr);gap:14px;margin:16px 0}.ms{border:1px solid #dcdcd8;border-radius:6px;padding:14px;text-align:center}.ms img{height:220px;max-width:100%;object-fit:contain;display:block;margin:0 auto 8px}.ms b{display:block}.ms em{font-style:normal;color:#b43c00;font-weight:bold;display:block}.ch{width:100%;border-collapse:collapse}.ch td,.ch th{border-bottom:1px solid #dcdcd8;padding:9px;text-align:left;vertical-align:top;width:50%}.ch td:first-child{color:#777}.own{background:#fff3df;border-radius:6px;padding:14px 16px;margin:16px 0}.sheet{display:inline-block;font-weight:bold;color:#235888}
.copy{border:1px solid #cfd2d6;border-radius:6px;margin:14px 0 0;overflow:hidden}.bar{display:flex;justify-content:space-between;align-items:center;background:#eceef0;padding:6px 8px 6px 14px;font-weight:bold;font-size:14px}button{font:bold 14px 'Malgun Gothic',sans-serif;background:#23262a;color:#fff;border:0;border-radius:5px;padding:7px 18px;cursor:pointer}button:hover{background:#b43c00}button:focus-visible,a:focus-visible{outline:3px solid #ff9b3d}pre{margin:0;padding:14px;white-space:pre-wrap;font:14px/1.7 'Malgun Gothic',sans-serif;max-height:320px;overflow:auto}li{margin:4px 0}@media(max-width:720px){.mix{grid-template-columns:1fr}section{padding:16px}main,header{padding:18px 12px}nav{justify-content:start}}'''
H = [f'<!doctype html><html lang=ko><meta charset=utf-8><meta name=viewport content="width=device-width,initial-scale=1"><title>정전 기체 12종 디자인 지시서 v4</title><style>{css}</style><header><h1>「정전」 기체 12종 디자인 지시서 v4</h1><p>건담 세계의 MS만 섞고, 원작의 표식은 새 특징으로 바꿨습니다.</p></header><nav>' + ''.join(f"<a href='#{m['id']}'>{m['id']}</a>" for m in MECHS) + '</nav><main><section><h2>쓰는 순서</h2><ol>' + ''.join(f'<li>{md(x)}</li>' for x in STEP) + '</ol><h3>나라별 얼굴</h3><ul>' + ''.join(f'<li>{v}.</li>' for v in NATION.values()) + '</ul>' + box(FIX, '너무 닮았을 때') + box(HERO, '대표 일러스트') + '</section>']
for m in MECHS:
    H.append(f"<section id='{m['id']}'><h2>{m['id']} {m['name']}</h2><p>{m['role']}.</p><div class=mix>" + ''.join(f"<div class=ms><img src='{img(i)}' alt='{e(name(i))}'><b>{'ABC'[k]}. {e(name(i))}</b><em>{p}</em>{h}</div>" for k, (i, p, h) in enumerate(m['mix'])) + '</div><table class=ch><tr><th>버릴 원작 표식<th>대신 넣을 새 특징</tr>' + ''.join(f'<tr><td>{a}<td>{b}</tr>' for a, b in m['change']) + f"</table><div class=own><b>이 기체만의 특징</b><br>{m['own']}.</div><a class=sheet href='첨부용_시트_v4/{m['id']}.png' target=_blank>첨부용 시트 열기</a>" + box(prompt(m), '프롬프트') + '</section>')
H.append('''</main><script>document.querySelectorAll('.copy button').forEach(b=>b.onclick=async()=>{const p=b.closest('.copy').querySelector('pre');let ok=true;try{await navigator.clipboard.writeText(p.textContent)}catch(e){const r=document.createRange();r.selectNodeContents(p);const g=getSelection();g.removeAllRanges();g.addRange(r);ok=document.execCommand('copy')}b.textContent=ok?'복사했습니다':'직접 복사해 주세요';setTimeout(()=>b.textContent='복사',1600)})</script></html>''')
open(DST + '/정전_기체_디자인_v4.html', 'w', encoding='utf8', newline='\n').write(''.join(H))
use = collections.Counter(i for m in MECHS for i, _, _ in m['mix']); print('MS', len(use), '겹침', [name(i) for i, n in use.items() if n > 1], '가리지 않은 머리', [name(i) for i in use if i not in HEADS])
for m in MECHS: print(m['id'], [name(i) for i, _, _ in m['mix']], len(prompt(m)), os.path.exists(f"{OUT}/{m['id']}.png"))
