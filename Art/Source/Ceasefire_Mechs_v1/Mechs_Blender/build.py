"""기체 하나를 Blender로 만든다: 모델링, UV, 칠, 굽기, 내보내기.
blender -b -P build.py -- <기체 이름> [해상도] [샘플] [출력 폴더]
모양은 mech_<이름>.py에 있다. WEAPON_DIR를 주면 그 폴더의 weapon_<이름>.py를 만든다. 결과는 out/<이름>.glb 와 out/<이름>.blend."""
import bpy, bmesh, json, math, sys, os, random, time, importlib
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); a = sys.argv[sys.argv.index('--') + 1:]; NAME = a[0]; RES = int(a[1]) if len(a) > 1 else 4096; SPP = int(a[2]) if len(a) > 2 else 24; out = a[3] if len(a) > 3 else os.path.join(HERE, 'out'); os.makedirs(out, exist_ok=True)
t0 = time.time(); lap = lambda s: print(f'{time.time() - t0:6.1f}s {s}', flush=True)
W = os.environ.get('WEAPON_DIR'); W and sys.path.insert(0, W); design = importlib.import_module(('weapon_' if W else 'mech_') + NAME.replace('-', '')).design(); D = design.table(); M = D['materials']; ARMOR = [m['armor'] for m in M]; GLOW = [bool(m['glow']) for m in M]
bpy.ops.wm.read_factory_settings(use_empty=True); scene = bpy.context.scene
to = lambda p: Vector((p[0], -p[2], p[1]))           # 게임 좌표(위 Y, 앞 -Z) -> Blender(위 Z, 앞 +Y)
random.seed(7); groups = {}                            # 부품 이름 -> 완성된 메시 목록

def face_attr(me, name, v):
    a = me.attributes.get(name) or me.attributes.new(name, 'FLOAT', 'FACE'); a.data.foreach_set('value', np.asarray(v, np.float32))
def get_attr(me, name):
    v = np.zeros(len(me.polygons), np.float32); a = me.attributes.get(name)
    if a: a.data.foreach_get('value', v)
    return v
def tag(me, mat, tone, under):
    """칠할 때 쓸 정보를 면마다 적는다: 재질 번호, 밝기 차이, 표식 밑 재질, 둥근 모서리인지."""
    n = len(me.polygons); edge = get_attr(me, 'edge')
    for a in list(me.attributes):
        if a.name in ('edge', 'bevel_weight_edge'): me.attributes.remove(a)
    for name, v in (('mat', np.full(n, mat)), ('tone', np.full(n, tone)), ('under', np.full(n, under)), ('edge', edge)): face_attr(me, name, v)
def bake_mods(ob):
    dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg)); return me
KIND, NOW = {}, ['']
def add(part, me, mat, tone=None, under=None):
    KIND[NOW[0]] = KIND.get(NOW[0], 0) + sum(len(p.vertices) - 2 for p in me.polygons)
    tag(me, mat, random.random() if tone is None else tone, mat if under is None else under); groups.setdefault(part, []).append(me)
def obj(me): o = bpy.data.objects.new('tmp', me); scene.collection.objects.link(o); return o
def drop(o): bpy.data.objects.remove(o)

def flatten(bm, lim=.19):
    """거의 평평한데 살짝 뒤틀린 이웃 면들을 한 면으로 합친 뒤 꼭짓점을 다시 구한다(대각선 금 방지)."""
    F = sorted(bm.faces, key=lambda f: -f.calc_area()); seen, N, K = set(), [], []
    for f in F:
        if f in seen or f.calc_area() < 1e-9: continue
        seen.add(f); g = [f]; n = f.normal * f.calc_area()
        for x in g:
            for e in x.edges:
                for y in e.link_faces:
                    if y not in seen and y.calc_area() > 1e-9 and n.normalized().dot(y.normal) > math.cos(lim): seen.add(y); g.append(y); n += y.normal * y.calc_area()
        n.normalize(); A = sum(x.calc_area() for x in g); N.append(n); K.append(sum(n.dot(x.calc_center_median()) * x.calc_area() for x in g) / A)
    N, K = np.array(N), np.array(K); m = len(N)
    if m < 4: return None
    i = np.array([(a, b, c) for a in range(m) for b in range(a + 1, m) for c in range(b + 1, m)]); A = N[i]; d = np.linalg.det(A); ok = abs(d) > 1e-4; i, A = i[ok], A[ok]
    X = np.linalg.solve(A, K[i][..., None])[..., 0]; X = X[(X @ N.T <= K + 1e-6).all(1)]; P = []
    for x in X:
        if all(((x - y) ** 2).sum() > 1e-8 for y in P): P.append(x)
    return [Vector(x) for x in P] if len(P) >= 4 else None
def pick(planes, p, n=None):
    """점 p에 가장 가까운, p를 품은 면."""
    best, e = None, .35
    for q in planes:
        k = abs((p - q[1]).dot(q[0])); P = q[2]; o = p - q[0] * (p - q[1]).dot(q[0])
        if k < e and all(q[0].cross(b - a).dot(o - a) > -1e-3 for a, b in zip(P, P[1:] + P[:1])): best, e = q, k
    return best
def groove_cutter(lines, bevel):
    """패널 라인 칼날: 바닥이 좁은 사다리꼴 막대. 양 끝이 둥근 모서리까지 넘어가 선이 판을 감싼다."""
    bm = bmesh.new()
    for g in lines:
        a, b, n = to(g['a']), to(g['b']), to(g['n']).normalized(); d = b - a; L = d.length
        if L < .03: continue
        d.normalize(); s = n.cross(d); e = bevel * .9 + .004; w, dp = g['w'] / 2, g['d']; a, b = a - d * e, b + d * e; top = .03
        v = [bm.verts.new(p + s * x + n * h) for p in (a, b) for x, h in ((-w * 1.25, top), (w * 1.25, top), (w * .8, -dp), (-w * .8, -dp))]
        for f in ((0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)): bm.faces.new([v[i] for i in f])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new('cut'); bm.to_mesh(me); bm.free(); return me

