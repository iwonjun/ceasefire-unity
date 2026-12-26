"""RX-02 Blender 2단계: UV 펼치기, 노드로 칠하기, 4096 텍스처로 굽기, GLB 내보내기.
blender -b <모델.blend> -P RX02_paint.py -- <치수표> <출력 폴더> [해상도] [샘플]"""
import bpy, json, math, sys, os, time
import numpy as np
a = sys.argv[sys.argv.index('--') + 1:]; D = json.load(open(a[0], encoding='utf-8')); out = a[1]; RES = int(a[2]) if len(a) > 2 else 4096; SPP = int(a[3]) if len(a) > 3 else 24; t0 = time.time(); lap = lambda s: print(f'{time.time() - t0:6.1f}s {s}', flush=True)
s = bpy.context.scene; obs = [o for o in s.objects if o.type == 'MESH']
for o in obs:                                           # 삼각형으로 나눠 두어야 구울 때와 게임에서 노멀이 같다
    m = o.modifiers.new('T', 'TRIANGULATE'); m.keep_custom_normals = True; me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); me.name = o.name; o.data = me
M = D['materials']; lin = lambda c: ((c / 255) / 12.92 if c / 255 <= .04045 else ((c / 255 + .055) / 1.055) ** 2.4)
C = np.array([[lin(x) for x in m['rgb']] for m in M], np.float32); metal = np.array([m['metal'] for m in M], np.float32); rough = np.array([m['rough'] for m in M], np.float32); glow = np.array([m['glow'] for m in M], bool); WHT, YEL = 14, 9
scale = np.array([1, 1, .8, 1, .95, .7, .4, .7, .6, 1.1, .02, .02, .35, .5, 1.2], np.float32)     # 재질별 텍스처 밀도
def read(me, n): v = np.empty(len(me.polygons), np.float32); me.attributes[n].data.foreach_get('value', v); return v
for o in obs:
    me = o.data; m = read(me, 'mat').astype(int); mark = read(me, 'tone') > 1.2
    col = me.attributes.new('col', 'FLOAT_VECTOR', 'FACE'); col.data.foreach_set('vector', C[m].ravel()); un = me.attributes.new('ucol', 'FLOAT_VECTOR', 'FACE'); un.data.foreach_set('vector', C[read(me, 'under').astype(int)].ravel())
    for n, v in (('metal', metal[m]), ('rough', rough[m]), ('armor', ((m <= 4) & ~mark).astype(np.float32)), ('mark', np.where(read(me, 'tone') > 1.7, 1, mark * .3).astype(np.float32))): x = me.attributes.new(n, 'FLOAT', 'FACE'); x.data.foreach_set('value', v)
    if not me.uv_layers: me.uv_layers.new(name='UV')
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
mat = bpy.data.materials.new('RX02'); mat.use_nodes = True; nt = mat.node_tree; N = nt.nodes; N.clear(); L = nt.links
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
light = mixc(1., c, (.030, .030, .033, 1), 'ADD'); c = mixc(math_('MULTIPLY', math_('MULTIPLY', edge, armor), ramp(mid, .35, .7, .35, .95)), c, light)
chip = math_('MULTIPLY', math_('MULTIPLY', ramp(edge, .2, .6), ramp(noise(8, 6, off=(3, 1, 7)), .575, .60)), armor)
scr = math_('MAXIMUM', ramp(noise(6, 2, (1, 14, 14), (.3, .6, .8)), .70, .725), ramp(noise(6, 2, (13, 1, 13), (.9, .2, .4), (5, 5, 5)), .70, .725)); scr0 = scr; scr = math_('MULTIPLY', math_('MULTIPLY', scr, armor), .26); chip = math_('MAXIMUM', math_('MULTIPLY', chip, .85), scr)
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
for n, nc in (('BaseColor', False), ('ORM', True), ('Normal', True)): i = bpy.data.images.new('RX02_BL_' + n, RES, RES, is_data=nc); imgs[n] = i
tex = node('ShaderNodeTexImage')
# ---- 굽기: 합친 사본 하나로 ----
mats = [mat]
for n, i in (('Glow_Red', 10), ('Glow_Yellow', 11)):
    g = bpy.data.materials.new(n); g.use_nodes = True; b = g.node_tree.nodes['Principled BSDF']; q = [float(x) for x in C[i]]; b.inputs['Base Color'].default_value = [x * .4 for x in q] + [1]; b.inputs['Emission Color'].default_value = q + [1]; b.inputs['Emission Strength'].default_value = 1; b.inputs['Roughness'].default_value = .3; mats.append(g)
