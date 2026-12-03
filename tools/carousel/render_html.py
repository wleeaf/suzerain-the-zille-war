#!/usr/bin/env python3
"""Render HTML pages to full-page PNGs with headless Chromium (Playwright), at the page width (2560 CSS px).

Usage: tools/carousel/render_html.py <page.html> [...] [--scale 1.25]   (writes page.png next to each page)
"""
import os
import sys
from playwright.sync_api import sync_playwright

args = sys.argv[1:]
scale = 1.25
if "--scale" in args:
    i = args.index("--scale")
    scale = float(args[i + 1])
    del args[i:i + 2]

with sync_playwright() as p:
    browser = p.chromium.launch(args=["--disable-gpu"])
    ctx = browser.new_context(viewport={"width": 2560, "height": 1440}, device_scale_factor=scale)
    page = ctx.new_page()
    for path in args:
        page.goto("file://" + os.path.abspath(path))
        page.evaluate("document.fonts.ready")
        page.wait_for_timeout(300)
        out = os.path.splitext(path)[0] + ".png"
        page.locator(".page").screenshot(path=out)
        print(out)
    browser.close()
