"""The workshop of the SIPAT characters, in Blender: what every script here leans on.

A character of the library is a whole GLB (scripts/buddy-source): the rig with its ten animations, the body in its
uniform, the head, the hard hat of the factory and a palette of 8 x 4 swatches that every face takes its colour from.
Here are the pieces for taking one of them apart and giving it a new head: the scene, the swatches of a mesh, the
skin of a new part, the pictures, and the head written out as a part for the library.

Run from Blender only (bpy). Sizes: a character is about 2.3 tall, faces -Y, and its head hangs on the bone `head`.
"""
import math
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve().parent
SOURCE = HERE.parent / "buddy-source"

# ---- the swatches of the palette (column, row) that every character shares ------------------------------------------
SKIN, HAIR, EYES = (0, 0), (1, 0), (2, 0)
HAT, HAT_TRIM = (4, 3), (3, 3)
HAT_BRIM_Z = 1.93


# ---- colour ---------------------------------------------------------------------------------------------------------
def srgb_to_linear(channel):
    return channel / 12.92 if channel <= 0.04045 else ((channel + 0.055) / 1.055) ** 2.4


def hex_rgb(hex_color):
    value = hex_color.lstrip("#")
    return tuple(int(value[i:i + 2], 16) / 255.0 for i in (0, 2, 4))


def linear(hex_color, alpha=1.0):
    return (*[srgb_to_linear(c) for c in hex_rgb(hex_color)], alpha)


def solid(name, color, roughness=0.72):
    material = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    material.use_nodes = True
    shader = material.node_tree.nodes["Principled BSDF"]
    shader.inputs["Base Color"].default_value = linear(color)
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = 0.0
    material.diffuse_color = linear(color)
    return material


# ---- the scene ------------------------------------------------------------------------------------------------------
def wipe():
    """Everything out of the file, without closing it: the window stays as it is."""
    for group in (bpy.data.objects, bpy.data.collections, bpy.data.meshes, bpy.data.armatures, bpy.data.actions,
                  bpy.data.materials, bpy.data.images, bpy.data.curves, bpy.data.cameras, bpy.data.lights):
        for item in list(group):
            if getattr(item, "name", "") in {"Render Result", "Viewer Node"}:
                continue
            group.remove(item)


def collection(name, parent=None):
    found = bpy.data.collections.get(name)
    if found is None:
        found = bpy.data.collections.new(name)
        (parent or bpy.context.scene.collection).children.link(found)
    return found


def move_to(obj, target):
    for owner in list(obj.users_collection):
        owner.objects.unlink(obj)
    target.objects.link(obj)


def studio(scene=None):
    """A studio for the pictures of the workshop: three suns, a camera with no perspective, a clear background."""
    scene = scene or bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.view_settings.exposure = -0.35
    scene.eevee.taa_render_samples = 32
    world = bpy.data.worlds.get("Estudio") or bpy.data.worlds.new("Estudio")
    scene.world = world
    world.use_nodes = True
    background = world.node_tree.nodes["Background"]
    background.inputs[0].default_value = (0.62, 0.66, 0.74, 1)
    background.inputs[1].default_value = 0.35
    home = collection("Estudio")
    for name, energy, rotation, size in (("key", 3.0, (50, 0, -35), 6), ("fill", 0.6, (60, 0, 50), 20), ("rim", 2.0, (-120, 0, 10), 5)):
        if bpy.data.objects.get(name):
            continue
        data = bpy.data.lights.new(name, "SUN")
        data.energy = energy
        data.angle = math.radians(size)
        lamp = bpy.data.objects.new(name, data)
        home.objects.link(lamp)
        lamp.rotation_euler = [math.radians(v) for v in rotation]
    if not bpy.data.objects.get("Preview Camera"):
        data = bpy.data.cameras.new("Preview Camera")
        data.type = "ORTHO"
        data.clip_end = 200.0
        camera = bpy.data.objects.new("Preview Camera", data)
        home.objects.link(camera)
    scene.camera = bpy.data.objects["Preview Camera"]
    return scene


# ---- a character of the library, brought in ------------------------------------------------------------------------
class Character:
    """One character standing in the scene: its rig, its meshes by name, and the collection that holds it."""

    def __init__(self, name, rig, meshes, home):
        self.name, self.rig, self.meshes, self.home = name, rig, meshes, home

    @property
    def head(self):
        return next(obj for key, obj in self.meshes.items() if key.endswith("_Head"))


def base_name(name):
    """`Rogue_Body.003` is `Rogue_Body`: Blender numbers what it already has."""
    head, dot, tail = name.rpartition(".")
    return head if dot and tail.isdigit() else name


