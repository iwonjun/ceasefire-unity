"""배경이 비쳐 보이는 틈을 찾는다. python slits.py <투명 배경 PNG...>"""
import sys, numpy as np
from PIL import Image
for f in sys.argv[1:]:
    a = np.array(Image.open(f).convert('RGBA'))[..., 3] < 200; H, W = a.shape; par, runs, prev = [], [], []
    def find(i):
        while par[i] != i: par[i] = par[par[i]]; i = par[i]
        return i
    for y in range(H):
        d = np.diff(np.concatenate([[0], a[y].astype(np.int8), [0]])); cur = []
        for s, e in zip(np.where(d == 1)[0], np.where(d == -1)[0]):
            i = len(par); par.append(i); runs.append((y, s, e)); cur.append((s, e, i))
            for ps, pe, j in prev:
                if ps < e and pe > s: par[find(j)] = find(i)
        prev = cur
    g = {}
    for i, (y, s, e) in enumerate(runs): g.setdefault(find(i), []).append((y, s, e))
    k = W / 7.6; out = []
    for r in g.values():
        n = sum(e - s for _, s, e in r); x0, x1, y0, y1 = min(s for _, s, _ in r), max(e for _, _, e in r), min(y for y, _, _ in r), max(y for y, _, _ in r)
        if n > 10 and x0 > 0 and x1 < W and y0 > 0 and y1 < H - 1: out.append(f'({((x0 + x1) / 2 - W / 2) / k:.2f},{5.03 - ((y0 + y1) / 2 - H / 2) / k:.2f}) {x1 - x0}x{y1 - y0 + 1}={n}')
    print(f.split('/')[-1], len(out), ' '.join(out))
