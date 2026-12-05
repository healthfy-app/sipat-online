"""What a new head of the library is made of, on the heads the library already has.

The three heads of the pack only ever changed their skin: the hair stayed straight. Here a head is taken apart (its
skin, eyes and brows stay), the head under its hair is measured (`Bald`), and hair is built over it: a scalp of skin a
hair's breadth inside the head (`liner`), a cap of coily hair whose every other place stands out (`lattice`), a ball
of it (`ball`) held by a band (`tie`). The hairline is drawn by height around the head (`hairline`). A head that
changed has its hard hat made again around it (`refit_hat`).

Everything is measured on the head at rest, where it faces -Y and its middle is `CENTRE`.
"""
import math
import random

import bmesh
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

import toolkit as kit

CENTRE = Vector((0.0, 0.0, 1.70))


# ---- a head of the pack, taken apart --------------------------------------------------------------------------------
def islands(mesh):
    """The faces of a mesh, grouped by what is joined together."""
    parent = list(range(len(mesh.vertices)))

    def find(a):
        while parent[a] != a:
            parent[a] = parent[parent[a]]
            a = parent[a]
        return a

    for poly in mesh.polygons:
        first = find(poly.vertices[0])
        for vertex in poly.vertices[1:]:
            other = find(vertex)
            if other != first:
                parent[other] = first
    groups = {}
    for poly in mesh.polygons:
        groups.setdefault(find(poly.vertices[0]), []).append(poly.index)
    return list(groups.values())


def box(mesh, faces):
    points = [mesh.vertices[i].co for f in faces for i in mesh.polygons[f].vertices]
    return (Vector((min(p.x for p in points), min(p.y for p in points), min(p.z for p in points))),
            Vector((max(p.x for p in points), max(p.y for p in points), max(p.z for p in points))))


def sort_head(head):
    """What each face of a head of the pack is: skin, eyes, brows (they take the colour of the hair), the hair on the
    skull, a ponytail, and what else hangs on it (the tie of a ponytail)."""
    mesh = head.data
    uv = mesh.uv_layers.active.data
    kinds = {"skin": [], "eyes": [], "brows": [], "hair": [], "tail": [], "extra": []}
    for faces in islands(mesh):
        cell = kit.poly_cell(mesh, uv, mesh.polygons[faces[0]])
        low, high = box(mesh, faces)
        if cell == kit.SKIN:
            kind = "skin"
        elif cell == kit.EYES:
            kind = "eyes"
        elif cell == kit.HAIR:
            if 1.64 < low.z and high.z < 1.82 and high.y < -0.2 and max(abs(low.x), abs(high.x)) < 0.37:
                kind = "brows"
            elif low.y > 0.38:
                kind = "tail"
            else:
                kind = "hair"
        else:
            kind = "extra"
        kinds[kind].extend(faces)
    return kinds


# ---- the skull ------------------------------------------------------------------------------------------------------
def direction(az, el):
    """A way out of the middle of the head: `az` degrees around it from the front (to the character's left), `el`
    degrees up."""
    a, e = math.radians(az), math.radians(el)
    return Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))


class Skull:
    """A head with no hair, asked how far from its middle its surface is in any direction: `radius(az, el)`, which
    each kind of head answers in its own way."""

    def point(self, az, el, offset=0.0):
        return CENTRE + direction(az, el) * (self.radius(az, el) + offset)

    def el_at(self, az, z, step=2.5, lowest=-70.0):
        """The elevation at which, going down the head at one azimuth, the skull is at the height z."""
        above = 90.0
        if self.point(az, above).z <= z:
            return above
        el = above
        while el > lowest:
            el -= step
            if self.point(az, el).z <= z:
                below = el
                for _ in range(16):
                    middle = (above + below) / 2.0
                    if self.point(az, middle).z > z:
                        above = middle
                    else:
                        below = middle
                return (above + below) / 2.0
            above = el
        return lowest


