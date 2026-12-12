#!/usr/bin/env python3
"""Royal Decrees posters: every decree the mod adds, one page per group (every game, during the war, after the war), with
when it can be signed, what it does and what it costs, as the decree panel lists the effects.

Usage: tools/carousel/make_decrees.py [out_dir]          (default media/nexus/decrees in the repo)
Writes decrees-1-every-game.html, decrees-2-during-the-war.html, decrees-3-after-the-war.html and their fonts into out_dir;
tools/carousel/render_html.py turns them into PNGs (headless Chromium through Playwright).
Titles and effects are read from the source (RoyalDecrees.cs, ActionPointDecrees.cs, WarDecrees.cs, WarDecreesPostWar.cs);
the availability and summary of each decree are written below, and the script stops if a decree has none.
Fonts (OFL, Google Fonts) are downloaded once into ~/.cache/zillewar-fonts.
"""
import html
import os
import re
import shutil
import sys
import urllib.request

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.expanduser(sys.argv[1]) if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "media", "nexus", "decrees")
FONTS = os.path.expanduser("~/.cache/zillewar-fonts")
GF = "https://github.com/google/fonts/raw/main/ofl/"
FONT_URLS = {
    "Cinzel.ttf": GF + "cinzel/Cinzel%5Bwght%5D.ttf",
    "EBGaramond.ttf": GF + "ebgaramond/EBGaramond%5Bwght%5D.ttf",
    "EBGaramondItalic.ttf": GF + "ebgaramond/EBGaramond-Italic%5Bwght%5D.ttf",
}
VERSION = "1.5.0"

