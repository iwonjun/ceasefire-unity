"""무기를 여러 방향에서 찍는다.
blender -b -P render.py -- <glb> <출력 폴더> <이름> <보기,...> [가로 픽셀] [샘플] [손 기체 GLB]
보기: side(왼쪽 면) right(오른쪽 면) front back top near(앞쪽 확대) rear(뒤쪽 확대) hand hand2 hand3(손에 쥔 모습) armL armR armB(팔뚝까지)"""
import bpy, math, sys, os
from mathutils import Vector, Matrix
a = sys.argv[sys.argv.index('--') + 1:]; glb, out, name, views = a[0], a[1], a[2], a[3].split(','); width = int(a[4]) if len(a) > 4 else 1100; spp = int(a[5]) if len(a) > 5 else 32; mech = a[6] if len(a) > 6 else None
bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; bpy.ops.import_scene.gltf(filepath=glb); gun = [o for o in s.objects if o.type == 'MESH']
for m in bpy.data.materials:
    for n in (m.node_tree.nodes if m.node_tree else ()):
        if n.type == 'BSDF_PRINCIPLED' and 'Glow' in m.name:
            n.inputs['Emission Strength'].default_value *= {'Glow_Core': 1.6, 'Glow_Haze': .8}.get(m.name, .8)
            if m.name == 'Glow_Haze':                              # 게임처럼 더해 그린다
                t = m.node_tree; o = [x for x in t.nodes if x.type == 'OUTPUT_MATERIAL'][0]; ad = t.nodes.new('ShaderNodeAddShader'); tr = t.nodes.new('ShaderNodeBsdfTransparent'); em = t.nodes.new('ShaderNodeEmission'); em.inputs[0].default_value = n.inputs['Emission Color'].default_value; em.inputs[1].default_value = .35; t.links.new(tr.outputs[0], ad.inputs[0]); t.links.new(em.outputs[0], ad.inputs[1]); t.links.new(ad.outputs[0], o.inputs[0])
