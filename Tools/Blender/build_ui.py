"""Renders every interface picture from the game's own models and palette.

    blender --background --factory-startup --python Tools/Blender/build_ui.py -- [name ...]

Give names (or the start of names, such as portrait_) to render only those.
Pictures go to Assets/_Project/Art/UI and are named in Assets/_Project/UI/Art.uss.
"""
import math
import os
import random
import sys

import bpy
from mathutils import Euler, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_assets as assets  # noqa: E402
from build_assets import Shape  # noqa: E402

OUT = os.path.join(assets.ART, "UI")

# People who only appear in the interface: landowners, and a voice on a train.
EXTRAS = {
    "farmer": dict(coat="denim", trousers="tan", hair="hair_fair", hat="wide", hat_colour="straw", beard=True, skin="skin2"),
    "conductor": dict(coat="blue", trousers="blue", hat="cap", hat_colour="black", moustache=True, hair="hair_grey"),
    "neighbour_1": dict(coat="tan", trousers="tan", hair="hair_grey", hat="wide", hat_colour="charcoal", skin="skin_old"),
    "neighbour_2": dict(coat="black", trousers="black", skirt=True, hair="hair_grey", hat="bonnet", hat_colour="black", build=0.88),
    "neighbour_3": dict(coat="grey", trousers="tan", hair="hair_fair", beard=True),
    "neighbour_4": dict(coat="red", trousers="tan", hat="cap", hat_colour="coat", skin="skin2", build=1.1),
    "neighbour_5": dict(coat="green", trousers="tan", moustache=True, hat="bowler", hat_colour="coat2"),
    "neighbour_6": dict(coat="dress", trousers="black", skirt=True, bun=True, build=0.86),
    "neighbour_7": dict(coat="canvas", trousers="tan", skin="skin2", hat="wide", hat_colour="cloth"),
    "neighbour_8": dict(coat="charcoal", trousers="tan", hair="hair_grey", skin="skin_old", beard=True, hat="bowler"),
    "neighbour_9": dict(coat="dress2", trousers="black", skirt=True, hair="hair_grey", skin="skin_old", bun=True, build=0.9),
    "neighbour_10": dict(coat="coat2", trousers="tan", hair="hair_fair", moustache=True, hat="wide", hat_colour="black"),
}
PORTRAITS = {**assets.PEOPLE, **EXTRAS}


# --- Icons: small models, seen from the front and a little above ---------------
def coins(s, x, y, count, r=0.42):
    for i in range(count):
        s.cyl((x + 0.03 * (i % 2), y, 0.07 + i * 0.15), r, 0.12, "brass", n=14)


def paper(s, colour="bone", lines=4):
    s.box((0, 0, 0.75), (1.1, 0.05, 1.45), colour)
    for i in range(lines):
        s.box((-0.05, -0.04, 1.25 - i * 0.22), (0.75 - 0.15 * (i % 2), 0.02, 0.06), "charcoal")


def arrow(s, x, z, colour, up=True, size=0.5):
    k = 1 if up else -1
    s.box((x, -0.5, z - k * size * 0.35), (size * 0.36, 0.12, size), colour)
    s.cyl((x, -0.5, z + k * size * 0.45), size * 0.52, size * 0.6, colour, rot=(0 if up else 180, 0, 0), r2=0.001, n=4)


def i_cash(s):
    coins(s, -0.35, 0.1, 6)
    coins(s, 0.5, -0.1, 3)


def i_debt(s):
    paper(s)
    s.cyl((0.3, -0.06, 0.3), 0.2, 0.06, "red", rot=(90, 0, 0), n=9)


def i_week(s):
    s.box((0, 0, 0.7), (1.3, 0.12, 1.3), "bone").box((0, -0.02, 1.22), (1.34, 0.16, 0.34), "red")
    for x in (-0.38, 0.38):
        s.box((x, -0.05, 1.45), (0.1, 0.12, 0.24), "iron")
    for row in range(3):
        for column in range(4):
            s.box((-0.42 + column * 0.28, -0.08, 0.86 - row * 0.28), (0.15, 0.03, 0.15), "charcoal" if row < 2 or column < 2 else "tan")


def i_ask(s):
    s.box((0, 0, 0.95), (1.5, 0.16, 0.95), "bone").box((-0.35, 0, 0.36), (0.12, 0.16, 0.34), "bone", rot=(0, 25, 0), top=(3.6, 1))
    for x in (-0.4, 0, 0.4):
        s.box((x, -0.1, 0.95), (0.18, 0.04, 0.18), "charcoal")


def i_survey(s):
    s.cyl((0, 0, 1.05), 0.52, 0.12, "brass", rot=(90, 0, 0), n=16).cyl((0, -0.05, 1.05), 0.4, 0.08, "glass", rot=(90, 0, 0), n=16)
    s.beam((0.36, 0, 0.66), (0.85, 0, 0.12), 0.2, "wood_dark")


def i_buy(s):
    paper(s, "paint")
    s.cyl((0.28, -0.06, 0.3), 0.21, 0.06, "red", rot=(90, 0, 0), n=9)
    s.beam((-0.5, -0.3, 0.05), (0.35, -0.3, 0.75), 0.09, "wood_dark")


def i_fair(s):
    s.box((0, 0, 0.75), (0.1, 0.1, 1.4), "brass").box((0, 0, 0.05), (0.7, 0.4, 0.1), "brass").box((0, 0, 1.4), (1.6, 0.1, 0.1), "brass")
    for x in (-0.72, 0.72):
        for d in (-0.24, 0.24):
            s.beam((x, 0, 1.4), (x + d, 0, 0.75), 0.03, "iron")
        s.cyl((x, 0, 0.7), 0.2, 0.12, "brass", r2=0.36, n=10)


