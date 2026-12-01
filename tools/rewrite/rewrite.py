"""Have Gemini (agy) rewrite the prose units of each file; validate; retry what fails; keep the original where it still fails.

usage: rewrite.py [--jobs N] [--words W] File.cs ...   (units from work/units/<File>.json; results to work/out/<File>.json)
"""
import argparse, concurrent.futures as cf, json, os, re, shutil, subprocess, sys, tempfile, time

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
SET = os.environ.get('REWRITE_SET', '')
UNITS, OUT, LOGS = (os.path.join(HERE, 'work', d + ('_' + SET if SET else '')) for d in ('units', 'out', 'logs'))
BRIEF = 'brief_%s.md' % SET if SET else 'brief.md'
LEN = (0.55, 1.15) if SET == 'reports' else (0.7, 1.4)
MODEL = os.environ.get('REWRITE_MODEL', 'gemini-4-neon-high')
SENTENCE = re.compile(r'^[A-Z"<(\'0-9]')
END = re.compile(r'([.!?":)]|>>)$')
BANNED = re.compile(r'\b(testament to|tapestry|delve|palpable|a stark reminder|unwavering|beacon of)\b', re.I)
COST = re.compile(r'\([+-]\d[^()]*\)')


def eligible(u):
    t = u['text'].strip()
    return bool(SENTENCE.match(t) and END.search(t))


def words(t):
    return len(re.findall(r"[A-Za-z][A-Za-z'-]*", re.sub(r'<<\d+>>', '', t)))


def check(u, new):
    """Problems with a rewritten text (empty list = accepted)."""
    old, errs = u['text'], []
    if not isinstance(new, str) or not new.strip():
        return ['empty']
    lead = re.match(r'\s*', old).group(0); trail = re.search(r'\s*$', old).group(0)
    new = lead + new.strip() + trail
    if re.findall(r'<<\d+>>', old) != re.findall(r'<<\d+>>', new):
        errs.append(f'placeholders must be exactly {re.findall(r"<<\d+>>", old)} in this order')
    o, n = old.strip(), new.strip()
    if o.startswith('"') != n.startswith('"') or o.endswith('"') != n.endswith('"'):
        errs.append('keep the opening/closing double quote exactly as the original (spoken vs narration)')
    if n.count('"') % 2 and o.count('"') % 2 == 0:
        errs.append('unbalanced double quotes')
    wo, wn = words(o), words(n)
    if wo >= 6 and not (LEN[0] * wo <= wn <= LEN[1] * wo + 3):
        errs.append(f'length {wn} words; keep it between {int((LEN[0] + .05) * wo)} and {int((LEN[1] - .1) * wo) + 2} (current {wo})')
    if sorted(re.findall(r'\d+', re.sub(r'<<\d+>>', '', o))) != sorted(re.findall(r'\d+', re.sub(r'<<\d+>>', '', n))):
        errs.append('keep every number exactly (no new numbers, none dropped)')
    if COST.findall(o) != COST.findall(n):
        errs.append(f'keep the cost parentheses exactly: {COST.findall(o)}')
    if ('[' in n and '[' not in o) or '—' in n or '–' in n or re.search(r'[“”‘’]', n):
        errs.append('no brackets, no em/en dashes, straight quotes only')
    if BANNED.search(n) and not BANNED.search(o):
        errs.append(f'banned phrase: {BANNED.search(n).group(0)}')
    if not re.match(r'^[\x09\x0a\x20-\x7e]*$', n.replace('é', 'e').replace('è', 'e')):
        bad = sorted({c for c in n if ord(c) > 126})
        if any(c not in o for c in bad):
            errs.append(f'plain ASCII only (found {bad})')
    return errs


def agy(workdir, prompt, log):
    t0 = time.time()
    try:
        r = subprocess.run(['agy', '-p', prompt, '--model', MODEL, '--dangerously-skip-permissions'], cwd=workdir,
                           capture_output=True, text=True, timeout=2400)
        out, err, code = r.stdout, r.stderr, r.returncode
    except subprocess.TimeoutExpired:
        out, err, code = '', 'timeout', -1
    with open(log, 'a') as f:
        f.write(f'--- agy exit {code} in {time.time() - t0:.0f}s\n{err[-1500:]}\n{out[-800:]}\n')
    p = os.path.join(workdir, 'out.json')
    if os.path.exists(p):
        try:
            return json.load(open(p))
        except json.JSONDecodeError as e:
            with open(log, 'a') as f:
                f.write(f'bad out.json: {e}\n')
    m = re.search(r'\{.*\}', out, re.S)
    try:
        return json.loads(m.group(0)) if m else {}
    except json.JSONDecodeError:
        return {}


