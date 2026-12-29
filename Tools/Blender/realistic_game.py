"""Turns the detailed oilman into the one the game uses: fewer triangles, baked textures and a skeleton.

Run realistic_man.py with the body view first, which saves man.blend. Then:
blender --background --factory-startup --python Tools/Blender/realistic_game.py -- [picture folder]
Bones carry the names Figure.cs looks for, so he moves by the same code as everyone else.
"""
import os
import sys
import tempfile

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.environ.setdefault("SAMPLE_OUT", os.path.join(tempfile.gettempdir(), "oil_models")).replace("\\", "/")
ART = os.path.normpath(os.path.join(HERE, "..", "..", "Assets", "_Project", "Art"))
if "--" not in sys.argv:
    sys.argv += ["--", ""]
exec(open(os.path.join(HERE, "realistic_man.py")).read().split("\n# ---------- stage\n")[0])  # shapes and helpers
bpy.ops.wm.open_mainfile(filepath=OUT + "/man/man.blend")
scene = bpy.context.scene
root = bpy.data.objects["oilman"]
root.rotation_euler = (0, 0, 0)
bpy.context.view_layer.update()

COAT = [(.40, .262, .205, .022), (.50, .256, .202, .022), (.68, .240, .190, .020), (.86, .222, .176, .012), (1.02, .206, .164, .006),
        (1.15, .206, .160, .002), (1.29, .214, .162, -.002), (1.37, .206, .152, .0), (1.43, .158, .128, .008), (1.468, .106, .104, .016), (1.50, .080, .086, .022)]
TARGET = {"coat": 4600, "trousers": 1500, "waistcoat": 1000, "shirt": 420, "boots": 1000, "soles": 200, "head": 5600, "hand": 950}
SHARE = {"tweed": .15, "linen": .22, "felt": .32, "cloth": .3, "twill_6a2a22": .3, "twill_2b2019": .22}


def verts(o):
    a = np.empty(len(o.data.vertices) * 3)
    o.data.vertices.foreach_get("co", a)
    return a.reshape(-1, 3)


def count(o):
    o.data.calc_loop_triangles()
    return len(o.data.loop_triangles)


def flatten(o):
    """Applies modifiers and transforms, turning mirrored parts the right way out."""
    flipped = o.matrix_world.determinant() < 0
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    me.transform(o.matrix_world)
    if flipped:
        me.flip_normals()
    n = bpy.data.objects.new(o.name, me)
    scene.collection.objects.link(n)
    return n


def join(objects, name):
    with bpy.context.temp_override(active_object=objects[0], selected_editable_objects=objects):
        if len(objects) > 1:
            bpy.ops.object.join()
    objects[0].name = name
    return objects[0]


def select(objects, active):
    for o in bpy.context.selected_objects:
        o.select_set(False)
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = active


parts, rest, hairs, bones = {}, {}, [], {}
for o in [c for c in root.children if c.type == "MESH"]:
    base, material = o.name.split(".")[0], o.data.materials[0].name.replace("MAT_", "")
    if base == "eye" or material.startswith("metal"):
        continue
    if base == "hair":
        hairs.append(o)
        continue
    new = flatten(o)
    if base == "Oilman_Head": parts["head"] = new
    elif base == "Oilman_Hand": parts["hand" + str(len([k for k in parts if k.startswith("hand")]))] = new
    elif base in TARGET: parts.setdefault(base, []).append(new) if base == "soles" else parts.__setitem__(base, new)
    else: rest.setdefault(material, []).append(new)
parts["soles"] = join(parts["soles"], "soles")
for material, objects in rest.items():
    parts["bit_" + material] = join(objects, "bit_" + material)
strands = sorted(hairs, key=lambda o: o.name)
for o in list(root.children):
    o.hide_render = True

# The skull is never seen under the hat.
bm = bmesh.new(); bm.from_mesh(parts["head"].data)
bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z > EY + .078 or v.co.z < 1.455], context="VERTS")
bm.to_mesh(parts["head"].data); bm.free()

# Unity draws only the outside of a surface, so every part has to face outwards.
for name, o in parts.items():
    bm = bmesh.new(); bm.from_mesh(o.data); before = [f.normal.copy() for f in bm.faces]
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.normal_update()
    say("facing", name, "turned", sum(a.dot(f.normal) < 0 for a, f in zip(before, bm.faces)), "of", len(bm.faces))
    bm.to_mesh(o.data); bm.free(); o.data.shade_smooth()

