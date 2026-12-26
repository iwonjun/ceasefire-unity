"""기체 모양을 적는 도구. 단위는 스터드, 위 +Y, 앞 -Z, 로봇의 오른쪽 +X.
여기서는 모양 목록만 만들고, 실제 모델링과 칠은 build.py가 Blender 기능으로 한다."""
import json, math
from contextlib import contextmanager

add = lambda a, b, k=1: tuple(x + y * k for x, y in zip(a, b))
sub = lambda a, b: tuple(x - y for x, y in zip(a, b))
mul = lambda a, k: tuple(x * k for x in a)
dot = lambda a, b: sum(x * y for x, y in zip(a, b))
cross = lambda a, b: (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
length = lambda a: math.sqrt(dot(a, a))
unit = lambda a: mul(a, 1 / max(1e-12, length(a)))
lerp = lambda a, b, t: tuple(x + (y - x) * t for x, y in zip(a, b))
AX = {'x': (1, 0, 0), 'y': (0, 1, 0), 'z': (0, 0, 1)}

# ---- 점 모음 ----
def S(p):
    """오른쪽 점만 주면 왼쪽을 채운다."""
    return list(p) + [(-a[0],) + tuple(a[1:]) for a in p if abs(a[0]) > 1e-9]
def box(x0, x1, y0, y1, z0, z1): return [(x, y, z) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)]
def boxc(c, s): return box(*[v for i in range(3) for v in (c[i] - s[i] / 2, c[i] + s[i] / 2)])
def oct(x0, x1, y0, y1, z0, z1, c, axis='y'):
    """axis 방향에서 본 네 귀를 c만큼 자른 상자."""
    def four(a0, a1, b0, b1): return [q for a, da in ((a0, c), (a1, -c)) for b, db in ((b0, c), (b1, -c)) for q in ((a + da, b), (a, b + db))]
    if axis == 'y': return [(a, y, b) for a, b in four(x0, x1, z0, z1) for y in (y0, y1)]
    if axis == 'x': return [(x, a, b) for a, b in four(y0, y1, z0, z1) for x in (x0, x1)]
    return [(a, b, z) for a, b in four(x0, x1, y0, y1) for z in (z0, z1)]
def _ex(p, t0, t1, shrink, place):
    c = [sum(q[i] for q in p) / len(p) for i in (0, 1)]; return [place(q, t0) for q in p] + [place([q[i] + (c[i] - q[i]) * shrink for i in (0, 1)], t1) for q in p]
def exZ(xy, z0, z1, shrink=0): return _ex(xy, z0, z1, shrink, lambda q, z: (q[0], q[1], z))
def exX(zy, x0, x1, shrink=0): return _ex(zy, x0, x1, shrink, lambda q, x: (x, q[1], q[0]))
def exY(xz, y0, y1, shrink=0): return _ex(xz, y0, y1, shrink, lambda q, y: (q[0], y, q[1]))
def loft(*rings):
    """[(축값, [(a, b)...])...] 대신 이미 3차원인 고리들을 잇는다."""
    return [p for r in rings for p in r]

def sec(y, x0, x1, z0, z1, c=.12):
    """높이 y에서 자른 단면(귀를 딴 네모). 여러 개를 이으면 갑옷 한 토막이 된다."""
    return [(x, y, z) for x, dx in ((x0, c), (x1, -c)) for z, dz in ((z0, c), (z1, -c)) for x, z in ((x + dx, z), (x, z + dz))]
def slab(p, n, t, grow=0):
    """앞면 p를 n의 반대쪽으로 t만큼 두껍게. grow만큼 뒤가 넓어진다."""
    n = unit(n); c = mul([sum(q[i] for q in p) for i in range(3)], 1 / len(p)); return list(p) + [add(add(q, n, -t), unit(sub(q, c)), grow) for q in p]
def nrm(a, b, c, toward):
    """세 점을 지나는 면의 바깥 방향. toward 쪽을 바깥으로 본다."""
    n = unit(cross(sub(b, a), sub(c, a))); return n if dot(n, toward) > 0 else mul(n, -1)

