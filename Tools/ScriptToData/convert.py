"""대본(Docs/이야기/대본/*.md)을 게임 데이터(Resources/Data/missionNN.json)로 옮긴다. 어떤 제목을 어느 장면에 넣을지는 plan.py에 적는다.
사용: python convert.py 09 [10 ...]     결과를 쓰고, 옮기지 않은 문단을 화면에 알려 준다.
한 번 옮긴 뒤에 데이터를 손으로 고쳤다면 다시 돌리지 않는다. 고친 것이 지워진다."""
import json, re, sys, pathlib
HERE = pathlib.Path(__file__).resolve().parent; ROOT = HERE.parents[1]; DOCS = ROOT / 'Docs/이야기/대본'; DATA = ROOT / 'Unity/Assets/Game/Resources/Data'
sys.path.insert(0, str(HERE)); from plan import PEOPLE, MISSIONS, HANGAR, COMMON
MOOD = {'굳음': 'hard', '풀림': 'soft', '놀람': 'shock'}; KIND = {'농담': 'joke', '되묻기': 'ask', '침묵': 'silent'}; notes = []

def clean(t): return re.sub(r'\s+', ' ', re.sub(r'\*(.+?)\*', r'\1', t.replace('**', '')).strip().rstrip('\\').strip())
def paren(t):
    """앞에 붙은 괄호를 표정과 동작으로 나눈다"""
    m = re.match(r'\((.+?)\)\s*', t); mood = act = None
    if m:
        t = t[m.end():]; rest = []
        for p in m[1].split(' · '):
            if p in MOOD: mood = MOOD[p]
            elif p not in ('무전', '공용 무전', '열린 주파수', '한참 뒤'): rest.append(p)
        act = ' · '.join(rest) or None
    return mood, act, t
def speech(who, t, radio):
    if who not in PEOPLE: raise SystemExit(f'모르는 이름: {who}')
    out = []; mood, act, t = paren(t); parts = re.split(r'(\([^)]{2,}\))', t); text = parts[0].strip(); todo = [(mood, act, text)] if text else []
    for i in range(1, len(parts), 2):
        a = parts[i][1:-1]; b = parts[i + 1].strip()
        if radio: todo = [(todo[0][0], todo[0][1], (todo[0][2] + ' ' + b).strip())] if todo else [(mood, act, b)]
        elif b: todo.append((mood, a, b))
        elif todo and not todo[-1][1]: todo[-1] = (todo[-1][0], a, todo[-1][2])
        else: todo.append((None, None, None)); todo.pop(); notes.append(f'뺀 동작: {who} ({a})')
    if not todo: todo = [(mood, act, '…')]
    for m, a, x in todo:
        l = {'who': PEOPLE[who][0]}
        if m: l['mood'] = m
        if a and not radio: l['act'] = a
        l['text'] = clean(x); out.append(l)
    return out
def narration(t, limit=118):
    t = clean(t); out = []; cur = ''
    for s in re.split(r'(?<=[.!?…”])\s+', t):
        if cur and len(cur) + len(s) > limit: out.append(cur); cur = s
        else: cur = (cur + ' ' + s).strip()
    if cur: out.append(cur)
    return [{'text': x} for x in out]
def blocks(name):
    """제목마다 [종류, 내용] 목록. 전투 무전은 `코드` 단위로 나눈다"""
    r = {}; cur = None; pick = False
    for raw in (DOCS / name).read_text(encoding='utf-8').splitlines():
        s = raw.strip()
        if not s or s.startswith('|') or s.startswith('# '): continue
        if s.startswith('## '): cur = s[3:].strip(); r[cur] = []; pick = False; continue
        if cur is None: continue
        m = re.match(r'\*\*(.+?)\*\* `(\w+)`', s)
        if m: cur = m[2]; r[cur] = []; pick = False; continue
        if s == '**고르기**': r[cur].append(('pick', [])); pick = True; continue
        if s.startswith('>'):
            m = re.match(r'>\s*\*\*(.+?):\*\*\s*(.+)', s); pick = False
            if m: r[cur].append(('say', m[1], m[2])); continue
            if s.strip('> ') == '': continue
            raise SystemExit(f'못 읽은 줄: {s}')
        m = re.match(r'- \*\*(.+?)\*\* (.*?) → (.+)', s)
        if m and pick: r[cur][-1][1].append((m[1], m[2], m[3])); continue
        if s.startswith(('[조작]', '[화면]')) or s.startswith('- **') or s.startswith('- '): r[cur].append(('note', s)); continue
        r[cur].append(('tell', s))
    return r
def replies(t):
    out = []
    for p in re.split(r'\s+/\s+(?=\*\*)', t): m = re.match(r'\*\*(.+?):\*\*\s*(.+)', p); out += speech(m[1], m[2], False)
    return out
def build(items, radio, picks, where):
    out = []
    for i, b in enumerate(items):
        if b[0] == 'say': out += speech(b[1], b[2], radio)
        elif b[0] == 'tell':
            if radio:
                tapes = re.findall(r'(?<!\*)\*([^*]+)\*(?!\*)', b[1]) # 기울임은 틀어 놓은 기록의 목소리다
                if tapes: out.append({'who': 'log', 'text': clean(' '.join(tapes))})
                else: notes.append(f'{where}: {b[1][:70]}')
            else: out += narration(b[1])
        elif b[0] == 'note': notes.append(f'{where}: {b[1][:90]}')
        else:
            picks.append(1); base = out.pop() if out else {'text': '…'}; base['pick'] = 'manner' if len(picks) == 1 else f'manner{len(picks)}'
            def option(k, label, rest):
                label = clean(label); said = label.startswith('“'); first = {'who': 'kaya', 'text': label.strip('“”')} if said else {'text': label if label.startswith('카야') else '카야가 ' + label}
                return {'id': KIND[k], 'label': f'{k} — ' + (label if said else label.rstrip('.')), 'then': [first] + replies(rest)}
            base['options'] = [option(*o) for o in b[1]]
            out.append(base)
    return out
