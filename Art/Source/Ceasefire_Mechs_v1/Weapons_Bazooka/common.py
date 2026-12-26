"""무기 여러 자루가 함께 쓰는 부품. 좌표는 스터드, 앞 -Z, 위 +Y, 오른쪽 +X.
총의 손잡이 가운데는 (0, -0.70, 0.78), 총열 높이는 y 0.05로 정해져 있다. 게임이 이 자리를 손에 맞춘다."""
import os, sys, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'Mechs_Blender'))
from design import *

def ring(z, x, y0, y1, c): return [(a, b, z) for x_, s in ((-x, 1), (x, -1)) for y_, t in ((y0, 1), (y1, -1)) for a, b in ((x_ + s * c, y_), (x_, y_ + t * c))]
def body(*rows): return [p for r in rows for p in ring(*r)]                       # (z, 반폭, 아래, 위, 귀) 단면을 이은 몸통
def both(d, f):
    for m in d.both(): f(m)

def window(d, c, n, w, h, glow, bars=3, depth=.07, up=(0, 1, 0)):
    """갑옷을 파내고 안쪽에 빛나는 판을 둔 창. 앞을 가는 살이 가린다."""
    with d.at(d.basis(c, n, up)):
        d.cut(box(-w / 2 + .012, w / 2 - .012, -h / 2 + .012, h / 2 - .012, -depth - .01, .5)); d.inner = True
        d.frame(d.GUN, (0, 0, 0), (0, 0, 1), (0, 1, 0), w, h, min(.03, h * .3), .022, depth, 2, .006); d.hull(glow, 0, box(-w / 2 + .02, w / 2 - .02, -h / 2 + .02, h / 2 - .02, -depth - .015, -depth + .02))
        for i in range(bars): x = -w / 2 + w * (i + 1) / (bars + 1); d.hull(d.GUN, .004, [(x + a + s * .012, b, z) for s in (-1, 1) for a, b in ((-.02, -h / 2 + .01), (.02, h / 2 - .01)) for z in (-.045, -.012)])
        d.inner = False
def grip(d, m, w=.125, wrap=None):
    """권총 손잡이. 손가락이 감싸는 두께를 넘지 않는다."""
    wrap = d.RUB if wrap is None else wrap; q = lambda y, z: (y, z + (-.70 - y) * .20)             # 아래로 갈수록 뒤로 눕는다
    d.hull(d.DRK, .03, [(x, *q(y, .78 + z)) for x in (-w, w) for y, a, b in ((-.34, -.17, .20), (-1.12, -.155, .16)) for z in (a, b)])
    for i in range(6):
        y = -.50 - i * .098; a, b = q(y, .78)
        for s in (-1, 1): d.hull(wrap, .008, [(s * x, a + v, b + z) for x, k in ((w - .01, 1), (w + .016, .8)) for v in (-.034 * k, .034 * k) for z in (-.125 * k, .125 * k)])
        d.hull(wrap, .008, [(x, a + v, b + z) for x in (-w * .7, w * .7) for v in (-.03, .03) for z in (.145, .185)])
    a, b = q(-1.13, .78); d.hull(m, .022, [(x * k, a + y, b + z) for x in (-w - .035, w + .035) for y, k in ((0, 1), (-.09, .88)) for z in (-.19, .20)]).riv((w + .03, a - .04, b), (-w - .03, a - .04, b), m=.05, r=.014)
def trigger(d, y=-.40, z0=.10, z1=.60):
    d.tube(d.GUN, [(0, y + .02, z0), (0, y - .20, z0 + .02), (0, y - .30, z0 + .12), (0, y - .31, z1 - .10), (0, y - .22, z1)], .030)
    d.hull(d.STL, .008, [(x, y + a, z0 + b) for x in (-.03, .03) for a, b in ((.02, .24), (.02, .33), (-.10, .25), (-.10, .31), (-.20, .20), (-.20, .24))])
def picatinny(d, m, y, z0, z1, w=.085, n=None):
    """위쪽 장착 레일: 등뼈 하나와 가로 이."""
    d.hull(d.GUN, .008, box(-w * .7, w * .7, y - .02, y + .035, z0, z1)); n = n or max(3, round((z1 - z0) / .105)); s = (z1 - z0) / n
    for i in range(n): c = z0 + s * (i + .5); d.hull(m, .006, [(x * w * k, y + h, c + a * s * .28) for x in (-1, 1) for a in (-1, 1) for h, k in ((.03, .8), (.045, 1), (.062, .86))])
def port(d, x, y, z, r, rim=None):
    """옆면의 둥근 구멍. x의 부호가 바깥 방향이다."""
    s = 1 if x > 0 else -1; d.lathe(d.GUN if rim is None else rim, (x, y, z), (s, 0, 0), [(r * .62, .004), (r * .66, .02), (r * .92, .02), (r, .004), (r, -.03)], 22, .005); d.lathe(d.DRK, (x, y, z), (s, 0, 0), [(r * .68, .008), (r * .60, -.012), (0, -.012)], 18, 0)
