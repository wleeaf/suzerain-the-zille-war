"""Find prose string runs in C# source and rewrite them in place.

A run is a maximal '+' chain of operands in which at least one operand is a string literal ("..." or $"..."). Non-literal
operands and interpolation holes become numbered placeholders <<1>>, <<2>> ... so the prose can be edited safely and the
code put back exactly. Verbatim (@"") and raw (\"\"\") literals end a run and are never touched.
"""
import re

ESC = {'n': '\n', 't': '\t', '"': '"', '\\': '\\', "'": "'", '0': '\0', 'r': '\r'}


class Lit:
    def __init__(self, start, end, interp, parts):
        self.start, self.end, self.interp, self.parts = start, end, interp, parts   # parts: list of ("t", text) / ("h", raw hole)


def lex(src):
    """Yield tokens: ('lit', Lit) | ('code', start, end) for everything else (comments included in code)."""
    i, n = 0, len(src)
    toks = []
    code_start = 0

    def flush(upto):
        if upto > code_start:
            toks.append(('code', code_start, upto))

    while i < n:
        c = src[i]
        if src.startswith('//', i):
            j = src.find('\n', i); i = n if j < 0 else j
            continue
        if src.startswith('/*', i):
            j = src.find('*/', i + 2); i = n if j < 0 else j + 2
            continue
        if c == "'":
            # char literal
            j = i + 1
            if j < n and src[j] == '\\':
                j += 2
            else:
                j += 1
            while j < n and src[j] != "'":
                j += 1
            i = j + 1
            continue
        m = re.match(r'(\$?@|@\$)"', src[i:i + 3])
        if m:   # verbatim: skip whole literal (kept as code)
            j = i + len(m.group(0))
            while j < n:
                if src[j] == '"':
                    if j + 1 < n and src[j + 1] == '"':
                        j += 2; continue
                    break
                j += 1
            i = j + 1
            continue
        if src.startswith('"""', i) or src.startswith('$"""', i):
            j = src.find('"""', i + 4 if src[i] == '$' else i + 3); i = n if j < 0 else j + 3
            continue
        interp = src.startswith('$"', i)
        if c == '"' or interp:
            flush(i)
            start = i
            j = i + (2 if interp else 1)
            parts, buf = [], []
            while j < n and src[j] != '"':
                ch = src[j]
                if ch == '\\':
                    e = src[j + 1]
                    if e == 'u':
                        buf.append(chr(int(src[j + 2:j + 6], 16))); j += 6; continue
                    if e == 'x':
                        m2 = re.match(r'[0-9a-fA-F]{1,4}', src[j + 2:]); buf.append(chr(int(m2.group(0), 16))); j += 2 + len(m2.group(0)); continue
                    buf.append(ESC.get(e, e)); j += 2; continue
                if interp and ch == '{':
                    if src[j + 1] == '{':
                        buf.append('{'); j += 2; continue
                    # hole: balance braces, skip nested strings
                    depth, k = 1, j + 1
                    while depth:
                        if src[k] == '"':
                            k += 1
                            while src[k] != '"':
                                k += 2 if src[k] == '\\' else 1
                        elif src[k] == "'":
                            k += 1
                            while src[k] != "'":
                                k += 2 if src[k] == '\\' else 1
                        elif src[k] == '{':
                            depth += 1
                        elif src[k] == '}':
                            depth -= 1
                        k += 1
                    if buf:
                        parts.append(('t', ''.join(buf))); buf = []
                    parts.append(('h', src[j + 1:k - 1]))
                    j = k; continue
                if interp and ch == '}' and src[j + 1] == '}':
                    buf.append('}'); j += 2; continue
                buf.append(ch); j += 1
            if buf:
                parts.append(('t', ''.join(buf)))
            i = j + 1
            toks.append(('lit', Lit(start, i, interp, parts)))
            code_start = i
            continue
        i += 1
    flush(n)
    return toks


OPEN = {'(': ')', '[': ']', '{': '}'}


def split_operand_code(code):
    """Code between two literals: is it '+' or '+ expr +' at depth 0? Returns list of expression operands or None."""
    s = re.sub(r'//[^\n]*|/\*.*?\*/', ' ', code, flags=re.S).strip()
    if s == '+':
        return []
    if not (s.startswith('+') and s.endswith('+')):
        return None
    inner = s[1:-1].strip()
    if not inner:
        return None
    ops, depth, cur = [], 0, []
    for ch in inner:
        if ch in '([{':
            depth += 1
        elif ch in ')]}':
            depth -= 1
            if depth < 0:
                return None
        if ch == '+' and depth == 0:
            ops.append(''.join(cur).strip()); cur = []
            continue
        if depth == 0 and ch in ',;=' :
            return None
        cur.append(ch)
    ops.append(''.join(cur).strip())
    if any(not o for o in ops) or depth != 0:
        return None
    # a ternary, null-coalescing, pattern or cast at the top level would change meaning inside one chain: not a plain operand
    for o in ops:
        flat, d = [], 0
        for ch in o:
            d += ch in '([{'
            d -= ch in ')]}'
            if d == 0:
                flat.append(ch)
        f = ''.join(flat)
        if '?' in f or ':' in f or re.search(r'\b(is|as|switch)\b', f) or '=>' in f:
            return None
    # operands must look like expressions, not statements
    if any(re.search(r'\b(return|new|var|if|else)\b', o) and not o.startswith('(') for o in ops):
        return None
    return ops


