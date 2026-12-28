"""data.py와 도감에서 첨부용 시트, HTML, README_KO.md를 만든다. python build.py
도감 그림이 든 시트와 HTML은 도감 폴더에만 저장하고 이 폴더와 Git에는 넣지 않는다."""
import base64, html, io, json, os, re, sys
from PIL import Image, ImageDraw, ImageFont
from data import MECHS
sys.stdout.reconfigure(encoding='utf8')
HERE = os.path.dirname(os.path.abspath(__file__)); BOOK = 'C:/Users/lee09/Documents/Codex/2026-12-28/new-chat/outputs/UC-0083.html'
DST = os.path.dirname(BOOK); SHEETS = DST + '/첨부용_시트'; OUT = DST + '/정전_기체_참고와_프롬프트.html'; os.makedirs(SHEETS, exist_ok=True)
s = open(BOOK, encoding='utf8').read(); rows, _ = json.JSONDecoder().raw_decode(s[s.find('const data=') + 11:]); book = {r[9]: r for r in rows}
pic = lambda i: Image.open(io.BytesIO(base64.b64decode(book[i][8].split(',')[-1]))).convert('RGBA')
name = lambda i: book[i][2]; code = lambda i: f' ({book[i][3]})' if book[i][3] else ''
F = lambda n: ImageFont.truetype('C:/Windows/Fonts/malgunbd.ttf', n)

