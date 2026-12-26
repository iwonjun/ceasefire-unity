"""RX-02를 Blender 방식으로 만든다 (1단계: 모델링).
같은 치수표(cpp/out/RX02_design.json)를 읽되, 형상은 Blender 기능으로 새로 만든다:
Bevel 모디파이어(여러 단 둥근 모서리), Boolean으로 판 패널 라인, Inset, Spin, 커브 배선, 글자 오브젝트, Weighted Normal.
blender -b -P RX02_build.py -- <치수표> <저장할 .blend>"""
import bpy, bmesh, json, math, sys, random, time
from mathutils import Vector, Matrix
import numpy as np
src, dst = sys.argv[sys.argv.index('--') + 1:][:2]; t0 = time.time()
D = json.load(open(src, encoding='utf-8')); M = D['materials']; BLK, BLK2, BLK3, RED, RED2, GUN, DRK, STL, BRS, YEL, GLW, YGL, RUB, LNS, WHT = range(15)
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
def add(part, me, mat, tone=None, under=None):
    tag(me, mat, random.random() if tone is None else tone, mat if under is None else under); groups.setdefault(part, []).append(me)
def obj(me): o = bpy.data.objects.new('tmp', me); scene.collection.objects.link(o); return o
def drop(o): bpy.data.objects.remove(o)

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
count = cuts = miss = panels = rings_ = 0; widths = []
for h in D['hulls']:
    pts = []; bm = bmesh.new()
    for p in map(to, h['p']):
        if all((p - q).length > h['bevel'] * .35 for q in pts): pts.append(p)
    for p in pts: bm.verts.new(p)
    r = bmesh.ops.convex_hull(bm, input=bm.verts); bmesh.ops.delete(bm, geom=[v for v in set(r['geom_interior'] + r['geom_unused']) if isinstance(v, bmesh.types.BMVert) and v.is_valid], context='VERTS')
    bmesh.ops.dissolve_limit(bm, angle_limit=.03, verts=bm.verts, edges=bm.edges); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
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
            b = ob.modifiers.new('Bevel', 'BEVEL'); b.limit_method = 'WEIGHT'; b.width = w * k if k else w; b.segments = 3 if w >= .034 else 2 if w >= .02 else 1; b.profile = .6; b.use_clamp_overlap = not k; m2 = bake_mods(ob); ob.modifiers.clear()
            co = np.empty(len(m2.vertices) * 3); m2.vertices.foreach_get('co', co); co = co.reshape(-1, 3); fn = np.empty(len(m2.polygons) * 3); m2.polygons.foreach_get('normal', fn); fn = fn.reshape(-1, 3); fc = np.empty(len(m2.polygons) * 3); m2.polygons.foreach_get('center', fc); fc = fc.reshape(-1, 3)
            if not k or ((co @ NP - DP).max() < 2e-3 and (co @ fn.T - (fn * fc).sum(1)).max() < 2.5e-3): break       # 바깥으로 튀거나 접힌 면이 없어야 통과
            bpy.data.meshes.remove(m2)
        widths.append(k); face_attr(m2, 'edge', (fn @ NP).max(1) < .9995); drop(ob); ob = obj(m2)
    used = []
    for t in h['insets']:                               # 오목한 덮개: 다각형을 안쪽으로 줄여 만든 틀로 파낸다
        n, p = to(t['n']).normalized(), to(t['p']); c = [q for q in planes if q[0].dot(n) > .99 and abs((p - q[1]).dot(q[0])) < .3]
        if not c: continue
        n, _, P = max(c, key=lambda q: sum((a - q[2][0]).cross(b - q[2][0]).length for a, b in zip(q[2][1:], q[2][2:]))); d = t['d'] * 1.2
        m = t['m'] + w * .55; e = .008; hi, lo = shrink(P, n, m - e), shrink(P, n, m + e); used.append(n)
        if len(hi) < 3 or len(lo) < 3: continue
        bm = bmesh.new(); [bm.verts.new(q + n * d) for q in hi]; [bm.verts.new(q - n * d) for q in lo]; bmesh.ops.convex_hull(bm, input=bm.verts); bmesh.ops.dissolve_limit(bm, angle_limit=.01, verts=bm.verts, edges=bm.edges); cm = bpy.data.meshes.new('cut'); bm.to_mesh(cm); bm.free(); cut = obj(cm); k = ob.modifiers.new('Panel', 'BOOLEAN'); k.operation = 'DIFFERENCE'; k.solver = 'EXACT'; k.object = cut; m2 = bake_mods(ob); drop(cut)
        if len(m2.polygons) > len(ob.data.polygons): drop(ob); ob = obj(m2); panels += 1
        else: ob.modifiers.clear(); miss += 1
    for n, _, P in planes:                              # 큰 면에는 둘레를 도는 가는 패널 선
        area = sum((a - P[0]).cross(b - P[0]).length for a, b in zip(P[1:], P[2:])) / 2
        if h['mat'] > RED2 or area < .09 or n.z < -.7 or any(n.dot(u) > .99 for u in used) or not shrink(P, n, w * .55 + .10) or random.random() > .6: continue
        cm = ring_cutter(P, n, w * .55 + .045)
        if not cm: continue
        cut = obj(cm); k = ob.modifiers.new('Ring', 'BOOLEAN'); k.operation = 'DIFFERENCE'; k.solver = 'EXACT'; k.object = cut; m2 = bake_mods(ob); drop(cut)
        if len(m2.polygons) > len(ob.data.polygons): drop(ob); ob = obj(m2); rings_ += 1
        else: ob.modifiers.clear()
    for g in h['lines']:                                 # 한 줄씩 판다
        cut = obj(groove_cutter([g], w)); ok = False
        for solver in ('EXACT', 'MANIFOLD', 'FLOAT'):
            k = ob.modifiers.new('Line', 'BOOLEAN'); k.operation = 'DIFFERENCE'; k.solver = solver; k.object = cut; m2 = bake_mods(ob); ob.modifiers.clear()
            v0, v1 = [sum((Vector(p.center).dot(p.normal) * p.area) for p in m.polygons) / 3 for m in (ob.data, m2)]
            if len(m2.polygons) and .85 < v1 / max(1e-9, v0) < 1.0001 and len(m2.polygons) > len(ob.data.polygons): ok = True; break
            bpy.data.meshes.remove(m2)
        drop(cut)
        if ok: drop(ob); ob = obj(m2); cuts += 1
        else: miss += 1
    me = ob.data; drop(ob); add(h['part'], me, h['mat']); count += 1