def i_low(s):
    coins(s, -0.35, 0, 1, 0.48)
    arrow(s, 0.5, 0.75, "red", up=False, size=0.8)


def i_drill(s):
    assets.derrick(s, wood="wood_pale", tall=6.5)


def i_cap(s):
    s.cyl((0, 0, 0.3), 0.3, 0.6, "iron").cyl((0, 0, 0.75), 0.1, 0.4, "steel")
    for i in range(12):
        a, b = math.tau * i / 12, math.tau * (i + 1) / 12
        s.beam((0.62 * math.cos(a), 0.62 * math.sin(a), 0.98), (0.62 * math.cos(b), 0.62 * math.sin(b), 0.98), 0.13, "red")
    s.box((0, 0, 0.98), (1.2, 0.1, 0.1), "red").box((0, 0, 0.98), (0.1, 1.2, 0.1), "red")


def i_pipeline(s):
    s.cyl((0, 0, 0.75), 0.3, 2.0, "iron", rot=(0, 90, 0), n=12)
    for x in (-0.6, 0.6):
        s.cyl((x, 0, 0.75), 0.4, 0.14, "rust", rot=(0, 90, 0), n=12).box((x, 0, 0.22), (0.16, 0.6, 0.45), "wood_dark")


def i_town(s):
    s.box((-0.4, 0, 0.45), (0.9, 0.8, 0.9), "paint").gable((-0.4, 0, 0.9), (1.05, 0.95, 0.5), "shingle").box((-0.4, -0.42, 0.28), (0.24, 0.04, 0.55), "wood_dark")
    s.box((0.55, 0.1, 0.6), (0.75, 0.8, 1.2), "wood_pale").box((0.55, -0.32, 0.8), (0.3, 0.04, 0.3), "glass").box((0.55, 0.1, 1.24), (0.85, 0.9, 0.1), "wood_dark")


def ground(s, top):
    s.box((0, 0, 1.2), (1.6, 1.0, 0.16), top).box((0, 0, 0.92), (1.6, 1.0, 0.4), "dirt").box((0, 0, 0.55), (1.6, 1.0, 0.34), "rock_dark")


def i_underground(s):
    ground(s, "leaf_dry")
    s.box((0, 0, 0.2), (1.6, 1.0, 0.36), "oil")
    arrow(s, 0, 0.75, "lamp", up=False, size=0.62)


def i_surface(s):
    ground(s, "leaf")
    s.box((0.35, 0, 1.5), (0.5, 0.5, 0.45), "paint").gable((0.35, 0, 1.72), (0.6, 0.6, 0.3), "red")
    arrow(s, -0.35, 0.75, "lamp", size=0.62)


def i_ledger(s):
    s.box((0, 0, 0.78), (1.15, 0.28, 1.5), "leather").box((0.05, 0, 0.78), (1.1, 0.2, 1.4), "bone").box((0, -0.13, 0.78), (1.15, 0.05, 1.5), "leather")
    s.box((0, -0.17, 1.05), (0.7, 0.03, 0.34), "brass").box((-0.5, -0.17, 0.78), (0.1, 0.03, 1.5), "brass")


def i_story(s):
    s.box((0, 0, 0.1), (0.8, 0.8, 0.2), "iron").box((0, 0, 0.62), (0.5, 0.5, 0.84), "lamp").box((0, 0, 1.1), (0.8, 0.8, 0.22), "iron", top=(0.4, 0.4))
    for x in (-0.32, 0.32):
        for y in (-0.32, 0.32):
            s.box((x, y, 0.6), (0.07, 0.07, 0.9), "iron")
    s.beam((-0.25, 0, 1.2), (0, 0, 1.5), 0.06, "iron").beam((0.25, 0, 1.2), (0, 0, 1.5), 0.06, "iron")


def i_trust(s):
    s.cyl((0, 0, 0.1), 0.85, 0.09, "tan", n=14).box((0, 0, 0.42), (0.85, 0.95, 0.6), "tan", top=(0.75, 0.85)).box((0, 0, 0.21), (0.9, 1.0, 0.13), "black")


def i_church(s):
    s.box((0, 0.2, 0.5), (0.9, 1.0, 1.0), "paint").gable((0, 0.2, 1.0), (1.05, 1.1, 0.5), "shingle")
    s.box((0, -0.35, 0.8), (0.42, 0.36, 1.6), "paint").box((0, -0.35, 1.78), (0.46, 0.4, 0.4), "shingle", top=(0.05, 0.05))
    s.box((0, -0.35, 2.15), (0.06, 0.06, 0.5), "brass").box((0, -0.35, 2.2), (0.28, 0.06, 0.06), "brass").box((0, -0.55, 0.3), (0.22, 0.04, 0.6), "wood_dark")


def i_son(s):
    s.cyl((0, 0, 0.44), 0.78, 0.34, "canvas", r2=0.5, n=10).cyl((0, 0, 0.17), 0.62, 0.22, "tan", n=10)
    s.box((0, -0.72, 0.13), (0.9, 0.6, 0.08), "tan", rot=(8, 0, 0), top=(0.8, 1)).cyl((0, 0, 0.64), 0.09, 0.08, "tan", n=8)


def i_school(s):
    s.box((0, 0, 0.5), (1.6, 0.9, 1.0), "red").gable((0, 0, 1.0), (1.8, 1.05, 0.5), "shingle").box((0, -0.47, 0.35), (0.3, 0.05, 0.7), "wood_dark")
    for x in (-0.5, 0.5):
        s.box((x, -0.47, 0.6), (0.3, 0.05, 0.4), "glass")
    s.box((0, 0, 1.62), (0.34, 0.34, 0.4), "paint").box((0, 0, 1.9), (0.44, 0.44, 0.2), "shingle", top=(0.1, 0.1))


