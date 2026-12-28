"""도감 MS 셋을 머리를 가려 한 장으로 묶는다. 그림은 도감 폴더에만 저장한다."""
import base64, io, json, os
from PIL import Image, ImageDraw, ImageFont
from data import MECHS, HEADS
DST = 'C:/Users/lee09/Documents/Codex/2026-12-28/new-chat/outputs'; OUT = DST + '/첨부용_시트_v4'
s = open(DST + '/UC-0083.html', encoding='utf8').read(); rows, _ = json.JSONDecoder().raw_decode(s[s.find('const data=') + 11:]); book = {r[9]: r for r in rows}; F = lambda n: ImageFont.truetype('C:/Windows/Fonts/malgunbd.ttf', n)
def pic(i):
    t = Image.open(io.BytesIO(base64.b64decode(book[i][8].split(',')[-1]))).convert('RGBA')
    if i in HEADS: a, b, c, d = HEADS[i]; ImageDraw.Draw(t).ellipse((a * t.width / 10, b * t.height / 10, c * t.width / 10, d * t.height / 10), fill=(214, 216, 219, 255))
    return t
def sheet(m):
    W, H, T = 760, 1000, 110; im = Image.new('RGB', (W * 3, H), 'white'); d = ImageDraw.Draw(im)
    for k, (i, part, _) in enumerate(m['mix']):
        t = pic(i); r = min((W - 50) / t.width, (H - T - 30) / t.height); t = t.resize((round(t.width * r), round(t.height * r)), Image.LANCZOS); im.paste(t, (k * W + (W - t.width) // 2, T + (H - T - t.height) // 2), t); d.text((k * W + 26, 28), f"{'ABC'[k]}. {part}", fill='#b43c00', font=F(40)); d.rectangle((k * W, 0, k * W + W, H), outline='#bbb', width=2)
    p = f"{OUT}/{m['id']}.png"; im.save(p); return p
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); big = Image.new('RGB', (1900, 1120), 'white')
    for k, m in enumerate(MECHS): t = Image.open(sheet(m)); t.thumbnail((625, 275)); big.paste(t, (k % 3 * 633, k // 3 * 280))
    big.save('C:/Users/lee09/AppData/Local/Temp/claude/s/457380969339/scratchpad/v4.jpg', quality=88)
