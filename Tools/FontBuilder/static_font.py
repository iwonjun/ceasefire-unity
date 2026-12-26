"""굵기가 변하는 글꼴(glyf + gvar)에서 한 굵기를 뽑아 보통 TTF로 만든다. 표준 라이브러리와 numpy만 쓴다.
사용: python static_font.py <원본.ttf> <굵기> <결과.ttf> <굵기 이름>
Noto Sans KR처럼 재배포를 허용하는(SIL OFL 1.1) 글꼴에만 쓴다."""
import struct, sys
import numpy as np
src, WEIGHT, out, STYLE = sys.argv[1], float(sys.argv[2]), sys.argv[3], sys.argv[4]
D = open(src, 'rb').read(); U = struct.unpack_from
T = {t.decode(): D[o:o + l] for t, _, o, l in (U('>4sIII', D, 12 + 16 * i) for i in range(U('>H', D, 4)[0]))}
fx = lambda b, o: U('>i', b, o)[0] / 65536; f2 = lambda b, o: U('>h', b, o)[0] / 16384

# 굵기를 -1~1로 바꾼다
f = T['fvar']; at, _, n, size = U('>HHHH', f, 4); assert n == 1, '축이 하나인 글꼴만 다룬다'; lo, de, hi = fx(f, at + 4), fx(f, at + 8), fx(f, at + 12); print('굵기 범위', lo, de, hi)
w = min(hi, max(lo, WEIGHT)); w = (w - de) / (hi - de if w > de else de - lo or 1) if w != de else 0.
if 'avar' in T:
    a = T['avar']; m = U('>H', a, 8)[0]; p = [(f2(a, 10 + 4 * i), f2(a, 12 + 4 * i)) for i in range(m)]
    for (x0, y0), (x1, y1) in zip(p, p[1:]):
        if x0 <= w <= x1 and x1 > x0: w = y0 + (y1 - y0) * (w - x0) / (x1 - x0); break
print('맞춘 값', round(w, 4))

G = T['gvar']; _, _, axes, shared, so, count, flags, base = U('>HHHHIHHI', G, 0); offs = [U('>I', G, 20 + 4 * i)[0] if flags & 1 else U('>H', G, 20 + 2 * i)[0] * 2 for i in range(count + 1)]; peaks = [f2(G, so + 2 * i) for i in range(shared)]
long_ = U('>h', T['head'], 50)[0]; loca = [U('>I', T['loca'], 4 * i)[0] if long_ else U('>H', T['loca'], 2 * i)[0] * 2 for i in range(count + 1)]; glyf = T['glyf']
nh = U('>H', T['hhea'], 34)[0]; hm = T['hmtx']; adv = [U('>H', hm, 4 * min(i, nh - 1))[0] for i in range(count)]; lsb = [U('>h', hm, 4 * i + 2)[0] if i < nh else U('>h', hm, 4 * nh + 2 * (i - nh))[0] for i in range(count)]

def points(b, o):
    n = b[o]; o += 1
    if n == 0: return None, o
    if n & 128: n = (n & 127) << 8 | b[o]; o += 1
    r, v = [], 0
    while len(r) < n:
        c = b[o]; o += 1; k = (c & 127) + 1
        for _ in range(k):
            if c & 128: v += U('>H', b, o)[0]; o += 2
            else: v += b[o]; o += 1
            r.append(v)
    return r, o
def deltas(b, o, n):
    r = []
    while len(r) < n:
        c = b[o]; o += 1; k = (c & 63) + 1
        if c & 128: r += [0] * k
        elif c & 64: r += U(f'>{k}h', b, o); o += 2 * k
        else: r += U(f'>{k}b', b, o); o += k
    return r, o