def bring(slug, name=None, parent=None):
    """Imports a whole character of the library and gives it a collection of its own. The animations are kept once."""
    known = set(bpy.data.actions)
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(SOURCE / f"{slug}.glb"))
    new = [obj for obj in bpy.data.objects if obj not in before]
    rig = next(obj for obj in new if obj.type == "ARMATURE")
    name = name or slug
    home = collection(name, parent)
    meshes = {}
    for obj in new:
        if obj.type == "MESH" and obj.parent is None:
            # the shape the importer draws bones with: nothing of the character
            bpy.data.objects.remove(obj, do_unlink=True)
            continue
        move_to(obj, home)
        if obj.type == "MESH":
            meshes[base_name(obj.name)] = obj
    for bone in rig.pose.bones:
        bone.custom_shape = None
    rig.name = name
    rig.show_in_front = False
    rig.data.display_type = "WIRE"
    rig.hide_viewport = False
    # the ten animations are the same in every file: the first ones brought in are the ones everybody plays
    for action in list(bpy.data.actions):
        if action not in known and base_name(action.name) != action.name and bpy.data.actions.get(base_name(action.name)):
            bpy.data.actions.remove(action)
    play(rig, "Idle")
    return Character(name, rig, meshes, home)


def play(rig, action_name):
    action = bpy.data.actions.get(action_name)
    if action is None:
        return
    rig.animation_data_create()
    rig.animation_data.action = action
    if getattr(action, "slots", None) and rig.animation_data.action_slot is None:
        rig.animation_data.action_slot = action.slots[0]


# ---- the swatches of a mesh -----------------------------------------------------------------------------------------
def poly_cell(mesh, uv, poly):
    us = [uv[i].uv[0] for i in poly.loop_indices]
    vs = [uv[i].uv[1] for i in poly.loop_indices]
    u, v = sum(us) / len(us), sum(vs) / len(vs)
    return min(7, int(u * 8)), min(3, int((1 - v) * 4))


def delete_faces(obj, indices):
    doomed = set(indices)
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.faces.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.faces[i] for i in doomed], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()
    return len(doomed)


def paint(obj, cell, low=None, high=None, u_in=0.34, shade=(0.1, 0.9)):
    """Gives a new part the look of the pack: one swatch, lighter at the top and darker at the bottom.

    `shade` is how much of the swatch the part runs through, from its bottom to its top."""
    mesh = obj.data
    layer = mesh.uv_layers.get("UVMap") or mesh.uv_layers.new(name="UVMap")
    zs = [v.co.z for v in mesh.vertices]
    low = min(zs) if low is None else low
    high = max(zs) if high is None else high
    u0 = cell[0] / 8.0 + u_in / 8.0
    v_top = 1 - cell[1] / 4.0
    v_bottom = 1 - (cell[1] + 1) / 4.0
    for poly in mesh.polygons:
        for loop in poly.loop_indices:
            z = mesh.vertices[mesh.loops[loop].vertex_index].co.z
            t = 0.0 if high == low else min(1.0, max(0.0, (z - low) / (high - low)))
            layer.data[loop].uv = (u0, v_bottom + (v_top - v_bottom) * (shade[0] + (shade[1] - shade[0]) * t))


# ---- new parts ------------------------------------------------------------------------------------------------------
def new_object(name, bm, home=None):
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    (home or bpy.context.scene.collection).objects.link(obj)
    return obj


