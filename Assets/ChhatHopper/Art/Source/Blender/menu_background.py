"""Chhat Hopper - main menu background, rendered in Blender (EEVEE).

Golden-hour view from a Lahore rooftop on Basant day: brick havelis with water tanks, a red-sandstone
mosque with white domes on the horizon, the low sun, haze, and the sky full of kites.
Portrait 1200 x 2400: open sky at the top for the logo, the rooftop at the bottom behind the buttons.

Run headless:  blender -b --factory-startup -P menu_background.py -- <wall_texture.png> <out.png> [samples]
"""
import math
import random
import sys

import bmesh
import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
WALL_TEX = argv[0] if len(argv) > 0 else ""
OUT = argv[1] if len(argv) > 1 else "//menu_bg.png"
SAMPLES = int(argv[2]) if len(argv) > 2 else 64
rng = random.Random(11)

scene = bpy.context.scene
for ob in list(bpy.data.objects):
    bpy.data.objects.remove(ob, do_unlink=True)


# ------------------------------------------------------------------ materials
def principled(name, color, rough=0.7, metal=0.0, emission=None, strength=0.0):
    m = bpy.data.materials.new(name)
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (*color, 1)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    if emission:
        bsdf.inputs["Emission Color"].default_value = (*emission, 1)
        bsdf.inputs["Emission Strength"].default_value = strength
    return m


def brick_material(name, tint):
    """Haveli brick + window texture, box-projected in world space so every building keeps the same brick size."""
    m = bpy.data.materials.new(name)
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Roughness"].default_value = 0.85
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    mapping = nt.nodes.new("ShaderNodeMapping")
    mapping.inputs["Scale"].default_value = (0.25, 0.25, 0.125)  # tile = 4 m wide, 8 m tall
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.projection = "BOX"
    tex.projection_blend = 0.15
    if WALL_TEX:
        tex.image = bpy.data.images.load(WALL_TEX)
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    mix.inputs["Factor"].default_value = 1.0
    mix.inputs["B"].default_value = (*tint, 1)
    nt.links.new(geo.outputs["Position"], mapping.inputs["Vector"])
    nt.links.new(mapping.outputs["Vector"], tex.inputs["Vector"])
    nt.links.new(tex.outputs["Color"], mix.inputs["A"])
    nt.links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
    return m


bricks = [brick_material(f"Brick{i}", t) for i, t in enumerate([(1, 1, 1), (1, 0.9, 0.82), (0.92, 0.8, 0.72), (1, 0.96, 0.9)])]
plaster = [principled(f"Plaster{i}", c, 0.9) for i, c in enumerate([(0.86, 0.66, 0.46), (0.78, 0.55, 0.38), (0.9, 0.78, 0.6), (0.74, 0.5, 0.36)])]
tank_mat = principled("TankBlack", (0.025, 0.025, 0.03), 0.35)
sandstone = principled("Sandstone", (0.62, 0.22, 0.12), 0.8)
marble = principled("Marble", (0.95, 0.93, 0.88), 0.35)
gold = principled("Gold", (1.0, 0.7, 0.2), 0.25, 1.0)
street = principled("Street", (0.12, 0.09, 0.08), 1.0)
string_mat = principled("String", (1, 0.95, 0.85), 0.5, emission=(1, 0.95, 0.85), strength=0.6)
kite_palette = [(0.91, 0.12, 0.45), (1.0, 0.72, 0.0), (0.1, 0.62, 0.32), (0.12, 0.45, 0.95), (1.0, 0.38, 0.05),
                (0.55, 0.15, 0.75), (0.95, 0.15, 0.15), (0.0, 0.75, 0.8)]
kite_mats = [principled(f"Kite{i}", c, 0.45, emission=c, strength=0.9) for i, c in enumerate(kite_palette)]
cloth_mats = [principled(f"Cloth{i}", c, 0.8) for i, c in enumerate(kite_palette)]


# ------------------------------------------------------------------ geometry helpers
def link(ob):
    scene.collection.objects.link(ob)
    return ob


def box(name, center, size, mat):
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
    bm.to_mesh(me)
    bm.free()
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    ob.location = center
    return link(ob)


def cylinder(name, center, radius, depth, mat, segs=24, cap_scale=1.0):
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=segs, radius1=radius, radius2=radius * cap_scale, depth=depth)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = True
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    ob.location = center
    return link(ob)


