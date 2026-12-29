"""Builds every model in the game and exports it as FBX.

    blender --background --factory-startup --python Tools/Blender/build_assets.py -- [--sheet out.png] [name ...]

Give names to rebuild only those models. All models share one palette texture, so a
face's colour is chosen by pointing its UVs at a swatch. Metres, Z up, facing -Y.
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ART = os.path.join(ROOT, "Assets", "_Project", "Art")
MODELS = os.path.join(ART, "Models")

# --- Palette -----------------------------------------------------------------
PALETTE = {
    "skin": "c99872", "skin2": "a9744f", "skin_old": "b98d72", "hair": "2e2119", "hair_grey": "8d877e",
    "hair_fair": "8a6a3c", "black": "1b1917", "charcoal": "34312e", "coat": "4a3f35", "coat2": "5d5140",
    "tan": "9c8259", "canvas": "c4b38d", "white": "ddd5c2", "blue": "46586a", "denim": "3c4c60", "green": "4c5a40",
    "red": "7a332a", "grey": "77736c", "dress": "8c7a86", "dress2": "a58f6a", "leather": "5a3a24", "straw": "bda065",
    "wood": "7d6043", "wood_dark": "4f3a28", "wood_pale": "a58a63", "paint": "cfc6b0", "shingle": "4b443d",
    "iron": "45454a", "rust": "7c4a30", "steel": "8c8e91", "rock": "8b7a63", "rock_dark": "5b5046", "sand": "c2a473",
    "dirt": "80664a", "leaf": "66703e", "leaf_dry": "93894f", "bark": "5d4b38", "glass": "9fb0b0", "lamp": "f3d48a",
    "fire": "f08a2c", "fire2": "f8c74a", "cloth": "8a7f6b", "bed": "b3a78f", "green_dark": "26392f", "bone": "e6dcc4",
    # Glossy: oil everywhere, and everything in the mansion
    "oil": "0b0908", "brass": "a9843f", "lacquer": "3a2116", "lane": "b57a3e", "pin": "f0eadb", "marble": "a9aea6",
}
GLOSSY = {"oil", "brass", "lacquer", "lane", "pin", "marble"}
NAMES = list(PALETTE)
GRID = 8


def swatch_uv(name):
    i = NAMES.index(name)
    return ((i % GRID + 0.5) / GRID, (i // GRID + 0.5) / GRID)


def write_palette():
    size, cell = 64, 64 // GRID
    image = bpy.data.images.new("T_Palette_BC", size, size)
    pixels = [0.0] * (size * size * 4)
    for y in range(size):
        for x in range(size):
            i = (y // cell) * GRID + x // cell
            value = PALETTE[NAMES[i]] if i < len(NAMES) else "ff00ff"
            o = (y * size + x) * 4
            pixels[o:o + 4] = [int(value[k:k + 2], 16) / 255 for k in (0, 2, 4)] + [1.0]
    image.pixels = pixels
    image.filepath_raw = os.path.join(ART, "T_Palette_BC.png")
    image.file_format = "PNG"
    image.save()
    return image


def make_material(name, image, roughness):
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    texture = nodes.new("ShaderNodeTexImage")
    texture.image = image
    shader = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    shader.inputs["Roughness"].default_value = roughness
    material.node_tree.links.new(texture.outputs["Color"], shader.inputs["Base Color"])
    nodes.active = texture
    return material


# --- Mesh building -----------------------------------------------------------
class Shape:
    """Collects simple solids into one flat-shaded mesh."""

    def __init__(self, origin=(0, 0, 0)):
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.origin = Vector(origin)

    def _solid(self, points, faces, colour, matrix):
        verts = [self.bm.verts.new(matrix @ Vector(p) - self.origin) for p in points]
        made = []
        for face in faces:
            f = self.bm.faces.new([verts[i] for i in face])
            f.material_index = 1 if colour in GLOSSY else 0
            for loop in f.loops:
                loop[self.uv].uv = swatch_uv(colour)
            made.append(f)
        bmesh.ops.recalc_face_normals(self.bm, faces=made)
        return self

    @staticmethod
    def _matrix(centre, rot):
        return Matrix.Translation(centre) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4()

    def box(self, centre, size, colour, rot=(0, 0, 0), top=(1, 1)):
        """A box; `top` scales its upper face for tapers and roofs."""
        x, y, z = (s / 2 for s in size)
        tx, ty = x * top[0], y * top[1]
        points = [(-x, -y, -z), (x, -y, -z), (x, y, -z), (-x, y, -z), (-tx, -ty, z), (tx, -ty, z), (tx, ty, z), (-tx, ty, z)]
        faces = [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
        return self._solid(points, faces, colour, self._matrix(centre, rot))

    def cyl(self, centre, r, h, colour, rot=(0, 0, 0), r2=None, n=8):
        r2 = r if r2 is None else r2
        r2 = max(r2, 0.001)
        ring = [(math.cos(2 * math.pi * i / n), math.sin(2 * math.pi * i / n)) for i in range(n)]
        points = [(c * r, s * r, -h / 2) for c, s in ring] + [(c * r2, s * r2, h / 2) for c, s in ring]
        faces = [tuple(range(n)), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
        return self._solid(points, faces, colour, self._matrix(centre, rot))

    def beam(self, a, b, width, colour):
        a, b = Vector(a), Vector(b)
        d = b - a
        matrix = Matrix.Translation((a + b) / 2) @ d.to_track_quat("Z", "Y").to_matrix().to_4x4()
        w, h = width / 2, d.length / 2
        points = [(-w, -w, -h), (w, -w, -h), (w, w, -h), (-w, w, -h), (-w, -w, h), (w, -w, h), (w, w, h), (-w, w, h)]
        return self._solid(points, [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], colour, matrix)

    def blob(self, centre, size, colour, seed=0):
        """A lumpy low-poly rock or bush."""
        made = bmesh.ops.create_icosphere(self.bm, subdivisions=1, radius=0.5)
        for i, v in enumerate(made["verts"]):
            wobble = 0.82 + 0.36 * (math.sin(seed * 12.9 + i * 78.2) * 43758.5 % 1)
            v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2])) * wobble + Vector(centre) - self.origin
        for f in {f for v in made["verts"] for f in v.link_faces}:
            f.material_index = 1 if colour in GLOSSY else 0
            for loop in f.loops:
                loop[self.uv].uv = swatch_uv(colour)
        return self

    def gable(self, centre, size, colour):
        """A roof prism, ridge along Y."""
        x, y, z = size[0] / 2, size[1] / 2, size[2]
        points = [(-x, -y, 0), (x, -y, 0), (0, -y, z), (-x, y, 0), (x, y, 0), (0, y, z)]
        return self._solid(points, [(0, 1, 2), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5)], colour, self._matrix(centre, (0, 0, 0)))

    def build(self, name, parent=None):
        mesh = bpy.data.meshes.new(name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        for material in MATERIALS:
            mesh.materials.append(material)
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        obj.location = self.origin
        if parent:
            obj.parent = parent
            obj.location = self.origin - PIVOTS.get(parent.name, Vector())
        PIVOTS[name] = self.origin.copy()
        return obj


PIVOTS = {}
MATERIALS = []


# --- People ------------------------------------------------------------------
def person(name, coat, trousers, height=1.78, skin="skin", hair="hair", hat=None, hat_colour="charcoal", skirt=False,
           long_coat=False, moustache=False, beard=False, build=1.0, shirt="white", apron=None, child=False, bun=False):
    """Separate limbs pivot at their joints, so Unity can animate them without a rig."""
    s = height / 1.78
    head = 1.22 if child else 1.0
    w = 0.44 * build

    def p(x, y, z):
        return (x * s, y * s, z * s)

    def d(x, y, z):
        return (x * s, y * s, z * s)

    body = Shape()
    body.box(p(0, 0, 1.18), d(w, 0.25, 0.56), coat, top=(1.12, 1.0))
    body.box(p(0, -0.127, 1.3), d(0.13, 0.012, 0.3), shirt)
    body.cyl(p(0, 0, 1.49), 0.065 * s, 0.1 * s, skin, n=6)
    if skirt:
        body.box(p(0, 0, 0.5), d(w * 1.55, 0.52, 0.86), coat, top=(0.62, 0.5))
        if apron:
            body.box(p(0, -0.2, 0.62), d(w * 0.8, 0.03, 0.62), apron, rot=(-12, 0, 0))
    elif long_coat:
        body.box(p(0, 0.02, 0.72), d(w * 1.22, 0.32, 0.44), coat, top=(0.88, 0.85))
    else:
        body.box(p(0, 0, 0.88), d(w * 0.98, 0.24, 0.12), trousers)
    root = body.build("body")

    h = Shape(p(0, 0, 1.52))
    k = head
    h.box(p(0, -0.005, 1.52 + 0.13 * k), d(0.2 * k, 0.22 * k, 0.25 * k), skin, top=(1.05, 1.05))
    h.box(p(0, -0.125 * k, 1.52 + 0.115 * k), d(0.035 * k, 0.04 * k, 0.06 * k), skin)
    for side in (-1, 1):
        h.box(p(side * 0.05 * k, -0.117 * k, 1.52 + 0.155 * k), d(0.028 * k, 0.012, 0.022 * k), "black")
    h.box(p(0, 0.035 * k, 1.52 + 0.235 * k), d(0.225 * k, 0.2 * k, 0.07 * k), hair)
    h.box(p(0, 0.105 * k, 1.52 + 0.15 * k), d(0.215 * k, 0.04 * k, 0.16 * k), hair)
    if moustache:
        h.box(p(0, -0.125 * k, 1.52 + 0.075 * k), d(0.12 * k, 0.035 * k, 0.03 * k), hair)
    if beard:
        h.box(p(0, -0.09 * k, 1.52 + 0.02 * k), d(0.17 * k, 0.09 * k, 0.12 * k), hair, top=(1.1, 1.0))
    if bun:
        h.blob(p(0, 0.12 * k, 1.52 + 0.31 * k), d(0.17, 0.17, 0.17), hair, 3)
    if skirt and hat != "bonnet":
        fall = 0.13 if bun else 0.27
        for side in (-1, 1):
            h.box(p(side * 0.112 * k, 0.01 * k, 1.52 + (0.25 - fall / 2) * k), d(0.04 * k, 0.17 * k, fall * k), hair)
        h.box(p(0, -0.105 * k, 1.52 + 0.235 * k), d(0.2 * k, 0.035 * k, 0.05 * k), hair)
    if hat == "wide":
        h.cyl(p(0, 0, 1.52 + 0.262 * k), 0.235 * s * k, 0.02 * s, hat_colour, n=10)
        h.box(p(0, 0, 1.52 + 0.33 * k), d(0.22 * k, 0.25 * k, 0.13 * k), hat_colour, top=(0.72, 0.85))
    elif hat == "bowler":
        h.cyl(p(0, 0, 1.52 + 0.262 * k), 0.165 * s, 0.02 * s, hat_colour, n=10)
        h.cyl(p(0, 0, 1.52 + 0.325 * k), 0.12 * s, 0.13 * s, hat_colour, r2=0.075 * s, n=8)
    elif hat == "cap":
        h.box(p(0, 0, 1.52 + 0.275 * k), d(0.25 * k, 0.26 * k, 0.06 * k), hat_colour, top=(0.8, 0.8))
        h.box(p(0, -0.15 * k, 1.52 + 0.25 * k), d(0.18 * k, 0.09 * k, 0.02 * k), hat_colour)
    elif hat == "bonnet":
        h.box(p(0, 0.02, 1.52 + 0.19 * k), d(0.27 * k, 0.24 * k, 0.22 * k), hat_colour, top=(0.75, 0.75))
    h.build("head", root)

    for side, tag in ((-1, "l"), (1, "r")):
        x = side * (w * 0.56 + 0.055)
        arm = Shape(p(x, 0, 1.42))
        arm.box(p(x, 0, 1.17), d(0.115 * build, 0.14, 0.52), coat, top=(1.1, 1.1))
        arm.box(p(x, -0.005, 0.87), d(0.075, 0.09, 0.12), skin)
        arm.build("arm_" + tag, root)
        x = side * w * 0.25
        leg = Shape(p(x, 0, 0.86))
        leg.box(p(x, 0, 0.47), d(0.155 * build, 0.18, 0.78), trousers, top=(1.12, 1.12))
        leg.box(p(x, -0.045, 0.05), d(0.13, 0.29, 0.1), "leather" if not skirt else "black")
        leg.build("leg_" + tag, root)
    return root


PEOPLE = {
    "oilman": dict(coat="coat", trousers="charcoal", hat="wide", hat_colour="coat", moustache=True, long_coat=True, height=1.84),
    "oilman_miner": dict(coat="cloth", trousers="denim", hat="wide", hat_colour="tan", beard=True, height=1.84),
    "oilman_old": dict(coat="lacquer", trousers="black", hair="hair_grey", skin="skin_old", moustache=True, long_coat=True, height=1.8, build=1.1),
    "son": dict(coat="coat2", trousers="charcoal", hat="cap", hat_colour="coat2", height=1.28, child=True),
    "son_adult": dict(coat="blue", trousers="charcoal", height=1.77, long_coat=True),
    "preacher": dict(coat="black", trousers="black", height=1.74, build=0.86, hair="hair_fair", long_coat=True),
    "preacher_old": dict(coat="white", trousers="white", height=1.74, build=0.98, hair="hair_fair", hat="bowler", hat_colour="straw", shirt="red"),
    "informant": dict(coat="denim", trousers="tan", height=1.74, build=0.86, hair="hair_fair", hat="wide", hat_colour="straw"),
    "rancher": dict(coat="cloth", trousers="coat", hair="hair_grey", skin="skin_old", beard=True, hat="wide", hat_colour="charcoal"),
    "daughter": dict(coat="dress2", trousers="black", height=1.2, child=True, skirt=True, hair="hair_fair", apron="white"),
    "daughter_adult": dict(coat="dress", trousers="black", height=1.65, build=0.85, skirt=True, hair="hair_fair", bun=True),
    "brother": dict(coat="tan", trousers="grey", height=1.76, hat="bowler", hat_colour="coat2", build=0.95),
    "holdout": dict(coat="green", trousers="denim", hair="hair_grey", skin="skin2", moustache=True, hat="wide", hat_colour="wood"),
    "associate": dict(coat="grey", trousers="charcoal", hat="bowler", moustache=True),
    "rival_agent": dict(coat="black", trousers="charcoal", hair="hair_grey", hat="bowler", hat_colour="black", long_coat=True, build=1.08),
    "worker": dict(coat="blue", trousers="denim", hat="cap", hat_colour="charcoal", skin="skin2", build=1.06),
    "worker2": dict(coat="red", trousers="coat2", hat="wide", hat_colour="cloth", beard=True),
    "townsman": dict(coat="coat2", trousers="tan", hat="wide", hat_colour="straw"),
    "townswoman": dict(coat="green", trousers="black", height=1.63, build=0.88, skirt=True, bun=True, apron="canvas"),
    "elder": dict(coat="dress", trousers="black", height=1.55, build=0.9, skirt=True, hair="hair_grey", skin="skin_old", hat="bonnet", hat_colour="white"),
    "interpreter": dict(coat="charcoal", trousers="charcoal", height=1.72),
    "butler": dict(coat="black", trousers="black", hair="hair_grey", height=1.75, long_coat=True),
}


# --- Buildings, machines and props -------------------------------------------
def derrick(s, wood="wood", tall=11.0):
    base, top = 1.9, 0.55
    corner = [(-1, -1), (1, -1), (1, 1), (-1, 1)]

    def at(c, t):
        r = base + (top - base) * t
        return (c[0] * r, c[1] * r, t * tall)

    for c in corner:
        s.beam(at(c, 0), at(c, 1), 0.2, wood)
    levels = [0, 0.16, 0.32, 0.48, 0.63, 0.77, 0.89, 1]
    for i, t in enumerate(levels):
        for k in range(4):
            a, b = corner[k], corner[(k + 1) % 4]
            if i:
                s.beam(at(a, t), at(b, t), 0.12, wood)
            if i < len(levels) - 1:
                s.beam(at(a, t), at(b, levels[i + 1]), 0.08, "wood_dark")
                s.beam(at(b, t), at(a, levels[i + 1]), 0.08, "wood_dark")
    s.box((0, 0, 0.12), (4.4, 4.4, 0.24), "wood_dark")
    s.box((0, 0, tall + 0.1), (1.4, 1.4, 0.16), wood)
    s.cyl((0, 0, tall + 0.4), 0.32, 0.16, "iron", rot=(0, 90, 0), n=10)
    s.beam((0, 0, 0.2), (0, 0, tall), 0.05, "iron")
    s.cyl((0, 0, 0.5), 0.18, 0.7, "iron")


def derrick_burnt(s):
    derrick(s, "black", 7.0)


def house(s):
    s.box((0, 0, 1.5), (6, 5, 3), "wood_pale")
    s.gable((0, 0, 3), (6.8, 5.8, 1.9), "shingle")
    s.box((0, -2.52, 1.05), (1, 0.08, 2.1), "wood_dark")
    for x in (-1.9, 1.9):
        s.box((x, -2.52, 1.7), (0.95, 0.08, 0.95), "glass").box((x, -2.57, 1.7), (1.1, 0.04, 0.09), "wood_dark")
        s.box((x, -2.56, 1.2), (1.15, 0.12, 0.08), "wood_dark")
    s.box((0, -3.3, 0.14), (6, 1.6, 0.28), "wood")
    s.box((0, -3.35, 2.75), (6.4, 1.9, 0.1), "shingle", rot=(8, 0, 0))
    for x in (-2.8, -0.95, 0.95, 2.8):
        s.beam((x, -4, 0.2), (x, -4, 2.65), 0.13, "wood")
    s.box((2, 1.2, 4.6), (0.6, 0.6, 1.7), "rock_dark")


def shack(s):
    s.box((0, 0, 1.2), (3.6, 3, 2.4), "wood")
    s.box((0, 0, 2.6), (4.1, 3.6, 0.14), "rust", rot=(7, 0, 0))
    s.box((-0.7, -1.52, 0.95), (0.9, 0.07, 1.9), "wood_dark")
    s.box((0.9, -1.52, 1.4), (0.8, 0.07, 0.7), "glass")


def church(s):
    s.box((0, 0, 2), (6.5, 10, 4), "paint")
    s.gable((0, 0, 4), (7.3, 10.8, 2.7), "shingle")
    s.box((0, -4.6, 5.6), (2, 2, 4.4), "paint")
    s.cyl((0, -4.6, 9.2), 1.55, 2.8, "shingle", rot=(0, 0, 45), r2=0.02, n=4)
    s.box((0, -4.6, 11.2), (0.12, 0.12, 1.4), "wood_dark").box((0, -4.6, 11.4), (0.75, 0.12, 0.12), "wood_dark")
    s.box((0, -5.62, 1.3), (1.7, 0.08, 2.6), "wood_dark").box((0, -5.66, 5.9), (0.9, 0.08, 1.3), "black")
    for y in (-2.4, 0.4, 3.2):
        for x in (-3.27, 3.27):
            s.box((x, y, 2.3), (0.08, 0.9, 1.9), "glass")
    s.box((0, -6.1, 0.15), (2.6, 1.2, 0.3), "wood")


def tank(s):
    s.cyl((0, 0, 1.5), 2.2, 3, "wood", n=16)
    for z in (0.4, 1.2, 2.0, 2.8):
        s.cyl((0, 0, z), 2.24, 0.09, "iron", n=16)
    s.cyl((0, 0, 3.25), 2.35, 0.5, "rust", r2=0.2, n=16)


def engine(s):
    s.box((0, 0, 0.2), (2.6, 1.2, 0.4), "wood_dark")
    s.cyl((-0.2, 0, 0.95), 0.5, 1.7, "iron", rot=(0, 90, 0), n=10)
    s.cyl((0.45, 0, 1.75), 0.13, 1.1, "iron", r2=0.17)
    s.cyl((-0.75, -0.75, 0.95), 0.75, 0.12, "rust", rot=(90, 0, 0), n=14)
    s.cyl((-0.75, -0.75, 0.95), 0.15, 0.2, "steel", rot=(90, 0, 0))


def walking_beam(s):
    s.box((0, 0, 0.15), (5.4, 1.2, 0.3), "wood_dark")
    for y in (-0.4, 0.4):
        s.beam((-0.7, y, 0.2), (0, y, 3.1), 0.2, "wood").beam((0.7, y, 0.2), (0, y, 3.1), 0.2, "wood")
    s.box((0, 0, 3.2), (5.6, 0.32, 0.42), "wood", rot=(0, 7, 0))
    s.beam((-2.7, 0, 3.5), (-2.7, 0, 0.3), 0.07, "iron")
    s.beam((2.6, 0, 2.9), (2.2, 0, 0.9), 0.12, "wood_dark")
    s.cyl((2.2, 0, 0.95), 0.75, 0.14, "wood_dark", rot=(90, 0, 0), n=12)


def wagon(s):
    s.box((0, 0, 0.95), (1.5, 3, 0.12), "wood")
    for x in (-0.75, 0.75):
        s.box((x, 0, 1.2), (0.06, 3, 0.4), "wood_pale")
    s.box((0, -1.1, 1.5), (1.3, 0.45, 0.08), "wood_dark")
    for x in (-0.88, 0.88):
        for y in (-1, 1):
            s.cyl((x, y, 0.55), 0.55, 0.08, "wood_dark", rot=(0, 90, 0), n=12)
            s.cyl((x, y, 0.55), 0.4, 0.1, "wood_pale", rot=(0, 90, 0), n=12)
    s.beam((0, -1.5, 0.8), (0, -3.3, 0.6), 0.09, "wood")


def motorcar(s):
    s.box((0, 0.1, 0.62), (1.35, 3.2, 0.22), "black")
    s.box((0, -1.05, 0.98), (0.85, 1.05, 0.55), "charcoal", top=(0.85, 1))
    s.box((0, -1.6, 0.98), (0.75, 0.06, 0.55), "brass")
    s.box((0, 0.55, 0.95), (1.35, 1.9, 0.5), "charcoal")
    for y in (0.15, 1.05):
        s.box((0, y, 1.15), (1.15, 0.5, 0.16), "leather").box((0, y + 0.27, 1.42), (1.15, 0.12, 0.5), "leather")
    for x in (-0.6, 0.6):
        s.beam((x, -0.35, 1.1), (x, -0.15, 2.05), 0.05, "black").beam((x, 1.45, 1.1), (x, 1.45, 2.05), 0.05, "black")
        s.cyl((x * 0.75, -1.68, 1.12), 0.11, 0.12, "brass", rot=(90, 0, 0))
        for y in (-1.15, 1.2):
            s.cyl((x * 1.25, y, 0.42), 0.42, 0.11, "black", rot=(0, 90, 0), n=12)
            s.cyl((x * 1.25, y, 0.42), 0.28, 0.13, "wood", rot=(0, 90, 0), n=12)
    s.box((0, 0.65, 2.1), (1.4, 1.9, 0.07), "canvas")


def train_car(s):
    s.box((0, 0, 1.0), (10, 2.7, 0.3), "black")
    s.box((0, 0, 2.4), (9, 2.6, 2.6), "green_dark")
    s.box((0, 0, 3.85), (9.6, 2.9, 0.3), "charcoal", top=(0.97, 0.65))
    for i in range(6):
        for y in (-1.32, 1.32):
            s.box((-3.2 + i * 1.28, y, 2.75), (0.8, 0.06, 0.85), "glass")
    s.box((4.75, 0, 1.0), (0.9, 2.4, 0.1), "wood_dark").box((4.4, -1.6, 0.45), (0.7, 0.5, 0.1), "iron")
    for x in (-3.5, -2.5, 2.5, 3.5):
        for y in (-0.8, 0.8):
            s.cyl((x, y, 0.45), 0.42, 0.14, "iron", rot=(90, 0, 0), n=12)


def rail(s):
    for i in range(10):
        s.box((-4.5 + i, 0, 0.05), (0.24, 2.4, 0.1), "wood_dark")
    for y in (-0.8, 0.8):
        s.box((0, y, 0.16), (10, 0.09, 0.13), "steel")


def windmill(s):
    for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        s.beam((x * 0.9, y * 0.9, 0), (x * 0.2, y * 0.2, 6), 0.11, "wood")
    for z, r in ((1.8, 0.7), (3.8, 0.44)):
        for a, b in (((-r, -r), (r, -r)), ((r, -r), (r, r)), ((r, r), (-r, r)), ((-r, r), (-r, -r))):
            s.beam((*a, z), (*b, z), 0.07, "wood")
    for i in range(10):
        a = 2 * math.pi * i / 10
        s.box((math.cos(a) * 0.75, -0.35, 6.2 + math.sin(a) * 0.75), (0.95, 0.03, 0.26), "steel", rot=(20, -math.degrees(a), 0))
    s.box((0, 0.9, 6.2), (0.04, 1.2, 0.5), "rust").beam((0, -0.4, 6.2), (0, 1, 6.2), 0.08, "iron")


def fence(s):
    for x in (-1.5, 0, 1.5):
        s.box((x, 0, 0.6), (0.13, 0.13, 1.2), "bark")
    for z in (0.5, 0.95):
        s.box((0, 0, z), (3.1, 0.06, 0.1), "wood", rot=(0, 1.5, 0))


def tree(s):
    s.cyl((0, 0, 1.2), 0.24, 2.4, "bark", r2=0.15, n=6)
    s.beam((0, 0, 1.9), (1, 0.2, 2.9), 0.14, "bark").beam((0, 0, 1.7), (-0.9, -0.3, 2.7), 0.13, "bark")
    s.blob((0.1, 0, 3.4), (3, 2.8, 1.8), "leaf", 1).blob((1.2, 0.3, 3.0), (1.9, 1.8, 1.3), "leaf", 2).blob((-1.1, -0.3, 2.9), (1.9, 1.8, 1.2), "leaf_dry", 3)


def bush(s):
    s.blob((0, 0, 0.28), (0.9, 0.8, 0.65), "leaf_dry", 4).blob((0.35, 0.2, 0.2), (0.6, 0.6, 0.45), "leaf", 5)


def grass(s):
    for i in range(7):
        a = i * 2.4
        s.cyl((math.cos(a) * 0.12 * (i % 3), math.sin(a) * 0.12 * (i % 3), 0.17), 0.035, 0.36, "leaf_dry",
              rot=(math.sin(a) * 18, math.cos(a) * 18, 0), r2=0.002, n=3)


def rock(s):
    s.blob((0, 0, 0.42), (1.7, 1.4, 1.2), "rock", 7)


def rock_wall(s):
    for i in range(5):
        s.blob((-2.4 + i * 1.2, 0.1 * (i % 2), 1.4 + 0.2 * (i % 3)), (2.0, 1.5, 3.8), "rock_dark" if i % 2 else "rock", 10 + i)


def mine_frame(s):
    for x in (-1.3, 1.3):
        s.box((x, 0, 1.3), (0.26, 0.26, 2.6), "wood")
    s.box((0, 0, 2.7), (3.2, 0.3, 0.3), "wood")
    s.beam((-1.3, 0, 2.1), (-0.7, 0, 2.6), 0.14, "wood_dark").beam((1.3, 0, 2.1), (0.7, 0, 2.6), 0.14, "wood_dark")


def windlass(s):
    for x in (-0.9, 0.9):
        s.beam((x, -0.6, 0), (x, 0, 1.3), 0.12, "wood").beam((x, 0.6, 0), (x, 0, 1.3), 0.12, "wood")
    s.cyl((0, 0, 1.3), 0.15, 2, "wood_pale", rot=(0, 90, 0))
    s.cyl((0, 0, 1.3), 0.22, 0.7, "canvas", rot=(0, 90, 0))
    s.beam((1.05, 0, 1.3), (1.05, 0, 0.95), 0.06, "iron").beam((1.05, 0, 0.95), (1.35, 0, 0.95), 0.05, "iron")


def ladder(s):
    for x in (-0.24, 0.24):
        s.box((x, 0, 2), (0.08, 0.08, 4), "wood_pale")
    for i in range(10):
        s.box((0, 0, 0.3 + i * 0.39), (0.46, 0.05, 0.06), "wood")


def crate(s):
    s.box((0, 0, 0.35), (0.8, 0.7, 0.7), "wood_pale")
    for z in (0.07, 0.63):
        s.box((0, 0, z), (0.86, 0.76, 0.1), "wood")


def barrel(s):
    s.cyl((0, 0, 0.23), 0.27, 0.46, "wood", r2=0.33, n=10).cyl((0, 0, 0.69), 0.33, 0.46, "wood", r2=0.27, n=10)
    for z in (0.14, 0.46, 0.78):
        s.cyl((0, 0, z), 0.335 if z == 0.46 else 0.31, 0.05, "iron", n=10)
    s.cyl((0, 0, 0.925), 0.24, 0.02, "oil", n=10)


def bucket(s):
    s.cyl((0, 0, 0.16), 0.13, 0.32, "steel", r2=0.18)


def table(s):
    s.box((0, 0, 0.76), (1.7, 0.85, 0.07), "wood")
    for x in (-0.75, 0.75):
        for y in (-0.34, 0.34):
            s.box((x, y, 0.37), (0.08, 0.08, 0.74), "wood_dark")


def table_cloth(s):
    s.box((0, 0, 0.4), (1.25, 1.25, 0.78), "white", top=(0.85, 0.85))
    s.cyl((0.2, 0.1, 0.92), 0.045, 0.26, "green_dark", r2=0.02).cyl((-0.2, -0.2, 0.8), 0.13, 0.02, "bone")


def chair(s):
    s.box((0, 0, 0.45), (0.44, 0.44, 0.05), "wood")
    for x in (-0.19, 0.19):
        s.box((x, 0.2, 0.48), (0.05, 0.05, 0.96), "wood_dark").box((x, -0.19, 0.22), (0.05, 0.05, 0.44), "wood_dark")
    s.box((0, 0.2, 0.8), (0.42, 0.04, 0.22), "wood")


def desk(s):
    s.box((0, 0, 0.78), (1.9, 0.95, 0.07), "wood_dark")
    for x in (-0.65, 0.65):
        s.box((x, 0, 0.38), (0.5, 0.85, 0.74), "wood")
        for z in (0.2, 0.55):
            s.box((x, -0.44, z), (0.1, 0.03, 0.04), "brass")
    s.box((0.1, 0, 0.82), (0.45, 0.32, 0.015), "bone").cyl((-0.65, 0.2, 0.95), 0.05, 0.28, "brass", r2=0.12)


def lamp(s):
    s.cyl((0, 0, 0.06), 0.09, 0.12, "brass").cyl((0, 0, 0.23), 0.06, 0.22, "lamp", r2=0.045).cyl((0, 0, 0.37), 0.06, 0.05, "brass", r2=0.02)


def bed(s):
    s.box((0, 0, 0.35), (1.1, 2, 0.14), "wood_dark").box((0, 0, 0.5), (1.05, 1.95, 0.18), "bed")
    s.box((0, 0.7, 0.63), (0.8, 0.4, 0.12), "white").box((0, 1, 0.65), (1.15, 0.07, 1.1), "wood_dark")
    s.box((0, -0.25, 0.6), (1.1, 1.3, 0.05), "blue")


def cradle(s):
    s.box((0, 0, 0.32), (0.42, 0.75, 0.26), "wood_pale", top=(1.25, 1.12)).box((0, 0, 0.46), (0.42, 0.7, 0.08), "white")
    s.blob((0, 0.2, 0.55), (0.18, 0.18, 0.18), "skin", 2)
    s.box((0, -0.3, 0.1), (0.55, 0.05, 0.1), "wood").box((0, 0.3, 0.1), (0.55, 0.05, 0.1), "wood")


def pew(s):
    s.box((0, 0, 0.45), (2.4, 0.42, 0.06), "wood").box((0, 0.2, 0.78), (2.4, 0.05, 0.55), "wood")
    for x in (-1.15, 1.15):
        s.box((x, 0.02, 0.45), (0.07, 0.48, 0.9), "wood_dark")


def pulpit(s):
    s.box((0, 0, 0.55), (0.8, 0.55, 1.1), "wood", top=(1.1, 1.1)).box((0, -0.05, 1.16), (0.95, 0.65, 0.06), "wood_dark", rot=(-14, 0, 0))
    s.box((0, -0.29, 0.62), (0.09, 0.03, 0.62), "wood_pale").box((0, -0.29, 0.74), (0.34, 0.03, 0.09), "wood_pale")


def cross(s):
    s.box((0, 0, 1.4), (0.2, 0.14, 2.8), "wood_dark").box((0, 0, 1.95), (1.3, 0.14, 0.2), "wood_dark")


def tent(s):
    s.gable((0, 0, 0), (2.6, 3, 1.9), "canvas")
    s.box((0, -1.52, 0.6), (0.7, 0.02, 1.2), "charcoal", top=(0.05, 1))
    s.beam((0, -1.6, 0), (0, -1.6, 2.1), 0.07, "wood")


def campfire(s):
    for i in range(7):
        a = 2 * math.pi * i / 7
        s.blob((math.cos(a) * 0.48, math.sin(a) * 0.48, 0.08), (0.27, 0.25, 0.22), "rock_dark", i)
    for a in (0, 60, 120):
        s.cyl((0, 0, 0.12), 0.055, 0.8, "bark", rot=(82, 0, a), n=6)


def bedroll(s):
    s.box((0, -0.1, 0.05), (0.75, 1.8, 0.09), "cloth").cyl((0, 0.8, 0.14), 0.13, 0.7, "blue", rot=(0, 90, 0))


def grave(s):
    s.blob((0, 0, 0.05), (1.0, 2.2, 0.5), "dirt", 8)


def pipe(s):
    s.cyl((0, 0, 0.45), 0.2, 4, "iron", rot=(0, 90, 0), n=10)
    for x in (-1.9, 1.9):
        s.cyl((x, 0, 0.45), 0.27, 0.14, "rust", rot=(0, 90, 0), n=10)
    for x in (-1, 1):
        s.box((x, 0, 0.13), (0.22, 0.75, 0.26), "wood_dark")


def oil_pool(s):
    ring = [(math.cos(a) * r, math.sin(a) * r * 0.75, 0.03) for a, r in
            ((2 * math.pi * i / 11, 1.0 + 0.25 * math.sin(i * 2.7)) for i in range(11))]
    s._solid(ring, [tuple(range(11))], "oil", Matrix.Identity(4))
    for f in s.bm.faces:
        if f.normal.z < 0:
            f.normal_flip()


def flame(s):
    s.cyl((0, 0, 0.9), 0.55, 1.8, "fire", r2=0.01, n=6).cyl((0.3, 0.1, 0.6), 0.32, 1.2, "fire2", r2=0.01, n=5).cyl((-0.3, -0.12, 0.5), 0.3, 1.0, "fire2", r2=0.01, n=5)


def mansion_column(s):
    s.box((0, 0, 0.15), (0.9, 0.9, 0.3), "marble").cyl((0, 0, 2.6), 0.33, 4.6, "marble", r2=0.28, n=12).box((0, 0, 5.05), (0.9, 0.9, 0.3), "marble")


def mansion_wall(s):
    s.box((0, 0, 2.6), (6, 0.3, 5.2), "green_dark").box((0, -0.17, 0.7), (6, 0.08, 1.4), "lacquer")
    s.box((0, -0.18, 1.45), (6, 0.12, 0.1), "brass").box((0, -0.18, 5.1), (6, 0.16, 0.24), "lacquer")
    s.box((0, -0.18, 3.1), (1.7, 0.07, 2), "brass").box((0, -0.22, 3.1), (1.45, 0.05, 1.75), "charcoal")


def staircase(s):
    for i in range(12):
        s.box((0, i * 0.34, (i + 1) * 0.11), (3, 0.36, (i + 1) * 0.22), "lacquer").box((0, i * 0.34, (i + 1) * 0.22 + 0.01), (1.5, 0.37, 0.02), "red")
    for x in (-1.45, 1.45):
        s.beam((x, 0, 1.1), (x, 3.9, 3.7), 0.11, "brass")


def sofa(s):
    s.box((0, 0, 0.3), (2.1, 0.85, 0.32), "leather").box((0, 0.36, 0.7), (2.1, 0.22, 0.75), "leather")
    for x in (-1.02, 1.02):
        s.box((x, 0, 0.48), (0.22, 0.85, 0.6), "leather")


def chandelier(s):
    s.beam((0, 0, 0.3), (0, 0, 2), 0.04, "brass").cyl((0, 0, 0.3), 0.7, 0.06, "brass", n=12)
    for i in range(8):
        a = 2 * math.pi * i / 8
        s.cyl((math.cos(a) * 0.65, math.sin(a) * 0.65, 0.46), 0.05, 0.24, "lamp", r2=0.02, n=5)


def bowling_lane(s):
    s.box((0, 0, 0.04), (1.25, 12, 0.08), "lane")
    for x in (-0.78, 0.78):
        s.box((x, 0, 0.02), (0.28, 12, 0.04), "charcoal").box((x * 1.24, 0, 0.09), (0.08, 12, 0.18), "lacquer")


def bowling_pins(s):
    for row in range(4):
        for i in range(row + 1):
            x, y = (i - row / 2) * 0.3, row * 0.26
            s.cyl((x, y, 0.12), 0.045, 0.24, "pin", r2=0.03, n=7).cyl((x, y, 0.31), 0.033, 0.14, "pin", r2=0.022, n=7)
            s.cyl((x, y, 0.26), 0.034, 0.02, "red", n=7)


def bowling_pin(s):
    s.cyl((0, 0, 0.12), 0.05, 0.24, "pin", r2=0.032, n=7).cyl((0, 0, 0.31), 0.036, 0.14, "pin", r2=0.024, n=7).cyl((0, 0, 0.26), 0.037, 0.02, "red", n=7)


def ball_return(s):
    s.box((0, 0, 0.3), (0.45, 1.7, 0.6), "lacquer")
    for i in range(3):
        s.blob((0, -0.5 + i * 0.45, 0.7), (0.24, 0.24, 0.24), "black", 0)


def dynamite(s):
    for x, z in ((-0.05, 0.05), (0.05, 0.05), (0, 0.13)):
        s.cyl((x, 0, z), 0.045, 0.4, "red", rot=(90, 0, 0), n=6)
    s.box((0, 0, 0.09), (0.21, 0.05, 0.2), "canvas").beam((0, -0.2, 0.12), (0.1, -0.42, 0.22), 0.015, "bone")


def pickaxe(s):
    s.beam((0, 0, 0), (0, 0, 0.9), 0.05, "wood_pale")
    s.beam((0, 0, 0.86), (0, -0.34, 0.76), 0.06, "iron").beam((0, 0, 0.86), (0, 0.3, 0.78), 0.06, "iron")


def shovel(s):
    s.beam((0, 0, 0.25), (0, 0, 1.15), 0.045, "wood_pale").box((0, 0, 1.17), (0.2, 0.05, 0.05), "wood")
    s.box((0, 0, 0.14), (0.24, 0.04, 0.3), "steel")


def valve(s):
    s.cyl((0, 0, 0.45), 0.12, 0.9, "iron", n=8).cyl((0, 0, 0.06), 0.24, 0.12, "iron", n=8)
    s.cyl((0, -0.2, 0.85), 0.05, 0.3, "steel", rot=(90, 0, 0), n=6)
    for i in range(8):
        a, b = math.pi * i / 4, math.pi * (i + 1) / 4
        s.beam((math.cos(a) * 0.3, -0.34, 0.85 + math.sin(a) * 0.3), (math.cos(b) * 0.3, -0.34, 0.85 + math.sin(b) * 0.3), 0.05, "red")
    s.box((0, -0.34, 0.85), (0.58, 0.04, 0.05), "red").box((0, -0.34, 0.85), (0.05, 0.04, 0.58), "red")


def book(s):
    s.box((0, 0, 0.03), (0.2, 0.28, 0.06), "leather").box((0.012, 0, 0.03), (0.19, 0.26, 0.045), "bone")


def stake(s):
    s.beam((0, 0, 0), (0, 0, 0.85), 0.06, "wood_pale").box((0.11, 0, 0.74), (0.2, 0.02, 0.15), "red")


def timber(s):
    s.box((0, 0, 0.13), (2.1, 0.24, 0.24), "charcoal", rot=(0, 3, 0)).box((0.5, 0.12, 0.16), (0.7, 0.2, 0.18), "wood_dark", rot=(0, -8, 24))


def canteen(s):
    s.cyl((0, 0, 0.15), 0.15, 0.1, "canvas", rot=(90, 0, 0), n=10).cyl((0, 0, 0.33), 0.035, 0.08, "steel", n=6)


def ore(s):
    s.blob((0, 0, 0.1), (0.3, 0.26, 0.24), "rock_dark", 21).blob((0.05, -0.08, 0.13), (0.14, 0.12, 0.14), "steel", 22)


def drill_pipe(s):
    s.cyl((0, 0, 0.09), 0.08, 1.7, "steel", rot=(0, 90, 0), n=8)
    for x in (-0.85, 0.85):
        s.cyl((x, 0, 0.09), 0.11, 0.16, "iron", rot=(0, 90, 0), n=8)


def bundle(s):
    s.blob((0, 0, 0.13), (0.5, 0.27, 0.25), "coat2", 23).blob((-0.19, -0.02, 0.17), (0.17, 0.17, 0.17), "skin", 24)


def school(s):
    s.box((0, 0, 1.6), (6.5, 4.5, 3.2), "red").gable((0, 0, 3.2), (7.2, 5.2, 1.7), "shingle")
    s.box((0, -2.28, 1.1), (1.1, 0.08, 2.2), "white")
    for x in (-2.2, 2.2):
        s.box((x, -2.28, 1.8), (1.2, 0.08, 1.1), "glass")
    s.box((0, -1.6, 5.2), (0.9, 0.9, 1.3), "white").cyl((0, -1.6, 6.2), 0.75, 0.8, "shingle", rot=(0, 0, 45), r2=0.02, n=4)


def school_shell(s):
    for x in (-3.2, -1.1, 1.1, 3.2):
        for y in (-2.2, 2.2):
            s.box((x, y, 1.6), (0.15, 0.15, 3.2), "wood_pale")
    for y in (-2.2, 2.2):
        s.box((0, y, 3.2), (6.6, 0.15, 0.15), "wood_pale")
    s.beam((-3.2, -2.2, 0.1), (-1.1, -2.2, 3), 0.1, "wood").box((1.8, 1, 0.12), (2.2, 0.9, 0.2), "wood")


def store(s):
    s.box((0, 0, 1.7), (5, 5, 3.4), "wood").box((0, -2.55, 2.4), (5.4, 0.16, 4.8), "wood_pale")
    s.box((0, -2.66, 3.9), (3.8, 0.06, 0.7), "paint").box((0, -2.65, 1.1), (1.1, 0.08, 2.2), "wood_dark")
    for x in (-1.6, 1.6):
        s.box((x, -2.65, 1.5), (1.2, 0.08, 1.3), "glass")
    s.box((0, -3.4, 2.75), (5.4, 1.6, 0.1), "shingle", rot=(9, 0, 0))
    for x in (-2.5, 2.5):
        s.beam((x, -4.1, 0), (x, -4.1, 2.6), 0.12, "wood_dark")


PROPS = {f.__name__: f for f in (
    derrick, derrick_burnt, house, shack, church, tank, engine, walking_beam, wagon, motorcar, train_car, rail, windmill,
    fence, tree, bush, grass, rock, rock_wall, mine_frame, windlass, ladder, crate, barrel, bucket, table, table_cloth, chair,
    desk, lamp, bed, cradle, pew, pulpit, cross, tent, campfire, bedroll, grave, pipe, oil_pool, flame, mansion_column,
    mansion_wall, staircase, sofa, chandelier, bowling_lane, bowling_pins, bowling_pin, ball_return, dynamite, school,
    school_shell, store, pickaxe, shovel, valve, book, stake, timber, canteen, ore, drill_pipe, bundle)}
REALISTIC = {"oilman"}  # their FBX comes from realistic_game.py; the blocky shape here is only for the portraits
BUDGETS = {"person": 1500, "prop": 500, "building": 2000}
BUILDINGS = {"derrick", "derrick_burnt", "house", "shack", "church", "tank", "walking_beam", "train_car", "windmill",
             "school", "school_shell", "store", "motorcar", "rock_wall", "bowling_pins", "staircase", "wagon"}


# --- Export ------------------------------------------------------------------
def clear():
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj)
    for mesh in list(bpy.data.meshes):
        bpy.data.meshes.remove(mesh)
    PIVOTS.clear()


def triangles():
    return sum(len(p.vertices) - 2 for o in bpy.data.objects if o.type == "MESH" for p in o.data.polygons)


def make(name):
    if name in PEOPLE:
        return person(name, **PEOPLE[name])
    shape = Shape()
    PROPS[name](shape)
    return shape.build("SM_" + name)


def export(name):
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(MODELS, name + ".fbx"), use_selection=True, object_types={"MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False, path_mode="STRIP")


def contact_sheet(path, names):
    """Every model scaled into a grid, for looking over."""
    clear()
    columns = 12
    for i, name in enumerate(names):
        before = set(bpy.data.objects)
        make(name)
        made = [o for o in bpy.data.objects if o not in before]
        for o in made:
            o.name = name + "_" + o.name
        PIVOTS.clear()
        bpy.context.view_layer.update()
        corners = [o.matrix_world @ Vector(c) for o in made for c in o.bound_box]
        low = Vector([min(c[k] for c in corners) for k in range(3)])
        high = Vector([max(c[k] for c in corners) for k in range(3)])
        scale = 1.7 / max(high - low)
        root = next(o for o in made if o.parent is None)
        root.scale = (scale,) * 3
        root.rotation_euler = (0, 0, math.radians(28))
        root.location = Vector((i % columns * 2.1, 0, -(i // columns) * 2.3)) - Vector((0, 0, low.z * scale))
    rows = (len(names) - 1) // columns + 1
    scene = bpy.context.scene
    camera = bpy.data.objects.new("CAM_Sheet", bpy.data.cameras.new("CAM_Sheet"))
    scene.collection.objects.link(camera)
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = columns * 2.1 + 0.4
    middle = Vector(((columns - 1) * 1.05, 0, 0.9 - (rows - 1) * 1.15))
    tilt = math.radians(14)
    camera.location = middle + Vector((0, -40 * math.cos(tilt), 40 * math.sin(tilt)))
    camera.rotation_euler = (math.pi / 2 - tilt, 0, 0)
    scene.camera = camera
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "TEXTURE"
    scene.display.shading.show_cavity = True
    scene.view_settings.view_transform = "Standard"
    scene.render.resolution_x = 1900
    scene.render.resolution_y = int(1900 * (rows * 2.3 + 0.3) / (columns * 2.1 + 0.4))
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    sheet = None
    if "--sheet" in args:
        at = args.index("--sheet")
        sheet = args[at + 1]
        del args[at:at + 2]
    os.makedirs(MODELS, exist_ok=True)
    clear()
    image = write_palette()
    MATERIALS.extend([make_material("MAT_Palette", image, 0.95), make_material("MAT_Gloss", image, 0.15)])
    everything = list(PEOPLE) + list(PROPS)
    over = []
    for name in args or everything:
        clear()
        make(name)
        count = triangles()
        kind = "person" if name in PEOPLE else "building" if name in BUILDINGS else "prop"
        if count > BUDGETS[kind]:
            over.append(f"{name}: {count} triangles, budget {BUDGETS[kind]}")
        if name not in REALISTIC:
            export(name)
        print(f"ASSET {name} {count}")
    if sheet:
        contact_sheet(sheet, args or everything)
    if over:
        print("OVER BUDGET\n" + "\n".join(over))
        sys.exit(1)


if __name__ == "__main__":
    main()