# What the three heads of the pack measure (see the measuring done on them: the skin of each face, and the hair of
# each head, in every direction from the middle). The face is as wide as a cylinder of 0.45 (0.44 on the second face);
# the hair of the pack stands 0.03 to 0.15 from that; under it there is no skin at all. `sides` is how far from the
# axis the head is at each height, `dome` how the top closes above the last of them: (how high, how square).
PROFILES = {
    "A": dict(sides=[(1.25, 0.30), (1.303, 0.333), (1.375, 0.387), (1.455, 0.4235), (1.534, 0.432), (1.616, 0.450),
                     (1.70, 0.455), (1.80, 0.453), (1.90, 0.450)], dome=(0.28, 2.5)),
    "B": dict(sides=[(1.25, 0.30), (1.303, 0.333), (1.375, 0.385), (1.455, 0.418), (1.534, 0.434), (1.616, 0.445),
                     (1.70, 0.438), (1.80, 0.436)], dome=(0.35, 2.6)),
}


class Bald(Skull):
    """The head under any hair: the skin where the pack has skin and, where it has none, a round skull of the size
    the three heads have under their hair."""

    def __init__(self, head, skin, face):
        """`head` is a head of the pack that nothing was done to, `skin` the faces of it that are skin."""
        mesh = head.data
        self.tree = BVHTree.FromPolygons([vertex.co.copy() for vertex in mesh.vertices],
                                         [tuple(mesh.polygons[index].vertices) for index in skin])
        self.cache = {}
        self.sides = PROFILES[face]["sides"]
        self.dome = PROFILES[face]["dome"]

    def wide(self, z):
        sides = self.sides
        if z >= sides[-1][0]:
            high, square = self.dome
            share = min(1.0, (z - sides[-1][0]) / high)
            return sides[-1][1] * math.sqrt(max(0.0, 1.0 - share ** square))
        if z <= sides[0][0]:
            return sides[0][1]
        for (z0, r0), (z1, r1) in zip(sides, sides[1:]):
            if z0 <= z <= z1:
                return r0 + (r1 - r0) * (z - z0) / (z1 - z0)

    def model(self, az, el):
        way = direction(az, el)
        flat = math.hypot(way.x, way.y)
        low, high = 0.05, 0.95
        for _ in range(26):
            middle = (low + high) / 2.0
            if flat * middle < self.wide(CENTRE.z + way.z * middle):
                low = middle
            else:
                high = middle
        return (low + high) / 2.0

    def skin(self, az, el):
        way = direction(az, el)
        hit = self.tree.ray_cast(CENTRE + way * 3.0, -way, 3.0)
        return (hit[0] - CENTRE).length if hit[0] is not None else None

    def radius(self, az, el):
        key = (round(az, 3), round(el, 3))
        if key not in self.cache:
            self.cache[key] = max(self.skin(az, el) or 0.0, self.model(az, el))
        return self.cache[key]

    def inner(self, az, el):
        """Inside everything: under the skin where there is skin, and through the foot of an ear, not around it."""
        model, skin = self.model(az, el), self.skin(az, el)
        return min(skin, model) if skin is not None and skin < model + 0.03 else model


class Under(Skull):
    """The same head a hair's breadth inside, where the scalp is drawn."""

    def __init__(self, skull, depth=0.003):
        self.skull, self.depth, self.cache = skull, depth, {}

    def radius(self, az, el):
        key = (round(az, 3), round(el, 3))
        if key not in self.cache:
            self.cache[key] = self.skull.inner(az, el) - self.depth
        return self.cache[key]


def hairline(points):
    """The height the hair comes down to, around the head: `points` are (degrees from the front, height), the same on
    both sides. Two points at the same angle make a step: the corner of a line-up."""
    def height(az):
        az = abs((az + 180.0) % 360.0 - 180.0)
        for (a0, z0), (a1, z1) in zip(points, points[1:]):
            if a0 <= az <= a1:
                return z0 if a1 == a0 else z0 + (z1 - z0) * (az - a0) / (a1 - a0)
        return points[-1][1]
    return height


def smooth(x):
    x = min(1.0, max(0.0, x))
    return x * x * (3.0 - 2.0 * x)


def finish(bm, name, home=None, weld=1e-5):
    """A mesh out of what was built: welded, and facing out of the head."""
    if weld:
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=weld)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return kit.new_object(name, bm, home)


# ---- the scalp ------------------------------------------------------------------------------------------------------
# how far down the scalp goes, around the head (0 is the middle of the forehead, the ear sits between 84 and 99, 180 is
# the nape): lower than any hair, and it stays under the skin wherever there is skin
BARE = hairline([(0, 1.80), (40, 1.74), (60, 1.62), (75, 1.50), (95, 1.30), (180, 1.27)])
# and where it begins: just under the top of the forehead, above which no hairline goes
SCALP_TOP = 1.86