def i_road(s):
    s.box((0, 0, 0.05), (1.7, 1.7, 0.1), "leaf_dry").box((0, 0, 0.11), (0.7, 1.7, 0.06), "sand")
    for y in (-0.6, 0, 0.6):
        s.box((0, y, 0.15), (0.09, 0.3, 0.03), "rock_dark")
    s.box((0.6, 0.3, 0.55), (0.1, 0.1, 1.0), "wood_dark").box((0.55, 0.22, 0.9), (0.7, 0.07, 0.24), "wood_pale")


def i_water(s):
    s.cyl((0, 0, 0.45), 0.42, 0.8, "wood", r2=0.56, n=12).cyl((0, 0, 0.88), 0.49, 0.04, "blue", n=12)
    for z, r in ((0.2, 0.47), (0.68, 0.555)):
        s.cyl((0, 0, z), r, 0.07, "iron", n=12)
    s.beam((-0.55, 0, 0.85), (-0.35, 0, 1.35), 0.05, "iron").beam((0.55, 0, 0.85), (0.35, 0, 1.35), 0.05, "iron").beam((-0.35, 0, 1.35), (0.35, 0, 1.35), 0.07, "wood_dark")


def i_crops(s):
    for x, lean in ((-0.4, -0.25), (0, 0), (0.4, 0.25)):
        s.beam((x * 0.4, 0, 0), (x + lean, 0, 1.1), 0.06, "leaf")
        for i in range(4):
            for side in (-1, 1):
                s.box((x + lean + side * 0.1, 0, 1.05 + i * 0.17), (0.15, 0.13, 0.2), "fire2", rot=(0, side * 25, 0))
    s.box((0, 0, 0.42), (0.42, 0.3, 0.12), "red")


def i_flattery(s):
    s.beam((0, 0, 0), (0.05, 0, 1.0), 0.07, "leaf").box((0.24, 0, 0.5), (0.4, 0.06, 0.18), "leaf", rot=(0, -30, 0))
    for i in range(6):
        a = math.tau * i / 6
        s.cyl((0.05 + 0.27 * math.cos(a), -0.03, 1.25 + 0.27 * math.sin(a)), 0.2, 0.12, "red", rot=(90, 0, 0), n=7)
    s.cyl((0.05, -0.12, 1.25), 0.16, 0.12, "fire2", rot=(90, 0, 0), n=8)


def fist(s, z=0.0):
    s.box((0, 0, z + 0.85), (0.8, 0.62, 0.66), "skin", top=(1.06, 1))
    for i in range(4):
        s.box((-0.3 + i * 0.2, -0.34, z + 0.95), (0.17, 0.16, 0.42), "skin2")
    s.box((0.05, -0.42, z + 0.66), (0.52, 0.16, 0.18), "skin", rot=(0, 12, 0))
    s.box((0, 0.02, z + 0.35), (0.6, 0.5, 0.4), "skin").box((0, 0.02, z + 0.1), (0.76, 0.64, 0.34), "coat")


def i_pressure(s):
    fist(s)


def i_raise(s):
    coins(s, -0.4, 0, 5)
    arrow(s, 0.5, 0.65, "leaf", size=0.85)


def i_haul(s):
    for z, r in ((0.12, 0.72), (0.34, 0.66), (0.56, 0.6)):
        for i in range(14):
            a, b = math.tau * i / 14, math.tau * (i + 1) / 14
            s.beam((r * math.cos(a), r * math.sin(a), z), (r * math.cos(b), r * math.sin(b), z), 0.2, "straw" if i % 2 else "tan")
    s.beam((0.55, -0.2, 0.6), (0.9, -0.5, 0.06), 0.18, "straw")


def i_bit(s):
    s.cyl((0, 0, 1.55), 0.16, 0.7, "steel").cyl((0, 0, 1.1), 0.3, 0.25, "iron").box((0, 0, 0.7), (0.42, 0.42, 0.6), "steel")
    s.box((0, 0, 0.2), (0.5, 0.18, 0.5), "iron", rot=(180, 0, 0), top=(1.5, 1.6))


def i_rig(s):
    s.beam((-0.55, 0, 0.05), (0.35, 0, 1.3), 0.13, "wood_pale")
    s.beam((0.35, 0, 1.3), (-0.4, 0, 1.55), 0.17, "steel").beam((0.35, 0, 1.3), (0.8, 0, 0.7), 0.17, "steel")


def i_hold(s):
    s.box((0, 0, 0.55), (0.75, 0.24, 0.7), "skin").box((0, 0, 0.1), (0.7, 0.34, 0.3), "coat")
    for i, tall in enumerate((0.5, 0.62, 0.58, 0.42)):
        s.box((-0.28 + i * 0.19, 0, 0.9 + tall / 2), (0.15, 0.18, tall), "skin")
    s.box((0.5, -0.03, 0.72), (0.17, 0.2, 0.5), "skin", rot=(0, 38, 0))


ICONS = {f.__name__[2:]: f for f in (
    i_cash, i_debt, i_week, i_ask, i_survey, i_buy, i_fair, i_low, i_drill, i_cap, i_pipeline, i_town, i_underground,
    i_surface, i_ledger, i_story, i_trust, i_church, i_son, i_school, i_road, i_water, i_crops, i_flattery, i_pressure,
    i_raise, i_haul, i_bit, i_rig, i_hold)}