print(f'{time.time() - t0:.1f}s hulls {count}, grooves {cuts}, panels {panels}, rings {rings_}, missed {miss}, bevel full {sum(k == 1 for k in widths)} reduced {sum(0 < k < 1 for k in widths)} clamped {sum(k == 0 for k in widths)}')

for s in D['sweeps']:
    c, n = to(s['c']), to(s['n']).normalized(); u = to(s['u']); u = (u - n * u.dot(n)).normalized(); r = u.cross(n); W, H, rc = s['w'], s['h'], s['rc']; circle = abs(W - 2 * rc) < 1e-6 and abs(H - 2 * rc) < 1e-6; bolt = s['kind'] == 'bolt'
    prof = [p[:] for p in s['prof']]; k = s['k']; bm = bmesh.new(); rings = []
    if bolt: path = [(math.cos(i * math.pi / 3 + .3), math.sin(i * math.pi / 3 + .3), 1, 1) for i in range(6)]     # 육각 볼트
    elif circle: N = max(14, min(48, int(k * 4 * 1.25))); path = [(math.cos(i * 2 * math.pi / N), math.sin(i * 2 * math.pi / N), 1, 1) for i in range(N)]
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
    if ch > .001: b = ob.modifiers.new('Bevel', 'BEVEL'); b.limit_method = 'ANGLE'; b.angle_limit = math.radians(38); b.width = ch; b.segments = 1 if bolt or ch < .009 else 2; b.use_clamp_overlap = True; b.profile = .6
    m2 = bake_mods(ob); drop(ob); add(s['part'], m2, s['mat'])
print(f'{time.time() - t0:.1f}s turned {len(D["sweeps"])}')

for t in D['tubes']:                                   # 배선과 호스: 베지어 커브, 주름은 고리로
    cu = bpy.data.curves.new('hose', 'CURVE'); cu.dimensions = '3D'; sp = cu.splines.new('BEZIER'); P = [to(p) for p in t['p']]; sp.bezier_points.add(len(P) - 1); cu.resolution_u = 6
    for b, p in zip(sp.bezier_points, P): b.co = p; b.handle_left_type = b.handle_right_type = 'AUTO'
    cu.bevel_depth = t['r'] * (.86 if t['rib'] else 1); cu.bevel_resolution = 2; cu.use_fill_caps = True; o = bpy.data.objects.new('hose', cu); scene.collection.objects.link(o); me = bake_mods(o); add(t['part'], me, t['mat'])
    if t['rib']:
        cu.bevel_depth = 0; line = bake_mods(o); pts = [v.co.copy() for v in line.vertices]; run = [0]
        for a, b in zip(pts, pts[1:]): run.append(run[-1] + (b - a).length)
        bm = bmesh.new(); step = t['r'] * .85; m = int(run[-1] / step)
        for i in range(1, m):
            x = i * step; j = next(j for j in range(1, len(run)) if run[j] >= x); f = (x - run[j - 1]) / max(1e-6, run[j] - run[j - 1]); p = pts[j - 1].lerp(pts[j], f); d = (pts[j] - pts[j - 1]).normalized(); R = d.to_track_quat('Z', 'Y').to_matrix().to_4x4(); R.translation = p; ring = []
            for z, rr in ((-.24, .84), (-.13, 1.04), (.13, 1.04), (.24, .84)): ring.append([bm.verts.new(R @ Vector((math.cos(a * math.pi / 6) * t['r'] * rr, math.sin(a * math.pi / 6) * t['r'] * rr, z * t['r'] * 1.4))) for a in range(12)])
            for A, B in zip(ring, ring[1:]):
                for a in range(12): bm.faces.new((A[a], A[(a + 1) % 12], B[(a + 1) % 12], B[a]))
        me = bpy.data.meshes.new('ribs'); bm.to_mesh(me); bm.free(); add(t['part'], me, t['mat'])
    drop(o)