def liner(skull, home=None, columns=24, rows=3):
    """The scalp: skin under the hair, a hair's breadth inside the head, so that it never shows through the face. Only
    where it can be seen: a strip all the way around the head, from `SCALP_TOP` down to `BARE`."""
    inside = Under(skull)
    bm = bmesh.new()
    strip = []
    for column in range(columns + 1):
        az = -180.0 + 360.0 * column / columns
        el_high, el_low = inside.el_at(az, SCALP_TOP), inside.el_at(az, BARE(az))
        strip.append([bm.verts.new(inside.point(az, el_high + (el_low - el_high) * row / rows)) for row in range(rows + 1)])
    for a, b in zip(strip, strip[1:]):
        for row in range(rows):
            bm.faces.new((a[row], b[row], b[row + 1], a[row + 1]))
    obj = finish(bm, "Scalp", home)
    kit.facet(obj, 50)
    paint_skin(obj)
    return obj


def paint_skin(obj):
    """Skin on a new part, in the shades the face has at each height."""
    mesh = obj.data
    layer = mesh.uv_layers.get("UVMap") or mesh.uv_layers.new(name="UVMap")
    for poly in mesh.polygons:
        for loop in poly.loop_indices:
            z = mesh.vertices[mesh.loops[loop].vertex_index].co.z
            v = min(0.76, max(0.24, 0.50 + (z - 1.50) * 0.57))
            layer.data[loop].uv = (0.40 / 8.0, 0.75 + v * 0.25)


def paint_hair(obj, low=None, high=None, shade=(0.36, 0.92)):
    kit.paint(obj, kit.HAIR, low, high, u_in=0.40, shade=shade)


# ---- coily hair -----------------------------------------------------------------------------------------------------
def stitch(bm, upper, lower):
    """Faces between two rings of places that go around the head, each in order of its angle and starting at 0."""
    a = upper + [(upper[0][0] + 360.0, upper[0][1])]
    b = lower + [(lower[0][0] + 360.0, lower[0][1])]
    i = k = 0
    while i < len(upper) or k < len(lower):
        if k == len(lower) or (i < len(upper) and a[i + 1][0] <= b[k + 1][0]):
            corners = (a[i][1], b[k][1], a[i + 1][1])
            i += 1
        else:
            corners = (a[i][1], b[k][1], b[k + 1][1])
            k += 1
        if len(set(corners)) == 3:
            try:
                bm.faces.new(corners)
            except ValueError:
                pass