P = [o.matrix_world @ Vector(c) for o in gun for c in o.bound_box]; lo = Vector(min(p[i] for p in P) for i in range(3)); hi = Vector(max(p[i] for p in P) for i in range(3)); mid = (lo + hi) / 2; L = hi.y - lo.y
def light(loc, aim, e, size, c):
    d = bpy.data.lights.new('L', 'AREA'); d.energy = e; d.size = size; d.color = c; o = bpy.data.objects.new('L', d); s.collection.objects.link(o); o.location = loc; o.rotation_euler = (Vector(aim) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
def rig(yaw, aim):
    for o in [o for o in s.objects if o.type == 'LIGHT']: bpy.data.objects.remove(o)
    R = Matrix.Rotation(yaw, 3, 'Z')
    for loc, e, z, c in (((4, 9, 9), 1500, 5, (1, .97, .93)), ((-9, 6, 3), 600, 7, (.88, .94, 1)), ((-5, -8, 9), 900, 4, (.85, .92, 1)), ((2, 8, -5), 260, 8, (1, 1, 1))): light(aim + R @ Vector(loc), aim, e, z, c)
w = bpy.data.worlds.new('W'); s.world = w; w.use_nodes = True; nt = w.node_tree; bg = nt.nodes['Background']; tc = nt.nodes.new('ShaderNodeTexCoord'); sp = nt.nodes.new('ShaderNodeSeparateXYZ'); r = nt.nodes.new('ShaderNodeValToRGB'); mr = nt.nodes.new('ShaderNodeMapRange'); mr.inputs[1].default_value = -1
nt.links.new(tc.outputs['Generated'], sp.inputs[0]); nt.links.new(sp.outputs['Z'], mr.inputs[0]); nt.links.new(mr.outputs[0], r.inputs[0]); nt.links.new(r.outputs[0], bg.inputs[0]); r.color_ramp.elements[0].color = (.16, .16, .17, 1); r.color_ramp.elements[1].color = (.95, .97, 1, 1); r.color_ramp.elements.new(.52).color = (.34, .36, .39, 1); bg.inputs[1].default_value = .62
s.render.film_transparent = True; s.render.engine = 'CYCLES'; s.cycles.samples = spp; s.cycles.use_denoising = True; s.cycles.max_bounces = 4
p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices(); [setattr(d, 'use', d.type == 'OPTIX') for d in p.devices]; s.cycles.device = 'GPU'; s.cycles.denoiser = 'OPTIX'; s.render.use_persistent_data = True
s.view_settings.view_transform = 'Khronos PBR Neutral'; s.view_settings.exposure = -.05; s.render.image_settings.color_mode = 'RGBA'
cd = bpy.data.cameras.new('C'); cam = bpy.data.objects.new('C', cd); s.collection.objects.link(cam); s.camera = cam
V = {'side': ((-1, .0, .06), mid, L * 1.04, .36, 0), 'right': ((1, .0, .06), mid, L * 1.04, .36, 0), 'top': ((0, 0, 1), mid, L * 1.04, .22, 0), 'front': ((-.75, 1, .38), mid, 70, .56, 1), 'back': ((.8, -1, .42), mid, 70, .56, 1),
     'near': ((-.85, .9, .30), Vector((0, lo.y + L * .80, mid.z)), 120, .60, 1), 'rear': ((-1, -.35, .28), Vector((0, lo.y + L * .24, mid.z)), 110, .60, 1), 'cam': ((1, .5, .3), Vector((0, lo.y + L * .45, mid.z)), 110, .60, 1)}
if mech:                                                          # 게임과 같은 자리에 손 부품을 붙여 본다
    old = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=mech); left = name in ('BeamSaber', 'Blade'); q = 'WristL' if left else 'WristR'; tilt = float(os.environ.get('TILT', .42))
    G = {'BeamRifle': (-.06, -.84, -.10), 'SMG': (-.06, -.84, -.10), 'BeamSaber': (-.06, -.84, -.10), 'Marksman': (-.08, -.95, -.10), 'Blade': (-.05, -.82, -.08)}[name]; g = Vector((G[0] * (-1 if left else 1), -G[2], G[1]))
    new = [o for o in bpy.data.objects if o not in old and o.type == 'MESH']; W = [o for o in new if q in o.name][0].matrix_world.translation.copy(); arm = [(o, o.matrix_world.translation - W) for o in new if q in o.name or q.replace('Wrist', 'Elbow') in o.name]
    for o, _ in arm: o.parent = None
    for o in [o for o in bpy.data.objects if o not in old and o not in [x for x, _ in arm]]: bpy.data.objects.remove(o)
    if left: M = Matrix.Rotation(tilt, 4, 'X'); M = Matrix.Translation(g) @ M
    else:
        f = Vector((.13309, .29237, -.947)).normalized(); up = Vector((0, 1, 0)); x = f.cross(up).normalized(); up = x.cross(f); R = Matrix((x, f, up)).transposed().to_4x4(); M = Matrix.Translation(g) @ R @ Matrix.Translation(-Vector((0, -.78, -.70)))
    I = M.inverted()
    for o, at in arm: o.matrix_world = I @ Matrix.Translation(at)
    hc = I @ Vector((0, 0, -.7)); V['armL'] = ((-1, .15, .15), hc + Vector((0, -.9, .2)), 120, .7, 1); V['armR'] = ((1, .15, .15), hc + Vector((0, -.9, .2)), 120, .7, 1); V['armB'] = ((-.5, -1, .5), hc + Vector((0, -.9, .2)), 120, .7, 1); V['hand'] = ((-1, .25, .15), hc, 210, .8, 1); V['hand2'] = ((1, .35, .15), hc, 210, .8, 1); V['hand3'] = ((-.3, -1, .3), hc, 210, .8, 1)
for v in views:
    d, aim, k, asp, persp = V[v]; d = Vector(d).normalized(); aim = Vector(aim); s.render.resolution_x = width; s.render.resolution_y = int(width * asp); rig(math.atan2(d.y, d.x) - math.pi / 2, aim); cd.type = 'PERSP' if persp else 'ORTHO'; cd.sensor_fit = 'HORIZONTAL'; dist = 14 * max(1, L / 7) if persp else 30
    if persp: cd.lens = k * (L / 8.4 if v in ('front', 'back') else 1) ** 0; cam.location = aim + d * dist
    else: cd.ortho_scale = k; cam.location = aim + d * dist
    cam.rotation_euler = (aim - cam.location).to_track_quat('-Z', 'Y').to_euler(); s.render.filepath = os.path.join(out, f'{name}_{v}.png'); bpy.ops.render.render(write_still=True)