def shift(i, P, ends):
    """gvar의 차이를 모두 더한다. P는 유령 점 네 개까지 든 원래 자리"""
    n = len(P); total = np.zeros((n, 2)); b = G[base + offs[i]:base + offs[i + 1]]
    if not b: return total
    tc, data = U('>HH', b, 0); o = 4; heads = []
    for _ in range(tc & 0xFFF):
        sz, idx = U('>HH', b, o); o += 4
        if idx & 0x8000: pk = f2(b, o); o += 2
        else: pk = peaks[idx & 0xFFF]
        s, e = (min(pk, 0), max(pk, 0))
        if idx & 0x4000: s, e = f2(b, o), f2(b, o + 2); o += 4
        heads.append((sz, idx, pk, s, e))
    common = None
    if tc & 0x8000: common, data = points(b, data)
    for sz, idx, pk, s, e in heads:
        q = data; data += sz; k = 1. if pk == 0 or w == pk else 0. if w <= s or w >= e else (w - s) / (pk - s) if w < pk else (e - w) / (e - pk)
        if not k: continue
        pts = common
        if idx & 0x2000: pts, q = points(b, q)
        m = n if pts is None else len(pts); dx, q = deltas(b, q, m); dy, q = deltas(b, q, m)
        if pts is None: total += k * np.array([dx, dy], float).T; continue
        d = np.zeros((n, 2)); have = np.zeros(n, bool)
        for p, x, y in zip(pts, dx, dy): d[p] += (x, y); have[p] = True
        s0 = 0
        for e0 in ends:                                            # 빠진 점은 양옆의 점으로 메운다
            hit = [p for p in range(s0, e0 + 1) if have[p]]
            if hit and len(hit) < e0 - s0 + 1:
                for a_, b_ in zip(hit, hit[1:] + hit[:1]):
                    p = a_ + 1 if a_ < e0 else s0
                    while p != b_:
                        for c in (0, 1):
                            A, B, V = P[a_][c], P[b_][c], P[p][c]; da, db = d[a_][c], d[b_][c]
                            if A > B: A, B, da, db = B, A, db, da
                            d[p][c] = (da if da == db else 0) if A == B else da if V <= A else db if V >= B else da + (db - da) * (V - A) / (B - A)
                        p = p + 1 if p < e0 else s0
                    if a_ == b_: break
            s0 = e0 + 1
        total += k * d
    return total

R = lambda v: int(np.floor(v + .5)); box = {}; new = []; moved = {}
def simple(b, i, nc):
    ends = list(U(f'>{nc}H', b, 10)); o = 10 + 2 * nc; il = U('>H', b, o)[0]; o += 2 + il; n = ends[-1] + 1; fl = []
    while len(fl) < n:
        c = b[o]; o += 1; k = 1
        if c & 8: k += b[o]; o += 1
        fl += [c] * k
    P = []
    for bit, same in ((2, 16), (4, 32)):
        v, r = 0, []
        for c in fl:
            if c & bit: v += b[o] if c & same else -b[o]; o += 1
            elif not c & same: v += U('>h', b, o)[0]; o += 2
            r.append(v)
        P.append(r)
    return ends, fl, list(zip(*P))
def pack(ends, fl, Q):
    xs, ys = [q[0] for q in Q], [q[1] for q in Q]; h = struct.pack('>hhhhh', len(ends), min(xs), min(ys), max(xs), max(ys)) + struct.pack(f'>{len(ends)}H', *ends) + b'\0\0'; F, X, Y = [], b'', b''; px = py = 0
    for c, (x, y) in zip(fl, Q):
        g = c & 0x41; dx, dy = x - px, y - py; px, py = x, y
        if dx == 0: g |= 16
        elif -256 < dx < 256: g |= 2 | (16 if dx > 0 else 0); X += bytes([abs(dx)])
        else: X += struct.pack('>h', dx)
        if dy == 0: g |= 32
        elif -256 < dy < 256: g |= 4 | (32 if dy > 0 else 0); Y += bytes([abs(dy)])
        else: Y += struct.pack('>h', dy)
        F.append(g)
    r = bytearray(); i = 0
    while i < len(F):
        k = 1
        while i + k < len(F) and F[i + k] == F[i] and k < 256: k += 1
        if k > 1: r += bytes([F[i] | 8, k - 1])
        else: r.append(F[i])
        i += k
    return h + bytes(r) + X + Y, (min(xs), min(ys), max(xs), max(ys))
for i in range(count):
    b = glyf[loca[i]:loca[i + 1]]; xmin = U('>h', b, 2)[0] if b else 0; ghost = [(xmin - lsb[i], 0), (xmin - lsb[i] + adv[i], 0), (0, 0), (0, 0)]
    if not b: d = shift(i, ghost, []); adv[i] = R(adv[i] + d[1][0] - d[0][0]); lsb[i] = 0; new.append(b''); continue
    nc = U('>h', b, 0)[0]
    if nc >= 0:
        ends, fl, P = simple(b, i, nc); d = shift(i, list(P) + ghost, ends); Q = [(R(x + a), R(y + c)) for (x, y), (a, c) in zip(P, d)]; left = ghost[0][0] + d[-4][0]; g, bb = pack(ends, fl, Q); box[i] = bb
    else:                                                          # 다른 글자를 모아 만든 글자: 놓는 자리만 움직인다
        parts, o = [], 10
        while True:
            fg, gi = U('>HH', b, o); q = o; o += 4; x, y = U('>hh', b, o) if fg & 1 else U('>bb', b, o); o += 4 if fg & 1 else 2; t = o; o += 2 if fg & 8 else 4 if fg & 64 else 8 if fg & 128 else 0; parts.append([fg, gi, x, y, b[t:o]])
            if not fg & 32: break
        d = shift(i, [(p[2], p[3]) for p in parts] + ghost, []); left = ghost[0][0] + d[-4][0]; g = b''
        for p, (a, c) in zip(parts, d): g += struct.pack('>HHhh', (p[0] | 1) & ~0x100, p[1], *( (R(p[2] + a), R(p[3] + c)) if p[0] & 2 else (p[2], p[3]))) + p[4]; p[2:4] = R(p[2] + a), R(p[3] + c)
        moved[i] = [(p[1], p[2], p[3]) for p in parts]; g = (g,)
    adv[i] = R(adv[i] + d[-3][0] - d[-4][0]); new.append(g); lsb[i] = (R(left), i)
