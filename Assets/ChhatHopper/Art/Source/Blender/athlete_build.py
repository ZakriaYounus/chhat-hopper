"""Chhat Hopper - low-poly athlete + jetpack, built from code in Blender (5.x).

Look follows the prop atlas: green kameez with rolled sleeves, white shalwar with rolled cuffs,
dark green wristbands, blue/white sneakers, spiky dark hair. ~1,000 triangles in total.

The body is made of rigid parts whose origins sit on the joints (hips, waist, neck, shoulders, elbows,
knees), parented in a chain. Unity animates the parts by rotating them, so there is no skinning cost.
All parts share ONE material: a 16 x 1 palette texture; every face is UV-mapped onto its colour swatch.

Run inside Blender:  import athlete_build; athlete_build.run(export_dir)
Facing: the athlete faces -Y (Blender front view); the jetpack is on his back (+Y).
"""
import math

import bmesh
import bpy
from mathutils import Vector

PAL = {
    "green": (0.16, 0.52, 0.32), "green_dark": (0.09, 0.34, 0.21), "white": (0.92, 0.92, 0.88),
    "skin": (0.78, 0.52, 0.34), "hair": (0.10, 0.07, 0.05), "shoe": (0.13, 0.33, 0.86),
    "sole": (0.96, 0.96, 0.96), "band": (0.07, 0.26, 0.17), "red": (0.85, 0.14, 0.11),
    "yellow": (1.0, 0.72, 0.08), "metal": (0.45, 0.46, 0.5), "dark": (0.05, 0.05, 0.06),
    "lace": (0.9, 0.2, 0.15), "white_shade": (0.80, 0.80, 0.76), "pink": (0.91, 0.29, 0.54), "gold": (0.95, 0.66, 0.0),
}
NAMES = list(PAL.keys())
COLLECTION = "ChhatHopper_Athlete"


# ------------------------------------------------------------------ palette material
def palette_material():
    img = bpy.data.images.get("AthletePalette") or bpy.data.images.new("AthletePalette", 16, 1, alpha=False)
    px = []
    for n in NAMES:
        px += [c ** (1 / 2.2) for c in PAL[n]] + [1.0]  # stored as sRGB
    img.pixels = px
    img.update()
    mat = bpy.data.materials.get("M_AthletePalette") or bpy.data.materials.new("M_AthletePalette")
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Roughness"].default_value = 0.8
    tex = next((n for n in nt.nodes if n.type == "TEX_IMAGE"), None) or nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    tex.interpolation = "Closest"
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    return mat, img


class Part:
    """Collects low-poly primitives, each with a palette colour, into one mesh object."""

    def __init__(self, col, mat):
        self.collection, self.mat = col, mat
        self.bm = bmesh.new()
        self.tag = self.bm.faces.layers.int.new("swatch")

    def _paint(self, verts, color):
        for f in {f for v in verts for f in v.link_faces}:
            f[self.tag] = NAMES.index(color)

    def cyl(self, x, y, z0, z1, r0, r1, color, segs=8, sx=1.0, sy=1.0):
        """Tapered cylinder along Z from z0 (radius r0) to z1 (radius r1); works in both directions."""
        lo, hi = (z0, z1) if z1 > z0 else (z1, z0)
        rlo, rhi = (r0, r1) if z1 > z0 else (r1, r0)
        ret = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=segs, radius1=rlo, radius2=rhi, depth=hi - lo)
        for v in ret["verts"]:
            v.co.x *= sx
            v.co.y *= sy
            v.co += Vector((x, y, (lo + hi) / 2))
        self._paint(ret["verts"], color)

    def box(self, center, size, color, taper_top=1.0):
        ret = bmesh.ops.create_cube(self.bm, size=1.0)
        for v in ret["verts"]:
            k = taper_top if v.co.z > 0 else 1.0
            v.co = Vector((v.co.x * size[0] * k, v.co.y * size[1] * k, v.co.z * size[2])) + Vector(center)
        self._paint(ret["verts"], color)

    def cone(self, base, tip, r, color, segs=4):
        """A spike from base point to tip point (hair)."""
        d = Vector(tip) - Vector(base)
        ret = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=segs, radius1=r, radius2=0.0, depth=d.length)
        rot = Vector((0, 0, 1)).rotation_difference(d.normalized()).to_matrix()
        for v in ret["verts"]:
            v.co = rot @ (v.co + Vector((0, 0, d.length / 2))) + Vector(base)
        self._paint(ret["verts"], color)

    def sphere(self, center, r, color, u=8, vseg=6, scale=(1, 1, 1), keep_above=None):
        ret = bmesh.ops.create_uvsphere(self.bm, u_segments=u, v_segments=vseg, radius=r)
        verts = ret["verts"]
        if keep_above is not None:
            bmesh.ops.delete(self.bm, geom=[v for v in verts if v.co.z < keep_above * r - 1e-4], context="VERTS")
            verts = [v for v in verts if v.is_valid]
        for v in verts:
            v.co = Vector((v.co.x * scale[0], v.co.y * scale[1], v.co.z * scale[2])) + Vector(center)
        self._paint(verts, color)

    def build(self, name, pivot):
        uv = self.bm.loops.layers.uv.verify()
        for f in self.bm.faces:
            f.smooth = False
            u = ((f[self.tag] + 0.5) / 16.0, 0.5)
            for loop in f.loops:
                loop[uv].uv = u
        bmesh.ops.remove_doubles(self.bm, verts=self.bm.verts, dist=1e-5)
        for v in self.bm.verts:
            v.co -= Vector(pivot)
        me = bpy.data.meshes.new(name)
        self.bm.to_mesh(me)
        self.bm.free()
        me.materials.append(self.mat)
        ob = bpy.data.objects.new(name, me)
        ob.location = pivot
        self.collection.objects.link(ob)
        return ob