def shrink(P, n, m):
    """볼록 다각형의 모든 변을 안쪽으로 m만큼 민다."""
    R = P[:]
    for a, b in zip(P, P[1:] + P[:1]):
        if (b - a).length < 1e-4: continue
        inn = n.cross(b - a).normalized(); o = a + inn * m; Q = []
        for u, v in zip(R, R[1:] + R[:1]):
            du, dv = (u - o).dot(inn), (v - o).dot(inn)
            if du >= 0: Q.append(u)
            if (du >= 0) != (dv >= 0): Q.append(u.lerp(v, du / (du - dv)))
        R = Q
        if len(R) < 3: return []
    return R
def ring_cutter(P, n, m, wide=.012, deep=.011):
    """면 둘레를 따라 도는 가는 홈."""
    A, B = shrink(P, n, m), shrink(P, n, m + wide)
    A, B = ([q for i, q in enumerate(R) if (q - R[i - 1]).length > .006] for R in (A, B))
    if len(A) < 3 or len(A) != len(B): return None
    k = min(range(len(B)), key=lambda i: (B[i] - A[0]).length); B = B[k:] + B[:k]
    if max((a - b).length for a, b in zip(A, B)) > wide * 4: return None
    bm = bmesh.new(); V = [[bm.verts.new(q + n * h) for q in R] for R, h in ((A, .02), (B, .02), (B, -deep), (A, -deep))]; N = len(A)
    for r in range(4):
        for i in range(N): bm.faces.new((V[r][i], V[r][(i + 1) % N], V[(r + 1) % 4][(i + 1) % N], V[(r + 1) % 4][i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new('ring'); bm.to_mesh(me); bm.free(); return me
lost = []; holes = 0; count = cuts = miss = panels = rings_ = 0; widths = []
for h in D['hulls']:                                      # 덧판이 뒤에 더해질 수 있다
    pts = []; bm = bmesh.new()
    for p in map(to, h['p']):
        if all((p - q).length > h['bevel'] * .35 for q in pts): pts.append(p)
    for p in pts: bm.verts.new(p)
    def solid():
        r = bmesh.ops.convex_hull(bm, input=bm.verts); bmesh.ops.delete(bm, geom=[v for v in set(r['geom_interior'] + r['geom_unused']) if isinstance(v, bmesh.types.BMVert) and v.is_valid], context='VERTS')
        bmesh.ops.dissolve_limit(bm, angle_limit=.03, verts=bm.verts, edges=bm.edges); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    solid()
    if not h.get('flat') and len(bm.faces) > 4:
        q = flatten(bm)
        if q: bm.clear(); [bm.verts.new(x) for x in q]; solid()
    thin = min((max((v.co - f.verts[0].co).dot(-f.normal) for v in bm.verts) for f in bm.faces), default=1); w = min(h['bevel'], thin * .3)
    keep = None
    # 모서리 굵기: 면이 꺾이는 모서리만
    lay = bm.edges.layers.float.new('bevel_weight_edge')
    for e in bm.edges:
        if len(e.link_faces) == 2 and e.calc_face_angle(0) > .2: e[lay] = 1
    me = bpy.data.meshes.new('hull')
    planes = [(f.normal.copy(), f.verts[0].co.copy(), [v.co.copy() for v in f.verts]) for f in bm.faces]; bm.to_mesh(me); bm.free(); ob = obj(me); NP = np.array([p[0] for p in planes]).T; DP = np.array([p[0].dot(p[1]) for p in planes])
    if w > .003:                                        # 여러 단으로 둥글린 모서리. 가장 굵게 되는 폭을 찾는다
        for k in (1, .8, .6, .45, .3, 0):
            b = ob.modifiers.new('Bevel', 'BEVEL'); b.limit_method = 'WEIGHT'; b.width = w * k if k else w; b.segments = 3 if w >= .05 else 2 if w >= .024 else 1; b.profile = .6; b.use_clamp_overlap = not k; m2 = bake_mods(ob); ob.modifiers.clear()
            co = np.empty(len(m2.vertices) * 3); m2.vertices.foreach_get('co', co); co = co.reshape(-1, 3); fn = np.empty(len(m2.polygons) * 3); m2.polygons.foreach_get('normal', fn); fn = fn.reshape(-1, 3); fc = np.empty(len(m2.polygons) * 3); m2.polygons.foreach_get('center', fc); fc = fc.reshape(-1, 3)
            if not k or ((co @ NP - DP).max() < 2e-3 and (co @ fn.T - (fn * fc).sum(1)).max() < 2.5e-3): break       # 바깥으로 튀거나 접힌 면이 없어야 통과
            bpy.data.meshes.remove(m2)
        widths.append(k); face_attr(m2, 'edge', (fn @ NP).max(1) < .9995); drop(ob); ob = obj(m2)
    used = []
    for t in h['insets']:                               # 오목한 덮개: 다각형을 안쪽으로 줄여 만든 틀로 파낸다
        p = to(t['p']); f = pick(planes, p)
        if not f: lost.append((h['part'], 'inset', t['p'])); continue
        n, _, P = f; d = t['d'] * 1.2
        m = t['m'] + w * .55; e = .008; hi, lo = shrink(P, n, m - e), shrink(P, n, m + e); used.append(n)
        if len(hi) < 3 or len(lo) < 3: continue
        bm = bmesh.new(); [bm.verts.new(q + n * d) for q in hi]; [bm.verts.new(q - n * d) for q in lo]; bmesh.ops.convex_hull(bm, input=bm.verts); bmesh.ops.dissolve_limit(bm, angle_limit=.01, verts=bm.verts, edges=bm.edges); cm = bpy.data.meshes.new('cut'); bm.to_mesh(cm); bm.free(); cut = obj(cm); k = ob.modifiers.new('Panel', 'BOOLEAN'); k.operation = 'DIFFERENCE'; k.solver = 'EXACT'; k.object = cut; m2 = bake_mods(ob); drop(cut)
        if len(m2.polygons) > len(ob.data.polygons): drop(ob); ob = obj(m2); panels += 1
        else: ob.modifiers.clear(); miss += 1
    for n, _, P in planes:                              # 큰 면에는 둘레를 도는 가는 패널 선
        area = sum((a - P[0]).cross(b - P[0]).length for a, b in zip(P[1:], P[2:])) / 2
        if not ARMOR[h['mat']] or area < .09 or n.z < -.7 or any(n.dot(u) > .99 for u in used) or not shrink(P, n, w * .55 + .10) or random.random() > .6: continue
        cm = ring_cutter(P, n, w * .55 + .045)
        if not cm: continue
        cut = obj(cm); k = ob.modifiers.new('Ring', 'BOOLEAN'); k.operation = 'DIFFERENCE'; k.solver = 'EXACT'; k.object = cut; m2 = bake_mods(ob); drop(cut)
        if len(m2.polygons) > len(ob.data.polygons): drop(ob); ob = obj(m2); rings_ += 1
        else: ob.modifiers.clear()
    todo = []
    for g in h['lines']:                                 # 축에 수직인 평면과 면이 만나는 선을 찾는다
        if 'ax' not in g: todo.append(g); continue
        p, ax = to(g['p']), to(g['ax']).normalized(); f = pick(planes, p)
        if not f: lost.append((h['part'], 'line', g['p'])); continue
        n, _, P = f; c = []
        for u, v in zip(P, P[1:] + P[:1]):
            du, dv = (u - p).dot(ax), (v - p).dot(ax)
            if (du < 0) != (dv < 0): c.append(u.lerp(v, du / (du - dv)))
        if len(c) == 2: back = lambda v: (v.x, v.z, -v.y); todo.append(dict(a=back(c[0]), b=back(c[1]), n=back(n), w=g['w'], d=g['d']))
    back = lambda v: (v.x, v.z, -v.y)
    for t in h['rivets']:                               # 면의 귀퉁이에 볼트
        f = pick(planes, to(t['p']))
        if not f: lost.append((h['part'], 'rivet', t['p'])); continue
        R, C = shrink(f[2], f[0], t['m'] + w * .4), []
        if len(R) >= 3: g = sum(R, Vector()) / len(R); C = [q for q in sorted(R, key=lambda q: -(q - g).length)]
        K = []
        for q in C:
            if len(K) < 4 and all((q - k).length > t['r'] * 5 for k in K): K.append(q)
        for q in K: r = t['r']; e = r * .5; D['sweeps'].append(dict(part=h['part'], mat=t['mat'], c=back(q - f[0] * .004), n=back(f[0]), u=(0, 1, 0) if abs(f[0].z) < .9 else (0, 0, -1), w=2 * r, h=2 * r, rc=r, k=2, prof=[(0, 0), (0, e), (r * .45, e), (r * .55, e * .35), (r, e * .35)], ch=r * .18, kind='bolt'))
    for t in h['plates']:                               # 덧판
        f = pick(planes, to(t['p']))
        if not f: lost.append((h['part'], 'plate', t['p'])); continue
        lo, hi = shrink(f[2], f[0], t['m'] + w * .5), shrink(f[2], f[0], t['m'] + w * .5 + t['t'] * .7)
        if len(lo) < 3 or len(hi) < 3: lost.append((h['part'], 'small', t['p'])); continue
        c = back(sum(hi, Vector()) / len(hi) + f[0] * t['t']); D['hulls'].append(dict(part=h['part'], mat=t['mat'], bevel=t['bevel'], p=[back(q - f[0] * .02) for q in lo] + [back(q + f[0] * t['t']) for q in hi], lines=[], insets=[dict(p=c, m=t['inset'], d=.014)] if t['inset'] else [], rivets=[dict(p=c, m=.05, r=t['riv'], mat=design.STL)] if t['riv'] else [], plates=[], marks=[]))
    for t in h['marks']:                                # 글자와 표식
        f = pick(planes, to(t['p']))
        if not f: lost.append((h['part'], t['kind'], t['p'])); continue
        D['decals'].append(dict({'poly': []}, **t, part=h['part'], n=back(f[0])))
    for g in todo:                                       # 한 줄씩 판다
        cut = obj(groove_cutter([g], w)); ok = False
        for solver in ('EXACT', 'MANIFOLD', 'FLOAT'):
            k = ob.modifiers.new('Line', 'BOOLEAN'); k.operation = 'DIFFERENCE'; k.solver = solver; k.object = cut; m2 = bake_mods(ob); ob.modifiers.clear()
            v0, v1 = [sum((Vector(p.center).dot(p.normal) * p.area) for p in m.polygons) / 3 for m in (ob.data, m2)]
            if len(m2.polygons) and .85 < v1 / max(1e-9, v0) < 1.0001 and len(m2.polygons) > len(ob.data.polygons): ok = True; break
            bpy.data.meshes.remove(m2)
        drop(cut)
        if ok: drop(ob); ob = obj(m2); cuts += 1
        else: miss += 1
    if ARMOR[h['mat']] and not h.get('inner'):           # 환기구와 추진구 자리 파내기
        bb = np.array([to(p) for p in h['p']]); lo, hi = bb.min(0), bb.max(0)
        for c in D.get('cuts', ()):
            q = np.array([to(p) for p in c['p']])
            if c['part'] != h['part'] or (q.min(0) > hi).any() or (q.max(0) < lo).any(): continue
            bm = bmesh.new(); [bm.verts.new(p) for p in q]; bmesh.ops.convex_hull(bm, input=bm.verts); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); cm = bpy.data.meshes.new('cut'); bm.to_mesh(cm); bm.free(); co = obj(cm)
            m = ob.modifiers.new('B', 'BOOLEAN'); m.operation = 'DIFFERENCE'; m.solver = 'EXACT'; m.object = co; old = ob.data; m2 = bake_mods(ob); ob.modifiers.clear(); drop(co)
            if len(m2.polygons): ob.data = m2; holes += 1
    me = ob.data; drop(ob); NOW[0] = 'hull'
    if sum(Vector(p.center).dot(p.normal) * p.area for p in me.polygons) < 0: me.flip_normals(); print('flipped', h['part'])     # 불리언이 가끔 안팎을 뒤집는다
    add(h['part'], me, h['mat']); count += 1
for x in lost: print('NO FACE', x[0], x[1], [round(v, 2) for v in x[2]])
print(f'holes {holes}'); print(f'{time.time() - t0:.1f}s hulls {count}, grooves {cuts}, panels {panels}, rings {rings_}, missed {miss}, bevel full {sum(k == 1 for k in widths)} reduced {sum(0 < k < 1 for k in widths)} clamped {sum(k == 0 for k in widths)}')

for s in D['sweeps']:
    c, n = to(s['c']), to(s['n']).normalized(); u = to(s['u']); u = (u - n * u.dot(n)).normalized(); r = u.cross(n); W, H, rc = s['w'], s['h'], s['rc']; circle = abs(W - 2 * rc) < 1e-6 and abs(H - 2 * rc) < 1e-6; bolt = s['kind'] == 'bolt'
    prof = [p[:] for p in s['prof']]; k = s['k']
    if bolt and W < .042: h_ = max(p[1] for p in prof); prof = [(0, 0), (0, h_), (rc * .3, h_ * 1.25), (rc, h_ * 1.25)]
    bm = bmesh.new(); rings = []
    if bolt: path = [(math.cos(i * math.pi / 3 + .3), math.sin(i * math.pi / 3 + .3), 1, 1) for i in range(6)]     # 육각 볼트
    elif circle: N = max(10, min(40, int(7 + 29 * math.sqrt(W / 2)))); path = [(math.cos(i * 2 * math.pi / N), math.sin(i * 2 * math.pi / N), 1, 1) for i in range(N)]
    else: kk = k + 2 if k > 1 else 1; path = [(math.cos((q + j / kk) * math.pi / 2), math.sin((q + j / kk) * math.pi / 2), (1, -1, -1, 1)[q], (1, 1, -1, -1)[q]) for q in range(4) for j in range(kk + 1)]
    for inn, hh in prof:
        if inn > min(W, H) / 2 - 1e-6: rings.append([bm.verts.new(c + n * hh)] * len(path)); continue
        cx, cy = max(0, min(W / 2 - rc, W / 2 - inn)), max(0, min(H / 2 - rc, H / 2 - inn)); q = max(0, rc - inn); rings.append([bm.verts.new(c + r * (cx * a[2] + q * a[0]) + u * (cy * a[3] + q * a[1]) + n * hh) for a in path])
    for A, B in zip(rings, rings[1:]):
        for j in range(len(path)):
            v = []; [v.append(x) for x in (A[j], A[(j + 1) % len(path)], B[(j + 1) % len(path)], B[j]) if x not in v]
            if len(v) > 2:
                try: bm.faces.new(v)
                except ValueError: pass
    # 뚜껑 가운데 부채꼴을 한 면으로
    for R in rings:
        if R[0] is R[-1] and R[0].is_valid and R[0].link_faces: bmesh.ops.dissolve_verts(bm, verts=[R[0]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); open_ = any(e.is_boundary for e in bm.edges)
    if open_:                                           # 열린 껍데기는 바깥쪽을 직접 정한다
        f = max(bm.faces, key=lambda f: f.calc_area()); i0 = 0
        for A, B, (p0, p1) in zip(rings, rings[1:], zip(prof, prof[1:])):
            dx, dh = -(p1[0] - p0[0]), p1[1] - p0[1]
            if len(set(A)) > 2 and len(set(B)) > 2 and (abs(dx) + abs(dh)) > 1e-4:
                want = (r * path[0][0] + u * path[0][1]) * dh + n * -dx; fs = [f for f in A[0].link_faces if B[0] in f.verts]
                if fs and fs[0].normal.dot(want) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
                break
    me = bpy.data.meshes.new('turn'); bm.to_mesh(me); bm.free(); ob = obj(me); ch = s['ch']
    if ch > .001 and not bolt and W > .24: b = ob.modifiers.new('Bevel', 'BEVEL'); b.limit_method = 'ANGLE'; b.angle_limit = math.radians(38); b.width = ch; b.segments = 1 if ch < .012 or W < .5 else 2; b.use_clamp_overlap = True; b.profile = .6
    m2 = bake_mods(ob); drop(ob); NOW[0] = s.get('kind') or 'turn'; add(s['part'], m2, s['mat'])
print(f'{time.time() - t0:.1f}s turned {len(D["sweeps"])}')

for t in D['tubes']:                                   # 배선과 호스: 베지어 커브, 주름은 고리로
    cu = bpy.data.curves.new('hose', 'CURVE'); cu.dimensions = '3D'; sp = cu.splines.new('BEZIER'); P = [to(p) for p in t['p']]; sp.bezier_points.add(len(P) - 1); cu.resolution_u = 6
    for b, p in zip(sp.bezier_points, P): b.co = p; b.handle_left_type = b.handle_right_type = 'AUTO'
    cu.bevel_depth = t['r'] * (.86 if t['rib'] else 1); cu.bevel_resolution = 2; cu.use_fill_caps = True; o = bpy.data.objects.new('hose', cu); scene.collection.objects.link(o); me = bake_mods(o); NOW[0] = 'tube'; add(t['part'], me, t['mat'])
    if t['rib']:
        cu.bevel_depth = 0; line = bake_mods(o); pts = [v.co.copy() for v in line.vertices]; run = [0]
        for a, b in zip(pts, pts[1:]): run.append(run[-1] + (b - a).length)
        bm = bmesh.new(); step = t['r'] * .85; m = int(run[-1] / step)
        for i in range(1, m):
            x = i * step; j = next(j for j in range(1, len(run)) if run[j] >= x); f = (x - run[j - 1]) / max(1e-6, run[j] - run[j - 1]); p = pts[j - 1].lerp(pts[j], f); d = (pts[j] - pts[j - 1]).normalized(); R = d.to_track_quat('Z', 'Y').to_matrix().to_4x4(); R.translation = p; ring = []
            for z, rr in ((-.24, .84), (0, 1.06), (.24, .84)): ring.append([bm.verts.new(R @ Vector((math.cos(a * math.pi / 5) * t['r'] * rr, math.sin(a * math.pi / 5) * t['r'] * rr, z * t['r'] * 1.4))) for a in range(10)])
            for A, B in zip(ring, ring[1:]):
                for a in range(10): bm.faces.new((A[a], A[(a + 1) % 10], B[(a + 1) % 10], B[a]))
        NOW[0] = 'rib'; me = bpy.data.meshes.new('ribs'); bm.to_mesh(me); bm.free(); add(t['part'], me, t['mat'])
    drop(o)

# 표식: 글자와 도형을 얇은 판으로 만들어 붙인다
def poly_mesh(polys):
    bm = bmesh.new()
    for p in polys: bm.faces.new([bm.verts.new((x, y, 0)) for x, y in p])
    bmesh.ops.triangulate(bm, faces=bm.faces); me = bpy.data.meshes.new('mark'); bm.to_mesh(me); bm.free(); return me
def big(h, t='07'):
    o = [(.10, 0), (0, .12), (0, .88), (.10, 1), (.275, 1), (.275, .82), (.185, .82), (.185, .18), (.275, .18), (.275, 0)]; seven = [(0, 1), (.62, 1), (.62, .8), (.33, 0), (.10, 0), (.40, .80), (0, .80)]
    two = [[(0, 1), (.52, 1), (.62, .88), (.62, .60), (.435, .60), (.435, .82), (0, .82)], [(.62, .60), (.62, .50), (.22, .18), (0, .18), (0, .20), (.435, .56), (.435, .60)], [(0, .18), (.62, .18), (.62, 0), (0, 0)]]; one = [[(0, .82), (.14, 1), (.30, 1), (.30, 0), (.11, 0), (.11, .80)]]
    G = {'0': ([o, [(.62 - x, y) for x, y in o][::-1]], .62), '7': ([seven], .62), '2': (two, .62), '1': (one, .32)}; x, out_ = 0, []; W = sum(G[c][1] + .16 for c in t) - .16
    for c in t: out_ += [[((a + x - W / 2) * h, (b - .5) * h) for a, b in q] for q in G[c][0]]; x += G[c][1] + .16
    return poly_mesh(out_)
trees, mats_of = {}, {}
FONT = bpy.data.fonts.load(bpy.utils.system_resource('DATAFILES') + '/fonts/DejaVuSansMono.woff2')
def tree(part):
    if part not in trees:
        v, f, mm = [], [], []
        for me in groups[part]:
            if me.attributes['mat'].data[0].value >= 0 and GLOW[int(me.attributes['mat'].data[0].value)]: continue
            o = len(v); v += [x.co.copy() for x in me.vertices]; f += [[o + i for i in p.vertices] for p in me.polygons]; mm += [int(me.attributes['mat'].data[0].value)] * len(me.polygons)
        trees[part] = BVHTree.FromPolygons(v, f); mats_of[part] = mm
    return trees[part]
for p in {d['part'] for d in D['decals']}: tree(p)
for d in D['decals']:
    n, u, p, h = to(d['n']).normalized(), to(d['u']), to(d['p']), d['h']; u = (u - n * u.dot(n)).normalized(); r = u.cross(n); k = d['kind']
    if k == 'big': me = big(h, d.get('text') or '07')
    elif k == 'poly': me = poly_mesh([d['poly']])
    elif k == 'tri': me = poly_mesh([[(a * h, b * h) for a, b in q] for q in ([(-.5, -.45), (.5, -.45), (.36, -.31), (-.36, -.31)], [(.5, -.45), (0, .42), (0, .2), (.29, -.31)], [(-.5, -.45), (-.29, -.31), (0, .2), (0, .42)], [(-.045, -.16), (.045, -.16), (.045, .06), (-.045, .06)])])
    elif k == 'haz': me = poly_mesh([[((i - 1.5 + a) * h, b * h) for a, b in ((-.54, -.5), (.04, -.5), (.54, .5), (-.04, .5))] for i in range(4)])
    else:
        cu = bpy.data.curves.new('t', 'FONT'); cu.body = d['text']; cu.font = FONT; cu.size = h * 1.50; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'; cu.resolution_u = 1; cu.space_character = 1.08; cu.offset = h * .02; o = bpy.data.objects.new('t', cu); scene.collection.objects.link(o); me = bake_mods(o); drop(o)
    # 굴곡을 따라 붙도록 잘게 나눈 뒤 표면에 투영
    bm = bmesh.new(); bm.from_mesh(me)
    if k == 'poly':
        for ax in (Vector((1, 0, 0)), Vector((0, 1, 0))):
            for i in range(-9, 10): bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=ax * (i * .06), plane_no=ax)
    T = tree(d['part']); bad = []
    for v in bm.verts:
        w0 = p + r * v.co.x + u * v.co.y; hit = T.ray_cast(w0 + n * .2, -n, .5)
        if hit[0] is None or hit[1].dot(n) < .55: hit2 = T.find_nearest(w0); v.co = w0 - n * (w0 - (hit2[0] if hit2[0] else w0)).dot(n) + n * .004
        else: v.co = hit[0] + n * .004
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        if f.normal.dot(n) < 0: f.normal_flip()
    NOW[0] = 'mark ' + k; m2 = bpy.data.meshes.new('mark'); bm.to_mesh(m2); bm.free(); hit = T.find_nearest(p); add(d['part'], m2, d['mat'], 1.5 if k == 'text' else 1.8, mats_of[d['part']][hit[2]])
print(f'{time.time() - t0:.1f}s decals {len(D["decals"])}')

# 부품별로 합치고 면 가중 노멀을 준다
total = 0
for j in D['joints']:
    ms = groups.get(j['name'])
    if not ms: continue
    bm = bmesh.new()
    for me in ms: bm.from_mesh(me)
    piv = to(j['p']); bmesh.ops.translate(bm, verts=bm.verts, vec=-piv); bmesh.ops.remove_doubles(bm, verts=[], dist=1e-5); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-5); me = bpy.data.meshes.new(j['name']); bm.to_mesh(me); bm.free()
    me.polygons.foreach_set('use_smooth', np.ones(len(me.polygons), bool)); me.set_sharp_from_angle(angle=math.radians(37)); o = bpy.data.objects.new(j['name'], me); scene.collection.objects.link(o); o.location = piv
    w = o.modifiers.new('WeightedNormal', 'WEIGHTED_NORMAL'); w.keep_sharp = True; w.weight = 60; w.mode = 'FACE_AREA'; m2 = bake_mods(o); o.modifiers.clear(); o.data = m2; m2.name = j['name']; m2.calc_loop_triangles(); total += len(m2.loop_triangles)
print(f'{time.time() - t0:.1f}s triangles {total}'); TRI = total; print('by kind', dict(sorted(KIND.items(), key=lambda q: -q[1])))

# ======== 칠 ========
s = bpy.context.scene; obs = [o for o in s.objects if o.type == 'MESH']
for o in obs:                                           # 삼각형으로 나눠 두어야 구울 때와 게임에서 노멀이 같다
    m = o.modifiers.new('T', 'TRIANGULATE'); m.keep_custom_normals = True; me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); me.name = o.name; o.data = me