# --- Flat pictures: drawn face-on, one unit to a pixel -------------------------
FLAT = {}


def flat(name, colour, points, z=0.0):
    """A filled outline in pixels from the bottom left. Colours are hex, or hex with alpha."""
    key = "FLAT_" + colour
    material = bpy.data.materials.get(key)
    if material is None:
        material = bpy.data.materials.new(key)
        material.use_nodes = True
        nodes, links = material.node_tree.nodes, material.node_tree.links
        nodes.clear()
        glow, out = nodes.new("ShaderNodeEmission"), nodes.new("ShaderNodeOutputMaterial")
        glow.inputs["Color"].default_value = [linear(int(colour[i:i + 2], 16) / 255) for i in (0, 2, 4)] + [1]
        links.new(glow.outputs[0], out.inputs["Surface"])
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([(x, y, z) for x, y in points], [], [tuple(range(len(points)))])
    mesh.materials.append(material)
    bpy.context.scene.collection.objects.link(bpy.data.objects.new(name, mesh))


def linear(v):
    return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4


def rounded(x, y, w, h, r, n=8):
    points = []
    for cx, cy, start in ((x + w - r, y + r, -90), (x + w - r, y + h - r, 0), (x + r, y + h - r, 90), (x + r, y + r, 180)):
        points += [(cx + r * math.cos(math.radians(start + 90 * i / n)), cy + r * math.sin(math.radians(start + 90 * i / n))) for i in range(n + 1)]
    return points


def circle(x, y, r, n=48):
    return [(x + r * math.cos(math.tau * i / n), y + r * math.sin(math.tau * i / n)) for i in range(n)]


def line(a, b, width):
    a, b = Vector(a), Vector(b)
    side = (b - a).normalized().orthogonal() * width / 2
    return [tuple(p) for p in (a - side, b - side, b + side, a + side)]


def rect(x, y, w, h):
    return [(x, y), (x + w, y), (x + w, y + h), (x, y + h)]


def letters(text, x, y, size, colour="f4ead6", z=2.0):
    """Interface letters from the font that ships inside Blender (Inter, SIL Open Font Licence)."""
    curve = bpy.data.curves.new("letters", "FONT")
    curve.body, curve.size, curve.align_x, curve.align_y, curve.offset = text, size, "CENTER", "CENTER", 0.012 * size
    obj = bpy.data.objects.new("letters", curve)
    obj.location = (x, y, z)
    bpy.context.scene.collection.objects.link(obj)
    flat("swatch", colour, rect(-90, -90, 1, 1))
    curve.materials.append(bpy.data.materials["FLAT_" + colour])


def picture(width, height):
    def register(draw):
        FLAT[draw.__name__] = (width, height, draw)
        return draw
    return register


def grain(x, y, w, h, colours, seed, step=5):
    """Long uneven streaks, for wood and paper."""
    rng = random.Random(seed)
    for i in range(int(h / step)):
        a = rng.uniform(0, w * 0.6)
        length = rng.uniform(w * 0.15, w - a)
        flat("grain", rng.choice(colours), rect(x + a, y + i * step + rng.uniform(0, step - 1), length, 1.2), 0.3)


@picture(192, 192)
def panel():
    flat("edge", "0b0806", rounded(0, 0, 192, 192, 8))
    flat("frame", "6b5033", rounded(3, 3, 186, 186, 6), 0.1)
    flat("light", "8a6a45", rounded(3, 5, 186, 184, 6), 0.12)
    flat("frame2", "5a422a", rounded(5, 5, 182, 181, 5), 0.14)
    flat("inner", "0b0806", rounded(14, 14, 164, 164, 3), 0.2)
    flat("fill", "1d1611", rounded(16, 16, 160, 160, 2), 0.25)
    for x in (12, 180):
        for y in (12, 180):
            flat("nail", "0b0806", circle(x, y - 1, 6.5), 0.4)
            flat("nail2", "b08d4e", circle(x, y, 5.5), 0.5)
            flat("nail3", "e0bf7c", circle(x - 1.5, y + 1.5, 2), 0.6)


@picture(192, 192)
def plate():
    flat("edge", "0b0806", rounded(0, 0, 192, 192, 5))
    flat("fill", "1d1611", rounded(2, 2, 188, 188, 4), 0.1)
    flat("line", "5a422a", rounded(6, 6, 180, 180, 3), 0.2)
    flat("fill2", "1d1611", rounded(8, 8, 176, 176, 2), 0.3)


def button(face, light, shade, sunk=False):
    flat("edge", "0b0806", rounded(0, 0, 128, 64, 6))
    flat("shade", shade, rounded(2, 2, 124, 60, 5), 0.1)
    flat("light", light, rounded(2, 2 if sunk else 5, 124, 57, 5), 0.15)
    flat("face", face, rounded(4, 4 if sunk else 7, 120, 53, 4), 0.2)


@picture(128, 64)
def button_up():
    button("4a3827", "7a5e3f", "2a1f15")


@picture(128, 64)
def button_over():
    button("66502f", "a8874f", "33261a")


@picture(128, 64)
def button_down():
    button("33261a", "1d1611", "1d1611", sunk=True)


