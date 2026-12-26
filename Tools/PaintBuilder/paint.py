"""부대 마크 5개와 도색에 쓰는 손그림을 만든다.
python Tools/PaintBuilder/paint.py
나오는 것: Resources/Marks/*.png(512), Art/Paints/pencil.png(앞·뒤·왼쪽·오른쪽 네 칸, 한 칸이 4m), Art/Paints/number.png"""
import math, pathlib, random
from PIL import Image, ImageDraw, ImageFont
ROOT = pathlib.Path(__file__).resolve().parents[2]; GAME = ROOT / 'Unity/Assets/Game'; FONT = str(GAME / 'Resources/Fonts/NotoSansKR-Bold.ttf'); K = 4; N = 512 * K
TEAL, NIGHT, BONE, GOLD, RED = (112, 214, 192), (17, 25, 34), (232, 226, 210), (242, 178, 64), (200, 62, 48)
def patch():
    im = Image.new('RGBA', (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(im); d.ellipse((20, 20, N - 20, N - 20), fill=BONE); d.ellipse((74, 74, N - 74, N - 74), fill=NIGHT); d.ellipse((104, 104, N - 104, N - 104), outline=BONE, width=12)
    return im, d
def s(*xy): return [(N / 2 + x * N / 2, N / 2 - y * N / 2) for x, y in xy]
def curve(a, b, c, e, n=40): return [tuple((1 - t) ** 3 * a[i] + 3 * (1 - t) ** 2 * t * b[i] + 3 * (1 - t) * t * t * c[i] + t ** 3 * e[i] for i in (0, 1)) for t in [k / n for k in range(n + 1)]]
def stroke(d, pts, w, col): p = s(*pts); w = w * N / 2; d.line(p, fill=col, width=int(w), joint='curve'); [d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), fill=col) for x, y in (p[0], p[-1])]
def word(d, t, at, size, col): f = ImageFont.truetype(FONT, int(size * N / 2)); x, y = s(at)[0]; d.text((x, y), t, font=f, fill=col, anchor='mm')
def bull():
    im, d = patch(); flip = lambda p: [(-x, y) for x, y in reversed(p)]
    horn = curve((0.2, 0.3), (0.5, 0.28), (0.66, 0.4), (0.6, 0.66)) + curve((0.6, 0.66), (0.5, 0.5), (0.4, 0.46), (0.16, 0.47)); [d.polygon(s(*p), fill=GOLD) for p in (horn, flip(horn))]
    ear = [(0.24, 0.24), (0.5, 0.2), (0.44, 0.06), (0.25, 0.08)]; [d.polygon(s(*p), fill=BONE) for p in (ear, flip(ear))]
    side = [(0.2, 0.46), (0.28, 0.26), (0.26, 0.02), (0.17, -0.26), (0.22, -0.42), (0.15, -0.58)]; d.polygon(s(*(side + flip(side))), fill=BONE); [d.polygon(s(*[(m * x, y) for x, y in ((0.1, 0.1), (0.21, 0.17), (0.2, 0.06))]), fill=NIGHT) for m in (-1, 1)]
    d.rectangle(s((-0.15, -0.36), (0.15, -0.38))[0] + s((-0.15, -0.36), (0.15, -0.38))[1], fill=NIGHT); [d.ellipse((*s((m * 0.09 - 0.028, -0.425))[0], *s((m * 0.09 + 0.028, -0.48))[0]), fill=NIGHT) for m in (-1, 1)]; d.arc((*s((-0.12, -0.44))[0], *s((0.12, -0.7))[0]), -30, 210, fill=GOLD, width=48) # 코에 낀 볼트 고리
    [d.line(s((m * 0.05, 0.4), (m * 0.05, 0.2)), fill=NIGHT, width=18) for m in (-1, 1)]; return im