low = {}
for name, hi in parts.items():
    lo = hi.copy(); lo.data = hi.data.copy(); scene.collection.objects.link(lo); lo.name = "low_" + name
    kind = "hand" if name.startswith("hand") else name
    have = count(lo)
    want = TARGET.get(kind) or have * next((s for k, s in SHARE.items() if name[4:].startswith(k)), .3)
    d = lo.modifiers.new("d", "DECIMATE"); d.ratio = min(1, want / have)
    if name == "head":  # keep the triangles where the eye goes
        P = verts(lo); z = P[:, 2] - EY; ax = np.abs(P[:, 0])
        care = np.maximum(np.exp(-((ax - .031) / .020) ** 2 - (z / .013) ** 2) * (P[:, 1] < -.03), .8 * np.exp(-(ax / .020) ** 2 - ((z + .045) / .022) ** 2) * (P[:, 1] < -.05))
        g = lo.vertex_groups.new(name="spare")
        for i, w in enumerate(1 - .93 * care): g.add([i], float(max(.05, w)), "REPLACE")
        d.vertex_group = "spare"
    me = bpy.data.meshes.new_from_object(lo.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    lo.modifiers.clear(); lo.vertex_groups.clear(); lo.data = me; me.shade_smooth(); low[name] = lo
say("reduced", {k: count(v) for k, v in low.items()})


def atlas(names, title, size, cage):
    """One set of textures for several parts, baked part by part so nothing catches its neighbour."""
    lows = [low[n] for n in names]
    for o in lows:
        while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
        o.data.uv_layers.new(name="UVMap")
    select(lows, lows[0])
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.0025, area_weight=.2)
    bpy.ops.object.mode_set(mode="OBJECT")
    m = bpy.data.materials.new("MAT_Oilman_" + title); m.use_nodes = True; nt = m.node_tree; images = {}
    for tag in ("BC", "N", "R"):
        im = bpy.data.images.new(f"T_Oilman_{title}_{tag}", size, size); im.colorspace_settings.name = "sRGB" if tag == "BC" else "Non-Color"
        node = nt.nodes.new("ShaderNodeTexImage"); node.image = im; images[tag] = node
    scene.render.engine = "CYCLES"; scene.cycles.samples = 6; scene.cycles.device = "CPU"
    b = scene.render.bake; b.use_selected_to_active = True; b.cage_extrusion = cage; b.max_ray_distance = cage * 2.6; b.margin = 6; b.use_clear = False
    b.use_pass_direct = b.use_pass_indirect = False; b.use_pass_color = True
    for n in names:
        lo, hi = low[n], parts[n]
        lo.data.materials.clear(); lo.data.materials.append(m); select([hi, lo], lo)
        for tag, kind in (("BC", "DIFFUSE"), ("N", "NORMAL"), ("R", "ROUGHNESS")):
            nt.nodes.active = images[tag]; bpy.ops.object.bake(type=kind)
    px = {}
    for tag, node in images.items():
        a = np.empty(size * size * 4, np.float32); node.image.pixels.foreach_get(a); px[tag] = a.reshape(size, size, 4)
    empty = px["N"][..., 2] < .1
    px["N"][empty] = (.5, .5, 1, 1)
    px["R"][..., 3] = 1 - np.clip(px["R"][..., 0], .3, 1); px["R"][empty, 3] = .2; px["R"][..., :3] = 0  # metallic, and smoothness in alpha
    for tag, file in (("BC", "BC"), ("N", "N"), ("R", "MS")):
        im = bpy.data.images.new("save_" + title + tag, size, size, alpha=tag == "R"); im.colorspace_settings.name = "sRGB" if tag == "BC" else "Non-Color"
        if tag == "R": im.alpha_mode = "CHANNEL_PACKED"
        im.pixels.foreach_set(px[tag].ravel()); im.filepath_raw = os.path.join(ART, "Realistic", f"T_Oilman_{title}_{file}.png"); im.file_format = "PNG"; im.save()
        if tag != "R": images[tag].image = im
    shader = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"); nm = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(images["BC"].outputs[0], shader.inputs["Base Color"]); nt.links.new(images["N"].outputs[0], nm.inputs["Color"]); nt.links.new(nm.outputs[0], shader.inputs["Normal"]); shader.inputs["Roughness"].default_value = .7
    say(title, "baked")


os.makedirs(os.path.join(ART, "Realistic"), exist_ok=True)
skin = [n for n in low if n == "head" or n.startswith("hand")]
atlas(skin, "Skin", 2048, .0025)
atlas([n for n in low if n not in skin], "Clothes", 2048, .009)