@picture(960, 600)
def ledger():
    flat("cover", "3a2415", rounded(0, 0, 960, 600, 16))
    flat("cover2", "5a3a24", rounded(5, 7, 950, 588, 13), 0.1)
    for i in range(3):
        flat("edge", ("b8a582", "cdbb98", "bfac88")[i], rounded(24 + i * 3, 22 + i * 3, 912 - i * 6, 556 - i * 4, 6), 0.2 + i * 0.05)
    for x in (34, 482):
        flat("page", "e6d9ba", rounded(x, 34, 444, 536, 5), 0.4)
        grain(x + 6, 40, 430, 520, ("dfd0ae", "ebe0c4"), x, 9)
        for i in range(15):
            flat("rule", "c3b48f", rect(x + 14, 66 + i * 30, 416, 1.2), 0.5)
        flat("margin", "b5705c", rect(x + 50, 40, 1.6, 524), 0.55)
    for i in range(12):
        shade = ("a89672", "b5a480", "c0b08c", "cabb98", "d2c4a2", "dacdac")[i // 2]
        flat("gutter", shade, rect(480 - 13 + i, 34, 1, 536), 0.6)
        flat("gutter", shade, rect(480 + 12 - i, 34, 1, 536), 0.6)
    flat("fold", "6e5d40", rect(479, 34, 2, 536), 0.7)
    for x, y in ((0, 0), (960, 0), (0, 600), (960, 600)):
        sx, sy = (1 if x == 0 else -1), (1 if y == 0 else -1)
        flat("corner", "a9843f", [(x + 4 * sx, y + 4 * sy), (x + 60 * sx, y + 4 * sy), (x + 4 * sx, y + 60 * sy)], 0.8)


@picture(256, 48)
def bar():
    flat("edge", "0b0806", rounded(0, 0, 256, 48, 8))
    flat("rim", "a9843f", rounded(2, 2, 252, 44, 7), 0.1)
    flat("rim2", "6d5426", rounded(2, 2, 252, 40, 7), 0.12)
    flat("inside", "120d0a", rounded(7, 7, 242, 34, 4), 0.2)


def fill(base, light, dark):
    flat("base", base, rect(0, 0, 64, 32))
    flat("light", light, rect(0, 22, 64, 6), 0.1)
    flat("dark", dark, rect(0, 0, 64, 6), 0.1)


@picture(64, 32)
def fill_brass():
    fill("c2954a", "e3bd77", "8d6a30")


@picture(64, 32)
def fill_red():
    fill("a8402f", "cf6a53", "74281c")


@picture(256, 32)
def rope():
    flat("base", "8a6b3e", rect(0, 4, 256, 24))
    for i in range(-1, 17):
        flat("strand", "c9a569", [(i * 16 + 2, 4), (i * 16 + 11, 4), (i * 16 + 25, 28), (i * 16 + 16, 28)], 0.1)
        flat("shine", "e0c48f", [(i * 16 + 10, 16), (i * 16 + 13, 16), (i * 16 + 19, 26), (i * 16 + 16, 26)], 0.2)


@picture(384, 384)
def gauge():
    for r, colour in ((191, "0b0806"), (187, "6d5426"), (182, "c9a254"), (172, "8d6a30"), (165, "0b0806"), (162, "e6d9ba")):
        flat("ring", colour, circle(192, 192, r, 96), (200 - r) / 100)
    for i in range(25):
        a = math.radians(210 - i * 10)
        big = i % 4 == 0
        flat("tick", "2a1f15", line([192 + math.cos(a) * (118 if big else 128), 192 + math.sin(a) * (118 if big else 128)],
                                    [192 + math.cos(a) * 140, 192 + math.sin(a) * 140], 5 if big else 2.5), 0.6)
    letters("PRESSURE", 192, 118, 26, "2a1f15")
    for i in range(8):
        a = math.tau * (i + 0.5) / 8
        flat("screw", "5a4420", circle(192 + 177 * math.cos(a), 192 + 177 * math.sin(a), 4, 12), 0.7)


@picture(384, 384)
def needle():
    flat("shadow", "2a1f15", [(180, 160), (204, 160), (195, 326), (189, 326)])
    flat("needle", "9c2f1f", [(183, 162), (201, 162), (193.5, 322), (190.5, 322)], 0.1)
    flat("hub", "2a1f15", circle(192, 192, 20), 0.2)
    flat("hub2", "c9a254", circle(192, 192, 15), 0.3)


@picture(256, 256)
def frame():
    """Around a portrait: the middle is empty."""
    def ring(outer, inner, colour, z):
        o, i = outer, inner
        for quad in ([(o, o), (256 - o, o), (256 - i, i), (i, i)], [(256 - o, o), (256 - o, 256 - o), (256 - i, 256 - i), (256 - i, i)],
                     [(256 - o, 256 - o), (o, 256 - o), (i, 256 - i), (256 - i, 256 - i)], [(o, 256 - o), (o, o), (i, i), (i, 256 - i)]):
            flat("side", colour, quad, z)
    ring(0, 22, "0b0806", 0)
    ring(3, 19, "5a3a24", 0.1)
    ring(5, 9, "7d5636", 0.2)
    ring(15, 19, "c9a254", 0.2)


@picture(96, 96)
def key():
    flat("edge", "0b0806", rounded(2, 0, 92, 96, 16))
    flat("side", "8c7f68", rounded(5, 3, 86, 90, 14), 0.1)
    flat("top", "e6dcc4", rounded(11, 17, 74, 74, 10), 0.2)


@picture(96, 96)
def mouse():
    flat("edge", "0b0806", rounded(18, 2, 60, 92, 28))
    flat("body", "e6dcc4", rounded(22, 6, 52, 84, 25), 0.1)
    flat("click", "d0932f", [(22, 52), (46, 52), (46, 90), (40, 89), (31, 84), (24, 74)], 0.2)
    flat("split", "0b0806", rect(46, 52, 4, 38), 0.3)
    flat("cross", "0b0806", rect(22, 50, 52, 4), 0.3)


def pad_button(colour):
    flat("edge", "0b0806", circle(48, 48, 46))
    flat("rim", colour, circle(48, 48, 42), 0.1)
    flat("face", "221c17", circle(48, 48, 36), 0.2)


def face(name, draw, colour):
    def make():
        pad_button(colour)
        draw(colour)
    FLAT[name] = (96, 96, make)


for letter, place, colour in (("A", "south", "7fb04f"), ("B", "east", "d0604a"), ("X", "west", "5f94c4"), ("Y", "north", "dfb243")):
    face("pad_" + place, lambda c, t=letter: letters(t, 48, 48, 60, c), colour)


def ps_cross(c):
    flat("a", c, line((32, 32), (64, 64), 8), 1)
    flat("b", c, line((32, 64), (64, 32), 8), 1.1)


def ps_circle(c):
    flat("a", c, circle(48, 48, 21), 1)
    flat("b", "221c17", circle(48, 48, 13), 1.1)


def ps_square(c):
    flat("a", c, rect(30, 30, 36, 36), 1)
    flat("b", "221c17", rect(38, 38, 20, 20), 1.1)


def ps_triangle(c):
    flat("a", c, [(26, 33), (70, 33), (48, 72)], 1)
    flat("b", "221c17", [(39, 41), (57, 41), (48, 57)], 1.1)


for draw, place, colour in ((ps_cross, "south", "8fb0dc"), (ps_circle, "east", "e07a6a"), (ps_square, "west", "d79ac4"), (ps_triangle, "north", "79c0a4")):
    face("ps_" + place, draw, colour)


def shoulder(text, trigger):
    def make():
        flat("edge", "0b0806", rounded(2, 14, 92, 74 if trigger else 60, 20 if trigger else 14))
        flat("rim", "b8ad98", rounded(6, 18, 84, 66 if trigger else 52, 17 if trigger else 11), 0.1)
        flat("face", "221c17", rounded(11, 23, 74, 56 if trigger else 42, 13 if trigger else 7), 0.2)
        letters(text, 48, 50 if trigger else 43, 38)
    return make


for name, text in (("pad_lb", "LB"), ("pad_rb", "RB"), ("pad_lt", "LT"), ("pad_rt", "RT"), ("ps_lb", "L1"), ("ps_rb", "R1"), ("ps_lt", "L2"), ("ps_rt", "R2")):
    FLAT[name] = (96, 96, shoulder(text, name.endswith("t")))


def stick(text):
    def make():
        flat("edge", "0b0806", circle(48, 48, 46))
        flat("ring", "6b6257", circle(48, 48, 42), 0.1)
        flat("top", "221c17", circle(48, 48, 27), 0.2)
        for a in range(4):
            c, s = round(math.cos(a * math.pi / 2)), round(math.sin(a * math.pi / 2))
            flat("arrow", "f4ead6", [(48 + 39 * c, 48 + 39 * s), (48 + 31 * c - 6 * s, 48 + 31 * s + 6 * c), (48 + 31 * c + 6 * s, 48 + 31 * s - 6 * c)], 0.3)
        letters(text, 48, 48, 36)
    return make


FLAT["pad_ls"], FLAT["pad_rs"] = (96, 96, stick("L")), (96, 96, stick("R"))


@picture(96, 96)
def pad_dpad():
    for grow, colour, z in ((4, "0b0806", 0), (0, "b8ad98", 0.1), (-5, "221c17", 0.2)):
        flat("h", colour, rect(8 - grow, 34 - grow, 80 + 2 * grow, 28 + 2 * grow), z)
        flat("v", colour, rect(34 - grow, 8 - grow, 28 + 2 * grow, 80 + 2 * grow), z + 0.01)


def small_button(draw):
    def make():
        flat("edge", "0b0806", rounded(6, 22, 84, 52, 26))
        flat("rim", "b8ad98", rounded(10, 26, 76, 44, 22), 0.1)
        flat("face", "221c17", rounded(14, 30, 68, 36, 18), 0.2)
        draw()
    return make


def three_lines():
    for y in (38, 46, 54):
        flat("line", "f4ead6", rect(34, y, 28, 4), 0.5)


def two_squares():
    flat("a", "f4ead6", rect(34, 38, 18, 14), 0.5)
    flat("b", "221c17", rect(37, 41, 12, 8), 0.6)
    flat("c", "f4ead6", rect(44, 46, 18, 14), 0.4)


FLAT["pad_start"], FLAT["pad_select"] = (96, 96, small_button(three_lines)), (96, 96, small_button(two_squares))


# --- Scenes --------------------------------------------------------------------
LETTERS = {
    "T": [((0, 6), (4, 6)), ((2, 6), (2, 0))],
    "W": [((0, 6), (1, 0)), ((1, 0), (2.3, 4.2)), ((2.3, 4.2), (3.6, 0)), ((3.6, 0), (4.6, 6))],
    "B": [((0, 0), (0, 6)), ((0, 6), (2.6, 6)), ((0, 3.1), (2.9, 3.1)), ((0, 0), (2.9, 0)), ((2.6, 6), (3.1, 4.6)), ((3.1, 4.6), (2.7, 3.1)),
          ((2.9, 3.1), (3.5, 1.6)), ((3.5, 1.6), (2.9, 0))],
    "H": [((0, 0), (0, 6)), ((3.2, 0), (3.2, 6)), ((0, 3), (3.2, 3))],
    "E": [((0, 0), (0, 6)), ((0, 6), (3, 6)), ((0, 3), (2.4, 3)), ((0, 0), (3, 0))],
    "G": [((3.2, 5), (2.6, 6)), ((2.6, 6), (0.6, 6)), ((0.6, 6), (0, 5)), ((0, 5), (0, 1)), ((0, 1), (0.6, 0)), ((0.6, 0), (3.2, 0)), ((3.2, 0), (3.2, 2.7)), ((3.2, 2.7), (1.8, 2.7))],
    "A": [((0, 0), (1.7, 6)), ((1.7, 6), (3.4, 0)), ((0.6, 2), (2.8, 2))],
    "M": [((0, 0), (0, 6)), ((0, 6), (2, 2.6)), ((2, 2.6), (4, 6)), ((4, 6), (4, 0))],
}


def sign(s, text, x, z, size, colour, thick):
    for letter in text:
        if letter == " ":
            x += 2.2 * size
            continue
        for i, (a, b) in enumerate(LETTERS[letter]):
            s.beam((x + a[0] * size, -0.04 * (i % 3), z + a[1] * size), (x + b[0] * size, -0.04 * (i % 3), z + b[1] * size), thick, colour)
        x += (max(p[0] for stroke in LETTERS[letter] for p in stroke) + 1.5) * size
    return x


def place(name, x, y, scale=1.0, turn=0.0):
    root = assets.make(name)
    root.name = f"{name}_{x}_{y}"
    root.location = (x, y, 0)
    root.scale = (scale,) * 3
    root.rotation_euler = (0, 0, math.radians(turn))
    for child in root.children:
        child.name = f"{root.name}_{child.name}"
    assets.PIVOTS.clear()


def light(kind, location, energy, colour, rotation=(0, 0, 0), size=1.0):
    data = bpy.data.lights.new("light", kind)
    data.energy, data.color = energy, colour
    if kind == "AREA":
        data.size = size
    elif kind == "SUN":
        data.angle = math.radians(size)
    else:
        data.shadow_soft_size = size
    obj = bpy.data.objects.new("light", data)
    obj.location, obj.rotation_euler = location, [math.radians(a) for a in rotation]
    bpy.context.scene.collection.objects.link(obj)


def world(colour, strength):
    w = bpy.data.worlds.get("World") or bpy.data.worlds.new("World")
    bpy.context.scene.world = w
    w.use_nodes = True
    node = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND")
    node.inputs["Color"].default_value = (*colour, 1)
    node.inputs["Strength"].default_value = strength


def camera(location, look_at, lens=None, ortho=None):
    data = bpy.data.cameras.new("CAM")
    obj = bpy.data.objects.new("CAM", data)
    obj.location = location
    obj.rotation_euler = (Vector(look_at) - Vector(location)).to_track_quat("-Z", "Y").to_euler()
    data.clip_end = 2000
    if ortho:
        data.type, data.ortho_scale = "ORTHO", ortho
    else:
        data.lens = lens
    bpy.context.scene.collection.objects.link(obj)
    bpy.context.scene.camera = obj
    bpy.context.view_layer.update()
    return obj


def fit(cam, margin):
    """Centres everything in an orthographic view."""
    inverse = cam.matrix_world.inverted()
    points = [inverse @ (o.matrix_world @ Vector(c)) for o in bpy.data.objects if o.type == "MESH" for c in o.bound_box]
    low, high = [min(p[k] for p in points) for k in (0, 1)], [max(p[k] for p in points) for k in (0, 1)]
    cam.location += cam.matrix_world.to_3x3() @ Vector(((low[0] + high[0]) / 2, (low[1] + high[1]) / 2, 0))
    render = bpy.context.scene.render
    aspect = render.resolution_x / render.resolution_y
    cam.data.ortho_scale = max(high[0] - low[0], (high[1] - low[1]) * aspect) * margin


def shoot(name, width, height, transparent):
    scene = bpy.context.scene
    scene.render.resolution_x, scene.render.resolution_y = width, height
    scene.render.film_transparent = transparent
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA" if transparent else "RGB"
    scene.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)
    print("PICTURE", name, flush=True)


