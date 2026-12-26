"""두 모델을 똑같은 조명과 카메라로 찍는다.
blender -b -P render.py -- <glb> <출력 폴더> <이름> <보기,보기,...> [가로 픽셀] [샘플] [pose]"""
import bpy, math, sys, os
from mathutils import Vector, Matrix
a = sys.argv[sys.argv.index('--') + 1:]
glb, out, name, views = a[0], a[1], a[2], a[3].split(',')
width = int(a[4]) if len(a) > 4 else 1200; samples = int(a[5]) if len(a) > 5 else 48; pose = len(a) > 6 and a[6] == 'pose'
bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene
bpy.ops.import_scene.gltf(filepath=glb)
K = float(os.environ.get('FIT', 0))                       # 큰 기체는 이 키로 줄여서 찍는다
if K:
    e = bpy.data.objects.new('fit', None); s.collection.objects.link(e); bpy.context.view_layer.update(); tall = max((o.matrix_world @ Vector(c)).z for o in s.objects if o.type == 'MESH' for c in o.bound_box)
    for o in list(s.objects):
        if o.parent is None and o is not e: o.parent = e
    e.scale = [K / tall] * 3; bpy.context.view_layer.update()
objs = {o.name: o for o in s.objects if o.type == 'MESH'}
for m in bpy.data.materials:
    if m.node_tree:
        for n in m.node_tree.nodes:
            if n.type == 'BSDF_PRINCIPLED' and 'Glow' in m.name: n.inputs['Emission Strength'].default_value *= .62
if pose:
    exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'pose.py'), encoding='utf-8').read())