def dome(name, center, radius, mat):
    """Mughal onion dome: a sphere pinched to a point at the top."""
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=32, v_segments=20, radius=radius)
    for v in bm.verts:
        if v.co.z > 0:
            t = v.co.z / radius
            k = 1.0 - 0.75 * t ** 2.2
            v.co.x *= k
            v.co.y *= k
            v.co.z *= 1.35
        else:
            v.co.z *= 0.6
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = True
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    ob.location = center
    link(ob)
    cylinder(name + "_finial", (center[0], center[1], center[2] + radius * 1.4), radius * 0.06, radius * 0.5, gold, 8)
    return ob


def curve_line(name, points, radius, mat):
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = radius
    cu.bevel_resolution = 1
    sp = cu.splines.new("POLY")
    sp.points.add(len(points) - 1)
    for i, p in enumerate(points):
        sp.points[i].co = (*p, 1)
    cu.materials.append(mat)
    return link(bpy.data.objects.new(name, cu))


def sag(a, b, n=14, amount=1.0):
    pts = []
    for i in range(n):
        t = i / (n - 1)
        p = Vector(a).lerp(Vector(b), t)
        p.z -= math.sin(t * math.pi) * amount
        pts.append(tuple(p))
    return pts


def kite(name, center, size, mats, yaw=0.0, roll=0.0):
    """A patang: diamond of four coloured triangles, a stick cross, and a tail."""
    me = bpy.data.meshes.new(name)
    w, h = 0.75 * size, 1.0 * size
    verts = [(0, 0, h), (w, 0, 0.15 * size), (0, 0, -h * 0.85), (-w, 0, 0.15 * size), (0, 0, 0.15 * size)]
    faces = [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)]
    me.from_pydata(verts, [], faces)
    me.materials.append(mats[0])
    me.materials.append(mats[1])
    for i, p in enumerate(me.polygons):
        p.material_index = 0 if i % 2 == 0 else 1
    ob = link(bpy.data.objects.new(name, me))
    ob.location = center
    ob.rotation_euler = (math.radians(rng.uniform(-8, 8)), math.radians(roll), math.radians(yaw))
    tail = cylinder(name + "_tail", (0, 0, -h * 1.15), 0.18 * size, 0.45 * size, mats[1], 3, 0.05)
    tail.parent = ob
    tail.rotation_euler = (math.pi, 0, 0)
    return ob


# ------------------------------------------------------------------ the city
box("Street", (0, 120, -0.5), (500, 500, 1), street)
roofs = []  # (x, y, top) of roof centres, for kite strings and tanks
for gy in range(0, 30):
    y = 14 + gy * 7.5 + rng.uniform(-2, 2)
    row_w = 18 + gy * 6
    x = -row_w
    while x < row_w:
        w = rng.uniform(5, 11)
        d = rng.uniform(5, 8)
        top = rng.uniform(6, 15) + min(gy, 8) * 0.25
        cx = x + w / 2
        if not (abs(cx) < 6 and gy < 2):  # keep a little gap in front of the camera
            mat = rng.choice(bricks)
            box(f"Haveli_{gy}_{int(x)}", (cx, y, top / 2), (w, d, top), mat)
            cap = rng.choice(plaster)
            box(f"Roof_{gy}_{int(x)}", (cx, y, top + 0.06), (w + 0.15, d + 0.15, 0.12), cap)
            # parapet
            for sx, sy, sw, sd in ((0, d / 2, w, 0.25), (0, -d / 2, w, 0.25), (w / 2, 0, 0.25, d), (-w / 2, 0, 0.25, d)):
                box("Parapet", (cx + sx, y + sy, top + 0.45), (sw, sd, 0.8), cap)
            if gy < 18 and rng.random() < 0.55:
                tx, ty = cx + rng.uniform(-w / 3, w / 3), y + rng.uniform(-d / 3, d / 3)
                cylinder("Tank", (tx, ty, top + 1.0), rng.uniform(0.55, 0.8), 1.6, tank_mat)
                cylinder("TankLid", (tx, ty, top + 1.85), 0.25, 0.2, tank_mat)
            roofs.append((cx, y, top))
        x += w + rng.uniform(0.3, 2.0)

