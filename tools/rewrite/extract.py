"""Collect the prose runs of the mod's C# (dialogue, narration, news, reports) into work/units/<File>.json.

usage: extract.py [File.cs ...]   (default: every ZilleWar/*.cs)
"""
import glob, json, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import cslex

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
OUT = os.path.join(ROOT, 'tools', 'rewrite', 'work', 'units')
# decree, codex and probe files: only their news/report texts are prose for this pass
PANEL_FILES = re.compile(r'(Decrees|RoyalDecrees|WorldCodex|ActionPointDecrees)')
# plumbing: no player-facing prose (logs, probes, map, save handling)
NO_PROSE = re.compile(r'^(Core|Vanilla|LuaLint|LuaFix|WarProbe|AnDiagnostics|SelfTest|Trace|WarDebug|MainMenuBadge|MenuFixes|Scheduler|EntityReload|NewGameReset|OwnershipCheck|WarSaveSlot|PhaseResume|StableHash|Polyfills|ArmyCarry|ZilleData|ZilleMapSwap|UnitTypes|WarFlags|WarState|FragmentKeeper|Talk|Audit|LateKit|SweepEarlyKit|SweepLateKit)\.cs$')
NEWS_CTX = {'P', 'Paper', 'News', 'Report', 'Rep', 'By', 'ByP', 'Publish', 'Dispatch', 'Join', 'When', 'Say', 'SayIf', 'Line'}
SKIP_CTX = re.compile(r'^(Insert|GetType|Msg|Warning|Error|Log|AppendLine|WriteLine|Lua|GetBool|GetInt|GetString|Set|Register|Expose|ExposePlain|Talk|'
                      r'Opt|Cost|EventOption|Decree|Policy|Status|Situation|Exception|InvalidOperationException|Rewrite|AppendNews|'
                      r'AppendReport|AddRow|And|Or|Not|Eq|Is|V|Add|Find|FindVanilla|Contains|StartsWith|Replace|Equals|Split|Format)$')
SKIP_NAMED = re.compile(r'\|(menu|condition|script|luaCondition|luaScript|sequence|name|cost|hooks|conv|speaker|title|key):$')
CODE = re.compile(r'Variable\[|RiziaDLC|ZilleWar\.|==|~=|\bthen\b|\bend\b|\(\)|AddConversant|PlaySceneMusic|Rizia/Turn|'
                  r'\w_\w|\.png|\.json|EnableToken|SetVariable|^\s*[A-Z][A-Za-z]+\s*$')


def prose(text):
    plain = re.sub(r'<<\d+>>', ' ', text)
    words = re.findall(r"[A-Za-z][A-Za-z'’-]*", plain)
    return len(words) >= 4 and re.search(r'[a-z]{3}', plain) and not CODE.search(text)


def ctx_lines(src, start, n=3):
    a = src.rfind('\n', 0, start)
    for _ in range(n):
        a = src.rfind('\n', 0, a)
    return src[a + 1:start].strip()[-400:]


def extract(path):
    src = open(path, encoding='utf-8').read()
    name = os.path.basename(path)
    panel = bool(PANEL_FILES.search(name))
    if NO_PROSE.match(name):
        return []
    units = []
    for r in cslex.runs(src):
        text, holes = cslex.flatten(r)
        if not prose(text):
            continue
        key = cslex.context_key(src, r['start'])
        short = re.sub(r'^.*\.', '', key)
        base = short.split('|')[0].lstrip('{')
        if SKIP_CTX.match(base) or SKIP_NAMED.search(short) or short.startswith('stmt|') and re.search(r'Lua|Script|Condition|Var', short):
            continue
        if panel and base not in NEWS_CTX:
            continue
        units.append({'id': f'{name}:{len(units) + 1}', 'text': text, 'holes': [h[1] for h in holes], 'kinds': [h[0] for h in holes],
                      'ctx': short, 'code_before': ctx_lines(src, r['start'])})
    return units


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    files = sys.argv[1:] or sorted(glob.glob(os.path.join(ROOT, 'ZilleWar', '*.cs')))
    tot = words = 0
    for f in files:
        u = extract(f)
        if not u:
            continue
        json.dump(u, open(os.path.join(OUT, os.path.basename(f) + '.json'), 'w'), indent=1, ensure_ascii=False)
        w = sum(len(re.findall(r"[A-Za-z']+", re.sub(r'<<\d+>>', '', x['text']))) for x in u)
        tot += len(u); words += w
        print(f'{os.path.basename(f):32} {len(u):5} units {w:7} words')
    print('total', tot, 'units', words, 'words')