def strings():
    im, d = patch(); cols = [(150, 86, 46), (238, 236, 228), (128, 126, 122), (52, 158, 84), (246, 190, 44), (58, 122, 222)]
    for i, c in enumerate(cols): x = (i - 2.5) * 0.1; stroke(d, curve((x * 3.4, 0.62 - abs(x) * 0.5), (x * 2.6, 0.3), (x * 0.4, 0.26), (x * 0.5, 0.02)), 0.062, c); stroke(d, curve((x * 0.5, 0.02), (x * 0.4, -0.2), (x * 2.7, -0.2), (x * 2.9, -0.6 + abs(x) * 0.5)), 0.062, c)
    d.rounded_rectangle((*s((-0.2, 0.1))[0], *s((0.2, -0.07))[0]), 60, fill=TEAL); [d.line(s((x, 0.09), (x - 0.05, -0.06)), fill=NIGHT, width=12) for x in (-0.09, 0.02, 0.13)]; return im
def clause():
    im, d = patch(); [d.polygon(s(*[(m * x, y) for x, y in ((0.02, -0.5), (0.02, 0.36), (0.12, 0.43), (0.36, 0.43), (0.6, 0.36), (0.6, -0.48), (0.36, -0.42), (0.12, -0.42))]), fill=BONE) for m in (-1, 1)]
    [d.line(s((m * 0.13, 0.2 - i * 0.12), (m * 0.5, 0.2 - i * 0.12)), fill=(150, 146, 134), width=14) for m in (-1, 1) for i in range(5)]; d.ellipse((*s((-0.36, 0.33))[0], *s((0.36, -0.39))[0]), fill=RED); d.ellipse((*s((-0.31, 0.28))[0], *s((0.31, -0.34))[0]), outline=BONE, width=14); word(d, '37', (0, -0.05), 0.4, BONE); return im
def pens():
    im, d = patch()
    def stick(turn, body, tip, band, lead):
        c, q = math.cos(turn), math.sin(turn); r = lambda *p: s(*[(x * c - y * q, x * q + y * c) for x, y in p]); d.polygon(r((-0.07, 0.66), (0.07, 0.66), (0.07, -0.4), (-0.07, -0.4)), fill=body); d.polygon(r((-0.07, -0.4), (0.07, -0.4), (0, -0.7)), fill=tip); d.polygon(r((-0.022, -0.6), (0.022, -0.6), (0, -0.7)), fill=lead); d.polygon(r((-0.07, 0.66), (0.07, 0.66), (0.07, 0.52), (-0.07, 0.52)), fill=band); d.line(r((0.0, 0.5), (0.0, -0.38)), fill=tuple(int(x * 0.8) for x in body), width=16)
    stick(math.radians(38), GOLD, (222, 188, 140), RED, NIGHT); stick(math.radians(-38), (62, 104, 168), (190, 196, 204), BONE, NIGHT); return im
def cup():
    im, d = patch(); d.arc((*s((0.24, 0.12))[0], *s((0.62, -0.26))[0]), -100, 120, fill=BONE, width=70); d.polygon(s(*([(-0.42, 0.18)] + curve((-0.42, 0.18), (-0.4, -0.2), (-0.3, -0.38), (-0.18, -0.44)) + [(0.18, -0.44)] + curve((0.18, -0.44), (0.3, -0.38), (0.4, -0.2), (0.42, 0.18)))), fill=BONE); d.ellipse((*s((-0.42, 0.25))[0], *s((0.42, 0.11))[0]), fill=(206, 200, 184)); d.ellipse((*s((-0.36, 0.225))[0], *s((0.36, 0.13))[0]), fill=(170, 92, 38)); d.polygon(s((-0.5, -0.5), (0.5, -0.5), (0.4, -0.57), (-0.4, -0.57)), fill=TEAL)
    [stroke(d, curve((x, 0.32), (x + 0.12, 0.42), (x - 0.12, 0.5), (x + 0.02, 0.64 - abs(x) * 0.4)), 0.035, TEAL) for x in (-0.18, 0, 0.18)]; return im # 세 번 우린 김