def studio():
    world((0.55, 0.6, 0.7), 0.55)
    light("SUN", (0, 0, 0), 3.4, (1, 0.93, 0.8), (48, 0, -38), 4)
    light("SUN", (0, 0, 0), 0.9, (0.65, 0.78, 1), (60, 0, 55), 20)


def portrait(model):
    root = assets.person(model, **PORTRAITS[model])
    s = PORTRAITS[model].get("height", 1.78) / 1.78
    root.rotation_euler = (0, 0, math.radians(20))
    for child in root.children:
        if child.name == "head":
            child.rotation_euler = (0, 0, math.radians(-10))
    back = Shape()
    back.box((0, 1.4, 1.4), (6, 0.05, 6), "coat2")
    back.build("backdrop")
    world((0.5, 0.45, 0.38), 0.4)
    light("AREA", (-1.3, -1.7, 2.6), 75, (1, 0.88, 0.68), (52, 0, -37), 0.8)
    light("AREA", (1.6, 0.7, 2.3), 45, (0.6, 0.75, 1), (65, 0, 115), 0.6)
    light("AREA", (0.4, 0.5, 1.9), 12, (1, 0.8, 0.55), (-70, 0, 0), 0.8)
    camera((0, -3, 1.6 * s), (0, 0, 1.6 * s), lens=150 / s)
    shoot("portrait_" + model, 256, 256, False)