# title: (when it can be signed, what it does and what it costs)
TEXT = {
    # ---- every Rizia game
    "Forward Gas Contracts with Lespian Utilities": (
        "While world energy prices are high and Lespia is not hostile, if Rizia has energy to spare.",
        "A fixed share of Rizian gas is sold forward to Lespian utilities at today's high prices, with some nine billion guilders "
        "paid up front. The gas leaves every turn after, whatever the winter brings, and Perla will remember whether Rizia kept its word."),
    "Rumburgian Arms on GRACE Credit": (
        "From Turn 2, as a GRACE member on good terms with Rumburg. Not together with the Valgslandian package.",
        "Rifles and armored vehicles from Rumburg's arsenals on the Guild's cheap credit, paid off over four turns. The terms are "
        "generous because the purpose is political: Valgsland will read the deal as a choice of camp."),
    "Accept the Valgslandian Arms Package": (
        "From Turn 2, before any war, while Valgsland is not hostile and Lespia has no ATO base at Caleqabiz. Not together with the GRACE arms.",
        "Surplus Valgslandian rifles, artillery and trucks, well below western prices. Cheap and plentiful, but Rumburg takes it as "
        "an affront to the Guild, and the Coalition asks what the Crown is doing in such company."),
    "Royal Arms Export Controls": (
        "From Turn 2.",
        "No Rizian arms are sold abroad: the surplus is kept or scrapped, and every arms sale in the panel closes. The world takes "
        "note and Rizia's standing rises; the treasury loses a ready income, and those who profited from the trade resent it."),
    "Import Duties on Foreign Manufactures": (
        "From Turn 3, once Rizia depends on foreign goods or is warned that it soon will.",
        "Duties on imported machinery, vehicles and wares shelter Rizian workshops and fill the treasury, twice as much during "
        "foreign goods reliance. Prices rise, Rumburg calls it a breach of the Guild's spirit, and Sordland answers in kind."),
    "Repeal the Import Duties": (
        "While the import duties are in force.",
        "Foreign goods enter on the Guild's terms again. Prices ease and partners note the gesture, but the revenue goes, and the "
        "sheltered producers face competition once more."),
    "Energy Conservation Ordinance": (
        "From Turn 2, when energy runs low. Not while wartime fuel rationing is in force.",
        "Shop windows dark after ten, half the street lamps, monthly quotas on power and heating gas. Energy is saved without "
        "spending a guilder, and paid for in colder homes, shorter shifts and the industrialists' patience."),
    "Lift the Energy Conservation Ordinance": (
        "While the ordinance is in force.",
        "The quotas end and the cities are lit again. Shopkeepers welcome the evenings back, and the grid draws once more on every "
        "unit the Kingdom makes or buys."),
    "Royal Gold Bonds": (
        "Turns 2 to 5, while the Crown still owns its Royal Gold stake. Not together with the war loan.",
        "Bonds secured on the Crown's stake in Rizian Royal Gold raise fifteen billion guilders at once from the banks and the "
        "Houses. The coupons come out of the budget for six turns."),
    "Relax Labor Regulations [RNC Proposal]": (
        "From Turn 2 to the start of Turn 6, unless workers' rights laws or the MITZ concession on regulations have passed.",
        "The cap on hours, workshop inspections and sick-day protection are struck out. Employers cheer and the Coalition counts it "
        "in the Turn 6 tally; the miners of Brenas, the dockers of Monqiz and the RPP remember who signed it."),
    "Royal Tax Inspectorate for the Provinces": (
        "Turns 4 to 9, while the provinces do not pay their taxes in full.",
        "Royal auditors enter the ducal tax offices of Valenqiris, Brenas and Cardesse-Montaklar, turning arrears and leaks into "
        "steady revenue. The dukes take royal clerks in their counting houses as an insult to their ancient rights."),
    "Royal Old-Age Pensions [RPP Proposal]": (
        "From Turn 2 to the start of Turn 6.",
        "The first royal pension for subjects over sixty-five with twenty years of work, paid at every post office. The RPP carries "
        "the credit into every village of Brenas; the Coalition calls it a Malenyevist treasury, and the bill grows every turn."),
    "Shelters for the Refugees of Pales in Mermi": (
        "During the Pales war.",
        "Tents, field kitchens and a clinic on the edge of Mermi for the families fleeing Pales, fed for as long as that war lasts. "
        "Some ask why Rizian money feeds Palesian mouths; Thornbourgh and the Alliance of Nations notice who helped."),
    "Develop the Montaklar Coast Resorts": (
        "Turns 2 to 8, unless the drug trade is thriving.",
        "Hotels, a promenade and a rail spur on the Montaklar shore under House Azaro's patronage. Two turns of building, then "
        "tourists and seasonal work; the clergy of the coast frets, and the new lines draw on a stretched grid."),
    "Fund the Rizian Societies of Zille": (
        "Turns 2 to 7, before any war and before Zille's peaceful return.",
        "Quiet money through private foundations for Zille's Rizian clubs, schools, choirs and newspapers, and scholarships to the "
        "capital. Zille's Rizians grow louder and better organized; Wraclawitz knows exactly who pays."),
    "Prohibit Reformist Assemblies [RNC Proposal]": (
        "Turns 5 to 9, when the reform movement is strong and the Crown has not taken the path of reform.",
        "Reformist rallies, marches and congresses are banned and dispersed. The movement loses its crowds but not its grievances, "
        "House Sazon takes the ban as aimed at Brenas, and observers abroad take note."),
    "Royal Crackdown on Su Omina in Iza": (
        "Turns 5 to 9, while Su Omina destabilizes Iza, in a game without the Zille war.",
        "Gendarmes and royal intelligence arrest Su Omina's commanders and seize their arms caches, ending the destabilization. "
        "Wraclawitz welcomes it; House Toras resents soldiers in Iza, and the Crown loses its only fighters in Zille."),
    "Repeal the Non-Wruhecist Religious Tax": (
        "From Turn 8, while the tax stands, the state faith remains and Sal is not its guardian.",
        "Dastnurist and Golcondist congregations return to the same footing as the Wruhecist faithful. Sallabes and Rumburg "
        "welcome it; the Coalition calls it a surrender, and the treasury feels it every turn."),
    "Convene the Royal Interfaith Council": (
        "Turns 3 to 9, while the state faith stands and Sal's laws have not passed.",
        "Wruhecist priests, Dastnurist elders and Golcondist clerics meet each season to settle disputes before they reach the "
        "streets. The minorities gain a seat near the throne; the clergy resents it, and the council dissolves if Sal's laws pass."),
    "Open a Staff Course at the General Staff College": (
        "From the first construction decrees of Turn 1 to Turn 7.",
        "Captains and majors learn to draft orders and run operations on a map rather than on the parade ground. When the first "
        "class graduates, two turns later, the army gains one war action point, for the Pales war as well as Zille."),
    "Build a Field Telephone and Radio Network": (
        "From the first construction decrees of Turn 1 to Turn 7.",
        "Trunk lines between the garrisons and the General Staff, field radios for every brigade. Orders reach the front in minutes "
        "instead of hours, and once the network is complete the army gains one war action point."),
    "Draw Up Military Railway Timetables": (
        "Turn 1 to Turn 7, once the Staff Course has opened.",
        "The new staff officers and the Royal Railways plan mobilization timetables for every line. Troops and supplies arrive in "
        "days instead of weeks, and when the plans are ready the army gains one war action point."),
    # ---- during the war
    "Call Up the Brenas Reserve Divisions [RNC Proposal]": (
        "While the war is fought.",
        "Brenas reservists are recalled to the colors and mustered in Sallabes and Iza to refill the ranks. The Crown pays them "
        "until they are stood down, and House Sazon remembers whose province gave its sons first."),
    "Stand Down the Brenas Reserves": (
        "Once the war is over, if the reserves were called up.",
        "The reservists go home to their mines and farms and their pay ends. Where the guns have stopped but nothing is signed, "
        "the line is held by fewer and younger men."),
    "Impose Wartime Censorship": (
        "While the war is fought.",
        "Every dispatch, casualty list and photograph from the front passes the General Staff's censors. The Crown speaks of the "
        "war with one voice and gains authority each turn of it; foreign correspondents call the measure what it is."),
    "Lift Wartime Censorship": (
        "Once the war is over, if censorship was imposed.",
        "The censors leave the papers. Abroad it reads as a Crown with nothing left to hide; at home the Kingdom learns at last "
        "what the campaign in Zille really cost."),
    "Requisition the Merchant Fleet": (
        "While the war is fought.",
        "Freighters and ferries refitted in Monqiz and Fort Ales carry troops, fuel and shells: enough lift for one more Royal "
        "Marines unit. The shipping houses are paid the Admiralty's rates, not the market's."),
    "Wartime Fuel Rationing": (
        "While the war is fought. Not together with price controls.",
        "Fuel for civilians only against coupons, private motoring two days a week, the rest to the front. The reserves stretch "
        "further, and queues form at every pump in Rizia."),
    "Safe Conduct for Wehzek Deserters": (
        "While the war is fought.",
        "Leaflets and broadcasts promise Wehzek soldiers safe conduct, hot food and gold for their rifles, and the Zille garrison "
        "weakens. The old officers call it buying victory with coin; the paymasters call it cheaper than a battle."),
    "Royal Protection of Wehzek Subjects": (
        "From the declaration. Not together with internment.",
        "Rizia's Wehzeks stay under the King's protection, their homes, shops and sanctuaries guarded. Nationalists call it soft; "
        "abroad it shows the war is with Smolak's army, and Smolak brings one grievance fewer to the peace table."),
    "Internment of Wehzek Nationals": (
        "While the war is fought. Not together with royal protection.",
        "Wehzek men of fighting age are held in camps in the interior, their property under royal administration. Wehlen's "
        "informants go quiet; the pits lose miners, the camps cost every turn, and the world remembers."),
    "Release the Wehzek Internees": (
        "Once the war is over, if the camps were opened.",
        "The camps close and the property is returned. Little Wraclawitz welcomes its men back, and those who cheered the trucks "
        "say the King forgot the war before its graves had grassed over."),
    "Pensions for the Veterans of Zille": (
        "Once the war is over.",
        "A pension and a medal for every soldier of the campaign, pensions for life for the widows and orphans of the fallen, "
        "free care for the wounded. A weight on the treasury for years, and authority every turn."),
    "War Loan of the Zille Campaign": (
        "While the war is fought. Not together with the Royal Gold Bonds.",
        "The banks of Porte Drazon and Monqiz pay for the campaign at once. The bill comes due in peace: five turns of "
        "repayments after the guns fall silent, victory or defeat."),
    "Seize Wehzek State Assets": (
        "While the war is fought.",
        "Wehlen's accounts, consulates and state cargoes in Rizia are sequestered. The treasury gains at a stroke what Wraclawitz "
        "kept in Monqiz; investors ask whose deposits are next, and Smolak remembers it at the peace talks."),
    "Put the Iza Works on a War Footing": (
        "While the war is fought.",
        "The Iza arms works take the War Office's orders: shifts doubled, shells and rifles first, equipment for the front every "
        "turn. The shops of Iza run short, and the district's power goes to the foundries."),
    "Raise the Zillean Legion": (
        "While the war is fought.",
        "Zilleans who fled the lease enlist under the Rizian flag, trained at Sallabes and led by Rizian officers: one new infantry "
        "division. If the war is lost, the families they left in Zille pay first."),
    "Price Controls on Bread and Fuel [RPP Proposal]": (
        "While the war is fought. Not together with fuel rationing.",
        "Bread, flour, oil, coal and fuel stay at their price on the day of the declaration, and the treasury pays the difference. "
        "Families do not pay for the war at the baker's; the merchants foresee a black market."),
    # ---- after the war
    "Civil Administration for Zille City": (
        "After a divided war, while Rizia holds Zille city.",
        "Civil servants take Zille city over from the army: curfews end, the harbor opens at night, the council meets again under "
        "a royal commissioner. Cheaper and gentler rule, handed over unwillingly by House Azaro's generals."),
    "Rebuild the Harbor of Zille": (
        "After the war, if Zille is liberated or its city is held.",
        "The wrecked quays and cranes are rebuilt, and the old fish market where the Queen Mother played as a girl is restored stone "
        "by stone. Two turns of building, then trade every turn; Monqiz watches a rival port rise."),
    "Loyalty Oath for the Officials of Zille": (
        "After the war, holding Zille, unless the treaty protects its Wehzeks. Not together with Wehzek schools and courts.",
        "Every official, teacher, judge and policeman of the old administration swears allegiance to the Crown or leaves. Brenas "
        "cheers; many Wehzeks leave, and the foreign press reports every family that does."),
    "Wehzek Schools and Courts in Zille": (
        "After the war, holding Zille. Not together with the loyalty oath.",
        "Wehzek schools, bilingual courts and signs in both languages wherever Wehzeks live. One reason fewer to look north, and "
        "praise abroad; in Brenas they ask what the war was for."),
    "Release the Wehzek Prisoners of War": (
        "Once the war is over.",
        "The Wehzek prisoners go home under Alliance escort, paid for or not, and the camps close. Konstantium thanks Rizia; the "
        "last hostage is gone, and the families of the dead ask why Smolak's men go home first."),
    "Ransom Our Soldiers": (
        "After a war that lost Zille.",
        "The Crown pays Wraclawitz, through Alliance intermediaries, to bring the captured Rizian soldiers home. Mothers see their "
        "sons before winter; Smolak is paid for his victory a second time."),
    "Court-Martial of the Zille Commanders": (
        "After a war that did not liberate Zille, up to Turn 9. Not together with the inquiry.",
        "The commanders of the failed operations stand trial in Porte Drazon. The public has its culprits and the defeat's penalty "
        "ends; House Azaro never forgives it."),
    "Royal Commission of Inquiry into the Zille Campaign": (
        "After a war that did not liberate Zille, up to Turn 9. Not together with the court-martial.",
        "Judges, retired officers and delegates examine the campaign and report in public. The King shares the blame, the army is "
        "spared a witch hunt, and its lessons serve in the wars to come."),
    "Suspend Reparation Payments to Wehlen": (
        "After a lost war, while Rizia pays reparations to Wehlen.",
        "The payments end, on the ground that a treaty signed under the guns does not bind a free kingdom. Brenas cheers and the "
        "treasury breathes; Konstantium and Thornbourgh read a broken word."),
    "Repay the Rumburgian War Credits Early": (
        "After the war, while Rumburg's war credits are still being repaid.",
        "Queen Beatrice's war credits are paid off in one sum, years early. Thornbourgh is pleased and no one there can call Rizia a "
        "client; the money is missed at home."),
    "Settle Lespia's Accounts": (
        "After the war, if Lespia holds a grievance and Rizia has Aureus gas to offer.",
        "Discounted Aureus gas for three turns and the King's personal regrets sent to Perla. Lespia's trade may return; those who "
        "know who planned the bombing in Zille ask why Rizia is the one paying."),
    "Redirect Trade Through the South": (
        "From the declaration, while Valgsland's embargo lasts.",
        "Royal guarantees and cheaper port fees send cargoes through Derdian and Morellan ports. The embargo costs less while it "
        "lasts, but the trade is slower and dearer, and Contana sees Rizia choosing a camp."),
}