def sheet(m):
    """여섯 기체를 번호와 함께 한 장에. 1번이 바탕."""
    W, H, T = 720, 860, 90; im = Image.new('RGB', (W * 3, H * 2), 'white'); d = ImageDraw.Draw(im)
    for k, i in enumerate(m['ids']):
        t = pic(i); r = min((W - 50) / t.width, (H - T - 30) / t.height); t = t.resize((round(t.width * r), round(t.height * r)), Image.LANCZOS); x, y = k % 3 * W, k // 3 * H
        im.paste(t, (x + (W - t.width) // 2, y + T + (H - T - t.height) // 2), t); d.text((x + 24, y + 18), f'{k + 1}. {name(i)}' + (' [바탕]' if k == 0 else ''), fill='#b43c00' if k == 0 else '#222', font=F(34)); d.rectangle((x, y, x + W, y + H), outline='#bbb', width=2)
    p = f"{SHEETS}/{m['id']}.png"; im.save(p); return p

def prompt(m):
    a = m['ids']; lst = '\n'.join(f'{k}. {name(i)}{code(i)}' + (' ← 바탕' if k == 1 else '') for k, i in enumerate(a, 1))
    return f"""첨부한 그림은 내가 정리한 우주세기 MS 도감에서 고른 「{m['line']}」 여섯 기체다.

{lst}

이 계열의 디자인을 적극적으로 참고해서 새 기체 「{m['id']} {m['name']}」의 설정화를 그려 줘.

역할: {m['role']}.

참고하는 방법:
- 1번을 바탕으로 삼고, 2번부터 6번까지에서 역할에 어울리는 요소를 골라 섞는다.
- 전체 비율, 장갑의 선, 관절과 추진기의 구성, 색의 분위기를 첨부 그림에서 가져온다.
- 어느 부위에 무엇을 쓸지는 첨부 그림을 보고 네가 정한다.
- 나란히 놓으면 같은 계열로 보이되, 여섯 중 하나를 그대로 옮기지 말고 새 기체로 완성한다.

그림 형식: 같은 기체를 앞, 뒤, 왼쪽, 오른쪽에서 본 네 방향 설정화 한 장. 가로 16:9, 흰 배경, 원근 없음, 같은 키, 차렷에 가까운 선 자세, 머리끝부터 발끝까지 모두 보이게. 선이 또렷한 애니메이션 메카닉 설정화 그림체. 글자, 로고, 배경, 사람은 넣지 않는다."""
HERO = '방금 만든 설정화의 기체를 그대로 써서 대표 일러스트를 한 장 그려 줘. 첨부한 도감 그림들과 같은 분위기의 비스듬한 앞모습, 전신, 역할에 어울리는 무기와 자세. 배경은 비우고 글자와 로고는 넣지 않는다.'
STEP = ['기체의 **첨부용 시트** 한 장을 그림 AI에 첨부한다. 도감에서 고른 여섯 기체가 번호와 함께 들어 있다.', '프롬프트를 복사해 붙여 넣는다.', '다른 기체를 쓰고 싶으면 `1번을 바탕으로`의 번호만 바꾼다. 예: `3번을 바탕으로`.', '설정화가 마음에 들면 같은 대화에서 대표 일러스트 프롬프트를 이어서 쓴다.']
NOTE = '프롬프트가 모양을 정하지 않으므로, 나온 그림은 지금 게임 모델과 다를 수 있다.'

for m in MECHS: m['sheet'] = sheet(m)
# 글
L = ['# 「정전」 기체 12종: 도감 계열과 프롬프트', '', '2026-12-28. 사용자의 결정에 따라 머리, 몸통, 색 같은 디자인 지정을 모두 빼고, 사용자가 정리한 「우주세기 MS 도감 · 0083」의 계열과 그림이 디자인을 이끌게 했다. 뽑은 그림은 아직 없다(미검증).', '', f'첨부용 시트와 그림 비교 화면은 `{DST}`에 있다. 도감 그림의 권리는 각 권리자에게 있으므로 이 저장소에는 넣지 않는다.', '', '## 쓰는 순서', ''] + [f'{i}. {x}' for i, x in enumerate(STEP, 1)] + ['', NOTE, '', '## 어떤 계열을 쓰나', '', '| 기체 | 도감 계열 | 바탕 | 섞을 기체 | 고른 까닭 |', '| --- | --- | --- | --- | --- |']
L += [f"| **{m['id']}** {m['name']} | **{m['line']}** | {name(m['ids'][0])} | {', '.join(map(name, m['ids'][1:]))} | {m['why']} |" for m in MECHS]
L += ['', '## 대표 일러스트 (모든 기체 공통)', '', '```text', HERO, '```', '']
for n, m in enumerate(MECHS, 1): L += [f"## {n}. {m['id']} {m['name']}: {m['line']}", '', f"첨부: `첨부용_시트/{m['id']}.png`", '', '```text', prompt(m), '```', '']
L += ['## 고치는 방법', '', '`data.py`의 계열과 번호를 고치고 `python build.py`를 돌리면 시트, HTML, 이 문서가 다시 나온다.', '']
open(HERE + '/README_KO.md', 'w', encoding='utf8', newline='\n').write('\n'.join(L))
# 화면
e = html.escape; md = lambda t: re.sub(r'\*\*(.+?)\*\*', r'<b>\1</b>', re.sub(r'`(.+?)`', r'<code>\1</code>', e(t)))
def uri(im, box): im.thumbnail(box); b = io.BytesIO(); im.save(b, 'WEBP', quality=84); return 'data:image/webp;base64,' + base64.b64encode(b.getvalue()).decode()
box = lambda t, label: f'<div class=copy><div class=bar><span>{label}</span><button type=button>복사</button></div><pre>{e(t)}</pre></div>'
H = ['''<!doctype html><html lang=ko><meta charset=utf-8><meta name=viewport content="width=device-width,initial-scale=1"><title>정전 기체 12종: 도감 계열과 프롬프트</title><style>
*{box-sizing:border-box}html{scroll-behavior:smooth;scroll-padding-top:64px}body{margin:0;background:#f3f3f1;color:#23262a;font:16px/1.65 'Malgun Gothic',sans-serif;word-break:keep-all}main,header{max-width:1120px;margin:auto;padding:28px 24px}h1{font-size:30px;line-height:1.3;margin:0 0 8px}h2{font-size:25px;margin:0}h2 span{color:#9a4a00}p{margin:8px 0}nav{position:sticky;top:0;z-index:2;background:#23262a;padding:8px 16px;display:flex;gap:4px;overflow-x:auto;justify-content:safe center}nav a{color:#fff;text-decoration:none;padding:6px 10px;border-radius:5px;white-space:nowrap;font-size:14px}nav a:hover{background:#4a4f55}
section{background:#fff;border:1px solid #dcdcd8;border-radius:8px;padding:26px;margin:0 0 26px}.refs{display:grid;grid-template-columns:repeat(3,1fr);gap:14px;margin:16px 0}.ref{border:1px solid #dcdcd8;border-radius:6px;padding:12px}.ref.base{border:2px solid #c25a00}.ref img{width:100%;height:230px;object-fit:contain;display:block;margin-bottom:8px}.ref small{color:#666;display:block}.save{display:inline-block;background:#9a4a00;color:#fff;text-decoration:none;font-weight:bold;border-radius:5px;padding:8px 16px}
.copy{border:1px solid #cfd2d6;border-radius:6px;margin:14px 0 0;overflow:hidden}.bar{display:flex;justify-content:space-between;align-items:center;background:#eceef0;padding:6px 8px 6px 14px;font-weight:bold;font-size:14px}button{font:bold 14px 'Malgun Gothic',sans-serif;background:#23262a;color:#fff;border:0;border-radius:5px;padding:7px 18px;cursor:pointer}button:hover{background:#9a4a00}button:focus-visible,a:focus-visible{outline:3px solid #ff9b3d}pre{margin:0;padding:14px;white-space:pre-wrap;font:14px/1.7 'Malgun Gothic',sans-serif}table{border-collapse:collapse;width:100%;font-size:14px}td,th{border-bottom:1px solid #dcdcd8;padding:8px;text-align:left;vertical-align:top}.wrap{overflow-x:auto}code{background:#eceef0;padding:1px 5px;border-radius:3px}li{margin:4px 0}
@media(max-width:720px){.refs{grid-template-columns:1fr 1fr}section{padding:16px}main,header{padding:18px 12px}nav{justify-content:start}table{min-width:760px}}</style>''',
 '<header><h1>「정전」 기체 12종: 도감 계열과 프롬프트</h1><p>기체마다 도감의 어느 계열을 쓸지 정했습니다. 모양은 글로 정하지 않고 도감 그림이 이끌게 했습니다.</p></header><nav>' + ''.join(f"<a href='#{m['id']}'>{m['id']}</a>" for m in MECHS) + '</nav><main>',
 '<section><h2>쓰는 순서</h2><ol>' + ''.join(f'<li>{md(x)}</li>' for x in STEP) + f'</ol><p>{NOTE}</p>' + box(HERO, '대표 일러스트 프롬프트 (모든 기체 공통)') + '</section>',
 '<section><h2>어떤 계열을 쓰나</h2><div class=wrap><table><tr><th>기체<th>도감 계열<th>바탕<th>섞을 기체<th>고른 까닭</tr>' + ''.join(f"<tr><td><a href='#{m['id']}'><b>{m['id']}</b></a> {m['name']}<td><b>{m['line']}</b><td>{e(name(m['ids'][0]))}<td>{e(', '.join(map(name, m['ids'][1:])))}<td>{m['why']}</tr>" for m in MECHS) + '</table></div></section>']
for m in MECHS:
    H.append(f"<section id='{m['id']}'><h2>{m['id']} {m['name']}: <span>{m['line']}</span></h2><p>{m['role']}. {m['why']}.</p><div class=refs>" + ''.join(f"<div class='ref{' base' if k == 1 else ''}'><img alt='{e(name(i))}' src='{uri(pic(i), (460, 460))}'><b>{k}. {e(name(i))}{' (바탕)' if k == 1 else ''}</b><small>{e(book[i][1])}</small></div>" for k, i in enumerate(m['ids'], 1)) + f"</div><a class=save href='첨부용_시트/{m['id']}.png' target=_blank>첨부용 시트 열기</a>" + box(prompt(m), '프롬프트') + '</section>')
H.append('''</main><script>document.querySelectorAll('.copy button').forEach(b=>b.onclick=async()=>{const p=b.closest('.copy').querySelector('pre');let ok=true;try{await navigator.clipboard.writeText(p.textContent)}catch(e){const r=document.createRange();r.selectNodeContents(p);const g=getSelection();g.removeAllRanges();g.addRange(r);ok=document.execCommand('copy')}b.textContent=ok?'복사했습니다':'직접 복사해 주세요';setTimeout(()=>b.textContent='복사',1600)})</script></html>''')
open(OUT, 'w', encoding='utf8', newline='\n').write(''.join(H))
for m in MECHS:
    t = prompt(m); print(m['id'], m['line'], '|', ', '.join(map(name, m['ids'])), '|', len(t), '자', os.path.getsize(m['sheet']) // 1024, 'KB', '중복' if len(set(m['ids'])) < 6 else '')
print('남은 디자인 지정', re.findall(r'HEAD|TORSO|ARMS|SKIRT|LEGS|BACKPACK|Colors|#[0-9A-F]{6}\b', open(HERE + '/README_KO.md', encoding='utf8').read()))
