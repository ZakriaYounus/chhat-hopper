"""Cuts the atlas athlete (player_back.png) into rig parts, and paints a few helper textures.

Parts keep the full 216x468 canvas so they line up exactly; only the visible pixels differ.
  player_torso   head + kameez + sleeves (everything above the hem, minus forearms)
  player_leg_l / player_leg_r   shalwar legs + shoes, split at the gap between the legs
  player_arm_l / player_arm_r   forearms + hands (pivot at the elbow)
Also writes: blob_shadow.png, T_HaveliWall.png (tiling brick wall with an arched jharokha window),
ui_shine.png (diagonal light streak for buttons).
"""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

props, ui, mats = sys.argv[1], sys.argv[2], sys.argv[3]
src = Image.open(f"{props}/player_back.png").convert("RGBA")
W, H = src.size  # 216 x 468

# The cut-out lost the colour of its transparent pixels when it was scaled, so take the true colours from the
# original prop atlas (same crop as the slicer, scaled x2) and find the small offset that lines it up.
atlas_crop = Image.open(f"{props}/../Source/PropAtlas.png").convert("RGB").crop((238, 866, 350, 1104))
big = np.asarray(atlas_crop.resize((atlas_crop.width * 2, atlas_crop.height * 2), Image.LANCZOS)).astype(np.int32)
spr = np.asarray(src).astype(np.int32)
opaque = spr[:, :, 3] > 250
best = None
for oy in range(0, big.shape[0] - H + 1):
    for ox in range(0, big.shape[1] - W + 1):
        diff = np.abs(big[oy:oy + H, ox:ox + W] - spr[:, :, :3])[opaque].mean()
        if best is None or diff < best[0]:
            best = (diff, ox, oy)
atlas_rgb = big[best[2]:best[2] + H, best[1]:best[1] + W].astype(np.uint8)
print("atlas alignment", best)
a = np.asarray(src).astype(np.int16)

# Remove the cream background trapped between the legs and the ground shadow (not reachable by flood fill).
cream = np.array([248, 238, 224])
dist = np.sqrt(((a[:, :, :3] - cream) ** 2).sum(axis=2))
yy, xx = np.mgrid[0:H, 0:W]
gap = (yy > 446) & (dist < 40)   # ground shadow under the shoes
a[gap, 3] = 0
clean = Image.fromarray(a.astype(np.uint8), "RGBA")


def poly_mask(points):
    m = Image.new("L", (W, H), 0)
    ImageDraw.Draw(m).polygon(points, fill=255)
    return m


def cut(mask):
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    out.paste(clean, (0, 0), mask)
    # keep the original alpha inside the mask
    arr = np.asarray(out).copy()
    arr[:, :, 3] = np.minimum(arr[:, :, 3], np.asarray(clean)[:, :, 3])
    return Image.fromarray(arr, "RGBA")


arm_l = [(4, 206), (64, 206), (64, 290), (4, 290)]
arm_r = [(156, 206), (214, 206), (214, 290), (156, 290)]
leg_l = [(40, 284), (100, 284), (88, 300), (88, 412), (100, 412), (100, 468), (0, 468), (0, 412), (40, 412)]
leg_r = [(110, 284), (182, 284), (182, 412), (216, 412), (216, 468), (135, 468), (135, 412), (123, 412), (123, 300)]

torso_mask = Image.new("L", (W, H), 0)
ImageDraw.Draw(torso_mask).rectangle([0, 0, W, 302], fill=255)
d = ImageDraw.Draw(torso_mask)
d.rectangle([0, 226, 62, 302], fill=0)      # forearms leave the torso below the elbow only,
d.rectangle([158, 226, W, 302], fill=0)    # so the elbow overlaps and the swing never shows a gap
# keep the bit of forearm that sits on top of the kameez (inside the body) in the torso, so no hole appears
d.rectangle([56, 206, 160, 302], fill=255)

parts = {
    "player_torso": cut(torso_mask),
    "player_arm_l": cut(poly_mask(arm_l)),
    "player_arm_r": cut(poly_mask(arm_r)),
    "player_leg_l": cut(poly_mask(leg_l)),
    "player_leg_r": cut(poly_mask(leg_r)),
}
def fill_rows(img, y0, y1):
    """Close holes in a leg: make every pixel between the leftmost and rightmost solid pixel of a row solid.
    The colours are still there (the slicer only zeroed alpha), so this restores the trousers."""
    arr = np.asarray(img).copy()
    src_rgb = atlas_rgb
    left = np.full(H, W); right = np.full(H, -1)
    for y in range(y0, y1):
        solid = np.where(arr[y, :, 3] > 128)[0]
        if len(solid) > 1:
            left[y], right[y] = solid[0], solid[-1]
    for y in range(y0, y1):
        # smooth the outline over +-14 rows so bites in the edge are filled too
        lo, hi = max(y0, y - 14), min(y1, y + 15)
        l, r = left[lo:hi].min(), right[lo:hi].max()
        if r > l:
            arr[y, l:r + 1, :3] = src_rgb[y, l:r + 1]
            arr[y, l:r + 1, 3] = 255
    return Image.fromarray(arr, "RGBA")