# themes on each page, in order; every decree of the page must be in exactly one (the card still names its panel tab)
THEMES = {
    "decrees-1-every-game": [
        ("Trade and Arms", ["Forward Gas Contracts with Lespian Utilities", "Rumburgian Arms on GRACE Credit",
                            "Accept the Valgslandian Arms Package", "Royal Arms Export Controls"]),
        ("The Treasury", ["Import Duties on Foreign Manufactures", "Repeal the Import Duties", "Royal Gold Bonds",
                          "Royal Tax Inspectorate for the Provinces"]),
        ("Energy", ["Energy Conservation Ordinance", "Lift the Energy Conservation Ordinance"]),
        ("Party Proposals", ["Relax Labor Regulations [RNC Proposal]", "Royal Old-Age Pensions [RPP Proposal]",
                             "Prohibit Reformist Assemblies [RNC Proposal]"]),
        ("Across the Kingdom", ["Develop the Montaklar Coast Resorts", "Shelters for the Refugees of Pales in Mermi",
                                "Royal Crackdown on Su Omina in Iza", "Fund the Rizian Societies of Zille"]),
        ("Faith", ["Repeal the Non-Wruhecist Religious Tax", "Convene the Royal Interfaith Council"]),
        ("Military Reform", ["Open a Staff Course at the General Staff College", "Build a Field Telephone and Radio Network",
                             "Draw Up Military Railway Timetables"]),
    ],
    "decrees-2-during-the-war": [
        ("Mobilization", ["Call Up the Brenas Reserve Divisions [RNC Proposal]", "Stand Down the Brenas Reserves",
                          "Requisition the Merchant Fleet", "Raise the Zillean Legion", "Pensions for the Veterans of Zille"]),
        ("Paying for the War", ["Put the Iza Works on a War Footing", "War Loan of the Zille Campaign", "Seize Wehzek State Assets"]),
        ("The Home Front", ["Impose Wartime Censorship", "Lift Wartime Censorship", "Wartime Fuel Rationing",
                            "Price Controls on Bread and Fuel [RPP Proposal]"]),
        ("The Wehzeks", ["Safe Conduct for Wehzek Deserters", "Royal Protection of Wehzek Subjects", "Internment of Wehzek Nationals",
                         "Release the Wehzek Internees"]),
    ],
    "decrees-3-after-the-war": [
        ("Governing Zille", ["Civil Administration for Zille City", "Rebuild the Harbor of Zille",
                             "Loyalty Oath for the Officials of Zille", "Wehzek Schools and Courts in Zille"]),
        ("Prisoners", ["Release the Wehzek Prisoners of War", "Ransom Our Soldiers"]),
        ("The Reckoning", ["Court-Martial of the Zille Commanders", "Royal Commission of Inquiry into the Zille Campaign"]),
        ("Accounts Abroad", ["Suspend Reparation Payments to Wehlen", "Repay the Rumburgian War Credits Early",
                             "Settle Lespia's Accounts", "Redirect Trade Through the South"]),
    ],
}