def stage(workdir, src_path, batch, extra=None):
    for f in (BRIEF, 'voices.json', 'press_samples.json'):
        shutil.copy(os.path.join(HERE, f), os.path.join(workdir, 'brief.md' if f == BRIEF else f))
    shutil.copy(src_path, os.path.join(workdir, 'source.cs'))
    items = [{k: u[k] for k in ('id', 'text', 'original', 'ctx', 'code_before') if k in u} for u in batch]
    if extra:
        for it in items:
            if it['id'] in extra:
                it['problems_last_time'] = extra[it['id']]['errs']
                it['your_last_draft'] = extra[it['id']]['draft']
    json.dump(items, open(os.path.join(workdir, 'units.json'), 'w'), indent=1, ensure_ascii=False)
    p = os.path.join(workdir, 'out.json')
    if os.path.exists(p):
        os.remove(p)


PROMPT = ('Read brief.md in this folder and follow it exactly. Rewrite every unit in units.json (source.cs, voices.json and '
          'press_samples.json are context). {retry}Write the result to out.json as one JSON object {{id: text}} with all '
          '{n} ids, then print DONE.')


def run_batch(name, src_path, batch, log):
    with tempfile.TemporaryDirectory(prefix='zw-rw-') as wd:
        stage(wd, src_path, batch)
        res = agy(wd, PROMPT.format(retry='', n=len(batch)), log)
        good, bad = {}, {}
        for u in batch:
            new = res.get(u['id'])
            errs = check(u, new)
            if errs:
                bad[u['id']] = {'errs': errs, 'draft': new}
            else:
                lead = re.match(r'\s*', u['text']).group(0); trail = re.search(r'\s*$', u['text']).group(0)
                good[u['id']] = lead + new.strip() + trail
        if bad:
            again = [u for u in batch if u['id'] in bad]
            stage(wd, src_path, again, bad)
            res2 = agy(wd, PROMPT.format(retry='Some units come back with problems_last_time and your_last_draft: fix those '
                                               'problems. ', n=len(again)), log)
            for u in again:
                new = res2.get(u['id'])
                errs = check(u, new)
                if not errs:
                    lead = re.match(r'\s*', u['text']).group(0); trail = re.search(r'\s*$', u['text']).group(0)
                    good[u['id']] = lead + new.strip() + trail
                    bad.pop(u['id'])
                else:
                    bad[u['id']] = {'errs': errs, 'draft': new}
        with open(log, 'a') as f:
            f.write(f'batch done: {len(good)} accepted, {len(bad)} kept original\n')
            for k, v in bad.items():
                f.write(f'  KEPT {k}: {v["errs"]}\n')
        return good, bad


def batches(units, max_words):
    cur, n = [], 0
    for u in units:
        w = words(u['text'])
        if cur and n + w > max_words:
            yield cur; cur, n = [], 0
        cur.append(u); n += w
    if cur:
        yield cur


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--jobs', type=int, default=4)
    ap.add_argument('--words', type=int, default=2200)
    ap.add_argument('files', nargs='+')
    a = ap.parse_args()
    os.makedirs(OUT, exist_ok=True); os.makedirs(LOGS, exist_ok=True)
    work = []
    for f in a.files:
        name = os.path.basename(f)
        units = [u for u in json.load(open(os.path.join(UNITS, name + '.json'))) if eligible(u)]
        outp = os.path.join(OUT, name + '.json')
        done = json.load(open(outp)) if os.path.exists(outp) else {}
        todo = [u for u in units if u['id'] not in done.get('accepted', {}) and u['id'] not in done.get('kept', {})]
        for i, b in enumerate(batches(todo, a.words)):
            work.append((name, os.path.join(ROOT, 'ZilleWar', name), b, os.path.join(LOGS, f'{name}.{i}.log')))
    print(f'{len(work)} batches', flush=True)

    def job(w):
        name, src, b, log = w
        return name, run_batch(name, src, b, log)

    with cf.ThreadPoolExecutor(a.jobs) as ex:
        for fut in cf.as_completed([ex.submit(job, w) for w in work]):
            name, (good, bad) = fut.result()
            outp = os.path.join(OUT, name + '.json')
            done = json.load(open(outp)) if os.path.exists(outp) else {'accepted': {}, 'kept': {}}
            done['accepted'].update(good)
            done['kept'].update({k: v['errs'] for k, v in bad.items()})
            json.dump(done, open(outp, 'w'), indent=1, ensure_ascii=False)
            print(f'{name}: +{len(good)} accepted, {len(bad)} kept', flush=True)


if __name__ == '__main__':
    main()