lin = lambda c: ((c / 255) / 12.92 if c / 255 <= .04045 else ((c / 255 + .055) / 1.055) ** 2.4)
C = np.array([[lin(x) for x in m['rgb']] for m in M], np.float32); metal = np.array([m['metal'] for m in M], np.float32); rough = np.array([m['rough'] for m in M], np.float32); glow = np.array([m['glow'] for m in M], bool); scale = np.array([.02 if m['glow'] else m['dens'] for m in M], np.float32); armor_ = np.array(ARMOR)
def read(me, n): v = np.empty(len(me.polygons), np.float32); me.attributes[n].data.foreach_get('value', v); return v
for o in obs:
    me = o.data; m = read(me, 'mat').astype(int); mark = read(me, 'tone') > 1.2
    col = me.attributes.new('col', 'FLOAT_VECTOR', 'FACE'); col.data.foreach_set('vector', C[m].ravel()); un = me.attributes.new('ucol', 'FLOAT_VECTOR', 'FACE'); un.data.foreach_set('vector', C[read(me, 'under').astype(int)].ravel())
    for n, v in (('metal', metal[m]), ('rough', rough[m]), ('armor', (armor_[m] & ~mark).astype(np.float32)), ('mark', np.where(read(me, 'tone') > 1.7, 1, mark * .3).astype(np.float32))): x = me.attributes.new(n, 'FLOAT', 'FACE'); x.data.foreach_set('value', v)
    while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
    me.uv_layers.new(name='UV')                          # 이름이 다르면 합쳐 구울 때 빠진다