PAGES = [
    ("decrees-1-every-game", "In Every Rizia Game", "War or peace. Signed from the Royal Decrees panel like any other decree.",
     ("RoyalDecrees", "ActionPointDecrees")),
    ("decrees-2-during-the-war", "During the War", "From the declaration of war on Turn 4 until the guns fall silent, or just after.",
     ("WarDecrees",)),
    ("decrees-3-after-the-war", "After the War", "Offered by how the war ended: Zille liberated, divided or lost.",
     ("WarDecreesPostWar",)),
]


def literal(s, i):
    out = ""
    while True:
        m = re.compile(r'\s*\$?"((?:[^"\\]|\\.)*)"').match(s, i)
        if not m:
            return out.replace("\\n", "\n").replace('\\"', '"'), i
        out += m.group(1)
        i = m.end()
        if re.compile(r'\s*\+\s*\$?"').match(s, i):
            i = re.compile(r"\s*\+").match(s, i).end()
        else:
            return out.replace("\\n", "\n").replace('\\"', '"'), i


def decrees(files):
    items = []
    for f in files:
        s = open(os.path.join(ROOT, "ZilleWar", f + ".cs"), encoding="utf-8").read()
        for m in re.finditer(r'new\((\w+), "(\w+)", \w+,\s*', s):
            title, i = literal(s, m.end())
            if not title:
                continue
            i = re.compile(r"\s*,\s*").match(s, i).end()
            cost, _ = literal(s, i)
            items.append((m.group(2), title, [c for c in cost.split("\n") if c]))
    return items