for o in obs:
    me = o.data; me.materials.clear(); [me.materials.append(m) for m in mats]; k = read(me, 'mat').astype(int); me.polygons.foreach_set('material_index', np.where(k == 10, 1, np.where(k == 11, 2, 0)).astype(np.int32))
s.render.engine = 'CYCLES'; s.cycles.samples = SPP; s.cycles.use_denoising = False; s.cycles.max_bounces = 2
p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices(); [setattr(d, 'use', d.type == 'OPTIX') for d in p.devices]; s.cycles.device = 'GPU'; s.cycles.use_auto_tile = False
bpy.ops.object.select_all(action='DESELECT'); cp = []
for o in obs: q = o.copy(); q.data = o.data.copy(); s.collection.objects.link(q); cp.append(q); q.select_set(True); o.hide_render = True
bpy.context.view_layer.objects.active = cp[0]; bpy.ops.object.join(); J = bpy.context.view_layer.objects.active
bpy.ops.mesh.primitive_plane_add(size=60, location=(0, 0, -.001)); bpy.ops.object.select_all(action='DESELECT'); J.select_set(True); bpy.context.view_layer.objects.active = J
gl = []
for g in mats[1:]: x = g.node_tree.nodes.new('ShaderNodeTexImage'); x.image = bpy.data.images.new('none', 8, 8); g.node_tree.nodes.active = x
N.active = tex
for n, src, typ in (('BaseColor', c, 'EMIT'), ('ORM', cb.outputs[0], 'EMIT'), ('Normal', None, 'NORMAL')):
    tex.image = imgs[n]
    for l in list(om.inputs[0].links): L.remove(l)
    if src is not None: L.new(src, em.inputs[0]); L.new(em.outputs[0], om.inputs[0])
    else: L.new(bs.outputs[0], om.inputs[0]); s.cycles.samples = 8
    bpy.ops.object.bake(type=typ, margin=4, margin_type='EXTEND', use_clear=True, target='IMAGE_TEXTURES', **({'normal_space': 'TANGENT'} if typ == 'NORMAL' else {})); i = imgs[n]; i.filepath_raw = os.path.join(out, i.name + '.png'); i.file_format = 'PNG'; i.save(); lap('bake ' + n)
# ---- 내보낼 재질 ----
bpy.data.objects.remove(J); N.clear(); om = node('ShaderNodeOutputMaterial'); bs = node('ShaderNodeBsdfPrincipled'); L.new(bs.outputs[0], om.inputs[0]); t = [node('ShaderNodeTexImage', image=imgs[k]) for k in ('BaseColor', 'ORM', 'Normal')]; L.new(t[0].outputs[0], bs.inputs['Base Color']); sp = node('ShaderNodeSeparateColor'); L.new(t[1].outputs[0], sp.inputs[0]); L.new(sp.outputs[1], bs.inputs['Roughness']); L.new(sp.outputs[2], bs.inputs['Metallic']); nm = node('ShaderNodeNormalMap'); L.new(t[2].outputs[0], nm.inputs['Color']); L.new(nm.outputs[0], bs.inputs['Normal'])
ng = bpy.data.node_groups.new('glTF Material Output', 'ShaderNodeTree'); ng.interface.new_socket('Occlusion', in_out='INPUT', socket_type='NodeSocketFloat'); oc = node('ShaderNodeGroup'); oc.node_tree = ng; L.new(sp.outputs[0], oc.inputs[0])
for g in mats[1:]: [g.node_tree.nodes.remove(x) for x in list(g.node_tree.nodes) if x.type == 'TEX_IMAGE']
bpy.ops.object.select_all(action='DESELECT')
for o in obs:
    o.hide_render = False; o.select_set(True)
    for n in ('col', 'metal', 'rough', 'armor', 'mark', 'mat', 'tone', 'under', 'edge', 'ucol'): o.data.attributes.remove(o.data.attributes[n])
bpy.ops.export_scene.gltf(filepath=os.path.join(out, 'RX02_BLENDER.glb'), use_selection=True, export_tangents=True, export_apply=False, export_image_format='AUTO', export_yup=True); lap('export')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, 'RX02_BLENDER.blend')); lap('done')