# ---- UV ----
bpy.ops.object.select_all(action='DESELECT')
for o in obs: o.select_set(True)
bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0, area_weight=.3, correct_aspect=False, scale_to_bounds=False); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT'); lap('unwrap')
for o in obs:
    me = o.data; k = scale[read(me, 'mat').astype(int)]; ls = np.empty(len(me.polygons), int); me.polygons.foreach_get('loop_total', ls); uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].uv.foreach_get('vector', uv); uv = uv.reshape(-1, 2) * np.repeat(k, ls)[:, None]; me.uv_layers[0].uv.foreach_set('vector', uv.ravel())
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, rotate_method='AXIS_ALIGNED', scale=True, margin_method='ADD', margin=1.6 / RES, shape_method='AABB', merge_overlap=False); bpy.ops.object.mode_set(mode='OBJECT'); lap('pack')
# 텍스처 밀도
o = max(obs, key=lambda o: len(o.data.polygons)); me = o.data; uvs = me.uv_layers[0].uv; r = [((uvs[p.loop_start].vector - uvs[p.loop_start + 1].vector).length * RES / max(1e-6, (me.vertices[p.vertices[0]].co - me.vertices[p.vertices[1]].co).length)) for p in me.polygons if me.attributes['armor'].data[p.index].value > .5]; print('texels/stud', round(float(np.median(r))))
# ---- 칠 노드 ----
mat = bpy.data.materials.new(NAME); mat.use_nodes = True; nt = mat.node_tree; N = nt.nodes; N.clear(); L = nt.links
def node(t, **k):
    n = N.new(t)
    for x, v in k.items():
        if x.startswith('i_'): n.inputs[int(x[2:])].default_value = v
        else: setattr(n, x, v)
    return n