# ------------------------------------------------------------------ mosque on the horizon (Badshahi-style)
MX, MY = 18, 260
box("MosqueBase", (MX, MY, 6), (90, 30, 12), sandstone)
box("MosqueHall", (MX, MY + 4, 20), (64, 18, 20), sandstone)
box("MosqueArch", (MX, MY - 5.2, 24), (18, 1, 22), principled("Arch", (0.45, 0.13, 0.08), 0.9))
for dx, r in ((-19, 6.5), (0, 9), (19, 6.5)):
    cylinder("Drum", (MX + dx, MY + 4, 31 + (2 if r > 7 else 0)), r * 0.9, 4, marble, 32)
    dome("Dome", (MX + dx, MY + 4, 35 + (2 if r > 7 else 0) + r * 0.4), r, marble)
for dx in (-48, 48):
    for dy in (-15, 15):
        cylinder("Minaret", (MX + dx, MY + dy, 26), 2.6, 52, sandstone, 8, 0.82)
        cylinder("Gallery", (MX + dx, MY + dy, 38), 3.4, 1.0, marble, 8)
        cylinder("Chhatri", (MX + dx, MY + dy, 54), 2.6, 3.0, marble, 8)
        dome("MinaretDome", (MX + dx, MY + dy, 56.5), 2.4, marble)

# ------------------------------------------------------------------ our rooftop (foreground)
roof_top = 12.0
box("OurHouse", (0, 0, roof_top / 2), (14, 16, roof_top), bricks[1])
box("OurFloor", (0, 0, roof_top + 0.05), (14.2, 16.2, 0.1), principled("Floor", (0.55, 0.28, 0.18), 0.9))
pot = principled("Pot", (0.62, 0.28, 0.14), 0.8)
leaf = principled("Leaf", (0.12, 0.45, 0.12), 0.7)
for px in (-2.6, 0.9, 4.9):
    cylinder("Pot", (px, 7.6, roof_top + 1.4), 0.32, 0.5, pot, 16, 0.75)
    for k in range(7):
        me = bpy.data.meshes.new("Leaf")
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=2, radius=rng.uniform(0.16, 0.26))
        bm.to_mesh(me)
        bm.free()
        for poly in me.polygons:
            poly.use_smooth = True
        me.materials.append(leaf)
        lf = link(bpy.data.objects.new("Leaf", me))
        lf.location = (px + rng.uniform(-0.22, 0.22), 7.6 + rng.uniform(-0.12, 0.12), roof_top + 1.75 + rng.uniform(0, 0.35))
cylinder("Charkhi", (-1.0, 7.6, roof_top + 1.38), 0.22, 0.45, principled("Spool", (0.85, 0.15, 0.15), 0.5), 12)
cylinder("CharkhiThread", (-1.0, 7.6, roof_top + 1.38), 0.17, 0.3, principled("Thread", (1.0, 0.9, 0.6), 0.4), 12)
box("OurParapetFront", (0, 7.6, roof_top + 0.55), (14.2, 0.45, 1.1), principled("ParapetPlaster", (0.7, 0.36, 0.24), 0.85))
box("OurParapetLeft", (-6.9, 3, roof_top + 0.55), (0.45, 10, 1.1), principled("Parapet2", (0.8, 0.55, 0.37), 0.9))
for i in range(9):  # jali (pierced screen) blocks on the parapet
    box("Jali", (-5.6 + i * 1.4, 7.6, roof_top + 1.25), (0.9, 0.5, 0.3), plaster[2])
cylinder("OurTank", (-4.8, 4.8, roof_top + 1.45), 1.05, 2.6, tank_mat, 32)
cylinder("OurTankLid", (-4.8, 4.8, roof_top + 2.85), 0.35, 0.25, tank_mat)
box("TankStandA", (-4.8, 4.8, roof_top + 0.1), (2.4, 2.4, 0.2), principled("Iron", (0.15, 0.15, 0.17), 0.5, 0.8))
# clothesline with laundry on the right
for px in (2.2, 6.4):
    cylinder("Pole", (px, 5.6, roof_top + 1.3), 0.05, 2.6, principled("Wood", (0.35, 0.22, 0.12), 0.8), 8)
