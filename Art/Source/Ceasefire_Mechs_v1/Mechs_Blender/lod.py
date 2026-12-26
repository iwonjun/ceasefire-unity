"""완성된 기체 GLB에서 멀리 있을 때 쓰는 가벼운 모델 두 단계를 만든다. 그림은 원본의 것을 같이 쓰므로 모양만 저장한다.
사용: blender -b -P lod.py -- RX-02 [출력 폴더] [원본 폴더]      결과: <이름>_LOD1.glb, <이름>_LOD2.glb"""
import bpy, bmesh, sys, os, math
A = sys.argv[sys.argv.index('--') + 1:]; NAME = A[0]; HERE = os.path.dirname(os.path.abspath(__file__)); OUT = A[1] if len(A) > 1 else os.path.join(HERE, 'out'); SRC = A[2] if len(A) > 2 else os.path.join(HERE, 'out')
LEVELS = {1: dict(small=.10, flat=4, ratio=.42, angle=38), 2: dict(small=.34, flat=9, ratio=.17, angle=42)}   # small: 이보다 작은 덩어리(스터드)는 뺀다

def islands(bm):
    seen = set()
    for v in bm.verts:
        if v in seen: continue
        seen.add(v); stack, got = [v], []
        while stack:
            a = stack.pop(); got.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b not in seen: seen.add(b); stack.append(b)
        yield got
def slim(o, small, flat, ratio, angle):
    me = o.data; first = len(me.polygons); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    glow = {i for i, s in enumerate(o.material_slots) if s.material and (s.material.name.startswith('Glow') or s.material.name.startswith('Lens'))}; dead = []
    for g in islands(bm):
        size = max(max(v.co[i] for v in g) - min(v.co[i] for v in g) for i in range(3))
        if size < small and not any(f.material_index in glow for v in g for f in v.link_faces): dead += g
    bmesh.ops.delete(bm, geom=dead, context='VERTS')
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(flat), use_dissolve_boundaries=False, verts=bm.verts, edges=bm.edges, delimit={'MATERIAL', 'UV'}); bmesh.ops.triangulate(bm, faces=bm.faces)
    if me.attributes.get('custom_normal'): me.attributes.remove(me.attributes['custom_normal'])
    bm.to_mesh(me); bm.free(); bpy.context.view_layer.objects.active = o; mid = len(me.polygons)
    want = first * ratio
    if mid > want: m = o.modifiers.new('d', 'DECIMATE'); m.ratio = want / mid; m.use_collapse_triangulate = True; bpy.ops.object.modifier_apply(modifier='d')
    for p in o.data.polygons: p.use_smooth = True
    o.data.set_sharp_from_angle(angle=math.radians(angle)); w = o.modifiers.new('w', 'WEIGHTED_NORMAL'); w.keep_sharp = True; w.weight = 60; return first, len(o.data.polygons)

for level, k in LEVELS.items():
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=os.path.join(SRC, NAME + '.glb'), merge_vertices=True)
    a = b = 0
    for o in [o for o in bpy.data.objects if o.type == 'MESH']:
        if 'Neon' in o.name: n = len(o.data.polygons); a += n; b += n; continue      # 눈은 멀리서 기체를 알아보는 표시라 그대로 둔다
        q = dict(k, ratio=max(k['ratio'], .32), flat=4) if o.name.split('.')[0] in ('MK2_Head', 'MK_Head_Heavy_01') else k
        x, y = slim(o, **q); a += x; b += y
    for m in bpy.data.materials: m.node_tree.nodes.clear()
    p = os.path.join(OUT, f'{NAME}_LOD{level}.glb'); bpy.ops.export_scene.gltf(filepath=p, export_format='GLB', export_apply=True, export_yup=True, export_image_format='NONE', export_normals=True, export_tangents=False, export_animations=False)
    print(f'LOD {NAME} {level}: 삼각형 {a:,} -> {b:,}, {os.path.getsize(p) / 1e6:.1f} MB')
