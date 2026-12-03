#!/usr/bin/env python3
"""Nexus header banner (1300x372): a strip of the Zille war map with the title over the sea on the left, in the gallery's
type (Oswald, Lora).

Usage: tools/carousel/make_banner.py <war map screenshot> <out.html>
Render with render_html.py --scale 2 (2600x744), then downscale a copy to 1300x372.
"""
import os
import sys

FONTS = os.path.expanduser("~/.cache/zillewar-fonts")

PAGE = """<!doctype html>
<html><head><meta charset="utf-8">
<style>
@font-face {{ font-family: Oswald; src: url("file://{fonts}/Oswald.ttf"); font-weight: 200 700; }}
@font-face {{ font-family: Lora; src: url("file://{fonts}/Lora.ttf"); font-weight: 400 700; }}
:root {{ --gold: #d6b46a; --gold-dim: #a68b52; --ink: #0c0d0e; --paper: #e2d9c4; }}
html, body {{ margin: 0; background: var(--ink); }}
.page {{ width: 1300px; height: 372px; position: relative; overflow: hidden; background: var(--ink); }}
.map {{
  position: absolute; inset: 0;
  background: url("file://{map}") no-repeat;
  /* the strip of the screenshot from y=340 down, 1840 px wide, scaled to the banner's width */
  background-size: calc(1920px * 1300 / 1840) auto;
  background-position: 0 calc(-340px * 1300 / 1840);
}}
.shade {{
  position: absolute; inset: 0;
  background:
    linear-gradient(90deg, rgba(12,13,14,0.96) 0%, rgba(12,13,14,0.90) 30%, rgba(12,13,14,0.45) 52%, rgba(12,13,14,0) 70%),
    linear-gradient(0deg, rgba(12,13,14,0.55) 0%, rgba(12,13,14,0) 30%),
    linear-gradient(180deg, rgba(12,13,14,0.35) 0%, rgba(12,13,14,0) 25%);
}}
.text {{ position: absolute; left: 64px; top: 0; bottom: 0; display: flex; flex-direction: column; justify-content: center; }}
.kicker {{ font-family: Oswald; font-weight: 500; font-size: 17px; letter-spacing: 0.30em; color: var(--gold-dim); }}
h1 {{
  margin: 6px 0 0; font-family: Oswald; font-weight: 600; font-size: 104px; line-height: 0.95;
  letter-spacing: 0.02em; color: var(--gold); text-shadow: 0 2px 18px rgba(0,0,0,0.6);
}}
.rule {{ width: 120px; height: 2px; margin: 18px 0 16px; background: var(--gold-dim); }}
p {{ margin: 0; font-family: Lora; font-size: 21px; line-height: 1.35; color: var(--paper); max-width: 520px; }}
.edition {{ font-family: Oswald; font-weight: 500; font-size: 17px; letter-spacing: 0.22em; color: var(--gold-dim); margin-top: 14px; }}
.frame {{ position: absolute; inset: 0; box-shadow: inset 0 0 0 1px rgba(166,139,82,0.55); }}
</style></head>
<body><div class="page">
  <div class="map"></div>
  <div class="shade"></div>
  <div class="text">
    <div class="kicker">SUZERAIN &middot; KINGDOM OF RIZIA</div>
    <h1>THE ZILLE WAR</h1>
    <div class="rule"></div>
    <p>King Romus takes Zille back by force: two roads to war, three phases on a new war map, and a peace written at the table.</p>
    <div class="edition">WLEEAF EDITION</div>
  </div>
  <div class="frame"></div>
</div></body></html>
"""

shot, out = sys.argv[1], sys.argv[2]
with open(out, "w") as f:
    f.write(PAGE.format(fonts=FONTS, map=os.path.abspath(shot)))
print(out)
