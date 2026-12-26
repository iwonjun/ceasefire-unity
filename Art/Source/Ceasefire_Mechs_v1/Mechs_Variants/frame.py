"""개수형 기체가 같이 쓰는 것: 완성된 기체의 뼈대를 불러오는 일, 부품을 떼는 일, 여러 기체에 쓰는 작은 부품.
완성된 mech_B1.py, mech_R21.py, RX-02의 치수표는 읽기만 한다. 관절 이름과 자리는 그대로라 게임의 자세를 그대로 쓴다."""
import sys, os, inspect; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Mechs_Blender'))
from design import *
import mech_B1, mech_R21, mech_RX02
B1S, R21S = 10.4 / 10.045, 9.2 / 10.10                     # 그린 치수를 정해진 키로 바꾸는 비율

def spot(e):
    p = e['p'] if 'p' in e and isinstance(e['p'], list) else [e['c']] if 'c' in e else [e['p']]
    return [sum(q[i] for q in p) / len(p) for i in range(3)]
def clear(d, part, keep=None):
    """부품에서 떼어 낸다. keep(가운데 점, 재질 번호)가 참인 조각은 남긴다."""
    k = lambda e: e['part'] != part or (keep is not None and keep(spot(e), e.get('mat', -1)))
    for n in ('hulls', 'sweeps', 'tubes', 'decals', 'cuts'): setattr(d, n, [e for e in getattr(d, n) if k(e)])
def one(d, m, f, *a):
    """한쪽만 만든다. m이 1이면 오른쪽, -1이면 왼쪽."""
    old, d.mir = d.mir, m
    try: f(d, *a)
    finally: d.mir = old
def rename(d, names):
    """표식의 글자를 바꾼다. None이면 뺀다."""
    for h in d.hulls: h['marks'] = [dict(m, text=names.get(m['text'], m['text'])) for m in h['marks'] if names.get(m['text'], 1) is not None]
    d.decals = [dict(m, text=names.get(m['text'], m['text'])) for m in d.decals if names.get(m['text'], 1) is not None]
def big(d, t):
    """가슴의 큰 번호를 바꾸거나 뺀다."""
    d.decals = [dict(m, text=t) if m['kind'] == 'big' else m for m in d.decals if m['kind'] != 'big' or t]
def blank(d, marks=True, rivets=True):
    for h in d.hulls:
        if marks: h['marks'] = []
        if rivets: h['rivets'] = []
    if marks: d.decals = []
    if rivets: d.sweeps = [e for e in d.sweeps if e['kind'] != 'bolt']
def b1(name, G, O, B, Y, glow=(18, 214, 226), hot=(190, 255, 255)):
    """B1의 재질을 원래 순서대로, 색만 바꿔 만든다."""
    d = Design(name); d.G, d.O, d.B, d.Y, d.F = d.mat('Armor_Green', G), d.mat('Armor_Olive', O), d.mat('Armor_Brown', B), d.mat('Armor_Grey', Y, .15, .5), d.mat('Frame', (50, 52, 57), .35, .5, True, dens=.8)
    d.common(); d.finish.update(wear=.45); d.GLW = d.mat('Glow_Cyan', glow, 0, .25, False, 1.); d.materials[d.GLW].update(map=hot, hot=(.35, .5)); d.LENS = d.mat('Lens', (44, 56, 50), .1, .06, False, .06); return d
def r21(name, R, RD, B, GRY, GLD, orange=(255, 140, 46), eye=(255, 140, 46), edge=None):
    d = Design(name); d.R, d.RD, d.B, d.GRY, d.F = d.mat('Armor_Crimson', R, .06, .43), d.mat('Armor_Maroon', RD, .06, .46), d.mat('Armor_Black', B, .12, .42), d.mat('Armor_Grey', GRY, .15, .5), d.mat('Frame', (46, 46, 50), .35, .5, True, dens=.8)
    d.common(); d.GLD = d.mat('Gold', GLD, .72, .30, False, dens=.8); d.BAR = d.mat('Barrel', (60, 58, 66), .75, .32, False, dens=.8); d.ORG = d.mat('Glow_Orange', orange, 0, .25, False, 1.); d.EYE = d.mat('Glow_Yellow', eye, 0, .25, False, 1.); d.LENS = d.mat('Lens', (96, 52, 20), .1, .06, False, .06)
    d.materials[d.ORG].update(map=(255, 220, 120), cell=True); d.materials[d.EYE].update(map=(255, 235, 150), cell=True); d.finish.update(wear=.30); edge and d.finish.update(edge=edge); return d
def _bare():
    """R-21의 팔에서 쌍열포와 방패를 만드는 토막을 뺀 함수."""
    s = inspect.getsource(mech_R21.arm); a = s.index('    if d.mir > 0:'); b = s.index("    d.part(f'MK2_Arm{q}_Wrist{q}'"); g = dict(mech_R21.__dict__); s = s[:a] + s[b:]; s = s.replace('1.25, True)', '1.15)'); exec(s, g); return g['arm']
arm21 = _bare()

# ---- 작은 부품 ----
def lens(d, c, n, r, l, glass, ring=None):
    """둥근 통 끝의 유리."""
    ring = d.STL if ring is None else ring; n = unit(n); d.lathe(d.DRK, c, n, [(0, 0), (r, 0), (r, l), (r * .86, l + r * .12), (r * .78, l + r * .12), (r * .74, l - r * .25), (0, l - r * .25)], 32, .008); d.lathe(ring, add(c, n, l * .82), n, [(r, 0), (r * 1.06, 0), (r * 1.06, r * .14), (r, r * .14)], 32, .004); d.lathe(glass, add(c, n, l - r * .24), n, [(0, r * .24), (r * .35, r * .2), (r * .62, r * .08), (r * .74, 0)], 28, 0)
def drum(d, m, a, b, r, wire, turns=9):
    """줄이 감긴 통."""
    v = unit(sub(b, a)); l = length(sub(b, a)); d.rod(d.GUN, a, b, r * .55, 24)
    for t in (0, l - .04): d.lathe(m, add(a, v, t), v, [(0, 0), (r, 0), (r, .04), (0, .04)], 32, .008)
    for i in range(turns): d.lathe(wire, add(a, v, .05 + (l - .1) * (i + .5) / turns), v, [(r * .5, -l * .46 / turns), (r * .8, -l * .46 / turns), (r * .84, 0), (r * .8, l * .46 / turns), (r * .5, l * .46 / turns)], 24, .004)
def bars(d, m, pts, r=.035):
    for a, b in zip(pts, pts[1:]): d.rod(m, a, b, r, 12, .006)
    for p in pts: d.lathe(m, add(p, (0, -r, 0)), (0, 1, 0), [(0, 0), (r * 1.05, r * .2), (r * 1.05, r * 1.8), (0, r * 2)], 12, .003)