# ---- effect chips: kind (gain, cost, other) and an icon by what they touch

GOOD_ENDS = ("Ends Su Omina", "Ends the Global Perception Penalty", "Ends the Reparations", "Ends the Rumburgian Credit",
             "Ends the Defeat", "Ends Brenas Reserve Pay")


def kind(text):
    if "Garrison Strength" in text:
        return "gain"
    if text.startswith("Ends"):
        return "gain" if text.startswith(GOOD_ENDS) else "other"
    if text.startswith("~"):
        return "other"
    if text.startswith("+"):
        return "gain"
    if text.startswith("-"):
        return "cost"
    return "other"


ICONS = {
    # 24x24 line icons, stroke currentColor
    "authority": '<path d="M3 18h18M4 18l-1-10 5 4 4-7 4 7 5-4-1 10"/>',
    "budget": '<ellipse cx="12" cy="6.5" rx="7" ry="3"/><path d="M5 6.5v5c0 1.7 3.1 3 7 3s7-1.3 7-3v-5M5 11.5v5c0 1.7 3.1 3 7 3s7-1.3 7-3v-5"/>',
    "energy": '<path d="M13 2 4 14h7l-1 8 9-12h-7z"/>',
    "world": '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3c3 3.2 3 14.8 0 18M12 3c-3 3.2-3 14.8 0 18"/>',
    "military": '<path d="M12 3 4 6v6c0 4.5 3.4 8 8 9 4.6-1 8-4.5 8-9V6z"/>',
    "time": '<path d="M6 3h12M6 21h12M7 3c0 5 5 6 5 9s-5 4-5 9M17 3c0 5-5 6-5 9s5 4 5 9"/>',
    "tourism": '<circle cx="12" cy="12" r="4"/><path d="M12 2v3M12 19v3M2 12h3M19 12h3M5 5l2 2M17 17l2 2M5 19l2-2M17 7l2-2"/>',
    "end": '<circle cx="12" cy="12" r="9"/><path d="M8 12h8"/>',
    "garrison": '<path d="M4 21V9l3 2V8l3 2V7h4v3l3-2v3l3-2v12zM10 21v-5h4v5"/>',
}


