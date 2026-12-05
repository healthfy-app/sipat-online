"""Makes the heads of people.py and writes them where the library is built from: scripts/buddy-source/cabecas.

A head is one file, `<id>-capacete.glb`: the skeleton, the head and the hard hat made for it, with no body and no
animations, which the library has already. (The head is the same with and without the hat, so the build takes both
parts from that file.) Every file written is read back and held against a character of the library: the same bones in
the same order and place, the names the build looks for, every face inside one swatch of the palette, and how much
the head weighs. Then `node scripts/build-buddy-library.mjs` turns each file into the parts the app loads.

    blender --background --python make_heads.py

With Blender open, to look at the people or to draw them: `import make_heads`, `shop = make_heads.run()` and
`make_heads.picture(shop, "somewhere/people.png")`. It empties the file that is open first.
"""
import json
import struct
import sys
from pathlib import Path

import bpy
import numpy as np

HERE = Path(__file__).resolve().parent
if str(HERE) not in sys.path:
    sys.path.insert(0, str(HERE))

import people  # noqa: E402
import toolkit as kit  # noqa: E402

OUT = kit.SOURCE / "cabecas"
# the three of the library the new heads are measured on and stand next to; the people whose hair is not the one of
# their tone borrow it from the first
LIBRARY = ("homem", "mulher", "sem-genero")
TONE = "05-retinto"
# every file is held against this one, which has every part a head file can have
REFERENCE = f"homem-fabrica-{TONE}"
OUTFITS = {"escritorio": -3.2, "fabrica": -6.4}
HEAVY = 80.0  # KB of a head; the heaviest of the library has 42
TEXEL = (32.0, 64.0)  # a swatch of the palette the library ships (256 x 256), in texels


class Shop:
    """What stands in the file: the ones of the library by name, and the people by (name, uniform)."""

    def __init__(self, library, made):
        self.library, self.made = library, made

    @property
    def everyone(self):
        return [*self.library.values(), *self.made.values()]


def build():
    """Empties the file and stands in it the three of the library in a row and, in front of them, every person of
    people.py in each uniform."""
    kit.wipe()
    scene = kit.studio()
    shelf = kit.collection("Referencia - os que ja existem")
    library = {}
    for index, kind in enumerate(LIBRARY):
        library[kind] = kit.bring(f"{kind}-escritorio-{TONE}", parent=shelf)
        library[kind].rig.location.x = index * 2.4
    skulls = people.skulls(library["homem"].head, library["sem-genero"].head)
    donors = {TONE: library[LIBRARY[0]]}
    home = kit.collection("Pessoas")
    made = {}
    for outfit, row in OUTFITS.items():
        for slot, name in enumerate(people.PEOPLE):
            character = people.make(f"{name}-{outfit}", name, outfit, skulls, donors=donors, parent=home)
            character.rig.location = (slot * 2.4, row, 0.0)
            made[name, outfit] = character
    scene.frame_set(12)
    if not bpy.app.background:
        kit.show(location=(3.6, -3.2, 1.2), distance=15.0, pitch=78.0)
    return Shop(library, made)


def write(shop, out=OUT):
    """The heads that are new, each under its hard hat. Gives back the files."""
    files = []
    for name, spec in people.PEOPLE.items():
        if not spec.get("hair"):
            continue  # a head the library has, in other colours: there is nothing to write
        files.append(kit.export_head(shop.made[name, "fabrica"], Path(out) / f"{name}-capacete.glb"))
    return files


# ---- a file, read back ----------------------------------------------------------------------------------------------
TYPES = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
WIDTH = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}


def values(doc, blob, index):
    accessor = doc["accessors"][index]
    view = doc["bufferViews"][accessor["bufferView"]]
    kind, width = TYPES[accessor["componentType"]], WIDTH[accessor["type"]]
    start = view.get("byteOffset", 0) + accessor.get("byteOffset", 0)
    stride = view.get("byteStride", 0)
    if stride and stride != np.dtype(kind).itemsize * width:
        return np.array([np.frombuffer(blob, kind, width, start + i * stride) for i in range(accessor["count"])])
    return np.frombuffer(blob, kind, accessor["count"] * width, start).reshape(accessor["count"], width)


def part_of(name):
    """Which part of a character a mesh is, by the name the build knows it by."""
    return "head" if name.endswith("_Head") else name