def icon(name):
    s = Shape()
    ICONS[name](s)
    s.build("icon")
    studio()
    turn, tilt = math.radians(24), math.radians(20)
    where = Vector((-math.sin(turn) * math.cos(tilt), -math.cos(turn) * math.cos(tilt), math.sin(tilt))) * 30
    bpy.context.scene.render.resolution_x = bpy.context.scene.render.resolution_y = 128
    fit(camera(where, (0, 0, 0), ortho=3), 1.08)
    shoot("icon_" + name, 128, 128, True)


def flat_picture(name):
    width, height, draw = FLAT[name]
    draw()
    camera((width / 2, height / 2, 50), (width / 2, height / 2, 0), ortho=max(width, height))
    shoot(name, width, height, True)


def logo():
    s = Shape()
    width = sign(s, "TWBB", 0, 0, 1, "paint", 0.95)
    s.box((width / 2 - 0.75, 0.3, -1.5), (width + 0.4, 0.3, 0.35), "rust")
    sign(s, "THE GAME", 2.4, -4.6, 0.38, "lamp", 0.36)
    s.build("logo")
    studio()
    bpy.context.scene.render.resolution_x, bpy.context.scene.render.resolution_y = 1024, 560
    fit(camera((-5, -30, 4), (0, 0, 0), ortho=10), 1.04)
    shoot("logo", 1024, 560, True)


