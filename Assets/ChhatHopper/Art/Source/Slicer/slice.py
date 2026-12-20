"""Cuts the Chhat Hopper UI atlas into separate transparent PNG sprites.

modes:
  rect   - plain crop (paintings / backgrounds)
  key    - remove the flat background around the element (flood fill from the crop border)
  round  - rounded-rectangle mask (buttons sitting on busy art)
  circle - circular mask
'blank' rects are painted with the colour around them, to remove baked placeholder text/numbers.
'erase' rects are painted with the background colour before keying (labels of the atlas sheet).
"""
import json, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage

SRC, OUT, SPEC = sys.argv[1], sys.argv[2], sys.argv[3]
atlas = Image.open(SRC).convert("RGB")
spec = json.load(open(SPEC))


def border_median(arr):
    b = np.concatenate([arr[0], arr[-1], arr[:, 0], arr[:, -1]])
    return np.median(b, axis=0)


def blank(img, box, ox, oy):
    """Fill box with the median colour of a 3px ring around it."""
    x0, y0, x1, y1 = box[0] - ox, box[1] - oy, box[2] - ox, box[3] - oy
    a = np.asarray(img).astype(np.float32)
    ring = np.concatenate([
        a[max(y0 - 3, 0):y0, x0:x1].reshape(-1, 3),
        a[y1:y1 + 3, x0:x1].reshape(-1, 3),
        a[y0:y1, max(x0 - 3, 0):x0].reshape(-1, 3),
        a[y0:y1, x1:x1 + 3].reshape(-1, 3)])
    col = tuple(int(v) for v in np.median(ring, axis=0))
    patch = Image.new("RGB", (x1 - x0, y1 - y0), col)
    # soft edge so the patch blends into gradients
    mask = Image.new("L", patch.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle([2, 2, patch.size[0] - 3, patch.size[1] - 3], 6, fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(2))
    img.paste(patch, (x0, y0), mask)


def key(img, tol):
    a = np.asarray(img).astype(np.float32)
    ref = border_median(a)
    dist = np.sqrt(((a - ref) ** 2).sum(axis=2))
    close = dist < tol
    lab, n = ndimage.label(close)
    border_labels = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    bg = np.isin(lab, list(border_labels))
    # small holes of background colour fully inside the element stay opaque
    alpha = np.where(bg, 0, 255).astype(np.uint8)
    # soften the edge: pixels next to the background that are fairly close to it become half transparent
    near = ndimage.binary_dilation(bg, iterations=1) & ~bg
    soft = near & (dist < tol * 1.8)
    alpha[soft] = 110
    alpha = np.asarray(Image.fromarray(alpha).filter(ImageFilter.GaussianBlur(0.6)))
    rgba = np.dstack([np.asarray(img), alpha])
    return Image.fromarray(rgba, "RGBA")


def mask_shape(img, shape, radius):
    w, h = img.size
    m = Image.new("L", (w * 4, h * 4), 0)
    d = ImageDraw.Draw(m)
    if shape == "circle":
        d.ellipse([2, 2, w * 4 - 3, h * 4 - 3], fill=255)
    else:
        d.rounded_rectangle([2, 2, w * 4 - 3, h * 4 - 3], radius * 4, fill=255)
    m = m.resize((w, h), Image.LANCZOS)
    out = img.convert("RGBA")
    out.putalpha(m)
    return out


meta = []
for item in spec:
    name, mode = item["name"], item["mode"]
    x0, y0, x1, y1 = item["box"]
    img = atlas.crop((x0, y0, x1, y1)).copy()
    a = np.asarray(img)
    bgcol = tuple(int(v) for v in border_median(a.astype(np.float32)))
    for e in item.get("erase", []):
        ImageDraw.Draw(img).rectangle([e[0] - x0, e[1] - y0, e[2] - x0 - 1, e[3] - y0 - 1], fill=bgcol)
    for b in item.get("blank", []):
        blank(img, b, x0, y0)
    if mode == "key":
        out = key(img, item.get("tol", 42))
    elif mode in ("round", "circle"):
        out = mask_shape(img, mode, item.get("r", 10))
    else:
        out = img.convert("RGBA")
    ox, oy = x0, y0
    if mode != "rect":
        bbox = out.getchannel("A").getbbox()
        if bbox:
            out = out.crop(bbox)
            ox, oy = x0 + bbox[0], y0 + bbox[1]
    meta.append({"name": name, "x": ox, "y": oy, "w": out.width, "h": out.height})
    scale = item.get("scale", 2)
    if scale != 1:
        out = out.resize((out.width * scale, out.height * scale), Image.LANCZOS)
    out.save(f"{OUT}/{name}.png")
    print(name, out.size)

if len(sys.argv) > 4:
    json.dump({"items": meta}, open(sys.argv[4], "w"), indent=1)