def seam(a, b, k=.045, t=.07):
    """두 단면 사이 틈 뒤에 넣는 띠: 단면을 k만큼 안으로 줄여 위아래로 t씩."""
    r = [];
    for p, dy in ((a, t), (b, -t)):
        cx, cz = sum(q[0] for q in p) / len(p), sum(q[2] for q in p) / len(p); r += [(q[0] - math.copysign(min(k, abs(q[0] - cx)), q[0] - cx), q[1] + dy, q[2] - math.copysign(min(k, abs(q[2] - cz)), q[2] - cz)) for q in p]
    return r

class Xf:
    def __init__(s, o=(0, 0, 0), x=(1, 0, 0), y=(0, 1, 0), z=(0, 0, 1)): s.o, s.x, s.y, s.z = o, x, y, z
    def d(s, a): return tuple(s.x[i] * a[0] + s.y[i] * a[1] + s.z[i] * a[2] for i in range(3))
    def p(s, a): return add(s.d(a), s.o)
def bone(top, bottom):
    """bottom이 원점이고 위로 top을 향하는 좌표. x는 되도록 바깥(+X)을 향한다."""
    y = unit(sub(top, bottom)); x = unit(sub((1, 0, 0), mul(y, y[0]))); return Xf(bottom, x, y, cross(x, y))
def turn(o, axis, deg):
    a = math.radians(deg); c, s = math.cos(a), math.sin(a); k = 'xyz'.index(axis); v = [[1, 0, 0], [0, 1, 0], [0, 0, 1]]; i, j = (k + 1) % 3, (k + 2) % 3
    v[i][i] = c; v[i][j] = s; v[j][i] = -s; v[j][j] = c; return Xf(o, *map(tuple, v))
def compose(a, b): return Xf(a.p(b.o), a.d(b.x), a.d(b.y), a.d(b.z))

class HB:
    """입체 하나에 붙이는 세부. p는 원하는 면 근처의 점이면 된다."""
    def __init__(s, d, h): s.d, s.h = d, h
    def s(s, ax, *ps, w=.022, dp=.03):
        """면에 판 홈. s('y', p)는 가로줄, s('x', p)는 앞뒤 면의 세로줄."""
        for p in ps: s.h['lines'].append({'p': s.d.P(p), 'ax': s.d.N(AX[ax] if isinstance(ax, str) else ax), 'w': w, 'd': dp})
        return s
    def inset(s, *ps, m=.06, dp=.02):
        for p in ps: s.h['insets'].append({'p': s.d.P(p), 'm': m, 'd': dp})
        return s
    def riv(s, *ps, m=.075, r=.028, mat=None):
        for p in ps: s.h['rivets'].append({'p': s.d.P(p), 'm': m, 'r': r, 'mat': s.d.STL if mat is None else mat})
        return s
    def plate(s, p, mat, m=.06, t=.03, riv=0, inset=0, bevel=.012):
        """면 위에 한 겹 덧댄 판."""
        s.h['plates'].append({'p': s.d.P(p), 'mat': mat, 'm': m, 't': t, 'riv': riv, 'inset': inset, 'bevel': bevel}); return s
    def text(s, t, p, h=.045, mat=None, up=(0, 1, 0)): s.h['marks'].append({'kind': 'text', 'text': t, 'p': s.d.P(p), 'u': s.d.N(up), 'h': h * 1.3, 'mat': s.d.WHT if mat is None else mat}); return s
    def mark(s, kind, p, h, mat, up=(0, 1, 0), text='', poly=()): s.h['marks'].append({'kind': kind, 'text': text, 'p': s.d.P(p), 'u': s.d.N(up), 'h': h, 'mat': mat, 'poly': [((-1 if s.d.mir < 0 else 1) * a, b) for a, b in poly]}); return s

