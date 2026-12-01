"""Rebuild the tile pipeline's region masks from the shipped tiles (the original work masks are gone).

usage: reconstruct.py <zille_tiles.json> <tiles_dir with N.png masks> <layout.json> <out_dir> [K=2]
Paints every shipped tile's mask back into war-frame space (the frame of towns.json minus frame_crop's offset) at scale K
and writes zille_mask.png / rizia_mask.png / sea_mask.png / mountain_mask.png (frame size, not K) plus old_labels.npy.
"""
import json, sys
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

spec_p, tiles_dir, layout_p, out = sys.argv[1:5]
K = int(sys.argv[5]) if len(sys.argv) > 5 else 2
spec = json.load(open(spec_p)); lay = json.load(open(layout_p))
fx0, fy0, fx1, fy1 = lay["frame_crop"]; FW, FH = fx1 - fx0, fy1 - fy0
cx0, cy0, cx1, cy1 = lay["content_box"]; TW, TH = lay["texture_size"]
W, H = FW * K, FH * K
best = np.zeros((H, W), np.float32); lab = np.zeros((H, W), np.int32)
names = [t["name"] for t in spec["tiles"]]
for i, t in enumerate(spec["tiles"], 1):
    a = np.asarray(Image.open(f"{tiles_dir}/{t['name']}.png").split()[3]).astype(np.float32) / 255
    # sheet px -> frame px (K)
    qx, qy = t["quad_center_uv"][0] * TW, t["quad_center_uv"][1] * TH
    sx, sy = t["quad_size_uv"][0] * TW, t["quad_size_uv"][1] * TH
    fx = lambda X: (X - cx0) / (cx1 - cx0) * W
    fy = lambda Y: (Y - cy0) / (cy1 - cy0) * H
    x0, x1 = fx(qx - sx / 2), fx(qx + sx / 2); y0, y1 = fy(qy - sy / 2), fy(qy + sy / 2)
    w, h = int(round(x1 - x0)), int(round(y1 - y0))
    m = np.asarray(Image.fromarray((a * 255).astype(np.uint8)).resize((w, h), Image.BILINEAR)).astype(np.float32) / 255
    ix0, iy0 = int(round(x0)), int(round(y0))
    sx0, sy0 = max(0, -ix0), max(0, -iy0)
    ex, ey = min(w, W - ix0), min(h, H - iy0)
    sub = m[sy0:ey, sx0:ex]
    tgt = (slice(iy0 + sy0, iy0 + ey), slice(ix0 + sx0, ix0 + ex))
    upd = (sub > 0.5) & (sub > best[tgt])
    best[tgt][upd] = sub[upd]
    lab[tgt][upd] = i
# close hairline gaps between neighbouring tiles: fill unlabelled px within 3K of a label from the nearest label
d, (ny, nx) = ndi.distance_transform_edt(lab == 0, return_indices=True)
filled = lab[ny, nx]; filled[d > 3 * K] = 0
filled = np.where(lab > 0, lab, filled)
np.save(f"{out}/old_labels.npy", filled)
meta = {i: t for i, t in enumerate(spec["tiles"], 1)}
def mask(pred):
    ids = np.array([0] + [1 if pred(meta[i]) else 0 for i in range(1, len(names) + 1)], bool)
    return ids[filled]
for nm, pred in (("zille", lambda t: t["region"] == "zille" and t["type"] == "Land"),
                 ("rizia", lambda t: t["region"] == "rizia" and t["type"] == "Land"),
                 ("sea", lambda t: t["type"] == "Sea"),
                 ("mountain", lambda t: t["type"] == "Land" and t.get("mountain"))):
    m = mask(pred)
    Image.fromarray((m * 255).astype(np.uint8)).save(f"{out}/{nm}_mask_K.png")
    print(nm, int(m.sum()), "px at K")
json.dump({"K": K, "frame": [FW, FH], "names": names}, open(f"{out}/old_meta.json", "w"))
prev = np.zeros((H, W, 3), np.uint8)
pal = np.random.default_rng(1).integers(60, 230, (len(names) + 1, 3)).astype(np.uint8); pal[0] = 0
Image.fromarray(pal[filled]).resize((1200, int(1200 * H / W))).save(f"{out}/_old_preview.png")