def icon(text):
    t = text.lower()
    if t.startswith("~"):
        return "time"
    if "garrison" in t:
        return "garrison"
    if t.startswith("ends"):
        return "end"
    for key, name in (("authority", "authority"), ("budget", "budget"), ("energy", "energy"), ("perception", "world"),
                      ("tourism", "tourism"), ("military", "military"), ("tanks", "military"), ("vehicles", "military"),
                      ("marines", "military"), ("infantry", "military"), ("manpower", "military"), ("action points", "military")):
        if key in t:
            return name
    return "end"


def chip(text):
    shown = text[1:] if text.startswith("~") else text
    m = re.match(r"([+-]\d+)\s+(.*)", shown)
    body = (f'<b>{html.escape(m.group(1).replace("-", "−"))}</b> {html.escape(m.group(2))}' if m else html.escape(shown))
    return (f'<span class="chip {kind(text)}"><svg viewBox="0 0 24 24">{ICONS[icon(text)]}</svg>'
            f'<span>{body}</span></span>')


def card(cat, title, chips):
    when, what = TEXT[title]
    party = re.search(r"\[(\w+) Proposal\]", title)
    name = re.sub(r"\s*\[\w+ Proposal\]", "", title)
    tag = f'<span class="party">{party.group(1)} proposal</span>' if party else ""
    return f"""
    <article class="card">
      <div class="meta"><span class="cat">{cat} decree</span>{tag}</div>
      <h3>{html.escape(name)}</h3>
      <p class="what">{html.escape(what)}</p>
      <div class="chips">{''.join(chip(c) for c in chips)}</div>
      <p class="when"><span>Available</span>{html.escape(when)}</p>
    </article>"""