curve_line("Line", sag((2.2, 5.6, roof_top + 2.5), (6.4, 5.6, roof_top + 2.5), 10, 0.15), 0.012, string_mat)
for i in range(5):
    x = 2.6 + i * 0.75
    box("Cloth", (x, 5.6, roof_top + 2.05 - 0.15 * math.sin((i + 0.5) / 5 * math.pi)), (0.6, 0.04, 0.8 + rng.uniform(-0.1, 0.2)), cloth_mats[i])
# bunting across the top of the frame
flags_a, flags_b = Vector((-9, 9, roof_top + 9.5)), Vector((10, 12, roof_top + 8.0))
pts = sag(flags_a, flags_b, 24, 1.6)
curve_line("BuntingLine", pts, 0.015, string_mat)
for i, p in enumerate(pts[1:-1]):
    me = bpy.data.meshes.new("Flag")
    me.from_pydata([(-0.3, 0, 0), (0.3, 0, 0), (0, 0, -0.7)], [], [(0, 1, 2)])
    me.materials.append(kite_mats[i % len(kite_mats)])
    f = link(bpy.data.objects.new("Flag", me))
    f.location = p

# ------------------------------------------------------------------ kites
for i in range(70):
    near = i < 8
    y = rng.uniform(20, 55) if near else rng.uniform(40, 230)
    x = rng.uniform(-0.55, 0.55) * (y * 0.9 + 10)
    z = roof_top + rng.uniform(6, 14) + y * rng.uniform(0.12, 0.3)
    size = rng.uniform(1.3, 2.0) if near else rng.uniform(1.0, 1.8)
    a, b = rng.sample(kite_mats, 2)
    k = kite(f"Kite{i}", (x, y, z), size, [a, b], yaw=rng.uniform(-25, 25), roll=rng.uniform(-25, 25))
    if roofs and (near or rng.random() < 0.35):
        rx, ry, rt = min(roofs, key=lambda r: abs(r[0] - x * 0.7) + abs(r[1] - (y - 15)))
        curve_line(f"KiteString{i}", sag((x, y, z - size * 0.6), (rx, ry, rt + 1.5), 16, (z - rt) * 0.08), 0.02 if near else 0.03, string_mat)

# birds
for i in range(9):
    me = bpy.data.meshes.new("Bird")
    me.from_pydata([(-0.5, 0, 0.15), (0, 0, 0), (0.5, 0, 0.15), (0, 0, -0.05)], [], [(0, 1, 3), (1, 2, 3)])
    me.materials.append(principled("BirdMat", (0.08, 0.06, 0.08), 0.9))
    b = link(bpy.data.objects.new("Bird", me))
    b.location = (rng.uniform(-30, 40), rng.uniform(80, 160), rng.uniform(45, 70))
    b.scale = (2.2, 2.2, 2.2)

# ------------------------------------------------------------------ light, sky, haze
world = bpy.data.worlds.new("Sky")
scene.world = world
wn = world.node_tree
bg = next(n for n in wn.nodes if n.type == "BACKGROUND")
SUN_ELEV, SUN_ROT = math.radians(7.0), math.radians(-12.0)  # low sun, slightly left of the mosque
coord = wn.nodes.new("ShaderNodeTexCoord")
sep = wn.nodes.new("ShaderNodeSeparateXYZ")
ramp = wn.nodes.new("ShaderNodeValToRGB")
els = ramp.color_ramp.elements
stops = [(0.0, (0.9, 0.45, 0.22)), (0.5, (1.0, 0.58, 0.22)), (0.535, (1.0, 0.48, 0.3)), (0.6, (0.92, 0.42, 0.48)),
         (0.7, (0.38, 0.42, 0.82)), (1.0, (0.06, 0.14, 0.42))]
els[0].position, els[0].color = stops[0][0], (*stops[0][1], 1)
els[1].position, els[1].color = stops[-1][0], (*stops[-1][1], 1)
for pos, col in stops[1:-1]:
    e = els.new(pos)
    e.color = (*col, 1)
mapz = wn.nodes.new("ShaderNodeMapRange")
mapz.inputs["From Min"].default_value = -1.0
mapz.inputs["From Max"].default_value = 1.0
wn.links.new(coord.outputs["Generated"], sep.inputs["Vector"])
wn.links.new(sep.outputs["Z"], mapz.inputs["Value"])
wn.links.new(mapz.outputs["Result"], ramp.inputs["Fac"])
wn.links.new(ramp.outputs["Color"], bg.inputs["Color"])
bg.inputs["Strength"].default_value = 1.0

