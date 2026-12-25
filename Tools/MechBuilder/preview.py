"""Blender background inspection of the four exported GLBs."""
import bpy,math
from pathlib import Path
from mathutils import Vector
root=Path(__file__).resolve().parents[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
for j,name in enumerate(['RX-02','B1','R-21','R-22']):
    bpy.ops.import_scene.gltf(filepath=str(root/'Art/Generated/Mechs'/(name+'.glb')))
    for ob in bpy.context.selected_objects:
        ob.location.x+=[12,4.1,-3.5,-12][j]
    bpy.ops.object.select_all(action='DESELECT')
s.render.engine='CYCLES'
s.cycles.samples=4
s.cycles.use_denoising=True
s.render.resolution_x=2240
s.render.resolution_y=800
s.render.resolution_percentage=100
s.world=bpy.data.worlds.new('White')
s.world.use_nodes=True
s.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.72,.77,.85,1)
s.world.node_tree.nodes['Background'].inputs['Strength'].default_value=.82
s.view_settings.view_transform='AgX'
s.view_settings.look='AgX - Medium High Contrast'
for v,power in [((9,10,16),2800),((-8,-7,13),1850)]:
    bpy.ops.object.light_add(type='AREA',location=v)
    l=bpy.context.object;l.data.energy=power;l.data.shape='DISK';l.data.size=10
    l.rotation_euler=(Vector((0,0,5))-l.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add()
c=s.camera=bpy.context.object
c.data.type='ORTHO';c.data.ortho_scale=34
for side in ['front','back']:
    c.location=(0,50 if side=='front' else -50,6.4)
    c.rotation_euler=(Vector((0,0,5.1))-c.location).to_track_quat('-Z','Y').to_euler()
    s.render.filepath=str(root/'Docs'/('Mechs_'+side+'.png'))
    bpy.ops.render.render(write_still=True)