attr = lambda n: node('ShaderNodeAttribute', attribute_name=n)
def math_(op, x, y=None, z=None, clamp=False):
    n = node('ShaderNodeMath', operation=op, use_clamp=clamp)
    for i, v in enumerate((x, y, z)):
        if v is None: continue
        if isinstance(v, (int, float)): n.inputs[i].default_value = v
        else: L.new(v, n.inputs[i])
    return n.outputs[0]
def ramp(x, lo, hi, a=0., b=1.):
    n = node('ShaderNodeMapRange', interpolation_type='SMOOTHSTEP'); L.new(x, n.inputs[0]); n.inputs[1].default_value = lo; n.inputs[2].default_value = hi; n.inputs[3].default_value = a; n.inputs[4].default_value = b; return n.outputs[0]
pos = node('ShaderNodeNewGeometry')
def noise(sc, detail=4, stretch=None, rot=None, off=(0, 0, 0)):
    m = node('ShaderNodeMapping'); L.new(pos.outputs['Position'], m.inputs[0]); m.inputs[1].default_value = off; m.inputs[3].default_value = stretch or (1, 1, 1)
    if rot: m.inputs[2].default_value = rot
    n = node('ShaderNodeTexNoise'); L.new(m.outputs[0], n.inputs['Vector']); n.inputs['Scale'].default_value = sc; n.inputs['Detail'].default_value = detail; n.inputs['Roughness'].default_value = .55; return n.outputs[0]
