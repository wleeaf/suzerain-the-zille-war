"""Move a city (urban blob, marker and name) on a finished war-map panel, and repaint the terrain where it stood.

usage: move_town.py <panel.png> <dot_x> <dot_y> <dx> <dy> [out.png]     (panel px; rewrites the panel when out is omitted)
overlay.py drew a city as an un-antialiased polygon (URBAN fill, URBAN_EDGE outline) with a dark dot, and its name in
antialiased INK above it. The blob is the connected urban-coloured region around the dot; the name is the ink above it.
Where they stood, the terrain is rebuilt from the flat elevation bands around (each hole pixel takes the nearest band, the
band map is smoothed, and contour lines are drawn back along the band edges). The blob is put down again offset by
(dx, dy), clipped to land so it stops at the coastline; the name is composited with its recovered alpha.
"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

Image.MAX_IMAGE_PIXELS = None
src, X, Y, DX, DY = sys.argv[1], *map(int, sys.argv[2:6])
out = sys.argv[6] if len(sys.argv) > 6 else src
im = Image.open(src)
mode = im.mode
a = np.asarray(im.convert("RGBA")).copy()
PAD = 700
x0, y0 = max(X - PAD, 0), max(Y - PAD, 0)
x1, y1 = min(X + PAD, a.shape[1]), min(Y + PAD, a.shape[0])
reg = a[y0:y1, x0:x1, :3].astype(np.int16)
g = reg[..., 0]
cx, cy = X - x0, Y - y0

# --- the blob: connected urban / edge / dot pixels containing the dot
# (the panels were resampled, so the edges are soft: take everything urban-dark, open away thin contour lines, then add the rim)
urban = (g <= 160) & (np.abs(reg[..., 0] - reg[..., 2]) <= 2)
core = ndi.binary_opening(urban, iterations=5)
lab, _ = ndi.label(core)
blob = ndi.binary_fill_holes(lab == lab[cy, cx])
blob = ndi.binary_dilation(blob, iterations=2) & (g < 250)
by, bx = np.nonzero(blob)
print("blob", blob.sum(), "px, bbox", bx.min(), bx.max(), by.min(), by.max())

# --- the name: ink (dark, grey) pixels in a box above the blob
top = by.min()
name_box = np.zeros_like(blob)
name_box[max(top - 330, 0):top, max(bx.min() - 300, 0):bx.max() + 300] = True
dark = (g < 200) & (np.abs(reg[..., 0] - reg[..., 2]) <= 2)
lines = (g >= 120) & (g <= 200)                                  # contour lines are mid grey; ink is near-black
ink_core = name_box & (g < 90)
ink_lab, _ = ndi.label(ndi.binary_dilation(ink_core, iterations=6))
ink_ids = np.unique(ink_lab[ink_core])
name = np.isin(ink_lab, ink_ids[ink_ids > 0]) & name_box
name_ink = ndi.binary_dilation(ink_core, iterations=3) & name      # glyphs and their antialiased rim
nys, nxs = np.nonzero(name_ink)
print("name", name_ink.sum(), "px, bbox", nxs.min(), nxs.max(), nys.min(), nys.max())

# --- rebuild the terrain under both
BANDS = np.array([255, 244, 234, 226, 216, 204, 192, 180])
hole = ndi.binary_dilation(blob | name_ink, iterations=3)
flat = np.isin(g, BANDS) & (reg[..., 0] == reg[..., 1]) & ~hole
band = np.searchsorted(-BANDS, -g)                                # index into BANDS where flat
_, (iy, ix) = ndi.distance_transform_edt(~flat, return_indices=True)
bidx = np.where(flat, band, band[iy, ix])
# smooth inside the hole: majority of a blurred one-hot
work = ndi.binary_dilation(hole, iterations=25)
votes = np.stack([ndi.gaussian_filter((bidx == k).astype(np.float32), 14) for k in range(len(BANDS))])
smooth = np.where(work & ~flat | hole, votes.argmax(0), bidx)
bg = BANDS[smooth].astype(np.float32)
# contour lines along band edges, as overlay drew them (grey, ~3 px)
edge_d = np.full(smooth.shape, 99.0, np.float32)
for k in np.unique(smooth[hole]):
    m = smooth == k
    d = ndi.distance_transform_edt(m)
    edge_d = np.where(m, np.minimum(edge_d, d), edge_d)
alpha_line = np.clip(2.2 - edge_d, 0, 1)
LINE = 150.0
bg_lined = bg * (1 - alpha_line) + LINE * alpha_line
fill = hole
new = reg.astype(np.float32).copy()
new[fill] = bg_lined[fill][:, None]

# --- the name's alpha against the rebuilt background, then the name moved
INK = 12.0
alpha_name = np.zeros_like(bg)
alpha_name[name_ink] = np.clip((bg_lined[name_ink] - g[name_ink]) / np.maximum(bg_lined[name_ink] - INK, 1), 0, 1)
alpha_name[alpha_name < 0.2] = 0                                   # stray contour pixels under the glyphs are not ink
def shift(m, dx, dy):
    o = np.zeros_like(m)
    H, W = m.shape
    o[max(dy, 0):H + min(dy, 0), max(dx, 0):W + min(dx, 0)] = m[max(-dy, 0):H - max(dy, 0), max(-dx, 0):W - max(dx, 0)]
    return o

# the city runs up to the water but stays inside the coastline and its rings
sea = (np.abs(new[..., 0] - 187) <= 6) & (new[..., 2] - new[..., 0] >= 8)
coast = new[..., 0] < 100
off_shore = ndi.distance_transform_edt(~(sea | coast))
blob_n = shift(blob, DX, DY) & (off_shore > 34)
for c in range(3):
    col = shift(np.where(blob, g, 0).astype(np.float32), DX, DY)
    new[..., c] = np.where(blob_n, col, new[..., c])
an = shift(alpha_name, DX, DY)
for c in range(3):
    new[..., c] = new[..., c] * (1 - an) + INK * an
a[y0:y1, x0:x1, :3] = np.clip(np.round(new), 0, 255).astype(np.uint8)
Image.fromarray(a, "RGBA").convert(mode).save(out)
print("moved by", DX, DY, "->", out)