def oil_country(derricks):
    """Dusk over the field, for the menu and the game's icon."""
    land = Shape()
    land.box((0, 60, -0.5), (500, 300, 1), "dirt")
    for i in range(16):
        land.blob((-190 + i * 26, 170 + 14 * math.sin(i * 2.1), -4), (62, 34, 26 + 11 * math.sin(i * 1.7)), "rock_dark", i)
    land.build("land")
    for x, y, turn in derricks:
        place("derrick", x, y, 1, turn)
    world((0.1, 0.09, 0.16), 0.9)
    tree = bpy.context.scene.world.node_tree
    background = next(n for n in tree.nodes if n.type == "BACKGROUND")
    coordinate, split, ramp = (tree.nodes.new(k) for k in ("ShaderNodeTexCoord", "ShaderNodeSeparateXYZ", "ShaderNodeValToRGB"))
    tree.links.new(coordinate.outputs["Generated"], split.inputs[0])
    tree.links.new(split.outputs["Z"], ramp.inputs[0])
    links = tree.links.new(ramp.outputs[0], background.inputs["Color"])
    stops = ramp.color_ramp.elements
    stops[0].position, stops[0].color = 0.0, (1.0, 0.36, 0.09, 1)
    stops[1].position, stops[1].color = 0.55, (0.022, 0.03, 0.075, 1)
    for at, colour in ((0.07, (0.78, 0.24, 0.1, 1)), (0.17, (0.27, 0.11, 0.13, 1)), (0.32, (0.07, 0.055, 0.12, 1))):
        stops.new(at).color = colour
    light("SUN", (0, 0, 0), 2.6, (1, 0.5, 0.22), (80, 0, 158), 2)
    light("SUN", (0, 0, 0), 0.7, (0.5, 0.6, 1), (55, 0, -30), 10)
    return links, tree


def reset_world(links, tree):
    for node in [n for n in tree.nodes if n.type in ("TEX_COORD", "SEPXYZ", "VALTORGB")]:
        tree.nodes.remove(node)


def menu():
    made = oil_country([(5.5, 11, 8), (17, 32, 0), (-3, 48, 20), (29, 52, 10), (10, 74, 0), (-24, 80, 0)])
    place("shack", 13.5, 13, 1, -25)
    place("tank", 1.5, 21, 1, 0)
    place("walking_beam", 10.2, 8.5, 1, 30)
    place("wagon", -1.2, 9.5, 1, 60)
    place("barrel", 2.6, 6.5)
    place("barrel", 3.4, 6.9)
    place("crate", 2.3, 7.7, 1, 20)
    place("oilman", 3.4, 4.2, 1, 168)
    place("son", 4.3, 4.4, 1, 185)
    for i in range(14):
        place("grass", -9 + i * 1.7, 3.4 + (i * 7 % 5) * 1.3, 1.2, i * 40)
    light("POINT", (12.4, 10.4, 2.2), 260, (1, 0.62, 0.25), size=0.2)
    light("POINT", (5.5, 9.5, 1.8), 200, (1, 0.62, 0.25), size=0.2)
    camera((0.2, -7, 1.9), (1.4, 10, 4.6), lens=27)
    shoot("menu", 1920, 1080, False)
    reset_world(*made)


def game_icon():
    made = oil_country([(0, 12, 12)])
    pool = Shape()
    for z in range(9):
        pool.blob((0.4 * math.sin(z * 2), 12, 11 + z * 0.8), (1.0 + z * 0.33, 1.0 + z * 0.33, 1.5), "oil", z)
    pool.build("gusher")
    camera((0, -13, 2.4), (0, 12, 10.2), lens=58)
    shoot("game_icon", 512, 512, False)
    reset_world(*made)


JOBS = {"menu": menu, "game_icon": game_icon, "logo": logo}
JOBS.update({"portrait_" + name: lambda n=name: portrait(n) for name in PORTRAITS})
JOBS.update({"icon_" + name: lambda n=name: icon(n) for name in ICONS})
JOBS.update({name: lambda n=name: flat_picture(n) for name in FLAT})


def clear():
    assets.clear()
    for group in (bpy.data.cameras, bpy.data.lights, bpy.data.curves):
        for item in list(group):
            group.remove(item)


def main():
    wanted = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    os.makedirs(OUT, exist_ok=True)
    image = bpy.data.images.load(os.path.join(assets.ART, "T_Palette_BC.png"))
    assets.MATERIALS.extend([assets.make_material("MAT_Palette", image, 0.95), assets.make_material("MAT_Gloss", image, 0.25)])
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.eevee.taa_render_samples = 32
    scene.view_settings.view_transform = "Standard"
    for name, job in JOBS.items():
        if wanted and not any(name.startswith(w) for w in wanted):
            continue
        clear()
        job()


if __name__ == "__main__":
    main()
