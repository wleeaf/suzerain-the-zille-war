"""World-map Kreleck isles: Rotsla and Wals in the colours of vanilla's world Zille layer (world_zille_rizia, 256 px).

usage: world_isles.py <vanilla T_Map_World_05.png> <out_dir>
The shapes are cut from the world map itself (tile 05 of the 3x2 grid of 2048 px tiles, so world map pixel = tile pixel +
(2048, 2048)): the island the world map draws as a "D" (Rotsla) and the blob on its north-east tip (Wals), fill and black
coast alike, so the recoloured isles sit exactly on the grey ones.
Layer texture <-> world map, fitted on the whole Zille coastline of world_zille_rizia against the world map's black coast
(mean distance 0.15 world px): world x = 0.47059 u + 2581.50, world y = 0.47237 v + 2775.85 (u, v: layer texture pixels,
continuous, y down).
The isles lie just west of world_zille_rizia's texture, so they get a texture of their own, the same size, with its content
shifted SHIFT px to the right; StrategicMap clones the vanilla world layer for it and moves the clone SHIFT px of texture
width back along the texture's u axis.
Writes world_isles.png (RGBA 256) and world_isles_index.png (L: 1 Rotsla, 2 Wals).
"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

tile, out = sys.argv[1:3]
SX, SY, OX, OY = 0.47059, 0.47237, 2581.50, 2775.85
TILE_X, TILE_Y = 2048, 2048
SHIFT, SS = 64, 8
SEA = np.array([156, 185, 195])
MINT, BLACK = (203, 235, 228), (0, 0, 0)
BEIGE = np.array([203, 199, 184])
WALS_CORE = 1.25                                 # world px deep into the Wals blob before its fill starts

t = np.asarray(Image.open(tile).convert("RGB")).astype(int)
# a window around the isles, clear of both coasts of the strait (world map pixels)
wx0, wy0, wx1, wy1 = 2562, 2800, 2600, 2830
win = t[wy0 - TILE_Y:wy1 - TILE_Y, wx0 - TILE_X:wx1 - TILE_X]
dark = win.max(-1) < 110                         # the black coast (anti-aliased edge included)
beige = np.abs(win - BEIGE).max(-1) < 30         # the land fill; the light halo around coasts is neither
lab, n = ndi.label(dark | beige)
keep = np.zeros(dark.shape, bool)
for k in range(1, n + 1):
    m = lab == k
    ys, xs = np.nonzero(m)
    if ys.min() > 0 and xs.min() > 0 and ys.max() < dark.shape[0] - 1 and xs.max() < dark.shape[1] - 1:
        keep |= m                                # whole islands only, nothing that runs off the window
land = ndi.binary_fill_holes(keep)
fill = land & beige & ~dark
# Rotsla is the D: its fill and the coast ring around it. Wals is the rest: the stroke and the black blob at the D's
# north-east tip, drawn without any fill of its own.
rest = land & ~ndi.binary_dilation(fill, iterations=3)
rl, rn = ndi.label(rest)
sizes = ndi.sum(rest, rl, range(1, rn + 1))
is_wals = rl == (int(np.argmax(sizes)) + 1)        # the largest piece outside the D's ring: the stroke and the blob
is_wals = land & ndi.binary_dilation(is_wals) & ~ndi.binary_dilation(fill, iterations=2)
# the blob, not the stroke: depth inside Wals, counted only well clear of the D (the stroke widens where it meets it)
blob_depth = ndi.distance_transform_edt(is_wals) * (ndi.distance_transform_edt(~ndi.binary_dilation(fill, iterations=2)) > 3)

# The isles recoloured pixel by pixel, so the coast keeps the world map's own weight and softness: a pixel on the blend from
# black to the land fill keeps its place on it, with the fill turned mint; a pixel on the blend from black to the sea is
# black, as opaque as it is dark.
isl = ndi.binary_dilation(land)                  # the island and its anti-aliased edge
c = win.astype(float)
sea, beige = SEA.astype(float), BEIGE.astype(float)
t_land = np.clip((c @ beige) / (beige @ beige), 0, 1)
t_sea = np.clip((c @ sea) / (sea @ sea), 0, 1)
d_land = np.linalg.norm(c - t_land[..., None] * beige, axis=-1)
d_sea = np.linalg.norm(c - t_sea[..., None] * sea, axis=-1)
on_land = (d_land <= d_sea) & land
rgba = np.zeros(win.shape[:2] + (4,))
mint = np.array(MINT, float)
rgba[..., :3] = np.where(on_land[..., None], t_land[..., None] * mint, 0)
rgba[..., 3] = np.where(on_land, 1.0, 1.0 - t_sea) * isl

# sample it for every supersampled pixel of the shifted texture, bilinear like the map itself (premultiplied)
H = W = 256 * SS
vv, uu = np.mgrid[0:H, 0:W]
u = (uu + 0.5) / SS - SHIFT
v = (vv + 0.5) / SS
x = SX * u + OX - wx0 - 0.5                      # window array coordinates (pixel centres at integers)
y = SY * v + OY - wy0 - 0.5
ok = (x >= 0) & (x <= land.shape[1] - 1) & (y >= 0) & (y <= land.shape[0] - 1)


def sample(m):
    r = np.zeros((H, W))
    r[ok] = ndi.map_coordinates(np.asarray(m, float), [y[ok], x[ok]], order=1)
    return r


alpha = sample(rgba[..., 3])
img = np.zeros((H, W, 4))
for k in range(3):
    img[..., k] = sample(rgba[..., k] * rgba[..., 3])
img[..., 3] = alpha
# Wals is drawn as a black blob with no fill; its deepest part takes the mint, inside the black rim
wals_depth = sample(blob_depth)
core = wals_depth >= WALS_CORE
img[core] = (*mint, 1.0)
img = img.reshape(256, SS, 256, SS, 4).mean((1, 3))
a = img[..., 3:4]
rgb = np.where(a > 0, img[..., :3] / np.maximum(a, 1e-6), 0)
Image.fromarray(np.concatenate([rgb, a * 255], -1).clip(0, 255).astype(np.uint8)).save(f"{out}/world_isles.png")

s_wals = sample(ndi.binary_dilation(is_wals) & isl)
painted = alpha > 0.01                         # every pixel the art touches belongs to one isle or the other
li = np.zeros((256, 256), np.uint8)
any_px = painted.reshape(256, SS, 256, SS).any((1, 3))
wals_px = (painted & (s_wals >= 0.5)).reshape(256, SS, 256, SS).any((1, 3))
li[any_px] = 1
li[wals_px] = 2
Image.fromarray(li).save(f"{out}/world_isles_index.png")
print(f"isles: {land.sum()} world px ({is_wals.sum()} Wals); texture px painted {any_px.sum()} ({wals_px.sum()} Wals)")