CSS = """
@font-face { font-family: Cinzel; src: url(fonts/Cinzel.ttf); font-weight: 400 900; }
@font-face { font-family: Garamond; src: url(fonts/EBGaramond.ttf); font-weight: 400 800; }
@font-face { font-family: Garamond; src: url(fonts/EBGaramondItalic.ttf); font-style: italic; font-weight: 400 800; }
:root {
  --paper: #efe3c8; --paper-hi: #f7efdc; --ink: #2b1f17; --ink-soft: #5a4632; --rule: rgba(92, 62, 34, .38);
  --maroon: #6e1f22; --maroon-deep: #4a1215; --gold: #b8913f; --gold-hi: #e9d39a;
  --gain: #2f6b35; --cost: #9a2a22; --other: #6a5536;
}
* { box-sizing: border-box; margin: 0; padding: 0; }
html, body { width: 2560px; background: #1c1210; }
body { font-family: Garamond, serif; color: var(--ink); -webkit-font-smoothing: antialiased; }
.page {
  position: relative; width: 2560px; padding: 0 0 70px;
  background:
    radial-gradient(ellipse at 50% 0%, rgba(255, 250, 235, .55), transparent 60%),
    radial-gradient(ellipse at 50% 120%, rgba(110, 70, 30, .28), transparent 55%),
    var(--paper);
}
.page::before {
  content: ""; position: absolute; inset: 0; pointer-events: none; opacity: .35; mix-blend-mode: multiply;
  background-image: url("data:image/svg+xml;utf8,<svg xmlns='http://www.w3.org/2000/svg' width='300' height='300'><filter id='n'><feTurbulence type='fractalNoise' baseFrequency='.85' numOctaves='3' stitchTiles='stitch'/><feColorMatrix values='0 0 0 0 .45  0 0 0 0 .33  0 0 0 0 .2  0 0 0 .55 0'/></filter><rect width='100%' height='100%' filter='url(%23n)'/></svg>");
}
.page::after {
  content: ""; position: absolute; inset: 22px; border: 2px solid var(--gold); outline: 1px solid var(--rule);
  outline-offset: 7px; pointer-events: none;
}
header { position: relative; text-align: center; padding: 92px 120px 0; }
.crown { width: 64px; height: 64px; color: var(--maroon); margin: 0 auto 6px; display: block; }
.kicker { font-family: Cinzel; font-weight: 700; letter-spacing: .42em; font-size: 22px; color: var(--ink-soft); }
h1 { font-family: Cinzel; font-weight: 900; font-size: 120px; letter-spacing: .08em; color: var(--maroon); line-height: 1.02; margin-top: 10px; }
.sub { font-style: italic; font-size: 34px; color: var(--ink-soft); margin-top: 8px; }
.ornament { display: flex; align-items: center; gap: 18px; justify-content: center; margin: 34px auto 0; width: 1200px; }
.ornament i { flex: 1; height: 1px; background: linear-gradient(90deg, transparent, var(--gold) 30%, var(--gold) 70%, transparent); }
.ornament b { width: 12px; height: 12px; transform: rotate(45deg); background: var(--gold); }
.band {
  position: relative; margin: 40px 100px 0; padding: 26px 40px; text-align: center; color: var(--gold-hi);
  background: linear-gradient(180deg, var(--maroon), var(--maroon-deep)); border: 1px solid #2a0a0b;
  box-shadow: inset 0 0 0 4px var(--maroon-deep), inset 0 0 0 5px rgba(233, 211, 154, .55);
}
.band h2 { font-family: Cinzel; font-weight: 800; font-size: 46px; letter-spacing: .16em; }
.band h2 em { font-style: normal; color: #fff4d6; }
.band p { font-style: italic; font-size: 27px; color: rgba(247, 233, 200, .86); margin-top: 4px; }
.grid { position: relative; display: grid; grid-template-columns: repeat(4, 1fr); column-gap: 34px; padding: 44px 100px 0; align-items: start; }
#src { position: absolute; left: 0; top: 0; width: 564.5px; visibility: hidden; }
.group-head.cont::before { content: none; }
.group-head small { font-size: 15px; letter-spacing: .2em; color: var(--ink-soft); font-weight: 700; }
.group-head {
  display: flex; align-items: center; gap: 14px; margin: 6px 0 14px;
  font-family: Cinzel; font-weight: 800; font-size: 22px; letter-spacing: .3em; color: var(--maroon);
}
.group-head::after { content: ""; flex: 1; height: 1px; background: var(--rule); }
.card {
  position: relative; margin-bottom: 26px; padding: 24px 28px 20px;
  background: linear-gradient(180deg, var(--paper-hi), #f3e8d0);
  border: 1px solid var(--rule); box-shadow: 0 1px 0 rgba(255, 255, 255, .6) inset, 0 6px 16px -10px rgba(60, 35, 15, .55);
}
.card::before { content: ""; position: absolute; left: 0; top: 0; bottom: 0; width: 4px; background: var(--gold); opacity: .8; }
.meta { display: flex; align-items: center; gap: 10px; margin-bottom: 6px; }
.cat { font-family: Cinzel; font-weight: 700; font-size: 15px; letter-spacing: .24em; color: var(--ink-soft); text-transform: uppercase; }
.party {
  font-family: Cinzel; font-weight: 700; font-size: 13px; letter-spacing: .14em; text-transform: uppercase;
  color: var(--paper-hi); background: var(--maroon); padding: 3px 9px 2px; border-radius: 2px;
}
h3 { font-family: Garamond; font-weight: 700; font-size: 33px; line-height: 1.1; color: var(--ink); letter-spacing: .005em; }
.what { font-size: 23px; line-height: 1.36; color: #3a2b20; margin-top: 10px; hyphens: auto; }
.chips { display: flex; flex-wrap: wrap; gap: 8px; margin-top: 16px; }
.chip {
  display: inline-flex; align-items: center; gap: 7px; padding: 5px 12px 5px 9px; border-radius: 3px;
  font-size: 20px; line-height: 1.15; border: 1px solid currentColor;
}
.chip svg { width: 19px; height: 19px; flex: none; fill: none; stroke: currentColor; stroke-width: 2; stroke-linecap: round; stroke-linejoin: round; }
.chip b { font-weight: 800; }
.chip.gain { color: var(--gain); background: rgba(47, 107, 53, .09); }
.chip.cost { color: var(--cost); background: rgba(154, 42, 34, .08); }
.chip.other { color: var(--other); background: rgba(106, 85, 54, .08); }
.when { margin-top: 16px; padding-top: 12px; border-top: 1px dashed var(--rule); font-style: italic; font-size: 20px; line-height: 1.35; color: var(--ink-soft); }
.when span { font-style: normal; font-family: Cinzel; font-weight: 700; font-size: 14px; letter-spacing: .22em; text-transform: uppercase; color: var(--maroon); margin-right: 10px; }
footer { position: relative; display: flex; justify-content: space-between; align-items: center; margin: 24px 100px 0; padding-top: 22px; border-top: 1px solid var(--rule); }
.legend { display: flex; gap: 12px; align-items: center; }
.legend .chip { font-size: 18px; }
.note { font-style: italic; font-size: 20px; color: var(--ink-soft); max-width: 760px; text-align: right; line-height: 1.3; }
.colophon { position: relative; text-align: center; margin-top: 22px; font-family: Cinzel; font-weight: 700; font-size: 16px; letter-spacing: .28em; color: var(--ink-soft); }
"""

