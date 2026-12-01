"""Second-generation Zille war-map tiles: Pales-sized, no river borders, every touching pair adjacent.

usage: tiles2.py <recon_dir from reconstruct.py> <towns.json> <out_dir> [land_area] [sea_area]
Islands are left out (the mainland only); the Pales-count map (2026-11-30) is land_area 12600, sea_area 30000 (99 land, 35 sea).
Regions come from the reconstructed masks (zille / rizia land, playable sea). Tiles are compact cells grown from evenly spread
seeds (towns fixed) over a smooth noise field, so borders wander naturally without following rivers or ridges. Mountain =
mostly over the old mountain tiles. Neighbours: any two tiles whose cells touch (with a 2 px tolerance at K).
Writes labels.npy + tiles.json in the format export_tiles.py and strategic.py read.
"""
import json, sys
import numpy as np
from PIL import Image
from scipy import ndimage as ndi
from scipy.spatial import cKDTree
from skimage.segmentation import watershed

rec, towns_p, out = sys.argv[1:4]
LAND_AREA = float(sys.argv[4]) if len(sys.argv) > 4 else 7500      # frame px (K=1); old tiles were 21000
SEA_AREA = float(sys.argv[5]) if len(sys.argv) > 5 else 9000
meta0 = json.load(open(f"{rec}/old_meta.json")); K = meta0["K"]; FW, FH = meta0["frame"]
W, H = FW * K, FH * K
rng = np.random.default_rng(1950)
ld = lambda n: np.asarray(Image.open(f"{rec}/{n}_mask_K.png")) > 127
zille, rizia, sea, mountain = ld("zille"), ld("rizia"), ld("sea"), ld("mountain")
# Islands are not part of the war: only the mainland is tiled, and an island's ground goes to the sea tile around it.
_land_lab, _n = ndi.label(zille | rizia)
if _n > 1:
    _main = np.argmax(ndi.sum(zille | rizia, _land_lab, range(1, _n + 1))) + 1
    islands = (_land_lab > 0) & (_land_lab != _main)
    print("islands left out:", _n - 1, "pieces,", int(islands.sum() / K / K), "frame px")
    zille &= ~islands; rizia &= ~islands; sea |= islands
Y_OFFSET = 372
LAND_MASK = sys.argv[6] if len(sys.argv) > 6 else "art/work/land_mask.png"
towns = [t for t in json.load(open(towns_p)) if t.get("x") is not None]
ROLE_DEFENCE = {"city": "City", "town": "KeyLocation", "fort": "Fort"}