def facet(obj, degrees=38.0):
    """Smooth where the surface turns little, a hard edge where it turns more than `degrees`: the facets of the pack."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    limit = math.radians(degrees)
    for face in bm.faces:
        face.smooth = True
    for edge in bm.edges:
        edge.smooth = not (len(edge.link_faces) == 2 and edge.calc_face_angle(0.0) > limit)
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()


def skin_rigid(obj, rig, bone="head"):
    """The whole part follows one bone."""
    obj.vertex_groups.clear()
    group = obj.vertex_groups.new(name=bone)
    group.add(list(range(len(obj.data.vertices))), 1.0, "REPLACE")
    for modifier in list(obj.modifiers):
        if modifier.type == "ARMATURE":
            obj.modifiers.remove(modifier)
    modifier = obj.modifiers.new("Armature", "ARMATURE")
    modifier.object = rig
    obj.parent = rig
    obj.matrix_parent_inverse = Matrix.Identity(4)


def use_material(obj, material):
    obj.data.materials.clear()
    obj.data.materials.append(material)


# ---- pictures -------------------------------------------------------------------------------------------------------
def bounds(objects):
    """The box of the meshes as they stand now, posed."""
    graph = bpy.context.evaluated_depsgraph_get()
    low, high = Vector((1e9,) * 3), Vector((-1e9,) * 3)
    for obj in objects:
        if obj.type != "MESH":
            continue
        shown = obj.evaluated_get(graph)
        mesh = shown.to_mesh()
        for vertex in mesh.vertices:
            point = shown.matrix_world @ vertex.co
            low = Vector(map(min, low, point))
            high = Vector(map(max, high, point))
        shown.to_mesh_clear()
    return low, high


def aim(target, direction, scale, distance=30.0):
    camera = bpy.data.objects["Preview Camera"]
    camera.data.ortho_scale = scale
    camera.location = Vector(target) + Vector(direction).normalized() * distance
    camera.rotation_euler = (Vector(target) - camera.location).to_track_quat("-Z", "Y").to_euler()
    return camera


def shoot(path, size, samples=None):
    scene = bpy.context.scene
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.resolution_percentage = 100
    if samples:
        scene.eevee.taa_render_samples = samples
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    return Path(path)


VIEWS = {
    "frente": (0.0, -1.0, 0.06),
    "tres-quartos": (0.55, -0.83, 0.10),
    "lado": (1.0, 0.0, 0.04),
    "costas": (0.0, 1.0, 0.06),
    "tres-quartos-costas": (-0.62, 0.78, 0.12),
    "cima": (0.0, -0.45, 0.9),
}


def only(characters, shown):
    """Only these characters are drawn; gives back how it was, for `restore`."""
    was = {character.name: character.home.hide_render for character in characters}
    for character in characters:
        character.home.hide_render = character not in shown
    return was


def restore(characters, was):
    for character in characters:
        character.home.hide_render = was.get(character.name, False)


def sheet(paths, out_path, columns, background=(0.90, 0.93, 0.92)):
    """Pictures of the same size side by side, over a flat colour."""
    images = [bpy.data.images.load(str(p), check_existing=False) for p in paths]
    width, height = images[0].size
    rows = math.ceil(len(images) / columns)
    canvas = np.ones((rows * height, columns * width, 4), dtype=np.float32)
    canvas[..., :3] = background
    for index, image in enumerate(images):
        buffer = np.empty(width * height * 4, dtype=np.float32)
        image.pixels.foreach_get(buffer)
        tile = buffer.reshape(height, width, 4)
        row, column = divmod(index, columns)
        y0 = (rows - 1 - row) * height
        area = canvas[y0:y0 + height, column * width:(column + 1) * width]
        alpha = tile[..., 3:4]
        area[..., :3] = tile[..., :3] * alpha + area[..., :3] * (1 - alpha)
    result = bpy.data.images.new("sheet", columns * width, rows * height, alpha=False)
    result.pixels.foreach_set(canvas.ravel())
    result.filepath_raw = str(out_path)
    result.file_format = "PNG"
    result.save()
    for image in images:
        bpy.data.images.remove(image)
    bpy.data.images.remove(result)
    return Path(out_path)


# ---- the window -----------------------------------------------------------------------------------------------------
def show(location=(0.0, 0.0, 1.1), distance=9.0, pitch=78.0, yaw=0.0, shading="MATERIAL"):
    """Turns the 3D view of the window to what is being made."""
    from mathutils import Euler
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type != "VIEW_3D":
                continue
            space = area.spaces.active
            space.shading.type = shading
            if shading == "SOLID":
                space.shading.color_type = "TEXTURE"
                space.shading.light = "STUDIO"
            space.clip_end = 500.0
            space.overlay.show_floor = False
            space.overlay.show_axis_x = False
            space.overlay.show_axis_y = False
            space.overlay.show_bones = False
            space.overlay.show_extras = False
            space.overlay.show_relationship_lines = False
            region = space.region_3d
            region.view_perspective = "PERSP"
            region.view_location = Vector(location)
            region.view_distance = distance
            region.view_rotation = Euler((math.radians(pitch), 0.0, math.radians(yaw))).to_quaternion()


# ---- out of Blender -------------------------------------------------------------------------------------------------
def export_head(character, path, rig_name="SIPAT Buddy"):
    """A head as the library takes new ones: the skeleton, the head in one mesh and the hard hat made for it, under
    the plain names the build looks for. No body and no animations: the library has those already, and puts a
    character together out of parts."""
    wanted = {character.rig: rig_name}
    for key, obj in character.meshes.items():
        if key.endswith("_Head") or key.startswith("Hard Hat"):
            wanted[obj] = key
    renamed = []

    def rename(block, name, pool):
        # Blender numbers a name it already has: whoever holds the plain one lends it while the file is written
        if block.name == name:
            return
        holder = pool.get(name)
        if holder is not None:
            renamed.append((holder, holder.name))
            holder.name = name + ".held"
        renamed.append((block, block.name))
        block.name = name

    # wherever the character stands in the scene, the file has it at the origin: the skeleton is written where it is
    stands = character.rig.location.copy()
    character.rig.location = (0.0, 0.0, 0.0)
    bpy.context.view_layer.update()
    try:
        for obj, name in wanted.items():
            rename(obj, name, bpy.data.objects)
            if obj.type == "MESH":
                rename(obj.data, name, bpy.data.meshes)
                material = obj.data.materials[0]
                rename(material, base_name(material.name), bpy.data.materials)
        bpy.ops.object.select_all(action="DESELECT")
        for obj in wanted:
            obj.hide_set(False)
            obj.select_set(True)
        bpy.context.view_layer.objects.active = character.rig
        Path(path).parent.mkdir(parents=True, exist_ok=True)
        bpy.ops.export_scene.gltf(
            filepath=str(path),
            export_format="GLB",
            use_selection=True,
            export_animations=False,
            export_skins=True,
            export_cameras=False,
            export_lights=False,
            export_yup=True,
            export_apply=False,
        )
    finally:
        for block, name in reversed(renamed):
            block.name = name
        character.rig.location = stands
        bpy.context.view_layer.update()
        bpy.ops.object.select_all(action="DESELECT")
    return Path(path)