def mixc(f, x, y, mode='MIX'):
    n = node('ShaderNodeMix', data_type='RGBA', blend_type=mode); ins = [i for i in n.inputs if i.enabled]
    for i, v in zip(ins, (f, x, y)):
        if isinstance(v, (int, float)): i.default_value = v
        elif isinstance(v, tuple): i.default_value = v
        else: L.new(v, i)
    return [q for q in n.outputs if q.enabled][0]
armor, tone, col = attr('armor').outputs['Fac'], attr('tone').outputs['Fac'], attr('col').outputs['Vector']; mark = attr('mark').outputs['Fac']; met, rou = attr('metal').outputs['Fac'], attr('rough').outputs['Fac']
big, mid, fine = noise(1.1), noise(5.5), noise(26, 2)
# 볼록한 모서리 찾기: Bevel 노드로 둥글린 노멀과 비교
bev = node('ShaderNodeBevel', samples=10); bev.inputs['Radius'].default_value = .045; vm = node('ShaderNodeVectorMath', operation='DOT_PRODUCT'); L.new(bev.outputs[0], vm.inputs[0]); L.new(pos.outputs['Normal'], vm.inputs[1]); edge = ramp(vm.outputs['Value'], .995, .90)
ao = node('ShaderNodeAmbientOcclusion', samples=12); ao.inputs['Distance'].default_value = 1.3; aov = ao.outputs['AO']; inner = node('ShaderNodeAmbientOcclusion', samples=8, inside=True); inner.inputs['Distance'].default_value = .06; convex = ramp(inner.outputs['AO'], .62, .35)
edge = math_('MULTIPLY', math_('MAXIMUM', edge, attr('edge').outputs['Fac']), ramp(aov, .25, .5))
v = math_('ADD', math_('MULTIPLY', math_('SUBTRACT', math_('MINIMUM', tone, 1), .5), .16), 1); v = math_('MULTIPLY', v, ramp(big, .3, .7, .92, 1.07)); v = math_('MULTIPLY', v, ramp(mid, .3, .7, .95, 1.04)); streak = noise(3.2, 3, (3.2, 3.2, .22)); v = math_('MULTIPLY', v, ramp(streak, .52, .72, 1., .88))
hs = node('ShaderNodeHueSaturation'); L.new(col, hs.inputs['Color']); L.new(v, hs.inputs['Value']); c = hs.outputs[0]
# 모서리 밝은 선, 칠 벗겨짐, 긁힘
light = mixc(1., c, tuple(design.finish.get('edge', (.050, .050, .054))) + (1,), 'ADD'); c = mixc(math_('MULTIPLY', math_('MULTIPLY', edge, armor), ramp(mid, .35, .7, .35, .95)), c, light)
chip = math_('MULTIPLY', math_('MULTIPLY', ramp(edge, .2, .6), ramp(noise(8, 6, off=(3, 1, 7)), .575, .60)), armor)
scr = math_('MAXIMUM', ramp(noise(6, 2, (1, 14, 14), (.3, .6, .8)), .70, .725), ramp(noise(6, 2, (13, 1, 13), (.9, .2, .4), (5, 5, 5)), .70, .725)); scr0 = scr; scr = math_('MULTIPLY', math_('MULTIPLY', scr, armor), .26); chip = math_('MULTIPLY', math_('MAXIMUM', math_('MULTIPLY', chip, .85), scr), design.finish.get('wear', 1.))
c = mixc(chip, c, (.21, .215, .23, 1)); metal_ = math_('ADD', met, math_('MULTIPLY', chip, .75), clamp=True)
# 표식이 닳아 바탕이 비친다
wear = math_('MULTIPLY', mark, ramp(noise(9, 7, off=(9, 2, 4)), .605, .62)); c = mixc(wear, c, attr('ucol').outputs['Vector'])
# 틈의 때, 금속의 열 자국
grime = math_('MULTIPLY', math_('SUBTRACT', 1, aov), ramp(big, .3, .7, .55, 1.1), clamp=True); c = mixc(math_('MULTIPLY', grime, .72), c, mixc(1., c, (.24, .20, .17, 1), 'MULTIPLY')); rust = math_('MULTIPLY', math_('MULTIPLY', ramp(mid, .56, .68), ramp(met, .5, .7)), ramp(aov, .85, .55, 0, .4)); c = mixc(rust, c, (.17, .07, .025, 1))
rg = math_('ADD', rou, math_('MULTIPLY', math_('SUBTRACT', mid, .5), .35)); rg = math_('ADD', rg, math_('MULTIPLY', grime, .25)); rg = math_('SUBTRACT', rg, math_('MULTIPLY', chip, .12)); rg = math_('MINIMUM', math_('MAXIMUM', rg, .12), 1)
ao2 = node('ShaderNodeAmbientOcclusion', samples=16); ao2.inputs['Distance'].default_value = 2.; cb = node('ShaderNodeCombineColor'); L.new(ao2.outputs['AO'], cb.inputs[0]); L.new(rg, cb.inputs[1]); L.new(metal_, cb.inputs[2])
em = node('ShaderNodeEmission'); om = node('ShaderNodeOutputMaterial'); L.new(em.outputs[0], om.inputs[0])
bs = node('ShaderNodeBsdfPrincipled'); bp = node('ShaderNodeBump'); bp.inputs['Strength'].default_value = .35; bp.inputs['Distance'].default_value = .02; hgt = math_('SUBTRACT', math_('ADD', math_('MULTIPLY', mid, .35), math_('MULTIPLY', fine, .10)), math_('MULTIPLY', chip, .35)); L.new(hgt, bp.inputs['Height']); L.new(bp.outputs[0], bs.inputs['Normal'])
imgs = {}
for n, nc in (('BaseColor', False), ('ORM', True), ('Normal', True)): i = bpy.data.images.new(NAME + '_' + n, RES, RES, is_data=nc); imgs[n] = i
tex = node('ShaderNodeTexImage')
# ---- 굽기: 합친 사본 하나로 ----
mats = [mat]
for n, i in ((m['name'], i) for i, m in enumerate(M) if m['glow']):
    g = bpy.data.materials.new(n); g.use_nodes = True; b = g.node_tree.nodes['Principled BSDF']; q = [float(x) for x in C[i]]; b.inputs['Base Color'].default_value = [x * .4 for x in q] + [1]; b.inputs['Emission Color'].default_value = q + [1]; b.inputs['Emission Strength'].default_value = 1; b.inputs['Roughness'].default_value = .3; mats.append(g)
