"""Second pass for reports only: the first rewrite turned some of them into storytelling. Collect every prose unit that sits in a
report (a Report/Rep/AppendReport call, a method whose name says Report, AfterAction.cs, ZilleReports.cs), pair it with its
text before the first rewrite, and write work/units_reports/<File>.json for rewrite.py with REWRITE_SET=reports.

usage: reports.py [File.cs ...]   (default: every ZilleWar/*.cs)
"""
import glob, json, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import cslex, extract

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
OUT = os.path.join(HERE, 'work', 'units_reports')
REPORT_CALL = re.compile(r'(^|\.)(Report|Rep|AppendReport|StaffReport|FullReport)$')
REPORT_METHOD = re.compile(r'Report')
WHOLE_FILE = {'AfterAction.cs', 'ZilleReports.cs'}


def masked(src):
    """The source with every string literal's contents blanked, so parens inside strings don't count."""
    s = list(src)
    for t in cslex.lex(src):
        if t[0] == 'lit':
            for i in range(t[1].start + 1, t[1].end - 1):
                if s[i] not in '\n':
                    s[i] = ' '
    return ''.join(s)


def ancestors(m, start):
    """Callee names of every unclosed '(' around start, and the name of the enclosing method."""
    calls, depth, i = [], 0, start - 1
    method = None
    while i >= 0:
        ch = m[i]
        if ch in ')]}':
            depth += 1
        elif ch in '([{':
            if depth == 0:
                if ch == '(':
                    mm = re.search(r'([A-Za-z_][A-Za-z0-9_\.]*)\s*$', m[max(0, i - 80):i])
                    if mm:
                        calls.append(mm.group(1))
                elif ch == '{':
                    head = m[max(0, i - 300):i]
                    mm = re.search(r'\b(?:static|void|string|private|public|internal)\b[^;{}=]*?\b([A-Za-z_]\w*)\s*\([^;{}]*\)\s*$', head)
                    if mm:
                        method = mm.group(1)
                        break
            else:
                depth -= 1
        i -= 1
    return calls, method


def originals(name):
    """current text -> text before the first rewrite, from the backups and the first pass's results."""
    pairs = {}
    srcs = []
    prev_u, prev_o = (os.path.join(HERE, 'work', 'prev', name + s) for s in ('.json', '.out.json'))
    if os.path.exists(prev_u) and os.path.exists(prev_o):
        srcs.append(({u['id']: u for u in json.load(open(prev_u))}, json.load(open(prev_o))['accepted']))
    bk = os.path.join(HERE, 'work', 'backup', name)
    outp = os.path.join(HERE, 'work', 'out', name + '.json')
    if os.path.exists(bk) and os.path.exists(outp):
        srcs.append(({u['id']: u for u in extract.extract(bk)}, json.load(open(outp))['accepted']))
    for old_units, acc in srcs:
        for k, new in acc.items():
            u = old_units.get(k)
            if u:
                pairs.setdefault(new, u['text'])
    return pairs


def collect(path):
    name = os.path.basename(path)
    if extract.NO_PROSE.match(name):
        return []
    src = open(path, encoding='utf-8').read()
    m = masked(src)
    orig = originals(name)
    units = []
    for r in cslex.runs(src):
        text, holes = cslex.flatten(r)
        if not extract.prose(text):
            continue
        calls, method = ancestors(m, r['start'])
        if not (name in WHOLE_FILE or any(REPORT_CALL.search(c) for c in calls) or (method and REPORT_METHOD.search(method))):
            continue
        units.append({'id': f'{name}:{len(units) + 1}', 'text': text, 'holes': [h[1] for h in holes], 'kinds': [h[0] for h in holes],
                      'original': orig.get(text, text), 'ctx': cslex.context_key(src, r['start']).split('.')[-1],
                      'code_before': extract.ctx_lines(src, r['start'])})
    return units


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    files = sys.argv[1:] or sorted(glob.glob(os.path.join(ROOT, 'ZilleWar', '*.cs')))
    tot = 0
    for f in files:
        u = collect(f)
        if u:
            json.dump(u, open(os.path.join(OUT, os.path.basename(f) + '.json'), 'w'), indent=1, ensure_ascii=False)
            print(f'{os.path.basename(f):32s} {len(u):4d} report units, {sum(x["original"] != x["text"] for x in u)} paired')
            tot += len(u)
    print('total', tot)