def runs(src):
    """Group literal tokens into + chains. Returns list of dict(start, end, items) where items are ('lit', Lit) | ('expr', text)."""
    toks = lex(src)
    out, cur = [], None
    for idx, t in enumerate(toks):
        if t[0] == 'lit':
            if cur is None:
                cur = {'items': [('lit', t[1])], 'start': t[1].start, 'end': t[1].end}
            else:
                cur['items'].append(('lit', t[1])); cur['end'] = t[1].end
            continue
        code = src[t[1]:t[2]]
        if cur is not None:
            ops = split_operand_code(code)
            nxt = toks[idx + 1] if idx + 1 < len(toks) else None
            if ops is not None and nxt and nxt[0] == 'lit':
                for o in ops:
                    cur['items'].append(('expr', o))
                continue
            out.append(cur); cur = None
    if cur is not None:
        out.append(cur)
    # a run followed by a member access ("...".Replace(...)) or preceded by one is code, not prose
    keep = []
    for r in out:
        after = src[r['end']:r['end'] + 3].lstrip()
        before = src[max(0, r['start'] - 3):r['start']].rstrip()
        if after.startswith('.') or after.startswith('[') or before.endswith('==') or before.endswith('!='):
            continue
        keep.append(r)
    return keep


def flatten(run):
    """-> (text with <<n>> placeholders, holes list of (kind, raw))"""
    text, holes = [], []
    for kind, v in run['items']:
        if kind == 'expr':
            holes.append(('expr', v)); text.append(f'<<{len(holes)}>>')
            continue
        for pk, pv in v.parts:
            if pk == 't':
                text.append(pv)
            else:
                holes.append(('hole', pv)); text.append(f'<<{len(holes)}>>')
    return ''.join(text), holes


def esc(s, interp):
    s = s.replace('\\', '\\\\').replace('"', '\\"').replace('\n', '\\n').replace('\t', '\\t').replace('\r', '\\r')
    if interp:
        s = s.replace('{', '{{').replace('}', '}}')
    return s


def render(text, holes, indent, width=128, first_col=0):
    """Rebuild C# for a rewritten run. With holes: interpolated pieces; without: plain pieces. Split at spaces into + chains."""
    interp = bool(holes)
    segs = re.split(r'(<<\d+>>)', text)
    atoms = []   # (code, breakable_after)
    for sgm in segs:
        if not sgm:
            continue
        m = re.fullmatch(r'<<(\d+)>>', sgm)
        if m:
            kind, raw = holes[int(m.group(1)) - 1]
            atoms.append(('{' + raw + '}' if kind == 'hole' else '{(' + raw + ')}', False))
        else:
            for w in re.split(r'(?<= )', sgm):
                if w:
                    atoms.append((esc(w, interp), w.endswith(' ')))
    pre = '$"' if interp else '"'
    lines, cur, col = [], '', first_col
    for code, brk in atoms:
        cur += code
        if brk and col + len(cur) + 4 > width and len(cur) > 20:
            lines.append(pre + cur + '"'); cur = ''; col = len(indent)
    if cur or not lines:
        lines.append(pre + cur + '"')
    return (' +\n' + indent).join(lines)


def context_key(src, start):
    """The innermost unclosed call or the property/variable the run is assigned to: 'Line', 'Msg', 'Description=', 'name:' ..."""
    depth = 0
    i = start - 1
    # scan back over code (strings ignored crudely: good enough for call names)
    while i >= 0:
        ch = src[i]
        if ch in ')]}':
            depth += 1
        elif ch in '([{':
            if depth == 0:
                if ch == '(':
                    m = re.search(r'([A-Za-z_][A-Za-z0-9_\.]*)\s*$', src[max(0, i - 80):i])
                    callee = m.group(1) if m else '?'
                    # a named argument right before the run?
                    na = re.search(r'([A-Za-z_]\w*)\s*:\s*$', src[max(0, start - 60):start])
                    return callee + (('|' + na.group(1) + ':') if na else '')
                if ch == '{':
                    na = re.search(r'([A-Za-z_]\w*)\s*=\s*$', src[max(0, start - 60):start])
                    return '{' + (na.group(1) + '=' if na else '')
                return '['
            depth -= 1
        elif ch == ';' and depth == 0:
            na = re.search(r'([A-Za-z_]\w*)\s*(=|=>|\+=)\s*$', src[max(0, start - 60):start])
            return 'stmt|' + (na.group(1) if na else '?')
        i -= 1
    return '?'
