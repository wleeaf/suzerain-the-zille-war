#!/usr/bin/env python3
"""Nexus gallery images: each game screenshot kept at its full 1920x1080 inside a 2048x1280 frame, with a title and one line
of caption above it. The default type follows the game's own: Oswald like its newspaper headlines, Lora like its dialogue.
No numbers on the images; the file names carry the order.

Usage: tools/carousel/make_gallery.py <screenshot dir> <out dir> [--style game|modern|playfair] [--only N]
Writes <out>/<name>.html per image; render them with render_html.py --scale 1, then convert to JPEG.
Two treaty shots come from <out>/src/ (the screenshot with the stale "+10 Power Projection" line painted out).
"""
import html
import os
import sys

FONTS = os.path.expanduser("~/.cache/zillewar-fonts")

SHOTS = [
    ("zille-war-map", "Screenshot From 2026-12-03 00-19-44.png",
     "Operation Northern Crown",
     "Phase I on the new war map of Zille. You plan each phase in a War Council, then fight it tile by tile."),
    ("evening-at-palas-rezna", "Screenshot From 2026-12-03 00-05-45.png",
     "The Evening after Konstantium",
     "At Palas Rezna, Lucita, Laurento and Hugo weigh it with you: keep to the talks, or declare war from the balcony."),
    ("before-the-balcony", "Screenshot From 2026-12-03 00-06-18.png",
     "Before the Doors Open",
     "Estela remembers your father's speeches, and Hugo asks whether any of the family will stand beside you."),
    ("balcony-speech", "Screenshot From 2026-12-03 00-06-33.png",
     "The Balcony Speech",
     "The gardens of Palas Rezna are full to the railings, and the crowd answers what you say."),
    ("royal-herald", "Screenshot From 2026-12-03 00-07-14.png",
     "War Declared",
     "The Royal Herald reports the speech, and the papers follow every battle that comes after it."),
    ("geopolitico", "Screenshot From 2026-12-03 00-07-19.png",
     "The World Answers",
     "The Alliance meets in emergency session, Wehlen closes its embassy, and Valgsland cuts off trade."),
    ("wehlen-mobilizes", "Screenshot From 2026-12-03 00-07-40.png",
     "Wehlen Mobilizes",
     "Smolak calls up his army and puts Zille under martial law, while troopships gather across the strait."),
    ("treaty-reparations", "src/fixed-22-51.png",
     "The Treaty of Kreleck",
     "After a victory, the peace is written on the game's own negotiation table, and every demand costs leverage."),
    ("treaty-isles", "src/fixed-23-11.png",
     "Rotsla and Wals",
     "The two isles in the Strait of Kreleck, Rizian on the map of 1836, can come home with the treaty."),
    ("treaty-terms", "Screenshot From 2026-12-03 00-23-21.png",
     "What Wehlen Must Accept",
     "A capped army, the Kreleck flotilla, an apology, new schoolbooks: a strong hand takes a great deal, but never everything."),
]

PAGE = """<!doctype html>
<html><head><meta charset="utf-8">
<style>
@font-face {{ font-family: Oswald; src: url("file://{fonts}/Oswald.ttf"); font-weight: 200 700; }}
@font-face {{ font-family: Lora; src: url("file://{fonts}/Lora.ttf"); font-weight: 400 700; }}
@font-face {{ font-family: Inter; src: url("file://{fonts}/Inter.ttf"); font-weight: 100 900; }}
@font-face {{ font-family: Playfair; src: url("file://{fonts}/Playfair.ttf"); font-weight: 400 900; }}
:root {{ --gold: #d6b46a; --gold-dim: #8c7442; --ink: #0c0d0e; --paper: #d9d0bc; }}
html, body {{ margin: 0; background: var(--ink); }}
.page {{
  width: 2048px; height: 1280px; position: relative; overflow: hidden;
  background:
    radial-gradient(ellipse 80% 60% at 50% 0%, rgba(214,180,106,0.10), transparent 70%),
    linear-gradient(180deg, #15171a 0%, #0c0d0e 100%);
}}
.head {{
  position: absolute; left: 64px; right: 64px; top: 0; height: 152px;
  display: flex; flex-direction: column; justify-content: center; gap: 6px;
}}
.mark {{
  position: absolute; right: 0; top: 34px;
  font-family: {mark_css}; color: var(--gold-dim);
}}
h1 {{
  margin: 0; font-family: {title_css}; color: var(--gold); line-height: 1.05;
}}
p {{
  margin: 0; font-family: {caption_css}; color: var(--paper); line-height: 1.25;
  max-width: 1760px;
}}
.shot {{
  position: absolute; left: 64px; top: 152px; width: 1920px; height: 1080px;
  outline: 1px solid var(--gold-dim); outline-offset: 0;
  box-shadow: 0 0 0 7px #0c0d0e, 0 0 0 8px rgba(140,116,66,0.45), 0 18px 60px rgba(0,0,0,0.7);
}}
.shot img {{ display: block; width: 1920px; height: 1080px; }}
.rule {{ position: absolute; left: 64px; right: 64px; bottom: 22px; height: 1px;
  background: linear-gradient(90deg, transparent, var(--gold-dim), transparent); }}
</style></head>
<body><div class="page">
  <div class="head">
    <div class="mark">THE ZILLE WAR</div>
    <h1>{title}</h1>
    <p>{caption}</p>
  </div>
  <div class="shot"><img src="file://{src}"></div>
  <div class="rule"></div>
</div></body></html>
"""


STYLES = {
    "game": dict(
        title_css="Oswald; font-weight: 600; font-size: 58px; letter-spacing: 0.03em; text-transform: uppercase",
        caption_css="Lora; font-weight: 400; font-size: 28px",
        mark_css="Oswald; font-weight: 500; font-size: 22px; letter-spacing: 0.24em"),
    "modern": dict(
        title_css="Inter; font-weight: 750; font-size: 52px; letter-spacing: -0.01em",
        caption_css="Inter; font-weight: 400; font-size: 27px",
        mark_css="Inter; font-weight: 700; font-size: 19px; letter-spacing: 0.28em"),
    "playfair": dict(
        title_css="Playfair; font-weight: 700; font-size: 56px",
        caption_css="Lora; font-weight: 400; font-size: 28px",
        mark_css="Oswald; font-weight: 500; font-size: 22px; letter-spacing: 0.24em"),
}


def main():
    args = sys.argv[1:]
    style, only = "game", None
    if "--style" in args:
        i = args.index("--style"); style = args[i + 1]; del args[i:i + 2]
    if "--only" in args:
        i = args.index("--only"); only = int(args[i + 1]); del args[i:i + 2]
    shots_dir, out = args
    os.makedirs(out, exist_ok=True)
    for i, (name, src, title, caption) in enumerate(SHOTS, 1):
        if only and i != only:
            continue
        path = os.path.join(out, src) if src.startswith("src/") else os.path.join(shots_dir, src)
        if not os.path.exists(path):
            sys.exit(f"missing screenshot: {path}")
        page = PAGE.format(fonts=FONTS, src=os.path.abspath(path), title=html.escape(title), caption=html.escape(caption),
                           **STYLES[style])
        target = os.path.join(out, f"{i:02d}-{name}.html")
        with open(target, "w") as f:
            f.write(page)
        print(target)


if __name__ == "__main__":
    main()