# 표식: 글자와 도형을 얇은 판으로 만들어 붙인다
def poly_mesh(polys):
    bm = bmesh.new()
    for p in polys: bm.faces.new([bm.verts.new((x, y, 0)) for x, y in p])
    bmesh.ops.triangulate(bm, faces=bm.faces); me = bpy.data.meshes.new('mark'); bm.to_mesh(me); bm.free(); return me
def big(h):
    o = [(.10, 0), (0, .12), (0, .88), (.10, 1), (.275, 1), (.275, .82), (.185, .82), (.185, .18), (.275, .18), (.275, 0)]; seven = [(0, 1), (.62, 1), (.62, .8), (.33, 0), (.10, 0), (.40, .80), (0, .80)]
    f = lambda pp, dx: [((x + dx - .70) * h, (y - .5) * h) for x, y in pp]; return poly_mesh([f(o, 0), f([(.62 - x, y) for x, y in o][::-1], 0), f(seven, .78)])
from mathutils.bvhtree import BVHTree
trees, mats_of = {}, {}
FONT = bpy.data.fonts.load(bpy.utils.system_resource('DATAFILES') + '/fonts/DejaVuSansMono.woff2')
def tree(part):
    if part not in trees:
        v, f, mm = [], [], []
        for me in groups[part]:
            if me.attributes['mat'].data[0].value in (GLW, YGL): continue
            o = len(v); v += [x.co.copy() for x in me.vertices]; f += [[o + i for i in p.vertices] for p in me.polygons]; mm += [int(me.attributes['mat'].data[0].value)] * len(me.polygons)
        trees[part] = BVHTree.FromPolygons(v, f); mats_of[part] = mm
    return trees[part]
for p in {d['part'] for d in D['decals']}: tree(p)
for d in D['decals']:
    n, u, p, h = to(d['n']).normalized(), to(d['u']), to(d['p']), d['h']; u = (u - n * u.dot(n)).normalized(); r = u.cross(n); k = d['kind']
    if k == 'big': me = big(h)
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
    m2 = bpy.data.meshes.new('mark'); bm.to_mesh(m2); bm.free(); hit = T.find_nearest(p); add(d['part'], m2, d['mat'], 1.5 if k == 'text' else 1.8, mats_of[d['part']][hit[2]])
print(f'{time.time() - t0:.1f}s decals {len(D["decals"])}')

# 부품별로 합치고 면 가중 노멀을 준다
total = 0
for j in D['joints']:
    ms = groups.get(j['name']);
    if not ms: continue
    bm = bmesh.new()
    for me in ms: bm.from_mesh(me)
    piv = to(j['p']); bmesh.ops.translate(bm, verts=bm.verts, vec=-piv); bmesh.ops.remove_doubles(bm, verts=[], dist=1e-5); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-5); me = bpy.data.meshes.new(j['name']); bm.to_mesh(me); bm.free()
    me.polygons.foreach_set('use_smooth', np.ones(len(me.polygons), bool)); me.set_sharp_from_angle(angle=math.radians(37)); o = bpy.data.objects.new(j['name'], me); scene.collection.objects.link(o); o.location = piv
    w = o.modifiers.new('WeightedNormal', 'WEIGHTED_NORMAL'); w.keep_sharp = True; w.weight = 60; w.mode = 'FACE_AREA'; m2 = bake_mods(o); o.modifiers.clear(); o.data = m2; m2.name = j['name']; m2.calc_loop_triangles(); total += len(m2.loop_triangles)
print(f'{time.time() - t0:.1f}s triangles {total}')
bpy.ops.wm.save_as_mainfile(filepath=dst)