class Design:
    def __init__(s, name):
        s.cuts, s.inner, s.name, s.materials, s.hulls, s.sweeps, s.tubes, s.decals, s.joints, s.part_, s.mir, s.f = [], False, name, [], [], [], [], [], {}, '', 1, Xf(); s.finish = {}
    def mat(s, name, rgb, metal=.05, rough=.46, armor=True, glow=0, dens=1.):
        s.materials.append(dict(name=name, rgb=rgb, metal=metal, rough=rough, armor=armor, glow=glow, dens=dens)); return len(s.materials) - 1
    def common(s):
        s.GUN = s.mat('Metal_Gun', (78, 82, 90), .85, .42, False, dens=.7); s.DRK = s.mat('Metal_Dark', (24, 25, 28), .6, .55, False, dens=.4); s.STL = s.mat('Metal_Steel', (168, 170, 174), .95, .30, False, dens=.7)
        s.BRS = s.mat('Brass', (176, 116, 40), .95, .34, False, dens=.6); s.RUB = s.mat('Rubber', (26, 26, 28), 0, .8, False, dens=.35); s.WHT = s.mat('White', (232, 230, 222), 0, .5, False, dens=1.2); s.YEL = s.mat('Yellow', (246, 186, 10), 0, .45, False, dens=1.1)
    @classmethod
    def load(cls, name, path, skip=()):
        """이미 있는 치수표(RX-02 몸체)를 읽는다. skip에 든 부품은 뺀다."""
        t = json.load(open(path, encoding='utf-8')); d = cls(name); dens = [1, 1, .8, 1, .95, .7, .4, .7, .6, 1.1, .02, .02, .35, .5, 1.2]
        for i, m in enumerate(t['materials']): d.mat(m['name'], tuple(m['rgb']), m['metal'], m['rough'], i <= 4, m['glow'], dens[i])
        for k in ('hulls', 'sweeps', 'tubes', 'decals'): setattr(d, k, [dict({'rivets': [], 'plates': [], 'marks': []}, **e) if k == 'hulls' else e for e in t[k] if e['part'] not in skip])
        for h in d.hulls: h['flat'] = True
        d.joints = {j['name']: tuple(j['p']) for j in t['joints']}; return d
    def scale(s, k):
        """다 그린 뒤 정해진 키에 맞춘다."""
        m = lambda p: tuple(v * k for v in p)
        for h in s.hulls:
            h['p'] = [m(p) for p in h['p']]; h['bevel'] *= k
            for g in ('lines', 'insets', 'rivets', 'plates', 'marks'):
                for e in h[g]: e.update({q: (m(e[q]) if q == 'p' else e[q] * k) for q in ('p', 'w', 'd', 'm', 'r', 't', 'h', 'riv', 'inset', 'bevel') if q in e}); 'poly' in e and e.update(poly=[(a * k, b * k) for a, b in e['poly']])
        for e in s.sweeps: e.update(c=m(e['c']), w=e['w'] * k, h=e['h'] * k, rc=e['rc'] * k, ch=e['ch'] * k, prof=[(a * k, b * k) for a, b in e['prof']])
        for e in s.cuts: e.update(p=[m(p) for p in e['p']])
        for e in s.tubes: e.update(p=[m(p) for p in e['p']], r=e['r'] * k)
        for e in s.decals: e.update(p=m(e['p']), h=e['h'] * k, poly=[(a * k, b * k) for a, b in e['poly']])
        s.joints = {n: m(p) for n, p in s.joints.items()}; return s
    def table(s): return dict(materials=s.materials, hulls=s.hulls, sweeps=s.sweeps, tubes=s.tubes, decals=s.decals, cuts=s.cuts, joints=[{'name': k, 'p': v} for k, v in s.joints.items()])
    # ---- 위치 ----
    def P(s, a): a = s.f.p(a); return (a[0] * s.mir, a[1], a[2])
    def N(s, a): a = s.f.d(a); return (a[0] * s.mir, a[1], a[2])
    @property
    def side(s): return 'R' if s.mir > 0 else 'L'
    def part(s, n, pivot): s.part_ = n; s.joints.setdefault(n, (pivot[0] * s.mir, pivot[1], pivot[2]))
    def both(s):
        for m in (1, -1): s.mir = m; yield m
        s.mir = 1
    @contextmanager
    def at(s, x):
        old, s.f = s.f, compose(s.f, x)
        try: yield
        finally: s.f = old
    # ---- 입체 ----
    def hull(s, m, bevel, p): h = dict(part=s.part_, mat=m, bevel=bevel, p=[s.P(a) for a in p], lines=[], insets=[], rivets=[], plates=[], marks=[], inner=s.inner); s.hulls.append(h); return HB(s, h)
    def lathe(s, m, c, n, prof, seg=24, ch=.012, kind='lathe'):
        if prof[0][0] < 1e-9 < prof[-1][0]: prof = prof[::-1]          # 열린 접시는 테두리에서 가운데로 그려야 바깥을 본다
        R = max(p[0] for p in prof); nn = unit(s.N(n)); up = (0, 1, 0) if abs(nn[1]) < .9 else (0, 0, -1)
        s.sweeps.append(dict(part=s.part_, mat=m, c=s.P(c), n=nn, u=up, w=2 * R, h=2 * R, rc=R, k=max(2, seg // 4), prof=[(R - a, b) for a, b in prof], ch=ch, kind=kind))
    def rod(s, m, a, b, r, seg=20, ch=.012): l = length(sub(b, a)); s.lathe(m, a, sub(b, a), [(0, 0), (r, 0), (r, l), (0, l)], seg, ch, 'rod')
    def cone(s, m, a, b, r0, r1, seg=20, ch=.012): l = length(sub(b, a)); s.lathe(m, a, sub(b, a), [(0, 0), (r0, 0), (r1, l), (0, l)], seg, ch, 'rod')
    def tube(s, m, p, r, rib=0): s.tubes.append(dict(part=s.part_, mat=m, p=[s.P(a) for a in p], r=r, rib=rib))
    def frame(s, m, c, n, up, w, h, rc, t, depth, k=3, ch=.02): s.sweeps.append(dict(part=s.part_, mat=m, c=s.P(c), n=unit(s.N(n)), u=s.N(up), w=w, h=h, rc=rc, k=k, prof=[(0, -depth), (0, 0), (t, 0), (t, -depth)], ch=ch, kind='frame'))
    def cut(s, p):
        """환기구와 추진구 자리를 갑옷에서 파낸다."""
        s.cuts.append(dict(part=s.part_, p=[s.P(a) for a in p]))
    def bolt(s, p, n, r=.03, m=None): n = unit(n); t = r * .5; s.lathe(s.STL if m is None else m, add(p, n, -.004), n, [(r, 0), (r, t), (r * .55, t), (r * .45, t * .35), (0, t * .35)], 8, r * .18, 'bolt')
    def bolts(s, ps, n, r=.03, m=None): [s.bolt(p, n, r, m) for p in ps]
    def piston(s, a, b, r, brass=True):
        n = sub(b, a); l = length(n); q = lambda t: lerp(a, b, t)
        s.lathe(s.GUN, a, n, [(0, 0), (r * 1.15, 0), (r * 1.15, l * .16), (r * .95, l * .2), (r * .95, l * .24), (0, l * .24)], 18, .01)
        s.lathe(s.STL, q(.24), n, [(0, 0), (r * .9, 0), (r * .9, l * .5), (0, l * .5)], 18, .006); s.lathe(s.GUN, q(.74), n, [(0, 0), (r * 1.2, 0), (r * 1.2, l * .1), (r, l * .14), (r, l * .26), (0, l * .26)], 18, .01)
        if brass:
            for t in (.24, .68): s.lathe(s.BRS, q(t), n, [(0, 0), (r * 1.06, 0), (r * 1.06, l * .06), (0, l * .06)], 18, .008)
    def basis(s, c, n, up): n = unit(n); up = unit(sub(up, mul(n, dot(up, n)))); return Xf(c, cross(up, n), up, n)
    def vent(s, c, n, up, w, h, slats, mf=None, ms=None, t=.055, depth=.09, rc=.07):
        mf = s.GUN if mf is None else mf; ms = s.STL if ms is None else ms
        with s.at(s.basis(c, n, up)):
            s.cut(box(-w / 2 + t * .5, w / 2 - t * .5, -h / 2 + t * .5, h / 2 - t * .5, -depth - .01, .6)); s.inner = True
            s.frame(mf, (0, 0, 0), (0, 0, 1), (0, 1, 0), w, h, rc, t, depth); iw, ih = w / 2 - t + .01, h - 2 * t + .02; s.hull(s.DRK, 0, box(-iw, iw, -ih / 2, ih / 2, -depth - .02, -depth + .012)); q = ih / slats
            for i in range(slats): y = -ih / 2 + q * (i + .5); s.hull(ms, .006, [(x, y + q * a, z) for x in (-iw, iw) for a, z in ((-.34, -.022), (-.06, -.022), (.3, -depth + .02), (.04, -depth + .02))])
            s.inner = False
    def bell(s, c, n, r, l, rim=None, inner=None):
        """종 모양 주 추진구."""
        rim = s.STL if rim is None else rim; inner = s.BRS if inner is None else inner; L = lambda m, p, seg=36, ch=.014: s.lathe(m, c, n, [(r * a, l * b) for a, b in p], seg, ch)
        L(s.GUN, [(0, 0), (.5, 0), (.55, .18), (.72, .2), (.78, .36)]); L(rim, [(.78, .34), (.9, .36), (.92, .56), (.86, .58)]); L(s.GUN, [(.86, .56), (.95, .6), (.97, .74), (.9, .76)]); L(rim, [(.9, .74), (1, .78), (1, 1), (.86, 1), (.8, .8), (.62, .42)]); L(s.DRK, [(.64, .46), (.5, .3), (0, .26)], 28, .01)
        for i in range(3): L(inner if i == 1 else s.GUN, [(.44 - i * .13, .26), (.42 - i * .13, .36 + i * .07), (.33 - i * .13, .36 + i * .07), (.31 - i * .13, .26)], 24, .008)
        L(inner, [(.1, .26), (.07, .58), (0, .62)], 12, .006)
    def jet(s, c, n, r, l, rim=None): L = lambda m, p, seg=22, ch=.008: s.lathe(m, c, n, [(r * a, l * b) for a, b in p], seg, ch); L(s.GUN if rim is None else rim, [(0, 0), (.7, 0), (.74, .5), (.92, .55), (1, 1), (.8, 1), (.55, .45)]); L(s.DRK, [(.6, .5), (0, .4)]); L(s.BRS, [(.3, .4), (.22, .72), (0, .74)], 12)
    def nozzle(s, c, n, up, w, h, depth, rim=None):
        """네모 추진구."""
        rim = s.STL if rim is None else rim
        with s.at(s.basis(c, n, up)):
            s.cut(box(-w / 2 + .03, w / 2 - .03, -h / 2 + .03, h / 2 - .03, -depth - .01, .6)); s.inner = True
            s.sweeps.append(dict(part=s.part_, mat=rim, c=s.P((0, 0, 0)), n=s.N((0, 0, 1)), u=s.N((0, 1, 0)), w=w, h=h, rc=.1, k=3, prof=[(-.035, -depth * .55), (-.035, -depth * .4), (0, -depth * .3), (0, 0), (.065, 0), (.085, -depth * .25), (.15, -depth)], ch=.016, kind='frame'))
            s.hull(s.DRK, 0, box(-w / 2 + .14, w / 2 - .14, -h / 2 + .14, h / 2 - .14, -depth - .02, -depth + .015))
            for i in (-1, 0, 1): s.rod(s.GUN if i else s.BRS, (i * w * .2, 0, -depth), (i * w * .2, 0, -depth * .62), h * .11, 12, .006)
            for q in (-1, 1): s.hull(s.GUN, .01, [(x * w * a, q * (h / 2 - b), z) for x in (-1, 1) for a, b, z in ((.33, .1, -.05), (.33, .072, -.05), (.29, .17, -depth * .8), (.29, .14, -depth * .8))])
            s.inner = False
    def text(s, t, p, n, up, h, m=None): n = unit(n); s.decals.append(dict(part=s.part_, kind='text', text=t, p=s.P(p), n=s.N(n), u=s.N(unit(sub(up, mul(n, dot(up, n))))), h=h * 1.3, mat=s.WHT if m is None else m, poly=[]))

    def mark(s, kind, p, n, up, h, m, poly=(), text=''): n = unit(n); s.decals.append(dict(part=s.part_, kind=kind, text=text, p=s.P(p), n=s.N(n), u=s.N(unit(sub(up, mul(n, dot(up, n))))), h=h, mat=m, poly=[((-1 if s.mir < 0 else 1) * a, b) for a, b in poly]))

# ---- 여러 기체가 함께 쓰는 속 뼈대 ----
def finger(d, a, b, w, t0, t1, m):
    y = unit(sub(b, a)); x = unit(cross(y, (0, 0, 1))); l = length(sub(b, a))
    with d.at(Xf(a, x, y, cross(x, y))):
        d.lathe(d.GUN, (0, 0, -w * .52), (0, 0, 1), [(0, 0), (t0 * .46, 0), (t0 * .46, w * 1.04), (0, w * 1.04)], 14, .008); d.bolt((0, 0, -w * .52), (0, 0, -1), t0 * .2); d.hull(d.DRK, .008, box(-t0 * .28, t0 * .28, 0, l, -w * .33, w * .33))
        d.hull(m, .016, [(x * a * t, l * y, z * w * q) for x in (-1, 1) for z in (-1, 1) for a, t, y, q in ((.5, t0, .16, .5), (.56, t0, .4, .5), (.5, t1, .92, .46))]).s('y', (-t0 * .55, l * .62, 0), (t0 * .55, l * .62, 0), w=.012, dp=.014)
def hand(d, W, k=1., arm=None, fin=None, lamp=None, plate=True, curl=1., fist=False):
    """손목 W에 붙는 손. 손등이 바깥(+X)을 본다. k는 크기, curl은 손가락이 굽은 정도, fist는 말아 쥔 주먹."""
    fin = d.DRK if fin is None else fin; q = lambda x, y, z: (W[0] + x * k, W[1] + y * k, W[2] + z * k)
    d.lathe(d.GUN, q(.02, -.18, -.04), (-.08, 1, .1), [(a * k, b * k) for a, b in ((0, 0), (.22, 0), (.22, .05), (.18, .07), (.18, .11), (.22, .13), (.22, .2), (0, .2))], 24, .01)
    d.hull(d.DRK, .03, [q(x, y, z) for x, y, z in box(-.10, .24, -.66, -.10, -.36, .14)])
    if plate: d.hull(arm, .03, [q(*p) for p in ((.20, -.14, -.34), (.20, -.14, .16), (.34, -.20, -.30), (.34, -.20, .12), (.36, -.58, -.38), (.36, -.58, .18), (.20, -.64, -.40), (.20, -.64, .20))]).s('y', q(.36, -.45, -.1)).riv(q(.36, -.4, -.1), m=.07 * k, r=.02)
    if lamp is not None: d.lathe(d.DRK, q(.10, -.04, -.05), (1, 0, 0), [(0, 0), (.19, 0), (.205, .1), (.205, .2), (.17, .225), (.145, .225), (.13, .15), (0, .15)], 32, .01); d.lathe(d.STL, q(.29, -.04, -.05), (1, 0, 0), [(.15, 0), (.15, .045), (.125, .045), (.12, 0)], 32, .006); d.lathe(lamp, q(.24, -.04, -.05), (1, 0, 0), [(0, .09), (.05, .085), (.09, .06), (.12, .01), (.12, 0)], 24, 0)
    for i in range(4):
        z = -.34 + i * .172; g = (.95, 1, 1, .84)[i]; e = i * .012; a = (.13, -.67 + e, z); b = add(a, (-.05 * curl, -.27 * g, -.005)); c = add(b, ((-.13 - .02 * i) * curl, -.21 * g, 0)); t = add(c, ((-.16 - .01 * i) * curl, -.13 * g, .01))
        if fist: b, c, t = add(a, (-.03, -.24 * g, 0)), add(a, (-.27, -.33 * g, 0)), add(a, (-.36, -.15 * g, 0))
        d.hull(d.GUN, .012, [q(*p) for p in box(.05, .2, -.68, -.60, z - .06, z + .06)])
        for u, v, w, t0, t1 in ((a, b, .148, .165, .155), (b, c, .142, .15, .14), (c, t, .134, .135, .085)): finger(d, q(*u), q(*v), w * k, t0 * k, t1 * k, fin)
    a, b, c, t = (-.10, -.32, -.42), (-.28, -.50, -.58), (-.42, -.74, -.64), (-.48, -.96, -.62); b, c, t = ((-.27, -.46, -.55), (-.36, -.66, -.52), (-.33, -.82, -.40)) if fist else (b, c, t); d.hull(d.GUN, .02, [q(*p) for p in boxc((-.10, -.34, -.38), (.2, .22, .16))])
    for u, v, w, t0, t1 in ((a, b, .16, .17, .16), (b, c, .15, .16, .145), (c, t, .14, .14, .09)): finger(d, q(*u), q(*v), w * k, t0 * k, t1 * k, fin)
def track(d, x0, x1, z0, z1, y0, y1, pad, m, wheel, fr=.5, bk=.5):
    """무한궤도: 둥근 고리를 따라 놓은 판과 바퀴. fr, bk는 앞뒤 끝이 둥근 정도."""
    r = (y1 - y0) / 2; rf, rb = r * fr * 2, r * bk * 2; P = []
    def arc(cz, cy, rad, a0, a1, n): return [(cz + rad * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy + rad * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]
    q = r - .092; P = arc(z1 - r, y0 + r, q, -90, 90, 10) + arc(z0 + r, y0 + r, q, 90, 270, 10); P.append(P[0]); run = [0]
    for a, b in zip(P, P[1:]): run.append(run[-1] + math.dist(a, b))
    n = max(8, round(run[-1] / pad)); xm = (x0 + x1) / 2
    for i in range(n):
        s_ = (i + .5) * run[-1] / n; j = next(j for j in range(1, len(run)) if run[j] >= s_); f = (s_ - run[j - 1]) / max(1e-9, run[j] - run[j - 1]); z, y = lerp(P[j - 1], P[j], f); tz, ty = unit(sub(P[j], P[j - 1])); l = run[-1] / n * .42
        with d.at(Xf((xm, y, z), (1, 0, 0), (0, -tz, ty), (0, ty, tz))): h = (x1 - x0) / 2; d.hull(m, .008, [(x, t, q) for x in (-h, h) for t, q in ((.0, -l), (.0, l), (.055, -l), (.055, l))]); d.hull(d.DRK, 0, box(-h * .5, h * .5, .05, .09, -l * .5, l * .5))
    d.hull(d.DRK, .01, [(x, y0 + r + (r - .085) * math.sin(math.radians(a)), c + (r - .085) * math.cos(math.radians(a)) * s_) for x in (x0 + .04, x1 - .04) for c, s_ in ((z1 - r, 1), (z0 + r, -1)) for a in (-90, -45, 0, 45, 90)])
    for z in wheel:
        for x, s_ in ((x0 + .03, -1), (x1 - .03, 1)): d.lathe(d.GUN, (x, y0 + r, z), (s_, 0, 0), [(0, 0), (r * .72, 0), (r * .72, .03), (r * .5, .04), (r * .42, .015), (r * .22, .015), (r * .18, .05), (0, .05)], 24, .006)
def disc(d, c, n, r, t, rim=None):
    """관절 옆면 원판: 테, 안쪽 단, 볼트."""
    d.lathe(d.GUN, c, n, [(0, 0), (r, 0), (r, t * .8), (r * .84, t), (r * .74, t), (r * .70, t * .8), (r * .55, t * .8), (r * .52, t * .92), (0, t * .92)], 32, .012); n = unit(n)
    if rim is not None: d.lathe(rim, add(c, n, t * .78), n, [(r * .9, 0), (r * .9, t * .3), (r * .78, t * .3), (r * .76, 0)], 32, .006)
    u = unit(cross(n, (0, 1, 0) if abs(n[1]) < .9 else (1, 0, 0))); v = cross(n, u)
    for i in range(6): a = i * math.pi / 3; d.bolt(add(add(add(c, n, t * .92), u, r * .36 * math.cos(a)), v, r * .36 * math.sin(a)), n, r * .06)