def bounds(i):
    if i not in box and i in moved: bs = [(b, x, y) for b, x, y in ((bounds(c), x, y) for c, x, y in moved[i]) if b]; box[i] = (min(b[0] + x for b, x, y in bs), min(b[1] + y for b, x, y in bs), max(b[2] + x for b, x, y in bs), max(b[3] + y for b, x, y in bs)) if bs else (0, 0, 0, 0)
    return box.get(i)
body, at_ = bytearray(), [0]
for i, g in enumerate(new):
    if isinstance(g, tuple): g = struct.pack('>hhhhh', -1, *bounds(i)) + g[0]
    if isinstance(lsb[i], tuple): lsb[i] = bounds(i)[0] - lsb[i][0]
    body += g + b'\0' * (-len(g) % 4); at_.append(len(body))
T['glyf'] = bytes(body); T['loca'] = struct.pack(f'>{count + 1}I', *at_); T['hmtx'] = b''.join(struct.pack('>Hh', a, l) for a, l in zip(adv, lsb)); hh = bytearray(T['hhea']); struct.pack_into('>H', hh, 34, count); struct.pack_into('>H', hh, 10, max(adv)); T['hhea'] = bytes(hh)
h = bytearray(T['head']); struct.pack_into('>h', h, 50, 1); struct.pack_into('>I', h, 8, 0); bold = WEIGHT >= 600; struct.pack_into('>H', h, 44, 1 if bold else 0); T['head'] = bytes(h)
o2 = bytearray(T['OS/2']); struct.pack_into('>H', o2, 4, int(WEIGHT)); s = U('>H', o2, 62)[0] & ~0x61 | (0x20 if bold else 0x40); struct.pack_into('>H', o2, 62, s); T['OS/2'] = bytes(o2)
# 이름표: 저작권과 사용 조건은 그대로 두고 굵기 이름만 바꾼다
nm = T['name']; _, c, st = U('>HHH', nm, 0); rec, blob = [], b''
for k in range(c):
    pid, eid, lid, nid, ln, of = U('>6H', nm, 6 + 12 * k); v = nm[st + of:st + of + ln]
    if nid >= 25 or pid != 3: continue
    fam = 'Noto Sans KR'; v = {2: STYLE, 4: f'{fam} {STYLE}', 6: f'NotoSansKR-{STYLE}', 3: f'{fam} {STYLE} (static)'}[nid].encode('utf-16-be') if nid in (2, 3, 4, 6) else v; rec.append(struct.pack('>6H', pid, eid, lid, nid, len(v), len(blob))); blob += v
T['name'] = struct.pack('>HHH', 0, len(rec), 6 + 12 * len(rec)) + b''.join(rec) + blob
for k in ('fvar', 'avar', 'gvar', 'HVAR', 'VVAR', 'MVAR', 'STAT', 'cvar', 'DSIG', 'vhea', 'vmtx', 'VORG'): T.pop(k, None)
def total(b): b += b'\0' * (-len(b) % 4); return int(np.frombuffer(b, '>u4').astype(np.uint64).sum()) & 0xFFFFFFFF
tags = sorted(T); n = len(tags); e = 1
while e * 2 <= n: e *= 2
head = struct.pack('>IHHHH', 0x10000, n, e * 16, e.bit_length() - 1, n * 16 - e * 16); o = 12 + 16 * n; rows, data = b'', b''; hpos = 0
for t in tags:
    b = T[t]; rows += struct.pack('>4sIII', t.encode(), total(b), o + len(data), len(b)); hpos = o + len(data) if t == 'head' else hpos; data += b + b'\0' * (-len(b) % 4)
F_ = bytearray(head + rows + data); struct.pack_into('>I', F_, hpos + 8, (0xB1B0AFBA - total(bytes(F_))) & 0xFFFFFFFF); open(out, 'wb').write(F_); print(out, len(F_) // 1024, 'KB', '글자', count)
