# C++ 생성기의 출력(GLB + 배치 JSON)을 Unity 없이 빨리 확인하는 도구. 맵을 만들거나 고치지 않는다.
#   blender -b --factory-startup -P preview.py -- <GLB> <배치 JSON> <출력 폴더> [가로] 이름=x,y,z:tx,ty,tz[:화각] ...
# 좌표는 생성기와 같은 스터드. 'solids'를 인자에 넣으면 충돌체를 반투명 빨강으로 겹쳐 그린다. 'lamps'를 넣으면 꺼진 가로등도 켠다.
import bpy, sys, json, math, pathlib
from mathutils import Vector, Matrix
A = sys.argv[sys.argv.index('--') + 1:]; glb, layout, out = A[0], json.load(open(A[1], encoding='utf-8')), pathlib.Path(A[2]).resolve(); rest = A[3:]; out.mkdir(parents=True, exist_ok=True)
W = next((int(a) for a in rest if a.isdigit()), 960); show = 'solids' in rest; lit = 'lamps' in rest; views = [a for a in rest if '=' in a]
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
bpy.ops.import_scene.gltf(filepath=glb, import_shading='NORMALS'); lib = {}
for o in list(bpy.data.objects):
    if o.type == 'MESH': lib[o.name] = o.data
    bpy.data.objects.remove(o)
toB = Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1))); B3 = toB.to_3x3(); fix = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1)))  # 가져오기가 이미 돌려 둔 정점을 되돌린다
def rgb(h): return tuple((int(h[i:i + 2], 16) / 255) ** 2.2 for i in (1, 3, 5))
def place(name, p, yaw):
    k = 1; n = name
    while n in lib:
        o = bpy.data.objects.new(n, lib[n]); sc.collection.objects.link(o); o.matrix_world = toB @ Matrix.Translation(p) @ Matrix.Rotation(math.radians(yaw), 4, 'Y') @ fix; k += 1; n = f'{name}_part{k}'
for n in layout['nodes']: place(n['mesh'], n['pos'], n['yaw'])
def light(l):
    spot = l['kind'] == 'spot'; d = bpy.data.lights.new('l', 'SPOT' if spot else 'POINT'); d.color = rgb(l['color']); d.energy = l['power'] * 60; d.shadow_soft_size = .4; d.use_shadow = l['shadow']; o = bpy.data.objects.new('l', d); sc.collection.objects.link(o); p = B3 @ Vector(l['pos']); o.location = p
    if spot: d.spot_size = math.radians(l['angle']); d.spot_blend = .6; o.rotation_euler = (B3 @ Vector(l['aim']) - p).to_track_quat('-Z', 'Y').to_euler()
for l in layout['lights']: light(l)
for l in layout.get('lamps', []):
    if l['on'] or lit: place(l['mesh'], l['pos'], l['yaw']); light(l['light'])
if show:
    m = bpy.data.materials.new('solid'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (1, .05, .05, 1); b.inputs['Alpha'].default_value = .35; m.surface_render_method = 'BLENDED'
    for s in layout['solids']:
        if s['kind'] in ('floor', 'player'): continue
        x, y, z = (v / 2 for v in s['size']); sh = s.get('shape', 'B')
        if sh == 'W': V = [(-x, -y, -z), (x, -y, -z), (x, -y, z), (-x, -y, z), (-x, y, z), (x, y, z)]; F = [(0, 1, 2, 3), (3, 2, 5, 4), (0, 4, 5, 1), (0, 3, 4), (1, 5, 2)]
        elif sh in ('C', 'CX'): r = [(math.cos(k * math.pi / 8), math.sin(k * math.pi / 8)) for k in range(16)]; V = [((x * c, q * y, z * t) if sh == 'C' else (q * x, y * c, z * t)) for q in (-1, 1) for c, t in r]; F = [tuple(range(16)), tuple(range(16, 32))] + [(k, (k + 1) % 16, 16 + (k + 1) % 16, 16 + k) for k in range(16)]
        else: V = [(a * x, b_ * y, c * z) for a in (-1, 1) for b_ in (-1, 1) for c in (-1, 1)]; F = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
        d = bpy.data.meshes.new('s'); d.from_pydata(V, [], F); d.materials.append(m); o = bpy.data.objects.new('s', d); sc.collection.objects.link(o); o.matrix_world = toB @ Matrix.Translation(s['pos']) @ Matrix.Rotation(math.radians(s['yaw']), 4, 'Y')
L = layout.get('look', {}); s = L.get('sun', dict(color='#FFF2DC', power=1.2, pitch=45, yaw=135)); sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun); sun.data.energy = s['power'] * 2.4; sun.data.color = rgb(s['color']); sun.data.angle = .02
a, e = math.radians(s['yaw']), math.radians(s['pitch']); d = Vector((math.sin(a) * math.cos(e), math.sin(e), -math.cos(a) * math.cos(e))); sun.rotation_euler = (B3 @ d).to_track_quat('Z', 'Y').to_euler()
w = bpy.data.worlds.new('w'); sc.world = w; bg = w.node_tree.nodes['Background']; amb = L.get('ambient', ['#A8B4C4']); bg.inputs[0].default_value = (*rgb(amb[0]), 1); bg.inputs[1].default_value = .9
for m in bpy.data.materials:                                          # 빛나는 재질
    if m.node_tree and m.name.split('.')[0].endswith('_Neon'):
        b = m.node_tree.nodes.get('Principled BSDF')
        if b: b.inputs['Emission Strength'].default_value = 3
sc.render.engine = 'BLENDER_EEVEE_NEXT' if bpy.app.version < (5, 0) else 'BLENDER_EEVEE'; q = sc.eevee; q.taa_render_samples = 12; q.use_raytracing = False; q.use_shadows = True; q.shadow_pool_size = '512'
sc.view_settings.view_transform = 'AgX'; sc.view_settings.exposure = L.get('exposure', 0) * .6; sc.render.resolution_x, sc.render.resolution_y = W, W * 9 // 16; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 88
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_end = 3000; cam.data.clip_start = .2
for v in views:
    k, t = v.split('=', 1); t = t.split(':'); p, g = (B3 @ Vector([float(x) for x in c.split(',')]) for c in t[:2]); cam.location = p; cam.rotation_euler = (g - p).to_track_quat('-Z', 'Y').to_euler(); cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(float(t[2]) if len(t) > 2 else 60); sc.render.filepath = str(out / f'{k}.jpg'); bpy.ops.render.render(write_still=True)
print('[preview]', len(layout['nodes']), 'nodes', len(views), 'views')