def shots(lines, cams, first=None, place=None):
    """말하는 사람이 바뀔 때 카메라를 옮긴다. cams가 None이면 첫 줄에서만 정한다"""
    last = None
    for i, l in enumerate(lines):
        want = first if i == 0 and first else cams.get(l.get('who'), cams.get('')) if cams else None
        if want and want != last: l_ = {'cam': want}; l_.update(l); lines[i] = l_; last = want
        if i == 0 and place: lines[0]['place'] = place
    return lines
def order(l): return {k: l[k] for k in ('who', 'mood', 'cam', 'place', 'act', 'wait', 'do', 'text', 'pick', 'options') if k in l}

def convert(no):
    p = MISSIONS[no]; src = blocks(p['file']); picks = []; used = set(); out = {k: p[k] for k in ('title',)}; out['number'] = no; out.update({k: p[k] for k in ('place', 'time', 'go', 'back')})
    def get(key):
        used.add(key.split('[')[0]); m = re.match(r'(.+?)\[(\d*):(\d*)\]$', key)
        if not m: return src[key]
        a, b = (int(x) if x else None for x in m.groups()[1:]); return src[m[1]][a:b]
    for scene, parts in p['scenes'].items():
        all_ = []
        for part in parts:
            key, *more = part if isinstance(part, tuple) else (part,); cams = HANGAR; first = place = None
            if more and isinstance(more[0], dict): cams = more[0]; first = more[1] if len(more) > 1 else None
            elif more: first = more[0]; place = more[1] if len(more) > 1 else None; cams = HANGAR if not first.startswith('still:') else None
            if len(more) > 2 and isinstance(more[2], list): # 문장마다 그림을 바꾼다: (줄 번호, 그림, 자리 이름)
                lines = shots(build(get(key), False, picks, key), cams, first, place)
                for n, cam, *where in more[2]: lines[n]['cam'] = cam; where and lines[n].__setitem__('place', where[0])
                all_ += lines; continue
            all_ += shots(build(get(key), False, picks, key), cams, first, place)
        for at, line in sorted(p.get('insert', {}).get(scene, []), key=lambda x: -x[0]): all_.insert(at if at >= 0 else len(all_) + 1 + at, line)
        out[scene] = [order(l) for l in all_]
    radio = {}
    for key, want in p.get('split', {}).items(): used.add(key)
    for key in src:
        if key in used or not re.fullmatch(r'\w+', key) or not re.fullmatch(r'[A-Za-z0-9]+', key): continue
        used.add(key); radio[key] = [order(l) for l in build(src[key], True, picks, key)]
    for key, want in p.get('split', {}).items():
        for name, a, b in want: radio[name] = [order(l) for l in build(src[key][a:b], True, picks, key)]
    for key, line in COMMON[p['common']].items():
        if key not in radio: radio[key] = speech(line[0], line[1], True)
    for key, lines in p.get('radio', {}).items(): radio[key] = [order(l) for l in lines]
    radio = {k: v for k, v in radio.items() if v}; out['radio'] = radio
    for k in src:
        if k not in used: notes.append(f'옮기지 않은 제목: {k}')
    for rule in p.get('replace', []):
        s = json.dumps(out, ensure_ascii=False); assert rule[0] in s, rule; out = json.loads(s.replace(rule[0], rule[1]))
    def dump(l): return json.dumps(l, ensure_ascii=False)
    body = []
    for k, v in out.items():
        if isinstance(v, list): body.append(f' "{k}": [\n' + ',\n'.join('  ' + dump(l) for l in v) + '\n ]')
        elif isinstance(v, dict): body.append(f' "{k}": {{\n' + ',\n'.join(f'  "{a}": [\n' + ',\n'.join('   ' + dump(l) for l in b) + '\n  ]' for a, b in v.items()) + '\n }')
        else: body.append(f' "{k}": {dump(v)}')
    (DATA / f'mission{no}.json').write_text('{\n' + ',\n'.join(body) + '\n}\n', encoding='utf-8', newline='\n'); json.loads((DATA / f'mission{no}.json').read_text(encoding='utf-8'))
    print(no, {k: len(v) for k, v in out.items() if isinstance(v, list)}, '무전', len(radio))
def people():
    f = DATA / 'people.json'; d = json.loads(f.read_text(encoding='utf-8'))
    for name, v in PEOPLE.items():
        if len(v) > 1 and v[0] not in d: d[v[0]] = {'name': v[1], 'full': v[2], 'color': v[3]}
    f.write_text('{\n' + ',\n'.join(f' "{k}": {json.dumps(v, ensure_ascii=False)}' for k, v in d.items()) + '\n}\n', encoding='utf-8', newline='\n')
if __name__ == '__main__':
    people()
    for no in sys.argv[1:]: notes.clear(); convert(no); print('\n'.join('  ' + n for n in notes))