def lattice(skull, name, line, thick, rings=11, cell=0.072, pole=(180.0, 58.0), rim=-0.004, edge=0.010, home=None):
    """A cap of hair made of places evenly apart all over it, so that every other one can stand out: the lumps of
    coily hair. It spreads from `pole`, a place at the back of the top of the head that is as far from the forehead as
    from the nape, down to the hairline. `thick(az, t, z, el, out)` is how far from the skull each place is; `out` is
    True for the ones that stand out."""
    p = direction(*pole)
    front = Vector((0.0, -1.0, 0.0))
    e1 = (front - p * front.dot(p)).normalized()
    e2 = p.cross(e1)

    def way(phi, theta):
        a, b = math.radians(phi), math.radians(theta)
        d = p * math.cos(b) + (e1 * math.cos(a) + e2 * math.sin(a)) * math.sin(b)
        return math.degrees(math.atan2(d.x, -d.y)), math.degrees(math.asin(max(-1.0, min(1.0, d.z))))

    def inside(phi, theta):
        az, el = way(phi, theta)
        return skull.point(az, el).z >= line(az)

    rays = {}

    def ray(phi):
        """How far from the pole each ring is, going out at one angle, the last of them on the hairline."""
        key = round(phi % 360.0, 3)
        if key not in rays:
            step, theta = 2.5, 0.0
            path = [(0.0, skull.point(*way(key, 0.0)))]
            while theta < 150.0:
                theta += step
                if not inside(key, theta):
                    low, high = theta - step, theta
                    for _ in range(14):
                        middle = (low + high) / 2.0
                        if inside(key, middle):
                            low = middle
                        else:
                            high = middle
                    path.append((low, skull.point(*way(key, low))))
                    break
                path.append((theta, skull.point(*way(key, theta))))
            lengths = [0.0]
            for (_, a), (_, b) in zip(path, path[1:]):
                lengths.append(lengths[-1] + (b - a).length)
            places = []
            for ring in range(1, rings + 1):
                want = lengths[-1] * ring / rings
                at = next((k for k in range(1, len(lengths)) if lengths[k] >= want - 1e-9), len(lengths) - 1)
                span = lengths[at] - lengths[at - 1]
                share = 0.0 if span < 1e-9 else (want - lengths[at - 1]) / span
                places.append(path[at - 1][0] + (path[at][0] - path[at - 1][0]) * share)
            rays[key] = places
        return rays[key]

    bm = bmesh.new()
    az, el = way(0.0, 0.0)
    crown = bm.verts.new(skull.point(az, el, thick(az, 0.0, skull.point(az, el).z, el, True)))
    loops, under = [], []
    for ring in range(1, rings + 1):
        last = ring == rings
        probe = [skull.point(*way(phi, ray(phi)[ring - 1])) for phi in range(0, 360, 15)]
        length = sum((probe[i] - probe[i - 1]).length for i in range(len(probe)))
        count = max(16, round(length / (cell * 0.6))) if last else max(6, 2 * round(length / cell / 2.0))
        loop = []
        for i in range(count):
            phi = 360.0 * i / count
            az, el = way(phi, ray(phi)[ring - 1])
            base = skull.point(az, el)
            offset = edge if last else thick(az, ring / rings, base.z, el, (i + ring) % 2 == 0)
            loop.append((phi, bm.verts.new(skull.point(az, el, offset))))
            if last and rim is not None:
                under.append((phi, bm.verts.new(skull.point(az, el, rim))))
        loops.append(loop)
    first = loops[0]
    for i in range(len(first)):
        bm.faces.new((crown, first[(i + 1) % len(first)][1], first[i][1]))
    for upper, lower in zip(loops, loops[1:]):
        stitch(bm, upper, lower)
    if under:
        stitch(bm, loops[-1], under)
    return finish(bm, name, home)


def coily(base=0.012, lump=0.022, seed=3, calm=0.25):
    """Short coily hair: lumps all over, lower towards the hairline, which stays neat."""
    rng = random.Random(seed)

    def thick(az, t, z, el, out):
        # calm at the hairline, and where the cap begins: few places meet there, and lumps would draw a star
        soften = smooth((1.0 - t) / calm) * smooth(t / 0.22)
        if out:
            return base + lump * soften * rng.uniform(0.75, 1.15)
        return base - lump * 0.12 * soften
    return thick


def ball(bm, centre, radius, rng, lump=0.055):
    """A ball of coily hair: a sphere whose every other corner stands out a little."""
    seeds = bmesh.new()
    bmesh.ops.create_icosphere(seeds, subdivisions=2, radius=1.0)
    out = {tuple(round(c, 3) for c in vert.co) for vert in seeds.verts}
    seeds.free()
    made = bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1.0)
    for vert in made["verts"]:
        peak = tuple(round(c, 3) for c in vert.co) in out
        grow = 1.0 + (lump * rng.uniform(0.7, 1.2) if peak else -lump * 0.25)
        vert.co = Vector(centre) + vert.co * (radius * grow)
    return made["verts"]


