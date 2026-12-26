"""비교판을 만든다. python compare.py <렌더 폴더> <설정화> <출력 폴더>"""
import sys, os
from PIL import Image, ImageDraw, ImageFont
R, sheet, out = sys.argv[1:4]; BG = (226, 228, 232); INK = (28, 30, 36); f = lambda s, b=True: ImageFont.truetype('C:/Windows/Fonts/malgunbd.ttf' if b else 'C:/Windows/Fonts/malgun.ttf', s)
def r(n, w):
    im = Image.open(f'{R}/{n}.png').convert('RGBA'); b = Image.new('RGBA', im.size, BG + (255,)); b.alpha_composite(im); b = b.convert('RGB'); return b.resize((w, round(b.height * w / b.width)), 3)
def tag(im, xy, t, c=INK, s=40):
    d = ImageDraw.Draw(im); b = d.textbbox(xy, t, font=f(s)); d.rounded_rectangle((b[0] - 16, b[1] - 10, b[2] + 16, b[3] + 12), 8, fill=c); d.text(xy, t, font=f(s), fill='white')
CP, BL, SH = (32, 84, 160), (190, 88, 16), (70, 72, 78)
# 1: 네 방향
sh = Image.open(sheet).convert('RGB'); W = 760; k = W / (7.6 * 70); rows = []
crop = [sh.crop((int(cx - 266), 0, int(cx + 266), 724)) for cx in (348, 900, 1424, 1902)]
H = round(W * 1.36); im = Image.new('RGB', (W * 4, H * 3 + 40), BG)
for i, c in enumerate(crop): im.paste(c.resize((W, round(724 * W / 532)), 3), (W * i, 0))
for j, n in enumerate(('cpp', 'bl')):
    for i, v in enumerate(('front', 'back', 'left', 'right')): im.paste(r(f'{n}_{v}', W), (W * i, H * (j + 1) + 20 * (j + 1)))
for j, (t, c) in enumerate((('설정화 (아스트라)', SH), ('C++', CP), ('Blender', BL))): tag(im, (34, 26 + j * (H + 20)), t, c)
im.save(f'{out}/1_네방향.jpg', quality=90)
# 2: 앞뒤 비스듬히
a = [r(n, 1300) for n in ('cpp_hero', 'bl_hero', 'cpp_heroback', 'bl_heroback')]; h = a[0].height; im = Image.new('RGB', (2600, h * 2), BG)
for i, x in enumerate(a): im.paste(x, (1300 * (i % 2), h * (i // 2)))
tag(im, (40, 36), 'C++', CP, 52); tag(im, (1340, 36), 'Blender', BL, 52); im.save(f'{out}/2_앞뒤.jpg', quality=90)
# 3, 4: 확대
for name, vs in (('3_확대_상체', ('face', 'chest', 'pack')), ('4_확대_하체와손', ('hand', 'calf', 'leg'))):
    L = [(r('cpp_' + v, 1300), r('bl_' + v, 1300)) for v in vs]; im = Image.new('RGB', (2620, sum(x.height for x, _ in L) + 20 * (len(L) - 1)), 'white'); y = 0
    for p, q in L: im.paste(p, (0, y)); im.paste(q, (1320, y)); y += p.height + 20
    tag(im, (36, 30), 'C++', CP, 48); tag(im, (1356, 30), 'Blender', BL, 48); im.save(f'{out}/{name}.jpg', quality=90)
# 5: 관절 자세
p, q = r('cppP_action', 1500), r('blP_action', 1500); im = Image.new('RGB', (3000, p.height), BG); im.paste(p, (0, 0)); im.paste(q, (1500, 0)); tag(im, (40, 36), 'C++', CP, 52); tag(im, (1540, 36), 'Blender', BL, 52); im.save(f'{out}/5_관절자세.jpg', quality=90)
