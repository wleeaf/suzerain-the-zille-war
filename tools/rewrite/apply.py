"""Write accepted rewrites back into the C# files.

usage: apply.py File.cs ...
Each unit is found again by its original flattened text and holes (so other edits to the file since extraction are fine);
a unit whose original can no longer be found is reported and skipped. The originals are saved to work/backup/<File>.
"""
import json, os, re, shutil, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import cslex

HERE = os.path.dirname(os.path.abspath(__file__))
SET = os.environ.get('REWRITE_SET', '')
SUF = '_' + SET if SET else ''
ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))


def indent_at(src, pos):
    line_start = src.rfind('\n', 0, pos) + 1
    col = pos - line_start
    return ' ' * col, col


def apply(name):
    path = os.path.join(ROOT, 'ZilleWar', name)
    units = {u['id']: u for u in json.load(open(os.path.join(HERE, 'work', 'units' + SUF, name + '.json')))}
    accepted = json.load(open(os.path.join(HERE, 'work', 'out' + SUF, name + '.json')))['accepted']
    src = open(path, encoding='utf-8').read()
    os.makedirs(os.path.join(HERE, 'work', 'backup' + SUF), exist_ok=True)
    bk = os.path.join(HERE, 'work', 'backup' + SUF, name)
    if not os.path.exists(bk):
        shutil.copy(path, bk)
    want = {}
    for k, new in accepted.items():
        u = units[k]
        want.setdefault((u['text'], tuple(u['holes'])), []).append(new)
    edits, missing = [], 0
    for r in cslex.runs(src):
        text, holes = cslex.flatten(r)
        key = (text, tuple(h[1] for h in holes))
        if key in want and want[key]:
            new = want[key].pop(0)
            ind, col = indent_at(src, r['start'])
            code = cslex.render(new, holes, ind, first_col=col)
            edits.append((r['start'], r['end'], code))
    missing = sum(len(v) for v in want.values())
    for s, e, code in sorted(edits, reverse=True):
        src = src[:s] + code + src[e:]
    open(path, 'w', encoding='utf-8').write(src)
    print(f'{name}: {len(edits)} rewritten, {missing} not found')


if __name__ == '__main__':
    for f in sys.argv[1:]:
        apply(os.path.basename(f))