def set_parent(child, par):
    # Plain local offsets (no parent-inverse matrix), so Unity gets clean joint transforms.
    bpy.context.view_layer.update()
    world = child.matrix_world.copy()
    child.parent = par
    child.matrix_parent_inverse.identity()
    bpy.context.view_layer.update()
    child.matrix_world = world


# ------------------------------------------------------------------ the athlete
def build_athlete(col, mat):
    P = lambda: Part(col, mat)
    parts = {}

    # Hips (root): shalwar seat + the kameez skirt below the waist (moves with the hips, legs swing under it)
    p = P()
    p.cyl(0, 0, 0.84, 0.96, 0.15, 0.165, "white", 8, 1.0, 0.75)
    p.cyl(0, 0, 0.96, 0.56, 0.175, 0.245, "green", 8, 1.0, 0.72)          # skirt flares out to the knee
    p.cyl(0, 0, 0.58, 0.56, 0.25, 0.25, "green_dark", 8, 1.0, 0.73)       # hem
    parts["Hips"] = p.build("Hips", (0, 0, 0.94))

    # Chest: kameez top, collar, buttons, (jetpack mounts on its back)
    p = P()
    p.cyl(0, 0, 0.94, 1.40, 0.175, 0.205, "green", 8, 1.0, 0.68)
    p.cyl(0, 0, 1.40, 1.45, 0.205, 0.10, "green", 8, 1.0, 0.68)            # shoulders slope
    p.cyl(0, 0, 1.44, 1.50, 0.075, 0.07, "green_dark", 8)                   # band collar
    for i in range(3):
        p.box((0, -0.138, 1.36 - i * 0.08), (0.02, 0.01, 0.02), "green_dark")
    parts["Chest"] = p.build("Chest", (0, 0, 0.94))

    # Head: neck, low-poly head, ears, eyes, spiky hair
    p = P()
    p.cyl(0, 0, 1.46, 1.56, 0.05, 0.05, "skin", 6)
    p.sphere((0, 0, 1.66), 0.115, "skin", 8, 6, (0.95, 1.0, 1.12))
    for sx in (-1, 1):
        p.box((sx * 0.112, 0.01, 1.66), (0.03, 0.04, 0.05), "skin")
        p.box((sx * 0.04, -0.105, 1.68), (0.022, 0.01, 0.018), "dark")      # eyes
    p.sphere((0, 0.012, 1.69), 0.126, "hair", 8, 6, (1.0, 1.04, 1.1), keep_above=-0.05)
    for (bx, by, bz, tx, ty, tz) in [(0, 0.02, 1.79, 0.0, 0.03, 1.88), (-0.06, 0.0, 1.78, -0.12, 0.0, 1.85),
                                     (0.06, 0.0, 1.78, 0.12, 0.02, 1.85), (0.0, -0.07, 1.77, 0.02, -0.15, 1.82),
                                     (-0.05, 0.08, 1.76, -0.09, 0.16, 1.80), (0.05, 0.08, 1.76, 0.10, 0.16, 1.79),
                                     (0.0, 0.1, 1.72, 0.0, 0.19, 1.70)]:
        p.cone((bx, by, bz), (tx, ty, tz), 0.045, "hair", 4)
    parts["Head"] = p.build("Head", (0, 0, 1.47))

    for side, sx in (("L", 1), ("R", -1)):
        x = sx * 0.235
        # Upper arm: green sleeve with a rolled cuff
        p = P()
        p.cyl(x, 0, 1.42, 1.17, 0.068, 0.062, "green", 6)
        p.cyl(x, 0, 1.19, 1.13, 0.074, 0.074, "green_dark", 6)
        parts["UpperArm." + side] = p.build("UpperArm." + side, (x, 0, 1.42))
        # Forearm: skin, wristband, fist
        p = P()
        p.cyl(x, 0, 1.14, 0.95, 0.046, 0.04, "skin", 6)
        p.cyl(x, 0, 0.97, 0.92, 0.052, 0.052, "band", 6)
        p.box((x, -0.005, 0.87), (0.06, 0.075, 0.09), "skin", 0.95)
        parts["Forearm." + side] = p.build("Forearm." + side, (x, 0, 1.14))
        # Thigh: shalwar (mostly under the kameez)
        lx = sx * 0.09
        p = P()
        p.cyl(lx, 0, 0.92, 0.50, 0.085, 0.074, "white", 6)
        parts["Thigh." + side] = p.build("Thigh." + side, (lx, 0, 0.90))
        # Shin: shalwar, rolled cuff, ankle, sneaker
        p = P()
        p.cyl(lx, 0, 0.51, 0.22, 0.074, 0.062, "white", 6)
        p.cyl(lx, 0, 0.25, 0.18, 0.08, 0.08, "white_shade", 6)                # rolled cuff
        p.cyl(lx, 0, 0.19, 0.10, 0.04, 0.042, "skin", 6)
        p.box((lx, -0.035, 0.065), (0.105, 0.25, 0.1), "shoe", 0.85)          # sneaker upper
        p.box((lx, -0.035, 0.012), (0.115, 0.26, 0.026), "sole")              # white sole
        p.box((lx, -0.10, 0.10), (0.06, 0.07, 0.012), "lace")                # laces
        parts["Shin." + side] = p.build("Shin." + side, (lx, 0, 0.51))

    # Hierarchy: Hips > Chest > Head / UpperArm > Forearm ; Hips > Thigh > Shin
    set_parent(parts["Chest"], parts["Hips"])
    set_parent(parts["Head"], parts["Chest"])
    for side in ("L", "R"):
        set_parent(parts["UpperArm." + side], parts["Chest"])
        set_parent(parts["Forearm." + side], parts["UpperArm." + side])
        set_parent(parts["Thigh." + side], parts["Hips"])
        set_parent(parts["Shin." + side], parts["Thigh." + side])
    root = parts["Hips"]
    root.name = "Athlete"
    return root, parts