def pencil():
    # 붉은 정비 연필. 칸 하나는 가로세로 4m이고 아래가 바닥이다
    P = 2048; im = Image.new('RGBA', (P * 2, P * 2), (190, 34, 28, 0)); d = ImageDraw.Draw(im); r = random.Random(37); f = lambda n: ImageFont.truetype(FONT, n)
    def wob(pts, col, w=9):
        for _ in range(2): q = [(x + r.uniform(-3, 3), y + r.uniform(-3, 3)) for x, y in pts]; d.line(q, fill=col, width=w, joint='curve')
    def ring(x, y, a, b, col): st = r.uniform(0, 6); wob([(x + math.cos(st + t * 0.17) * a * (1 + t * 0.0012), y + math.sin(st + t * 0.17) * b * (1 + t * 0.0014)) for t in range(42)], col)
    def note(t, x, y, n, col): g = Image.new('RGBA', (900, 260), (0, 0, 0, 0)); ImageDraw.Draw(g).text((450, 130), t, font=f(n), fill=col, anchor='mm'); g = g.rotate(r.uniform(-7, 7), resample=Image.BICUBIC); im.alpha_composite(g, (max(0, int(x - 450)), max(0, int(y - 130))))
    for c in range(4):
        ox, oy = c % 2 * P, c // 2 * P; red = (214, 40, 30, 245); at = lambda x, h: (ox + P / 2 + x * 512, oy + P - h * 512)
        for x, h, a in ((-0.62, 3.55, 70), (0.55, 3.0, 85), (-0.6, 1.72, 95), (0.62, 1.7, 95), (0.05, 2.45, 60), (-0.72, 0.62, 80), (0.75, 0.6, 72), (1.12, 3.4, 90), (-1.15, 3.3, 90)): X, Y = at(x + r.uniform(-0.08, 0.08), h + r.uniform(-0.07, 0.07)); ring(X, Y, a, a * r.uniform(0.7, 0.95), red)
        for t, x, h, n in (('확인', -0.2, 3.3, 78), ('반 바퀴', 0.55, 2.62, 60), ('조임', -0.72, 1.35, 72), ('조임', 0.72, 1.32, 72), ('말했음', 0.35, 3.78, 62), ('들었음', -0.5, 2.85, 62), ('3.14', -0.85, 0.95, 64), ('새것', 0.9, 0.98, 66), ('왼쪽부터', -1.15, 2.9, 56), ('OK', 1.15, 2.95, 74)): note(t, *at(x + r.uniform(-0.05, 0.05), h), n, red)
        for x, h, k in ((-0.95, 3.75, 1), (0.2, 2.05, 1.2), (-0.45, 2.2, 0.9), (0.95, 2.1, 1), (-0.9, 0.35, 0.9), (0.5, 0.95, 1)): X, Y = at(x, h); wob([(X - 34 * k, Y - 8 * k), (X - 8 * k, Y + 28 * k), (X + 52 * k, Y - 52 * k)], red, 12)
        for x, h, l, a in ((-0.1, 3.05, 230, 0.12), (-0.85, 1.05, 170, 1.4), (0.8, 1.1, 170, 1.7), (0.3, 3.5, 160, -0.2)): X, Y = at(x, h); wob([(X, Y), (X + math.cos(a) * l, Y + math.sin(a) * l)], red); [wob([(X + math.cos(a) * l, Y + math.sin(a) * l), (X + math.cos(a) * l - math.cos(a + e) * 36, Y + math.sin(a) * l - math.sin(a + e) * 36)], red) for e in (-0.5, 0.5)]
    return im
def number(): im = Image.new('RGBA', (1024, 512), (226, 230, 232, 0)); d = ImageDraw.Draw(im); d.text((512, 250), '4:11', font=ImageFont.truetype(FONT, 330), fill=(226, 230, 232, 255), anchor='mm'); return im
if __name__ == '__main__':
    out = GAME / 'Resources/Marks'; out.mkdir(exist_ok=True); art = ROOT / 'Art/Paints'; art.mkdir(exist_ok=True)
    for f in (bull, strings, clause, pens, cup): f().resize((512, 512), Image.LANCZOS).save(out / f'{f.__name__}.png')
    pencil().save(art / 'pencil.png'); number().save(art / 'number.png'); print('마크 5개, 손그림 2장')
