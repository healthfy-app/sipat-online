"""New heads for the library: the same doll, with the hair of more of the people who work in Brazil.

The library puts a character together out of parts: one body for each uniform, a head, a hard hat, and a palette that
paints them. So a new person is never a new model: it is a head (one of the two faces of the pack, A or B, with other
hair) that goes on the same body, and colours. The hair is thought out for the hard hat first: a hard hat covers the
whole top of the head, so what shows under it is the hair at the temples, over the ears and at the nape. Nothing
stands above the brim that the hat of the library would not cover, and so the head is the same with and without it.
"""
import random

import bmesh
import bpy
import numpy as np

import heads
import toolkit as kit
from heads import hairline

PEOPLE = {}


def person(name, **spec):
    PEOPLE[name] = spec


# ---- hairlines ------------------------------------------------------------------------------------------------------
# around the head: 0 is the middle of the forehead, the ear sits between 84 and 99, 180 is the nape
# the first face has skin up to 1.93 and more across the whole forehead: a squared line with its corner at the temple
# (at the nape both stop where the hair of the pack stopped, 1.50 and 1.33: the skin of the neck begins right there)
CRISP = hairline([(0, 1.93), (44, 1.93), (44, 1.775), (60, 1.70), (72, 1.63), (79, 1.61), (83, 1.69), (88, 1.715), (99, 1.715),
                  (106, 1.61), (118, 1.53), (132, 1.50), (180, 1.50)])
# the second face only has skin where its hair of the pack left it bare: the line follows that edge, a round frame
FRAME = hairline([(0, 1.875), (18, 1.835), (38, 1.745), (55, 1.655), (68, 1.585), (78, 1.56), (83, 1.69), (88, 1.715),
                  (99, 1.715), (106, 1.60), (120, 1.46), (136, 1.36), (180, 1.33)])


# ---- hair -----------------------------------------------------------------------------------------------------------
def crespo(skull, home, line, seed, base=0.012, lump=0.022):
    cap = heads.lattice(skull, "Hair", line, heads.coily(base, lump, seed), cell=0.082, home=home)
    kit.facet(cap, 55)
    heads.paint_hair(cap, shade=(0.30, 0.92))
    return cap


def crespo_curto(skull, home):
    """Short coily hair, the line squared at the forehead and the temples."""
    return [crespo(skull, home, CRISP, 3)]


def crespo_puff(skull, home):
    """Short coily hair framing the face, the rest gathered in a ball at the nape, where the hard hat leaves room."""
    cap = crespo(skull, home, FRAME, 5)
    axis = heads.direction(180.0, -10.0)
    hair = bmesh.new()
    heads.ball(hair, skull.point(180.0, -10.0) + axis * 0.17, 0.215, random.Random(11))
    puff = heads.finish(hair, "Hair Puff", home, weld=0)
    kit.facet(puff, 55)
    heads.paint_hair(puff, shade=(0.30, 0.92))
    return [cap, puff]


# ---- the people -----------------------------------------------------------------------------------------------------
# The face is always the one of the pack, untouched: in a doll this simple a face is five marks, and changing the nose,
# the lips or the eyes to say where somebody comes from turns it into a caricature (it was tried, and it did). What
# says who the person is: the head they wear (the shape of the hair), the tone of the skin and the colour of the hair.
#
# The first two are new heads. The other two are heads the library already has, shown with the hair of another tone:
# no new mesh, only a colour the library does not let be chosen yet.
person("homem-crespo", base="homem", face="A", tone="05-retinto", hair=crespo_curto, label="Crespo curto")
person("mulher-crespo-puff", base="sem-genero", face="B", tone="04-escuro", hair=crespo_puff, label="Crespo com puff")
person("homem-cabelo-preto", base="homem", face="A", tone="01-claro", hair_of="05-retinto", label="Homem de hoje, cabelo preto")
person("mulher-cabelo-preto", base="mulher", face="B", tone="01-claro", hair_of="05-retinto", label="Mulher de hoje, cabelo preto")


def skulls(first_head, second_head):
    """The head under the hair of each face, measured on heads of the library that nothing was done to: the one of
    `homem` has the first face, the one of `sem-genero` the second (`mulher` has that face too)."""
    return {"A": heads.Bald(first_head, heads.sort_head(first_head)["skin"], "A"),
            "B": heads.Bald(second_head, heads.sort_head(second_head)["skin"], "B")}


def absorb(head, parts, rig):
    """The new parts become part of the head: the library wants a head in one mesh."""
    bm = bmesh.new()
    bm.from_mesh(head.data)
    for part in parts:
        bm.from_mesh(part.data)
    bm.to_mesh(head.data)
    bm.free()
    head.data.update()
    for part in parts:
        old = part.data
        bpy.data.objects.remove(part, do_unlink=True)
        bpy.data.meshes.remove(old)
    kit.skin_rigid(head, rig)


def palette(character):
    material = character.head.data.materials[0]
    return next(node for node in material.node_tree.nodes if node.type == "TEX_IMAGE")


def borrow(character, donor, cells=(kit.HAIR,)):
    """Swatches of another character's palette on this one: the hair of one tone with the skin of another."""
    node, other = palette(character), palette(donor).image
    image = node.image.copy()
    width, height = image.size
    mine = np.empty(width * height * 4, dtype=np.float32)
    theirs = np.empty(width * height * 4, dtype=np.float32)
    image.pixels.foreach_get(mine)
    other.pixels.foreach_get(theirs)
    mine, theirs = mine.reshape(height, width, 4), theirs.reshape(height, width, 4)
    for column, row in cells:
        x0, x1 = column * width // 8, (column + 1) * width // 8
        y0, y1 = height - (row + 1) * height // 4, height - row * height // 4
        mine[y0:y1, x0:x1] = theirs[y0:y1, x0:x1]
    image.pixels.foreach_set(mine.ravel())
    image.update()
    image.pack()
    node.image = image


def make(name, who, outfit, skulls, donors=None, parent=None):
    """A character of the library as one of these people, in a uniform. `donors` are characters of the library by
    tone, for the people whose hair is not the one their tone of skin has in the library."""
    spec = PEOPLE[who]
    character = kit.bring(f"{spec['base']}-{outfit}-{spec['tone']}", name=name, parent=parent)
    head = character.head
    if spec.get("hair"):
        kinds = heads.sort_head(head)
        kit.delete_faces(head, kinds["hair"] + kinds["tail"] + kinds["extra"])
        skull = skulls[spec["face"]]
        parts = [heads.liner(skull, character.home), *spec["hair"](skull, character.home)]
        for part in parts:
            kit.use_material(part, head.data.materials[0])
        absorb(head, parts, character.rig)
        if "Hard Hat" in character.meshes:
            heads.refit_hat(character)
    if spec.get("hair_of") and donors:
        borrow(character, donors[spec["hair_of"]])
    character.rig["sipat_person"] = who
    return character