slot = np.zeros(len(M), np.int32); slot[np.where(GLOW)[0]] = np.arange(1, sum(GLOW) + 1)
for o in obs:
    me = o.data; me.materials.clear(); [me.materials.append(m) for m in mats]; k = read(me, 'mat').astype(int); me.polygons.foreach_set('material_index', slot[k])
s.render.engine = 'CYCLES'; s.cycles.samples = SPP; s.cycles.use_denoising = False; s.cycles.max_bounces = 2
p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices(); [setattr(d, 'use', d.type == 'OPTIX') for d in p.devices]; s.cycles.device = 'GPU'; s.cycles.use_auto_tile = False
bpy.ops.object.select_all(action='DESELECT'); cp = []
for o in obs: q = o.copy(); q.data = o.data.copy(); s.collection.objects.link(q); cp.append(q); q.select_set(True); o.hide_render = True
bpy.context.view_layer.objects.active = cp[0]; bpy.ops.object.join(); J = bpy.context.view_layer.objects.active
design.finish.get('floor', True) and bpy.ops.mesh.primitive_plane_add(size=60, location=(0, 0, -.001)); bpy.ops.object.select_all(action='DESELECT'); J.select_set(True); bpy.context.view_layer.objects.active = J
gl = []
for g in mats[1:]: x = g.node_tree.nodes.new('ShaderNodeTexImage'); x.image = bpy.data.images.new('none', 8, 8); g.node_tree.nodes.active = x
N.active = tex
for n, src, typ in (('BaseColor', c, 'EMIT'), ('ORM', cb.outputs[0], 'EMIT'), ('Normal', None, 'NORMAL')):
    tex.image = imgs[n]
    for l in list(om.inputs[0].links): L.remove(l)
    if src is not None: L.new(src, em.inputs[0]); L.new(em.outputs[0], om.inputs[0])
    else: L.new(bs.outputs[0], om.inputs[0]); s.cycles.samples = 8
    bpy.ops.object.bake(type=typ, margin=4, margin_type='EXTEND', use_clear=True, target='IMAGE_TEXTURES', **({'normal_space': 'TANGENT'} if typ == 'NORMAL' else {})); i = imgs[n]; i.filepath_raw = os.path.join(out, i.name + '.png'); i.file_format = 'PNG'; i.save(); lap('bake ' + n)