# ---- the hard hat, fitted to the new head ---------------------------------------------------------------------------
def refit_hat(character):
    """The hard hat of the library was made for the hair the head had: it is made again around what it has now."""
    materials = {}
    for key in ("Hard Hat", "Hard Hat Ridge"):
        old = character.meshes.pop(key, None)
        if old is not None:
            materials[key] = old.data.materials[0] if old.data.materials else None
            bpy.data.objects.remove(old, do_unlink=True)
    points = [vertex.co for vertex in character.head.data.vertices]
    z0 = kit.HAT_BRIM_Z
    worn = [p for p in points if p.z > z0 - 0.1 and p.y < 0.62]
    x_low, x_high = min(p.x for p in worn), max(p.x for p in worn)
    y_low, y_high = min(p.y for p in worn), max(p.y for p in worn)
    top = max(p.z for p in worn)
    a = (x_high - x_low) / 2 + 0.07
    b = (y_high - y_low) / 2 + 0.07
    cx, cy = (x_high + x_low) / 2, (y_high + y_low) / 2
    height = top + 0.08 - z0
    segments, steps, n = 40, 9, 2.7
    profile = []
    for k in range(steps + 1):
        phi = (math.pi / 2) * (1 - k / steps)
        profile.append((max(0.0, math.cos(phi)) ** (2 / n), height * math.sin(phi) ** (2 / n), False))
    brim = 0.055
    profile += [(1.0 + brim / a, -0.004, True), (1.0 + brim / a, -0.034, True), (0.9, -0.034, True)]

    def peak(theta):
        return 0.24 * max(0.0, -math.sin(theta)) ** 1.25

    bm = bmesh.new()
    rings = []
    for index, (radius, z, is_rim) in enumerate(profile):
        if index == 0:
            rings.append([bm.verts.new((cx, cy, z0 + z))])
            continue
        ring = []
        for i in range(segments):
            theta = math.tau * i / segments
            push = (1 + peak(theta)) if is_rim and radius > 0.95 else 1.0
            drop = -0.035 * peak(theta) / 0.24 if is_rim and radius > 0.95 else 0.0
            ring.append(bm.verts.new((cx + a * radius * math.cos(theta), cy + b * radius * math.sin(theta) * push, z0 + z + drop)))
        rings.append(ring)
    floor = bm.verts.new((cx, cy, z0 - 0.034))
    for index in range(len(rings) - 1):
        upper, lower = rings[index], rings[index + 1]
        for i in range(segments):
            j = (i + 1) % segments
            if index == 0:
                bm.faces.new((upper[0], lower[i], lower[j]))
            else:
                bm.faces.new((upper[i], upper[j], lower[j], lower[i]))
    last = rings[-1]
    for i in range(segments):
        bm.faces.new((last[(i + 1) % segments], last[i], floor))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    dome = kit.new_object("Hard Hat", bm, character.home)

    bm = bmesh.new()
    sections = []
    half_width, rise, samples = 0.07, 0.03, 22
    for k in range(samples + 1):
        s = -1 + 2 * k / samples
        phi = (math.pi / 2) - abs(s) * 1.18
        r = max(0.0, math.cos(phi)) ** (2 / n)
        z = height * math.sin(phi) ** (2 / n)
        y = cy + math.copysign(b * r, s if s != 0 else 1)
        point = Vector((cx, y, z0 + z))
        phi2 = phi + 1e-3
        r2 = max(0.0, math.cos(phi2)) ** (2 / n)
        z2 = height * math.sin(phi2) ** (2 / n)
        tangent = Vector((0, math.copysign(b * (r2 - r), s if s != 0 else 1), z2 - z)).normalized()
        normal = Vector((0, -tangent.z, tangent.y))
        if normal.dot(Vector((0, y - cy, z - height * 0.3))) < 0:
            normal = -normal
        sections.append([point + Vector((-half_width, 0, 0)) - normal * 0.01,
                         point + normal * rise + Vector((-half_width * 0.62, 0, 0)),
                         point + normal * rise + Vector((half_width * 0.62, 0, 0)),
                         point + Vector((half_width, 0, 0)) - normal * 0.01])
    grid = [[bm.verts.new(p) for p in section] for section in sections]
    for k in range(len(grid) - 1):
        for c in range(3):
            bm.faces.new((grid[k][c], grid[k][c + 1], grid[k + 1][c + 1], grid[k + 1][c]))
    bm.faces.new(grid[0])
    bm.faces.new(list(reversed(grid[-1])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ridge = kit.new_object("Hard Hat Ridge", bm, character.home)

    for obj, cell, key, colour, rough in ((dome, kit.HAT, "Hard Hat", "#FFC62B", 0.56), (ridge, kit.HAT_TRIM, "Hard Hat Ridge", "#F7FAF8", 0.5)):
        kit.facet(obj, 38)
        kit.paint(obj, cell, z0 - 0.04, z0 + height)
        kit.skin_rigid(obj, character.rig)
        kit.use_material(obj, materials.get(key) or kit.solid("Hard Hat Yellow" if key == "Hard Hat" else "Hard Hat Ridge", colour, rough))
        character.meshes[key] = obj
    return dome, ridge