parts["player_leg_l"] = fill_rows(parts["player_leg_l"], 296, 405)
parts["player_leg_r"] = fill_rows(parts["player_leg_r"], 296, 405)

for name, img in parts.items():
    img.save(f"{props}/{name}.png")
    print(name, img.getbbox())

# ---------------------------------------------------------------- blob shadow
s = 128
sh = Image.new("L", (s, s), 0)
ImageDraw.Draw(sh).ellipse([10, 10, s - 10, s - 10], fill=200)
sh = sh.filter(ImageFilter.GaussianBlur(12))
shadow = Image.new("RGBA", (s, s), (20, 10, 30, 0))
shadow.putalpha(sh)
shadow.save(f"{props}/blob_shadow.png")

# ---------------------------------------------------------------- haveli brick wall (4 m wide x 8 m tall tile)
TW, TH = 512, 1024
rng = np.random.default_rng(7)
wall = Image.new("RGB", (TW, TH), (178, 98, 58))
dw = ImageDraw.Draw(wall)
brick_h, brick_w = 32, 96
for row in range(TH // brick_h):
    y = row * brick_h
    off = (brick_w // 2) if row % 2 else 0
    for x in range(-brick_w, TW + brick_w, brick_w):
        base = np.array([190, 104, 60]) + rng.integers(-22, 22, 3)
        base = np.clip(base, 0, 255)
        dw.rectangle([x + off + 2, y + 2, x + off + brick_w - 3, y + brick_h - 3], fill=tuple(int(v) for v in base))
# mortar lines are the gaps (darker sand colour underneath)
mortar = Image.new("RGB", (TW, TH), (214, 178, 136))
mask = Image.new("L", (TW, TH), 0)
dm = ImageDraw.Draw(mask)
for row in range(TH // brick_h):
    y = row * brick_h
    off = (brick_w // 2) if row % 2 else 0
    for x in range(-brick_w, TW + brick_w, brick_w):
        dm.rectangle([x + off + 2, y + 2, x + off + brick_w - 3, y + brick_h - 3], fill=255)
wall = Image.composite(wall, mortar, mask)
dw = ImageDraw.Draw(wall)
# sandstone band and an arched jharokha window near the top of the tile
dw.rectangle([0, 40, TW, 70], fill=(226, 190, 140))
dw.rectangle([0, 70, TW, 78], fill=(150, 90, 52))
cx, top, ww, wh = TW // 2, 140, 200, 300
dw.rectangle([cx - ww // 2 - 22, top + 40, cx + ww // 2 + 22, top + wh + 30], fill=(226, 190, 140))      # stone frame
dw.pieslice([cx - ww // 2 - 22, top - 60, cx + ww // 2 + 22, top + 140], 180, 360, fill=(226, 190, 140))
dw.rectangle([cx - ww // 2, top + 40, cx + ww // 2, top + wh], fill=(44, 30, 36))                    # opening
dw.pieslice([cx - ww // 2, top - 40, cx + ww // 2, top + 120], 180, 360, fill=(44, 30, 36))
for i in range(1, 4):                                                                                 # wooden lattice
    x = cx - ww // 2 + i * ww // 4
    dw.line([(x, top), (x, top + wh)], fill=(120, 70, 40), width=6)
dw.line([(cx - ww // 2, top + wh // 2 + 20), (cx + ww // 2, top + wh // 2 + 20)], fill=(120, 70, 40), width=6)
dw.rectangle([cx - ww // 2 - 34, top + wh + 30, cx + ww // 2 + 34, top + wh + 52], fill=(200, 160, 110))  # sill
# soft dirt towards the bottom
grad = Image.linear_gradient("L").resize((TW, TH))
dirt = Image.new("RGB", (TW, TH), (90, 55, 40))
wall = Image.composite(dirt, wall, grad.point(lambda v: int(v * 0.25)))
wall.save(f"{mats}/T_HaveliWall.png")

# ---------------------------------------------------------------- button shine
shine = Image.new("RGBA", (128, 256), (255, 255, 255, 0))
g = np.zeros((256, 128), np.float32)
for x in range(128):
    g[:, x] = max(0.0, 1.0 - abs(x - 64) / 64.0) ** 2
alpha = Image.fromarray((g * 170).astype(np.uint8), "L")
shine.putalpha(alpha)
shine.save(f"{ui}/ui_shine.png")
print("done")