# ---- 눈의 빛: 바깥쪽이 밝게 타는 작은 그림을 따로 붙인다 ----
for i, m in enumerate(M):
    if not m.get('map'): continue
    u, v = np.meshgrid(np.linspace(0, 1, 128), np.linspace(0, 1, 64)); a, h = np.array(m['rgb']) / 255, np.array(m['map']) / 255; c0, r0 = m.get('hot', (.66, .30))
    hot = np.exp(-((u - c0) / r0) ** 2 - ((v - .60) / .24) ** 2)[..., None]; body = (.52 + .48 * np.exp(-((v - .55) / .42) ** 2) * (.70 + .30 * u))[..., None]; px = np.ones((64, 128, 4), np.float32)
    if m.get('cell'): hot = np.exp(-((u - .5) / .34) ** 2 - ((v - .52) / .30) ** 2)[..., None]; body = (.36 + .64 * np.exp(-((u - .5) / .42) ** 2 - ((v - .5) / .42) ** 2))[..., None]
    px[..., :3] = np.clip(a * body * (1 - hot) + h * hot, 0, 1)
    im = bpy.data.images.new(m['name'] + '_Map', 128, 64); im.pixels.foreach_set(px.ravel()); im.filepath_raw = os.path.join(out, NAME + '_' + im.name + '.png'); im.file_format = 'PNG'; im.save(); g = bpy.data.materials[m['name']].node_tree; tx = g.nodes.new('ShaderNodeTexImage'); tx.image = im; g.links.new(tx.outputs[0], g.nodes['Principled BSDF'].inputs['Emission Color']); tx.name = 'keep'
    for o in obs:
        k = np.empty(len(o.data.polygons), np.float32); o.data.attributes['mat'].data.foreach_get('value', k); f = [o.data.polygons[int(q)] for q in np.where(k == i)[0]]
        if not f: continue
        if m.get('cell'):                                # 빛나는 칸마다 가운데가 밝게
            par = {}
            def root(v):
                while par.setdefault(v, v) != v: v = par[v]
                return v
            for q in f:
                r_ = root(q.vertices[0]); [par.__setitem__(root(v), r_) for v in q.vertices]
            isl = {}; uv = o.data.uv_layers[0].uv
            for v in list(par): isl.setdefault(root(v), []).append(o.matrix_world @ o.data.vertices[v].co)
            box_ = {}
            for r_, W_ in isl.items(): W_ = np.array(W_); c_ = W_.mean(0); e_, V_ = np.linalg.eigh(np.cov((W_ - c_)[:, :2].T)); ax_ = V_[:, 1]; t_ = (W_ - c_)[:, :2] @ ax_; box_[r_] = (c_, ax_, t_.min(), t_.max(), W_[:, 2].min(), W_[:, 2].max())
            for q in f:
                c_, ax_, a0, a1, y0, y1 = box_[root(q.vertices[0])]
                for l in q.loop_indices: e = np.array(o.matrix_world @ o.data.vertices[o.data.loops[l].vertex_index].co); uv[l].vector = (((e - c_)[:2] @ ax_ - a0) / max(1e-6, a1 - a0) * .98 + .01, (e[2] - y0) / max(1e-6, y1 - y0) * .96 + .02)
            continue
        w = np.array([o.matrix_world @ o.data.vertices[v].co for q in f for v in q.vertices]); x0, x1, y0, y1 = abs(w[:, 0]).min(), abs(w[:, 0]).max(), w[:, 2].min(), w[:, 2].max(); uv = o.data.uv_layers[0].uv
        for q in f:
            for l in q.loop_indices: e = o.matrix_world @ o.data.vertices[o.data.loops[l].vertex_index].co; uv[l].vector = ((abs(e.x) - x0) / max(1e-6, x1 - x0) * .98 + .01, (e.z - y0) / max(1e-6, y1 - y0) * .96 + .02)
# ---- 내보낼 재질 ----
bpy.data.objects.remove(J); N.clear(); om = node('ShaderNodeOutputMaterial'); bs = node('ShaderNodeBsdfPrincipled'); L.new(bs.outputs[0], om.inputs[0]); t = [node('ShaderNodeTexImage', image=imgs[k]) for k in ('BaseColor', 'ORM', 'Normal')]; L.new(t[0].outputs[0], bs.inputs['Base Color']); sp = node('ShaderNodeSeparateColor'); L.new(t[1].outputs[0], sp.inputs[0]); L.new(sp.outputs[1], bs.inputs['Roughness']); L.new(sp.outputs[2], bs.inputs['Metallic']); nm = node('ShaderNodeNormalMap'); L.new(t[2].outputs[0], nm.inputs['Color']); L.new(nm.outputs[0], bs.inputs['Normal'])
ng = bpy.data.node_groups.new('glTF Material Output', 'ShaderNodeTree'); ng.interface.new_socket('Occlusion', in_out='INPUT', socket_type='NodeSocketFloat'); oc = node('ShaderNodeGroup'); oc.node_tree = ng; L.new(sp.outputs[0], oc.inputs[0])
for g in mats[1:]: [g.node_tree.nodes.remove(x) for x in list(g.node_tree.nodes) if x.type == 'TEX_IMAGE' and x.name != 'keep']
bpy.ops.object.select_all(action='DESELECT')
for o in obs:
    o.hide_render = False; o.select_set(True)
    for n in ('col', 'metal', 'rough', 'armor', 'mark', 'mat', 'tone', 'under', 'edge', 'ucol'): o.data.attributes.remove(o.data.attributes[n])
bpy.ops.export_scene.gltf(filepath=os.path.join(out, NAME + '.glb'), use_selection=True, export_tangents=True, export_apply=False, export_image_format='AUTO', export_yup=True); lap('export')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, NAME + '.blend')); lap('done')