# 조명: 큰 앞 등, 약한 옆 등, 뒤 테두리 등
def light(loc, aim, energy, size, color=(1, 1, 1)):
    d = bpy.data.lights.new('L', 'AREA'); d.energy = energy; d.size = size; d.color = color; o = bpy.data.objects.new('L', d); s.collection.objects.link(o); o.location = loc; o.rotation_euler = (Vector(aim) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
def rig(yaw):
    for o in [o for o in s.objects if o.type == 'LIGHT']: bpy.data.objects.remove(o)
    R = Matrix.Rotation(yaw, 3, 'Z')
    for loc, e, sz, c in [((7, 13, 15), 3300, 7, (1, .97, .93)), ((-13, 9, 7), 1300, 9, (.88, .94, 1)), ((-8, -12, 14), 1700, 6, (.85, .92, 1)), ((11, -9, 9), 1500, 5, (1, .95, .9)), ((0, 14, 2), 420, 10, (1, 1, 1))]:
        light(R @ Vector(loc), (0, 0, 5), e, sz, c)
w = bpy.data.worlds.new('W'); s.world = w; w.use_nodes = True; nt = w.node_tree; bg = nt.nodes['Background']
tc = nt.nodes.new('ShaderNodeTexCoord'); sep = nt.nodes.new('ShaderNodeSeparateXYZ'); ramp = nt.nodes.new('ShaderNodeValToRGB'); nt.links.new(tc.outputs['Generated'], sep.inputs[0]); mr = nt.nodes.new('ShaderNodeMapRange'); mr.inputs[1].default_value = -1; nt.links.new(sep.outputs['Z'], mr.inputs[0]); nt.links.new(mr.outputs[0], ramp.inputs[0]); nt.links.new(ramp.outputs[0], bg.inputs[0])
ramp.color_ramp.elements[0].color = (.16, .16, .17, 1); ramp.color_ramp.elements[1].color = (.95, .97, 1, 1); ramp.color_ramp.elements.new(.52).color = (.34, .36, .39, 1); bg.inputs[1].default_value = .62
s.render.film_transparent = True
s.render.engine = 'CYCLES'; s.cycles.samples = samples; s.cycles.use_denoising = True; s.cycles.max_bounces = 5
try:
    p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
    for d in p.devices: d.use = d.type == 'OPTIX'
    s.cycles.device = 'GPU'; s.cycles.denoiser = 'OPTIX'
except Exception as e: print('CPU', e)
s.view_settings.view_transform = 'Khronos PBR Neutral'; s.view_settings.exposure = -.15
bpy.ops.mesh.primitive_plane_add(size=80, location=(0, 0, 0)); g = bpy.context.object; g.is_shadow_catcher = True
s.render.use_persistent_data = True; s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'
cd = bpy.data.cameras.new('C'); cam = bpy.data.objects.new('C', cd); s.collection.objects.link(cam); s.camera = cam
#  이름: (카메라 방향, 겨눌 점, 폭(스터드) 또는 렌즈, 가로세로비, 원근)
V = {'front': ((0, 1, 0), (0, 0, 5.03), 7.6, 1.36, 0), 'back': ((0, -1, 0), (0, 0, 5.03), 7.6, 1.36, 0), 'left': ((-1, 0, 0), (0, .37, 5.03), 7.6, 1.36, 0), 'right': ((1, 0, 0), (0, .37, 5.03), 7.6, 1.36, 0),
     'hero': ((-.62, 1, .10), (0, 0, 4.95), 62, 1.30, 1), 'heroback': ((.70, -1, .22), (0, 0, 4.95), 62, 1.30, 1), 'low': ((.5, 1, -.12), (0, 0, 5.05), 48, 1.30, 1),
     'hf': ((0, 1, 0), (0, .5, 9.12), 1.9, 1., 0), 'hl': ((-1, 0, 0), (0, .37, 9.12), 1.9, 1., 0), 'hr': ((1, 0, 0), (0, .37, 9.12), 1.9, 1., 0), 'hb': ((0, -1, 0), (0, .5, 9.12), 1.9, 1., 0), 'head': ((-.62, 1, .12), (0, .35, 9.0), 235, .9, 1), 'headback': ((.7, -1, .3), (0, .1, 9.05), 235, .9, 1),
     'face': ((-.45, 1, .10), (0, .55, 8.35), 150, .66, 1), 'chest': ((.5, 1, .05), (0, .6, 7.3), 105, .72, 1), 'hand': ((1, .75, .02), (2.9, .3, 5.0), 170, .8, 1), 'leg': ((.8, 1, .05), (1.4, .4, 2.0), 105, .9, 1), 'calf': ((.55, -1, .12), (1.4, -.6, 2.0), 115, .9, 1), 'pack': ((.45, -1, .18), (0, -.9, 7.2), 100, .75, 1), 'hip': ((-.6, 1, .1), (-.5, .6, 5.1), 115, .7, 1), 'action': ((-.75, 1, .02), (0, .1, 4.75), 55, 1.2, 1)}
H = float(os.environ.get('HEAD', 9.12)); F = float(os.environ.get('HEADW', 1.9)); FZ = float(os.environ.get('HEADZ', .37)); TALL = max((o.matrix_world @ Vector(c)).z for o in objs.values() for c in o.bound_box)
for k, (d_, a_, w_, asp_, p_) in list(V.items()):
    if k in ('hf', 'hl', 'hr', 'hb'): V[k] = (d_, (0, FZ if k in ('hl', 'hr') else .5, H), F, 1., 0)
    elif k in ('head', 'headback'): V[k] = (d_, (0, a_[1], H - .12), w_ * 1.9 / F, asp_, 1)
    elif k in ('front', 'back', 'left', 'right'): V[k] = (d_, (0, a_[1], TALL / 2 + .02), 7.6 * max(1, TALL / 10), 1.36, 0)
for v in views:
    d, aim, k, asp, persp = V[v]; d = Vector(d).normalized(); aim = Vector(aim); s.render.resolution_x = width; s.render.resolution_y = int(width * asp); rig(math.atan2(d.y, d.x) - math.pi / 2)
    cd.type = 'PERSP' if persp else 'ORTHO'; cd.sensor_fit = 'HORIZONTAL'
    if persp: cd.lens = k; cam.location = aim + d * 18
    else: cd.ortho_scale = k; cam.location = aim + d * 30
    cam.rotation_euler = (aim - cam.location).to_track_quat('-Z', 'Y').to_euler(); s.render.filepath = os.path.join(out, f'{name}_{v}.png'); bpy.ops.render.render(write_still=True)
