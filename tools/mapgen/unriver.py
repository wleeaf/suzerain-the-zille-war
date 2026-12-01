"""Paint the rivers out of finished war-map panels (Pales maps have none).

usage: unriver.py <panel.png> [...]   (rewrites each panel in place; keep a backup)
overlay.py drew the rivers in RIVER (64, 108, 130), antialiased into the grey land bands. A pixel is river ink when it leans
blue (B - R >= 6) on land. The sea (B - R = 13) and its blue lettering lean blue too, so a blue stroke counts as a river only
when most of the ground around it is land (B - R <= 2). Each river pixel then takes the colour of the nearest land pixel, so
the elevation bands close up over it.
"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

Image.MAX_IMAGE_PIXELS = None

for p in sys.argv[1:]:
    a = np.asarray(Image.open(p).convert("RGBA")).copy()
    rgb = a[..., :3].astype(np.int16)
    opaque = a[..., 3] > 0
    chroma = rgb[..., 2] - rgb[..., 0]
    land = opaque & (np.abs(chroma) <= 2)
    blue = opaque & (chroma >= 6) & ~((chroma >= 11) & (chroma <= 15) & (np.abs(rgb[..., 0] - 187) <= 12))  # not plain sea
    lab, n = ndi.label(ndi.binary_dilation(blue, iterations=1))
    if n == 0:
        print(p, "no blue strokes"); continue
    ring = ndi.binary_dilation(lab > 0, iterations=4) & ~(lab > 0)
    near = ndi.distance_transform_edt(lab == 0, return_distances=False, return_indices=True)
    # the stroke each ring pixel belongs to: the label of its nearest stroke pixel
    owner = lab[near[0], near[1]]
    land_ring = np.bincount(owner[ring & land], minlength=n + 1)
    all_ring = np.bincount(owner[ring & opaque], minlength=n + 1)
    river_ids = np.nonzero((all_ring > 0) & (land_ring >= 0.7 * all_ring))[0]
    river_ids = river_ids[river_ids > 0]
    river = np.isin(lab, river_ids) & opaque
    river = ndi.binary_dilation(river, iterations=1) & opaque & ~(~land & ~blue)      # antialiased fringe, never into the sea
    src = ~river & land
    _, (iy, ix) = ndi.distance_transform_edt(~src, return_indices=True)
    a[river, :3] = a[iy[river], ix[river], :3]
    Image.fromarray(a, "RGBA").save(p)
    print(f"{p}: {len(river_ids)} river strokes, {int(river.sum())} px painted over")