def build_jetpack(col, mat):
    p = Part(col, mat)
    for sx, c in ((-1, "red"), (1, "yellow")):
        x = sx * 0.095
        p.cyl(x, 0.21, 1.02, 1.40, 0.085, 0.085, c, 10)                      # tank
        p.cyl(x, 0.21, 1.40, 1.45, 0.085, 0.04, c, 10)                       # dome top
        p.cyl(x, 0.21, 1.45, 1.49, 0.025, 0.025, "metal", 6)                 # valve
        p.cyl(x, 0.21, 1.10, 1.06, 0.088, 0.088, "metal", 10)                # band
        p.cyl(x, 0.21, 1.02, 0.94, 0.04, 0.06, "dark", 8)                    # nozzle
    p.box((0, 0.155, 1.22), (0.26, 0.04, 0.3), "metal")                     # back plate
    p.box((0, 0.21, 1.30), (0.08, 0.06, 0.04), "gold")                      # little badge
    for sx in (-1, 1):
        p.box((sx * 0.11, 0.0, 1.43), (0.035, 0.26, 0.025), "dark")          # shoulder straps
    return p.build("Jetpack", (0, 0.14, 1.2))


def tris_of(ob):
    return sum(len(poly.vertices) - 2 for poly in ob.data.polygons)


def run(export_dir=None):
    col = bpy.data.collections.get(COLLECTION)
    if col is None:
        col = bpy.data.collections.new(COLLECTION)
        bpy.context.scene.collection.children.link(col)
    for ob in list(col.objects):
        bpy.data.objects.remove(ob, do_unlink=True)
    mat, img = palette_material()
    root, parts = build_athlete(col, mat)
    jet = build_jetpack(col, mat)
    jet.location.x = 1.0  # shown beside the athlete in Blender; Unity attaches it to the chest
    report = {"parts": {ob.name: tris_of(ob) for ob in col.objects}}
    report["total_tris"] = sum(report["parts"].values())
    if export_dir:
        import os
        os.makedirs(export_dir, exist_ok=True)
        img.filepath_raw = os.path.join(export_dir, "AthletePalette.png")
        img.file_format = "PNG"
        img.save()
        for name, objs in (("Athlete.fbx", [o for o in col.objects if o.name != "Jetpack"]), ("Jetpack.fbx", [jet])):
            bpy.ops.object.select_all(action="DESELECT")
            for o in objs:
                o.hide_set(False)
                o.select_set(True)
            bpy.context.view_layer.objects.active = objs[0]
            saved = jet.location.copy()
            if name == "Jetpack.fbx":
                jet.location = (0, 0.14, 1.2)
            bpy.ops.export_scene.fbx(filepath=os.path.join(export_dir, name), use_selection=True, object_types={"MESH"},
                                     apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                                     mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False, path_mode="COPY")
            jet.location = saved
        report["exported"] = export_dir
    return report