def read(path):
    """What a GLB holds that the build of the library looks at: the skeleton and, for each part, its swatches."""
    data = Path(path).read_bytes()
    size, = struct.unpack_from("<I", data, 12)
    doc, blob = json.loads(data[20:20 + size]), data[20 + size + 8:]
    skin = doc["skins"][0]
    bones = [doc["nodes"][joint]["name"] for joint in skin["joints"]]
    rigs = [node["name"] for node in doc["nodes"] if "mesh" not in node and node["name"] not in bones and node.get("children")]
    parts = {}
    for node in doc["nodes"]:
        if "mesh" not in node:
            continue
        found = parts.setdefault(part_of(node["name"]), dict(name=node["name"], materials=set(), cells=set(), corners=0, triangles=0,
                                                              weight=0.0, margin=1e9, crossing=0, top=-1e9))
        for primitive in doc["meshes"][node["mesh"]]["primitives"]:
            attributes = primitive["attributes"]
            uv = values(doc, blob, attributes["TEXCOORD_0"])
            corners = values(doc, blob, primitive["indices"]).ravel().reshape(-1, 3)
            # glTF counts v from the top of the picture, so a swatch is (column, row) as the palette is drawn
            cells = np.stack([np.minimum(7, np.floor(uv[:, 0] * 8)), np.minimum(3, np.floor(uv[:, 1] * 4))], axis=1).astype(int)
            inside = np.minimum(np.minimum(uv[:, 0] * 8 - cells[:, 0], cells[:, 0] + 1 - uv[:, 0] * 8) * TEXEL[0],
                                np.minimum(uv[:, 1] * 4 - cells[:, 1], cells[:, 1] + 1 - uv[:, 1] * 4) * TEXEL[1])
            found["materials"].add(doc["materials"][primitive["material"]]["name"])
            found["cells"] |= {(int(column), int(row)) for column, row in cells}
            found["corners"] += len(uv)
            found["triangles"] += len(corners)
            found["weight"] += sum(doc["bufferViews"][doc["accessors"][index]["bufferView"]]["byteLength"]
                                   for index in [*attributes.values(), primitive["indices"]]) / 1024
            found["margin"] = min(found["margin"], float(inside.min()))
            found["crossing"] += int((np.abs(cells[corners] - cells[corners][:, :1]).sum(axis=(1, 2)) > 0).sum())
            found["top"] = max(found["top"], float(values(doc, blob, attributes["POSITION"])[:, 1].max()))
    return dict(size=len(data) / 1024, bones=bones, binds=values(doc, blob, skin["inverseBindMatrices"]), rigs=rigs, parts=parts)


def check(path, library):
    """What is wrong with a head file, held against a character of the library (`read`): nothing, if it is right."""
    mine = read(path)
    wrong = []
    if mine["bones"] != library["bones"]:
        wrong.append("the bones are not the ones of the library, in their order")
    else:
        apart = float(np.abs(mine["binds"] - library["binds"]).max())
        if apart > 1e-4:
            wrong.append(f"the bones stand {apart:.2g} from where the library has them")
    if mine["rigs"] != library["rigs"]:
        wrong.append(f"the skeleton hangs on {mine['rigs']}, the one of the library on {library['rigs']}")
    wanted = {"head", "Hard Hat", "Hard Hat Ridge"}
    if set(mine["parts"]) != wanted:
        wrong.append(f"it holds {sorted(mine['parts'])}, not {sorted(wanted)}")
    print("  %-34s %6.1f KB" % (Path(path).name, mine["size"]))
    for key, part in mine["parts"].items():
        theirs = library["parts"].get(key)
        print("      %-15s %5d corners %5d triangles %5.1f KB  swatches %s  %.1f texels from the edge of one  top %.3f" % (
            part["name"], part["corners"], part["triangles"], part["weight"], sorted(part["cells"]), part["margin"], part["top"]))
        if theirs is None:
            continue
        if part["materials"] != theirs["materials"]:
            wrong.append(f"{part['name']} is painted by {sorted(part['materials'])}, not {sorted(theirs['materials'])}")
        if not part["cells"] <= theirs["cells"]:
            wrong.append(f"{part['name']} takes colour from {sorted(part['cells'] - theirs['cells'])}, which that part of the library never does")
        if part["crossing"]:
            wrong.append(f"{part['name']} has {part['crossing']} faces across two swatches")
        if part["margin"] < 1.0:
            wrong.append(f"{part['name']} comes {part['margin']:.2f} texels from the edge of a swatch: less than one")
        if key == "head" and part["weight"] > HEAVY:
            wrong.append(f"{part['name']} weighs {part['weight']:.0f} KB: more than {HEAVY:.0f}")
    return wrong


def run(out=OUT):
    """Makes everybody, writes the new heads and reads them back. Gives back what stands in the file and what is
    wrong with what was written."""
    shop = build()
    files = write(shop, out)
    library = read(kit.SOURCE / f"{REFERENCE}.glb")
    head = library["parts"]["head"]
    print("a head of the library, for comparison: %d corners, %d triangles, %.1f KB, top %.3f" % (head["corners"], head["triangles"], head["weight"], head["top"]))
    shop.wrong = [f"{path.name}: {problem}" for path in files for problem in check(path, library)]
    for problem in shop.wrong:
        print("WRONG", problem)
    print(f"{len(files)} files in {out}: {len(shop.wrong)} wrong")
    return shop


# ---- a picture of everybody -----------------------------------------------------------------------------------------
def picture(shop, path, size=300, views=("frente", "tres-quartos", "costas")):
    """Everybody in one picture, all at the same size: a row for each person, in the office and under the hard hat."""
    path = Path(path)
    folder = path.parent / path.stem
    folder.mkdir(parents=True, exist_ok=True)
    rows = []
    for name in people.PEOPLE:
        tiles = []
        for outfit in OUTFITS:
            character = shop.made[name, outfit]
            was = kit.only(shop.everyone, [character])
            low, high = kit.bounds([obj for key, obj in character.meshes.items() if key.endswith("_Head") or key.startswith("Hard Hat")])
            low.z = max(low.z, 1.2)
            for view in views:
                kit.aim((low + high) / 2, kit.VIEWS[view], 1.62)
                tiles.append(kit.shoot(folder / f"{name}-{outfit}-{view}.png", (size, size)))
            kit.restore(shop.everyone, was)
        rows.append(kit.sheet(tiles, folder / f"{name}.png", len(tiles)))
    return kit.sheet(rows, path, 1)


if __name__ == "__main__":
    sys.exit(1 if run().wrong else 0)