sun_data = bpy.data.lights.new("Sun", "SUN")
sun_data.energy = 4.2
sun_data.color = (1.0, 0.72, 0.45)
sun_data.angle = math.radians(1.5)
sun = link(bpy.data.objects.new("Sun", sun_data))
sun.rotation_euler = (math.pi / 2 - SUN_ELEV, 0, math.pi - SUN_ROT)

sun_dir = Vector((math.sin(-SUN_ROT) * -1, math.cos(SUN_ROT), math.tan(SUN_ELEV))).normalized()
glow_mat = principled("SunGlow", (1, 0.8, 0.5), 1.0, emission=(1.0, 0.78, 0.45), strength=25.0)
cam_pos = Vector((0.3, 3.0, 13.4))
disc = link(bpy.data.objects.new("SunDisc", bpy.data.meshes.new("SunDisc")))
bm = bmesh.new()
bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=12, radius=9)
bm.to_mesh(disc.data)
bm.free()
disc.data.materials.append(glow_mat)
disc.location = cam_pos + Vector((-0.42, 1, 0.05)).normalized() * 700

fill = bpy.data.lights.new("SkyFill", "SUN")
fill.energy = 0.5
fill.color = (0.55, 0.65, 1.0)
fl = link(bpy.data.objects.new("SkyFill", fill))
fl.rotation_euler = (math.radians(35), 0, math.radians(20))

# warm haze (aerial perspective) in a big volume
haze = box("Haze", (0, 150, 40), (600, 340, 90), principled("HazeDummy", (1, 1, 1)))
haze_mat = bpy.data.materials.new("HazeVol")
hn = haze_mat.node_tree
for n in list(hn.nodes):
    if n.type == "BSDF_PRINCIPLED":
        hn.nodes.remove(n)
vol = hn.nodes.new("ShaderNodeVolumePrincipled")
vol.inputs["Color"].default_value = (1.0, 0.72, 0.5, 1)
vol.inputs["Density"].default_value = 0.0011
out = next(n for n in hn.nodes if n.type == "OUTPUT_MATERIAL")
hn.links.new(vol.outputs["Volume"], out.inputs["Volume"])
haze.data.materials[0] = haze_mat

# ------------------------------------------------------------------ camera and render
cam_data = bpy.data.cameras.new("Cam")
cam_data.lens = 22
cam_data.sensor_fit = "VERTICAL"
cam_data.clip_end = 1200
cam_data.dof.use_dof = True
cam_data.dof.focus_distance = 60
cam_data.dof.aperture_fstop = 5.6
cam = link(bpy.data.objects.new("Cam", cam_data))
cam.location = (0.3, 0.2, roof_top + 2.5)
cam.rotation_euler = (math.radians(94.0), 0, math.radians(-2))
scene.camera = cam

scene.render.resolution_x = 1200
scene.render.resolution_y = 2400
scene.render.resolution_percentage = 100
try:
    scene.render.engine = "BLENDER_EEVEE"
except TypeError:
    scene.render.engine = "BLENDER_EEVEE_NEXT"
ee = scene.eevee
for attr, val in (("taa_render_samples", SAMPLES), ("use_raytracing", True), ("use_shadows", True),
                  ("volumetric_end", 450.0), ("volumetric_tile_size", "4"), ("use_volumetric_shadows", True),
                  ("shadow_ray_count", 2), ("shadow_step_count", 8), ("use_gtao", True)):
    if hasattr(ee, attr):
        try:
            setattr(ee, attr, val)
        except Exception:
            pass
vs = scene.view_settings
for vt in ("Standard", "AgX"):
    try:
        vs.view_transform = vt
        break
    except TypeError:
        continue
for look in ("None",):
    try:
        vs.look = look
        break
    except TypeError:
        continue
vs.exposure = -0.25
scene.render.image_settings.file_format = "PNG"
scene.render.filepath = OUT
print("objects", len(bpy.data.objects), "rendering", OUT)
bpy.ops.render.render(write_still=True)
print("done", OUT)