# smooth noise: wobbly borders instead of straight Voronoi edges
noise = ndi.gaussian_filter(rng.standard_normal((H // 4, W // 4)).astype(np.float32), 6)
noise = np.asarray(Image.fromarray(noise).resize((W, H), Image.BILINEAR))
noise = (noise - noise.min()) / (noise.max() - noise.min() + 1e-6) * 255
COMPACTNESS = 0.6


def poisson(mask, area, fixed):
    """Dart throwing on a grid: no two seeds closer than r."""
    r = np.sqrt(area * K * K / np.pi) * 1.55
    cell = r / np.sqrt(2)
    grid = {}
    pts = []

    def ok(x, y):
        gx, gy = int(x // cell), int(y // cell)
        for i in range(gx - 2, gx + 3):
            for j in range(gy - 2, gy + 3):
                q = grid.get((i, j))
                if q is not None and (q[0] - x) ** 2 + (q[1] - y) ** 2 < r * r:
                    return False
        return True

    def add(x, y):
        pts.append((float(x), float(y))); grid[(int(x // cell), int(y // cell))] = (x, y)

    for x, y in fixed:
        add(x, y)
    ys, xs = np.nonzero(mask)
    for i in rng.permutation(len(xs))[:400000]:
        if ok(xs[i], ys[i]):
            add(xs[i], ys[i])
    return np.array(pts)


def relax(mask, seeds, n_fixed, iters=6):
    ys, xs = np.nonzero(mask)
    q = np.stack([xs, ys], 1)
    qt = cKDTree(q)
    for _ in range(iters):
        _, idx = cKDTree(seeds).query(q)
        cnt = np.bincount(idx, minlength=len(seeds)); ok = cnt > 0
        new = seeds.copy()
        new[ok, 0] = np.bincount(idx, weights=xs, minlength=len(seeds))[ok] / cnt[ok]
        new[ok, 1] = np.bincount(idx, weights=ys, minlength=len(seeds))[ok] / cnt[ok]
        new[:n_fixed] = seeds[:n_fixed]
        seeds = q[qt.query(new)[1]].astype(float)
    return seeds


def segment(mask, seeds):
    markers = np.zeros((H, W), np.int32)
    for k, (x, y) in enumerate(seeds.astype(int), 1):
        markers[y, x] = k
    markers = ndi.grey_dilation(markers, size=3) * mask
    return watershed(noise, markers, mask=mask, compactness=COMPACTNESS)


def clean(lab):
    out_ = lab.copy()
    for l in np.unique(lab):
        if l == 0:
            continue
        m = lab == l
        cl, cn = ndi.label(m)
        if cn <= 1:
            continue
        keep = np.argmax(ndi.sum(m, cl, range(1, cn + 1))) + 1
        for c in range(1, cn + 1):
            if c != keep:
                frag = cl == c
                nb = out_[ndi.binary_dilation(frag, iterations=2) & ~frag]
                nb = nb[(nb != 0) & (nb != l)]
                out_[frag] = np.bincount(nb).argmax() if len(nb) else l
    return out_


def fixed_for(mask, region):
    pts = []
    for t in towns:
        if t["side"] != region:
            continue
        x, y = int(t["x"] * K), int((t["y"] - Y_OFFSET) * K)
        if 0 <= y < H and 0 <= x < W and mask[y, x]:
            pts.append((x, y))
        else:   # nudge onto the region
            ys, xs = np.nonzero(mask); j = np.argmin((xs - x) ** 2 + (ys - y) ** 2); pts.append((xs[j], ys[j]))
    return pts


labels = np.zeros((H, W), np.int32)
meta, nid = [], 0
for region, mask, area, typ in (("zille", zille, LAND_AREA, "Land"), ("rizia", rizia, LAND_AREA, "Land"), ("sea", sea, SEA_AREA, "Sea")):
    fixed = fixed_for(mask, region) if typ == "Land" else []
    seeds = relax(mask, poisson(mask, area, fixed), len(fixed))
    lab = clean(segment(mask, seeds))
    for l in np.unique(lab):
        if l:
            nid += 1
            labels[lab == l] = nid
            meta.append({"id": nid, "region": region, "type": typ})

# merge slivers into a same-region neighbour (town tiles are never merged away)
town_lab = {}
for t in towns:
    l = labels[min(H - 1, int((t["y"] - Y_OFFSET) * K)), min(W - 1, int(t["x"] * K))]
    if l:
        town_lab[int(l)] = t
for t in list(meta):
    m = labels == t["id"]
    target = (SEA_AREA if t["type"] == "Sea" else LAND_AREA) * K * K
    if m.sum() < 0.3 * target and t["id"] not in town_lab:
        nb = labels[ndi.binary_dilation(m, iterations=2) & ~m]
        ok = [n for n in nb if n and next(x for x in meta if x["id"] == n)["region"] == t["region"]]
        if ok:
            labels[m] = np.bincount(ok).argmax(); meta.remove(t)

by_id = {t["id"]: t for t in meta}
land_meta = sorted([t for t in meta if t["type"] == "Land"], key=lambda t: (t["region"] != "zille", t["id"] not in town_lab, t["id"]))
sea_meta = [t for t in meta if t["type"] == "Sea"]
for i, t in enumerate(land_meta, 1):
    t["name"] = str(i)
for i, t in enumerate(sea_meta, 1):
    t["name"] = f"S{i}"

# adjacency: cells that touch, allowing a 2 px (K) seam
contact = {}
grown = ndi.grey_dilation(labels, size=3)
for a, b in ((labels, grown),):
    m = (a > 0) & (b > 0) & (a != b)
    keys = np.minimum(a[m], b[m]).astype(np.int64) * 100000 + np.maximum(a[m], b[m])
    u, c = np.unique(keys, return_counts=True)
    contact = dict(zip(u.tolist(), c.tolist()))
for t in meta:
    t["neighbors"] = []
for k, n in contact.items():
    a, b = divmod(k, 100000)
    if n >= 2 * K and a in by_id and b in by_id:
        by_id[a]["neighbors"].append(by_id[b]["name"]); by_id[b]["neighbors"].append(by_id[a]["name"])

real_land = np.asarray(Image.open(LAND_MASK).convert("L").crop((0, Y_OFFSET, FW, Y_OFFSET + FH)).resize((W, H), Image.NEAREST)) > 127
coast_sea = ndi.binary_dilation(~real_land, iterations=3 * K)
near_z = ndi.binary_dilation(zille, iterations=3 * K); near_r = ndi.binary_dilation(rizia, iterations=3 * K)
objs = ndi.find_objects(labels)
for t in meta:
    sl_ = objs[t["id"] - 1]
    m = labels[sl_] == t["id"]
    ys, xs = np.nonzero(m); ys = ys + sl_[0].start; xs = xs + sl_[1].start
    t["centroid"] = [float(xs.mean() / K), float(ys.mean() / K)]
    t["bbox"] = [int(xs.min() / K), int(ys.min() / K), int(xs.max() / K + 1), int(ys.max() / K + 1)]
    t["area"] = int(m.sum() / K / K)
    land = t["type"] == "Land"
    t["shore"] = bool(land and coast_sea[ys, xs].any())
    t["border"] = bool(land and ((t["region"] == "rizia" and near_z[ys, xs].any()) or (t["region"] == "zille" and near_r[ys, xs].any())))
    t["mountain"] = bool(land and mountain[ys, xs].mean() > 0.5)
    t["fort"] = False
    if t["id"] in town_lab:
        tw = town_lab[t["id"]]
        t["town"], t["defence"] = tw["name"], ROLE_DEFENCE[tw["role"]]
        if tw["role"] == "fort":
            t["fort"] = True
            t["fort_xy"] = [tw["x"], tw["y"]]
    t["neighbors"] = sorted(set(t["neighbors"]), key=lambda s: (s[0] == "S", int(s.lstrip("S"))))
    del t["id"]

np.save(f"{out}/labels.npy", labels)
json.dump({"frame_size": [FW, FH], "scale": K, "tiles": land_meta + sea_meta}, open(f"{out}/tiles.json", "w"), indent=1)
pal = rng.integers(70, 230, (labels.max() + 1, 3)).astype(np.uint8); pal[0] = 0
rgb = pal[labels]
edge = np.zeros((H, W), bool); edge[:, 1:] |= labels[:, 1:] != labels[:, :-1]; edge[1:, :] |= labels[1:, :] != labels[:-1, :]
rgb[edge] = 30
Image.fromarray(rgb).resize((1600, int(1600 * H / W)), Image.NEAREST).save(f"{out}/_tiles_preview.png")
cnt = {r: sum(1 for t in land_meta + sea_meta if t["region"] == r) for r in ("zille", "rizia", "sea")}
deg = [len(t["neighbors"]) for t in land_meta + sea_meta]
print("tiles:", cnt, "| neighbours min/mean/max", min(deg), round(float(np.mean(deg)), 1), max(deg))
print("towns:", {t["town"]: t["name"] for t in land_meta if "town" in t})
print("mountain:", sum(t["mountain"] for t in land_meta), "shore:", sum(t["shore"] for t in land_meta), "border:", sum(t["border"] for t in land_meta))