# --- Hair and eyes, with small textures of their own --------------------------
def picture(name, a):
    im = bpy.data.images.new(name, a.shape[1], a.shape[0]); im.pixels.foreach_set(np.dstack([a, np.ones(a.shape[:2])]).astype(np.float32).ravel())
    im.filepath_raw = os.path.join(ART, "Realistic", name + ".png"); im.file_format = "PNG"; im.save()
    m = bpy.data.materials.new(name.replace("T_", "MAT_").replace("_BC", "")); m.use_nodes = True; n = m.node_tree.nodes.new("ShaderNodeTexImage"); n.image = im
    m.node_tree.links.new(n.outputs[0], next(k for k in m.node_tree.nodes if k.type == "BSDF_PRINCIPLED").inputs["Base Color"])
    return m


tone = np.linspace(.62, 1.45, 64)[None, :, None] * np.array((.235, .170, .125)); along = np.linspace(.8, 1.12, 16)[:, None, None]
HAIR = picture("T_Oilman_Hair_BC", np.clip(tone * along, 0, 1))
rn = random.Random(4)


def thin(o, plan):
    """Keeps some strands and widens them. plan: (strands, points each, share kept, widening)."""
    P = verts(o); bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap"); at = 0
    for strands_, points, keep, wide in plan:
        for _ in range(strands_):
            q = P[at:at + points * 2]; at += points * 2
            if len(q) < points * 2 or rn.random() > keep: continue
            u = rn.random(); prev = None
            for i in (0, points // 2, points - 1):
                a, b = Vector(q[i * 2]), Vector(q[i * 2 + 1]); c = (a + b) / 2; v = i / (points - 1)
                now = (bm.verts.new(c + (a - c) * wide), bm.verts.new(c + (b - c) * wide), v)
                if prev:
                    f = bm.faces.new((prev[0], prev[1], now[1], now[0])); f.smooth = True
                    for l, t in zip(f.loops, (prev[2], prev[2], now[2], now[2])): l[uv].uv = (.02 + .96 * u, .05 + .9 * t)
                prev = now
    me = bpy.data.meshes.new("hair"); bm.to_mesh(me); bm.free(); me.materials.append(HAIR); n = bpy.data.objects.new("low_hair", me); scene.collection.objects.link(n)
    return n


faces_hair, head_hair = strands[0], strands[1]
low["whiskers"] = thin(faces_hair, [(430, 5, .42, 2.1), (170, 4, .5, 1.7)] * 2)
low["hair"] = thin(head_hair, [(len(head_hair.data.vertices) // 8, 4, .42, 2.2)])

H, W = 128, 256
t = np.linspace(0, 180, H)[:, None]; ang = np.linspace(0, 1, W, endpoint=False)[None, :]
streak = .9 + .22 * np.sin(ang * 2 * np.pi * 23) * np.sin(ang * 2 * np.pi * 9 + 1) + .12 * np.sin(ang * 2 * np.pi * 41)
band = lambda lo_, hi_: ((t >= lo_) & (t < hi_)).astype(float) * np.ones((1, W))
col = band(0, 11)[..., None] * .012 + (band(11, 25) * streak)[..., None] * np.array((.17, .105, .055)) + band(25, 30)[..., None] * np.array((.05, .035, .025))
k = np.clip((t - 40) / 35, 0, 1); white = np.dstack([.50 - .03 * k, .455 - .20 * k, .42 - .21 * k]); col += band(30, 181)[..., None] * white
EYE = picture("T_Oilman_Eye_BC", np.where(col < .0031308, col * 12.92, 1.055 * np.maximum(col, 1e-6) ** (1 / 2.4) - .055))
bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap"); nu, stops = 18, (0, 7, 14, 22, 30, 44, 62, 84)
for sd in (-1, 1):
    rows = []
    for th in stops:
        r = .0121 * (1 + .045 * max(0, 1 - (th / 31) ** 2)); a = math.radians(th); row = []
        for j in range(nu + 1):
            f = 2 * math.pi * j / nu; row.append(bm.verts.new((sd * .0315 - sd * .0004 + r * math.sin(a) * math.cos(f), -.0692 - r * math.cos(a), EY + .0002 + r * math.sin(a) * math.sin(f))))
        rows.append(row)
    for i in range(len(stops) - 1):
        for j in range(nu):
            f = bm.faces.new((rows[i][j], rows[i][j + 1], rows[i + 1][j + 1], rows[i + 1][j])); f.smooth = True
            for l, (u, th) in zip(f.loops, ((j, stops[i]), (j + 1, stops[i]), (j + 1, stops[i + 1]), (j, stops[i + 1]))): l[uv].uv = (u / nu, max(.004, th / 180))
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
if sum(f.normal.y for f in bm.faces) > 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
me = bpy.data.meshes.new("eyes"); bm.to_mesh(me); bm.free(); me.materials.append(EYE); low["eyes"] = bpy.data.objects.new("low_eyes", me); scene.collection.objects.link(low["eyes"])

# The watch chain, as one bent wire.
tree = BVHTree.FromPolygons([v.co for v in parts["waistcoat"].data.vertices], [tuple(p.vertices) for p in parts["waistcoat"].data.polygons])
BRASS = picture("T_Oilman_Brass_BC", np.ones((4, 4, 3)) * np.array((.69, .53, .28)))
bm = bmesh.new(); rows = []
for x, z in ((0, 1.125), (-.02, 1.103), (-.045, 1.090), (-.072, 1.096), (-.096, 1.118)):
    h = tree.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0)))[0]; y = (h.y if h else -.14) - .003
    rows.append([bm.verts.new((x, y + a * .0022, z + b * .0026)) for a, b in ((-1, 0), (0, 1), (1, 0), (0, -1))])
for p, q in zip(rows, rows[1:]):
    for j in range(4): bm.faces.new((p[j], p[(j + 1) % 4], q[(j + 1) % 4], q[j]))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.loops.layers.uv.new("UVMap")
me = bpy.data.meshes.new("chain"); bm.to_mesh(me); bm.free(); me.materials.append(BRASS); me.shade_smooth(); low["chain"] = bpy.data.objects.new("low_chain", me); scene.collection.objects.link(low["chain"])

# --- Skeleton ----------------------------------------------------------------
JOINTS = [("hips", None, (0, 0, .95), (0, 0, 1.03)), ("spine", "hips", (0, 0, 1.03), (0, 0, 1.40)), ("head", "spine", (0, .02, 1.54), (0, .02, 1.80))]
for side, s in (("l", 1), ("r", -1)):  # he faces -Y, so his right hand is at -X
    JOINTS += [("arm_" + side, "spine", (s * .185, .004, 1.385), (s * .275, .016, 1.115)), ("fore_" + side, "arm_" + side, (s * .275, .016, 1.115), (s * .318, -.060, .870)),
               ("hand_" + side, "fore_" + side, (s * .318, -.060, .870), (s * .318, -.080, .760)), ("leg_" + side, "hips", (s * .095, 0, .93), (s * .103, -.012, .505)),
               ("shin_" + side, "leg_" + side, (s * .103, -.012, .505), (s * .111, .012, .095)), ("foot_" + side, "shin_" + side, (s * .111, .012, .095), (s * .107, -.12, .03))]
rig = bpy.data.objects.new("rig", bpy.data.armatures.new("rig")); scene.collection.objects.link(rig); select([rig], rig)
bpy.ops.object.mode_set(mode="EDIT")
for name, parent, a, b in JOINTS:
    e = rig.data.edit_bones.new(name); e.head, e.tail = a, b; e.roll = 0
    if parent: e.parent = rig.data.edit_bones[parent]
bpy.ops.object.mode_set(mode="OBJECT")


def both(w, right, stem):
    return {stem + "_r": w * right, stem + "_l": w * (1 - right)}


def torso(P, skirt):
    x, y, z = P.T; right = 1 - ss(x, -.085, .085); leg = skirt * .92 * (1 - ss(z, .60, .96)); up = ss(z, .93, 1.12)
    return {**both(leg, right, "leg"), "spine": (1 - leg) * up, "hips": (1 - leg) * (1 - up)}


def sleeve(P):
    z = P[:, 2]; right = (P[:, 0] < 0) * 1.; fore = 1 - ss(z, 1.055, 1.175)
    return {**both(1 - fore, right, "arm"), **both(fore, right, "fore")}


def weigh(name, P):
    x, y, z = P.T; right = (x < 0) * 1.; one = np.ones(len(P))
    if name in ("head", "eyes", "hair", "whiskers") or "felt" in name or "1f1a17" in name:
        up = ss(z, 1.49, 1.56) if name == "head" else one
        return {"head": up, "spine": 1 - up}
    if name.startswith("hand"): return both(one, right, "hand")
    if name in ("boots", "soles"):
        up = ss(z, .085, .135); return {**both(up, right, "shin"), **both(1 - up, right, "foot")}
    if name == "trousers":
        leg = 1 - ss(z, .82, .97); side = 1 - ss(x, -.018, .018); shin = 1 - ss(z, .435, .575)
        return {**both(leg * (1 - shin), side, "leg"), **both(leg * shin, side, "shin"), "hips": 1 - leg}
    if name == "coat":
        f = types.SimpleNamespace(x=np.abs(x), y=y, z=z); f.cap = lambda *a: Field.cap(f, *a)
        T, S = np.abs(body(f, COAT, 2.25)), np.abs(Field.chain(f, ARM, .02)); near = ss(T / (T + S + 1e-6), .30, .70) * ss(np.abs(x), .15, .21)
        axis = np.array((.27, .02, -.81)) / np.linalg.norm((.27, .02, -.81)); run = (np.c_[np.abs(x), y, z] - np.array((.185, .004, 1.385))) @ axis
        arm = near * ss(run, -.055, .075); a, b = sleeve(P), torso(P, 1)
        return {k: a.get(k, 0) * arm + b.get(k, 0) * (1 - arm) for k in {*a, *b}}
    if "linen" in name:
        cuff = (np.abs(x) > .25) & (z < .96); return {**both(one * cuff, right, "fore"), "spine": one * ~cuff}
    return torso(P, 1 if name.startswith("bit") else 0)


import types
for name, o in low.items():
    w = weigh(name, verts(o)); top = sum(w.values())
    for bone, v in w.items():
        g = o.vertex_groups.new(name=bone); v = v / top
        for i in np.nonzero(v > .004)[0]: g.add([int(i)], float(v[i]), "REPLACE")
total = {k: count(o) for k, o in low.items()}
man = join(list(low.values()), "SM_Oilman")
man.parent = rig; md = man.modifiers.new("Armature", "ARMATURE"); md.object = rig
say("TRIANGLES", count(man), total, [m.name for m in man.data.materials])
for hi in parts.values(): bpy.data.objects.remove(hi)

if sys.argv[sys.argv.index("--") + 1]:  # a look at the light one, standing and stepping
    folder = sys.argv[sys.argv.index("--") + 1]
    scene.render.engine = "BLENDER_EEVEE"; cam_ = scene.camera

    def shot(name, at, to, lens, w=700, h=900):
        cam_.location = at; cam_.rotation_euler = (Vector(to) - Vector(at)).to_track_quat("-Z", "Y").to_euler(); cam_.data.lens = lens
        scene.render.resolution_x, scene.render.resolution_y = w, h; scene.render.filepath = folder + "/" + name + ".png"; bpy.ops.render.render(write_still=True)

    shot("g_stand", (.35, -3.4, 1.25), (0, 0, .96), 50); shot("g_face", (.42, -1.12, 1.68), (0, -.02, 1.625), 85, 700, 700)

    def turn(bone, deg):
        """Forward is negative, as in Figure.cs."""
        pb = rig.pose.bones[bone]; bpy.context.view_layer.update(); m = pb.matrix.copy(); at = m.to_translation()
        pb.matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(deg), 4, "X") @ Matrix.Translation(-at) @ m; bpy.context.view_layer.update()

    for bone, deg in (("leg_l", 25), ("shin_l", 12), ("leg_r", -27), ("shin_r", 8), ("arm_l", -22), ("fore_l", -28), ("arm_r", 20), ("fore_r", -14)): turn(bone, deg)
    shot("g_walk", (2.6, -2.3, 1.2), (0, 0, .93), 50)
    for pb in rig.pose.bones: pb.matrix_basis.identity()
    for bone, deg in (("arm_l", -35), ("fore_l", -55), ("arm_r", -110), ("fore_r", -40), ("leg_l", -75), ("shin_l", 80), ("leg_r", -70), ("shin_r", 75)): turn(bone, deg)
    shot("g_sit", (2.2, -2.7, 1.3), (0, 0, .95), 50)
    for pb in rig.pose.bones: pb.matrix_basis.identity()
select([rig, man], rig)
bpy.ops.export_scene.fbx(filepath=os.path.join(ART, "Models", "oilman.fbx"), use_selection=True, object_types={"ARMATURE", "MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                         axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", use_tspace=False, add_leaf_bones=False, bake_anim=False, path_mode="STRIP")
say("exported")
