# Nexus Mods page: The Zille War (Wleeaf Edition) 2.0.0

Everything for the 2.0.0 page at https://www.nexusmods.com/suzerain/mods/20, made here and not uploaded anywhere.

| file | what |
|---|---|
| `fields.txt` | every field of the page (name, summary, category, tags, AI disclosure, file, old files to archive, changelog, requirements, permissions, source, VirusTotal), the image upload order with captions, and the placeholders to fill |
| `description.bbcode` | the description, Nexus BBCode; each `{IMG:name}` is swapped for the image's URL after upload (list in `fields.txt`) |
| `preview.html` | a local mock-up of the page in Nexus's dark theme (open it in a browser) |
| `images/` | header (2600x744 and 1300x372), main image (1920x1080), `gallery/` (1920x1080 JPG), `sections/` (description headers, 1800x220 PNG), `contact-sheet.png` |
| `upload/` | the file to upload, gitignored: the GitHub v2.0.0 asset `Suzerain-The-Zille-War-2.0.0.zip`, sha256 `dbb43b9f…c2515c309` |
| `src/` | the sources: HTML/CSS pages rendered with Playwright (`render.mjs`), the screenshots they frame (`shots/`), the fonts (OFL), `fields.json`, `gallery.json`, `sections.json`, `build-page.py` (preview, fields.txt, contact sheet), and `playtest/`, the configs of the game runs the screenshots come from |

Rebuild: `cd src && node render.mjs && python3 build-page.py` (Chrome, playwright-core, Python 3 with Pillow and
fontTools). The pipeline is the Story Kit page's (`modkit/release/nexus/story-kit-page`), with its own look.

## The look

A General Staff dispatch file. The ground is an olive-drab army folder; the title is stencilled on it in paint
(Saira Stencil One); every caption is typed on telegraph tape pasted over it and ends in a red STOP (Courier Prime);
the censor's red rubber stamp says where each scene happens; Rizia's white and orange, the halves of the royal arms,
run down the folder's tab. Each gallery image is a numbered dispatch with a print of the screenshot under it. The
section headers are single strips of tape, numbered. No Torpor Games logo or key art is used as branding; the game
appears only in the screenshots. No image on the page is AI-generated (the war map's terrain inside the game's
screenshots is the mod's own AI-made art, disclosed in the fields).

## The screenshots

Every in-game picture is a real Suzerain 4.0.0.1.218 screenshot of The Zille War 2.0.0 with the Suzerain Story Kit
0.1.0, at 1920x1080, from headless runs of `modkit/tools/run-headless.sh` with the kit's isolated test prefix. The game
folder was a btrfs reflink copy of the player's, with the released kit zip and the released Zille War zip extracted
into it and no other story mod; it was deleted afterwards, so the player's game folder, its `StoryMods` and the
player's saves were never touched (the runs checksum the save folder before and after). The runs start from the
playtest campaign's Turn 4 save (`~/.local/share/modkit/test-fixtures`); their configs are in `src/playtest/`.
`main-menu.png` is the Story Kit page's menu shot of the same install. Run C (`C.json`) takes each phase's cities with
the driver's `capture` action, so the war is won; its war is not played for real. Gallery 08 (`report-won.png`) is the final report of that run.
Whether the enemy retakes a city before a phase ends varies from run to run, so the ending (liberated or divided) does too.
