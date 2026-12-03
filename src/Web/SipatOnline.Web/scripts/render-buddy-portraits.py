import bpy, sys, os, math
from mathutils import Vector
args = sys.argv[sys.argv.index('--')+1:]
src, out = args[0], args[1]
only = args[2] if len(args) > 2 else None
files = sorted(f for f in os.listdir(src) if f.endswith('.glb') and (only is None or only in f))

def setup_scene():
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGBA'
    sc.render.image_settings.compression = 100
    sc.view_settings.view_transform = 'AgX'
    sc.view_settings.look = 'AgX - Medium High Contrast'
    sc.view_settings.exposure = -0.35
    # enough samples for clean edges and soft shadows
    sc.eevee.taa_render_samples = 64
    world = bpy.data.worlds.new('w'); sc.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes['Background']; bg.inputs[0].default_value = (0.62,0.66,0.74,1); bg.inputs[1].default_value = 0.35
    def light(name, kind, energy, rot, size=3):
        d = bpy.data.lights.new(name, kind); d.energy = energy
        if kind == 'SUN': d.angle = math.radians(size)
        o = bpy.data.objects.new(name, d); sc.collection.objects.link(o); o.rotation_euler = [math.radians(v) for v in rot]
    light('key', 'SUN', 3.0, (50, 0, -35), 6)
    light('fill', 'SUN', 0.6, (60, 0, 50), 20)
    light('rim', 'SUN', 2.0, (-120, 0, 10), 5)
    return sc

for f in files:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = setup_scene()
    bpy.ops.import_scene.gltf(filepath=os.path.join(src, f))
    arm = next(o for o in sc.objects if o.type == 'ARMATURE')
    for o in sc.objects:
        if o.type == 'MESH' and o.name.startswith('Icosphere'):
            o.hide_render = True
    arm.animation_data.action = bpy.data.actions['Idle']
    sc.frame_set(12)
    dg = bpy.context.evaluated_depsgraph_get()
    lo = Vector((1e9,)*3); hi = Vector((-1e9,)*3)
    for o in sc.objects:
        if o.type != 'MESH' or o.hide_render: continue
        ev = o.evaluated_get(dg); me = ev.to_mesh()
        for v in me.vertices:
            p = ev.matrix_world @ v.co
            lo = Vector(map(min, lo, p)); hi = Vector(map(max, hi, p))
        ev.to_mesh_clear()
    size = hi - lo; center = (lo + hi) / 2
    cam_d = bpy.data.cameras.new('cam'); cam = bpy.data.objects.new('cam', cam_d); sc.collection.objects.link(cam); sc.camera = cam
    cam_d.type = 'ORTHO'
    # front is -Y in Blender after glTF import (glTF +Z forward); turn a little to three quarters
    yaw = math.radians(18)
    def aim(target, scale, w, h, name):
        sc.render.resolution_x, sc.render.resolution_y = w, h
        cam_d.ortho_scale = scale
        direction = Vector((math.sin(yaw), -math.cos(yaw), 0.08)).normalized()
        cam.location = target + direction * 20
        cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(out, name)
        bpy.ops.render.render(write_still=True)
    slug = f[:-4]
    height = size.z
    # twice the size it is shown at, for sharp pictures on dense screens
    aim(center, height * 1.12, 480, 640, f'{slug}-corpo.png')
    head = Vector((center.x, center.y, hi.z - height * 0.31))
    aim(head, height * 0.70, 256, 256, f'{slug}-rosto.png')
    print('DONE', slug, tuple(round(v,2) for v in size))
