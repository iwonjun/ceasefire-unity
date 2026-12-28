"""출발 기체와 갈아 끼울 부품을 한 장에 모은다. 그림은 도감 폴더에만 저장한다."""
import base64, io, json, os
from PIL import Image, ImageDraw, ImageFont
from data import MECHS, BASE
DST = 'C:/Users/lee09/Documents/Codex/2026-12-28/new-chat/outputs'; OUT = DST + '/첨부용_시트_v5'
s = open(DST + '/UC-0083.html', encoding='utf8').read(); rows, _ = json.JSONDecoder().raw_decode(s[s.find('const data=') + 11:]); book = {r[9]: r for r in rows}; F = lambda n: ImageFont.truetype('C:/Windows/Fonts/malgunbd.ttf', n)
G = dict(g0=[361,1527,383,238,243,371,313,1587,256,1571,87,338,109,263,162,370,225,1524], g1=[1563,323,71,114,66,1540,322,88,72,227,70,110,391,39,1562,389,133,237], g2=[2,191,32,199,210,365])
full = lambda i: Image.open(io.BytesIO(base64.b64decode(book[i][8].split(',')[-1]))).convert('RGBA')
trim = lambda t: t.crop(t.getchannel('A').point(lambda a: 255 * (a > 20)).getbbox())
def crop(i, g, b):  # b는 눈금 시트의 좌표
    t = full(i); r = min(310 / t.width, 400 / t.height, 1); k = G[g].index(i); x, y = k % 6 * 330 + 5, k // 6 * 440 + 28
    return t.crop([round(max(0, min(v, m))) for v, m in zip(((b[0]-x)/r, (b[1]-y)/r, (b[2]-x)/r, (b[3]-y)/r), (t.width, t.height) * 2)])
def head(m, n=420):  # 투구와 바이저 모양을 알려 주는 간단한 도안
    z = 4; im = Image.new('RGBA', (n*z, n*z)); d = ImageDraw.Draw(im); q = lambda ps: [(x*n*z/100, (y*.86+6)*n*z/100) for x, y in ps]; ln = dict(outline='#23262a', width=7*z)
    if m['line'] == '연방':
        d.polygon(q([(2,44),(12,40),(12,68),(2,64)]), fill='#8a9096', **ln); d.polygon(q([(98,44),(88,40),(88,68),(98,64)]), fill='#8a9096', **ln); d.polygon(q([(10,34),(26,12),(74,12),(90,34),(92,62),(74,94),(26,94),(8,62)]), fill='#cdd2d6', **ln); d.polygon(q([(42,12),(45,2),(55,2),(58,12),(56,28),(44,28)]), fill='#8a9096', **ln)
    else:
        d.polygon(q([(6,60),(8,36),(20,16),(36,6),(50,4),(64,6),(80,16),(92,36),(94,60),(82,78),(66,92),(34,92),(18,78)]), fill='#a9b29a', **ln); d.line(q([(50,4),(50,28)]), fill='#23262a', width=5*z)
    v = m['shape']
    if m['line'] == '지온': d.polygon(q([(7,30),(50,24),(93,30),(95,62),(50,70),(5,62)]), fill='#7f8a72', **ln)
    d.polygon(q(v), fill=m['tint'] if m['line'] == '연방' else '#2a1c20', **ln)
    if m['line'] == '지온':
        ys = [y1 + (y2-y1)*(38-x1)/(x2-x1) for (x1, y1), (x2, y2) in zip(v, v[1:] + v[:1]) if x1 != x2 and min(x1, x2) <= 38 <= max(x1, x2)]; cy = (min(ys)+max(ys))/2; a = q([(32, cy-7), (44, cy+7)]); d.ellipse(a[0]+a[1], fill=m['tint'])
    if m['id'] == 'RX-02': d.polygon(q(v), fill=m['tint'], **ln)
    if m['id'] == 'B1-C': [d.ellipse(sum(q([(x-8,14),(x+8,28)]), ()), fill='#ffe9a0', **ln) for x in (26,74)]
    return im.resize((n, n), Image.LANCZOS)
def fit(t, w, h): r = min(w/t.width, h/t.height); return t.resize((max(1, round(t.width*r)), max(1, round(t.height*r))), Image.LANCZOS)
def sheet(m):
    W, H, X, C, R = 2100, 1260, 720, 460, 630; im = Image.new('RGB', (W, H), 'white'); d = ImageDraw.Draw(im); t = fit(trim(full(BASE[m['line']][0])), X-80, H-170); im.paste(t, ((X-t.width)//2, 120+(H-140-t.height)//2), t); d.text((30, 26), '출발 기체', fill='#23262a', font=F(48)); d.line((X, 0, X, H), fill='#23262a', width=6)
    for k, (n, t) in enumerate([('머리 모양 안내', head(m))] + [(p, crop(i, g, b)) for p, i, g, b, _ in m['parts']]):
        x, y = X + k % 3 * C, k // 3 * R; t = fit(t, C-50, R-120); d.rectangle((x, y, x+C, y+R), outline='#bbb', width=2); im.paste(t, (x+(C-t.width)//2, y+90+(R-100-t.height)//2), t); d.text((x+22, y+18), f'{k+1}. {n}', fill='#b43c00', font=F(42))
    p = f"{OUT}/{m['id']}.png"; im.save(p); return p
def heads():  # 머리 12종 안내. 왼쪽은 출발 머리
    C = 330; im = Image.new('RGB', (C*8, 900), 'white'); d = ImageDraw.Draw(im)
    for r, (ln, i, b) in enumerate([('연방', 191, (.34, 0, .66, .15)), ('지온', 32, (.28, 0, .66, .17))]):
        t = trim(full(i)); t = fit(t.crop([round(v*s) for v, s in zip(b, t.size*2)]), C-40, 320); im.paste(t, ((C-t.width)//2, r*450+90), t); d.text((20, r*450+20), f'{ln} 출발', fill='#23262a', font=F(36))
        for k, m in enumerate([m for m in MECHS if m['line'] == ln], 1): h = head(m, 300); im.paste(h, (k*C+15, r*450+90), h); d.text((k*C+20, r*450+20), m['id'], fill='#b43c00', font=F(36))
    d.line((0, 450, C*8, 450), fill='#23262a', width=4); d.line((C, 0, C, 900), fill='#23262a', width=4); p = OUT + '/머리_12종.png'; im.save(p); return p
if __name__ == '__main__':
    import sys
    os.makedirs(OUT, exist_ok=True); heads(); big = Image.new('RGB', (1960, 1580), 'white')
    for k, m in enumerate(MECHS): t = Image.open(sheet(m)); t.thumbnail((645, 387)); big.paste(t, (k % 3 * 653, k // 3 * 394))
    if len(sys.argv) > 1: big.save(sys.argv[1], quality=90)