# Flow the themed groups into four columns of about equal height, measured in the browser: a card goes to the next column once
# the current one would pass a quarter of the total by more than half the card; a theme split across columns repeats its
# heading there, marked "continued".
LAYOUT = """
(() => {
  const cols = [...document.querySelectorAll('.grid .col')];
  const src = document.getElementById('src');
  const h = el => { const s = getComputedStyle(el); return el.offsetHeight + parseFloat(s.marginTop) + parseFloat(s.marginBottom); };
  const blocks = [];
  for (const g of src.querySelectorAll('.group')) {
    const head = g.querySelector('.group-head');
    g.querySelectorAll('.card').forEach((c, i) => blocks.push({ theme: g.dataset.theme, head, card: c, first: i === 0 }));
  }
  const height = b => h(b.card) + (b.first ? h(b.head) : 0);
  const total = blocks.reduce((a, b) => a + height(b), 0), target = total / 4;
  let k = 0, acc = 0, lastTheme = null;
  for (const b of blocks) {
    const hb = height(b);
    if (k < 3 && acc > 0 && acc + hb / 2 > target) { k++; acc = 0; }
    const col = cols[k];
    if (b.first) { col.appendChild(b.head.cloneNode(true)); }
    else if (!col.children.length) {
      const c = b.head.cloneNode(true); c.innerHTML = b.theme + ' <small>· CONTINUED</small>'; col.appendChild(c); acc += h(c);
    }
    col.appendChild(b.card);
    acc += hb;
  }
  src.remove();
})();
"""

CROWN = ('<svg class="crown" viewBox="0 0 64 64" fill="currentColor"><path d="M10 46h44l3-26-12 9-13-17-13 17-12-9z"/>'
         '<rect x="9" y="49" width="46" height="6" rx="1"/><circle cx="7" cy="18" r="3.4"/><circle cx="32" cy="9" r="3.6"/>'
         '<circle cx="57" cy="18" r="3.4"/></svg>')


def page(slug, name, sub, items, n_total, index):
    by_title = {t: (c, chips) for c, t, chips in items}
    themed = [t for _, ts in THEMES[slug] for t in ts]
    assert sorted(themed) == sorted(by_title), f"{slug}: themes and decrees differ: {set(themed) ^ set(by_title)}"
    groups = []
    for theme, titles in THEMES[slug]:
        cards = "".join(card(by_title[t][0], t, by_title[t][1]) for t in titles)
        groups.append(f'<section class="group" data-theme="{html.escape(theme.upper())}">'
                      f'<div class="group-head">{html.escape(theme.upper())}</div>{cards}</section>')
    legend = "".join(chip(t) for t in ("+1 Gain", "-1 Cost", "~Other effects"))
    return f"""<!doctype html><html><head><meta charset="utf-8"><title>{name}</title><style>{CSS}</style></head><body>
<div class="page">
  <header>
    {CROWN}
    <div class="kicker">THE ZILLE WAR · WLEEAF EDITION</div>
    <h1>ROYAL DECREES</h1>
    <div class="sub">{n_total} new decrees for the Kingdom of Rizia · page {index} of 3</div>
    <div class="ornament"><i></i><b></b><i></i></div>
  </header>
  <section class="band"><h2>{name.upper()} · <em>{len(items)}</em></h2><p>{html.escape(sub)}</p></section>
  <main class="grid"><div class="col"></div><div class="col"></div><div class="col"></div><div class="col"></div></main>
  <div id="src">{''.join(groups)}</div>
  <footer>
    <div class="legend">{legend}</div>
    <div class="note">Effects as the decree panel lists them. Most decrees also move the Houses, the councilors and opinion abroad.</div>
  </footer>
  <div class="colophon">SUZERAIN: THE ZILLE WAR (WLEEAF EDITION) {VERSION} · A FAN MOD, NOT AFFILIATED WITH TORPOR GAMES</div>
</div><script>{LAYOUT}</script></body></html>"""


def main():
    os.makedirs(os.path.join(OUT, "fonts"), exist_ok=True)
    for name, url in FONT_URLS.items():
        path = os.path.join(FONTS, name)
        if not os.path.exists(path):
            os.makedirs(FONTS, exist_ok=True)
            urllib.request.urlretrieve(url, path)
        shutil.copy(path, os.path.join(OUT, "fonts", name))
    pages = [(slug, name, sub, decrees(files)) for slug, name, sub, files in PAGES]
    missing = [t for *_, items in pages for _, t, _ in items if t not in TEXT]
    assert not missing, f"no text for: {missing}"
    total = sum(len(items) for *_, items in pages)
    for k, (slug, name, sub, items) in enumerate(pages, 1):
        with open(os.path.join(OUT, slug + ".html"), "w", encoding="utf-8") as f:
            f.write(page(slug, name, sub, items, total, k))
        print(f"{slug}.html: {len(items)} decrees")


if __name__ == "__main__":
    main()
