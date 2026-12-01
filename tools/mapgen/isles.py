"""Kreleck isles art: Rotsla and Wals drawn Rizian, in the Zille map layer's texture space.

usage: isles.py <vanilla T_Map_Rizia_01.png> <out_dir>
Vanilla's national map fills both isles with Wehlen's orange. Their shapes are cut from the full-resolution map tile (sea
colour 166,215,215) and drawn in the style of the vanilla Zille layers (rizia_zille_brenas / _ownstate): a fill in the
layer's colour and the dark coast outline, slightly grown so the orange underneath is covered.
Layer texture <-> map: rizia_full (the 2x2 map tiles at half size) = 0.853 * layer + (648, 663), fitted on the Zille coast;
map tile pixels = 2 * rizia_full.
Writes zille_isles_brenas.png, zille_isles_ownstate.png (RGBA, 2048) and zille_isles_index.png (L: 1 Rotsla, 2 Wals).
"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

tile, out = sys.argv[1:3]
t1 = np.asarray(Image.open(tile).convert("RGB")).astype(int)
y0, y1, x0, x1 = 1680, 1800, 1960, 2140          # the isles on map tile 01
c = t1[y0:y1, x0:x1]
land = ndi.binary_fill_holes(~(np.abs(c - np.array([166, 215, 215])).max(-1) < 28))
lab, n = ndi.label(land)
sz = ndi.sum(land, lab, range(1, n + 1))
o = np.argsort(sz)[::-1]
rot, wal = lab == o[0] + 1, lab == o[1] + 1      # Rotsla is the larger

S, OX, OY, SS = 0.853, 648, 663, 4               # fit, supersampling
tx0 = int(((x0 / 2) - OX) / S) - 4; ty0 = int(((y0 / 2) - OY) / S) - 4
tw = int((x1 - x0) / 2 / S) + 10; th = int((y1 - y0) / 2 / S) + 10
H, W = th * SS, tw * SS
yy, xx = np.mgrid[0:H, 0:W]
gx = (((tx0 + (xx + 0.5) / SS) * S + OX) * 2 - x0).astype(int)
gy = (((ty0 + (yy + 0.5) / SS) * S + OY) * 2 - y0).astype(int)
ok = (gx >= 0) & (gx < x1 - x0) & (gy >= 0) & (gy < y1 - y0)


def warp(m):
    r = np.zeros((H, W), bool)
    r[ok] = m[gy[ok], gx[ok]]
    return ndi.binary_dilation(r, iterations=SS)


R, Wm = warp(rot), warp(wal)
OUTLINE = int(1.6 * SS)


def render(fill):
    img = np.zeros((H, W, 4), float)
    for m in (R, Wm):
        img[m] = (57, 49, 35, 255)
        img[ndi.binary_erosion(m, iterations=OUTLINE)] = (*fill, 255)
    im = img.reshape(th, SS, tw, SS, 4).mean((1, 3))
    a = im[..., 3:4]
    rgb = np.where(a > 0, im[..., :3] / np.maximum(a, 1e-6) * 255, 0)
    canvas = np.zeros((2048, 2048, 4), np.uint8)
    canvas[ty0:ty0 + th, tx0:tx0 + tw] = np.concatenate([rgb, a], -1).clip(0, 255).astype(np.uint8)
    return canvas


for name, fill in (("brenas", (186, 197, 145)), ("ownstate", (186, 172, 186))):
    Image.fromarray(render(fill)).save(f"{out}/zille_isles_{name}.png")
idx = np.zeros((2048, 2048), np.uint8)
sub = idx[ty0:ty0 + th, tx0:tx0 + tw]
sub[R.reshape(th, SS, tw, SS).any((1, 3))] = 1
sub[Wm.reshape(th, SS, tw, SS).any((1, 3))] = 2
Image.fromarray(idx).save(f"{out}/zille_isles_index.png")
