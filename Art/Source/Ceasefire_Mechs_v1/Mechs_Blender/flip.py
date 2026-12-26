"""GLB에서 안팎이 뒤집힌 덩어리를 찾는다. 유니티는 뒷면을 그리지 않아서 뒤집힌 덩어리는 검거나 비어 보인다.
python flip.py [--fix] <glb...>   --fix는 뒤집힌 덩어리와 안쪽을 보는 렌즈 접시를 제자리에서 바로잡는다. 그림과 모양은 바뀌지 않는다.
닫힌 덩어리는 부피의 부호로, 열린 껍데기는 노멀과 면 방향이 맞는지로 본다."""
import sys, os, numpy as np
from check import load, acc
def groups(I, n):
    """이어진 정점끼리 번호를 붙인다."""
    p = np.arange(n)
    while True:
        m = p[I].min(1); q = p.copy(); np.minimum.at(q, I.ravel(), np.repeat(m, 3)); q = q[q]
        if (q == p).all(): return p
        p = q
bad = 0; FIX = '--fix' in sys.argv
for f in [x for x in sys.argv[1:] if x != '--fix']:
    g, d = load(f); raw = bytearray(open(f, 'rb').read()); base = len(raw) - len(d); turned = 0
    def flip(prims, tri):
        """고른 삼각형의 순서를 뒤집고 그 꼭짓점의 노멀을 반대로 한다."""
        at = 0
        for q in prims:
            a = g['accessors'][q['indices']]; t = {5125: 'u4', 5123: 'u2'}[a['componentType']]; i = np.frombuffer(raw, t, a['count'], base + g['bufferViews'][a['bufferView']].get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, 3); m = tri[at:at + len(i)]; at += len(i); used = np.unique(i[m]); assert not np.isin(used, i[~m]).any(); i[m] = i[m][:, ::-1]
            b = g['accessors'][q['attributes']['NORMAL']]; w = g['bufferViews'][b['bufferView']]; assert w.get('byteStride', 12) == 12; N = np.frombuffer(raw, 'f4', b['count'] * 3, base + w.get('byteOffset', 0) + b.get('byteOffset', 0)).reshape(-1, 3); N[used] *= -1
    for n in g['nodes']:
        if 'mesh' not in n: continue
        P, I, N, M, o = [], [], [], [], 0
        for q in g['meshes'][n['mesh']]['primitives']: a = q['attributes']; p = acc(g, d, a['POSITION']); i = acc(g, d, q['indices']).ravel().reshape(-1, 3).astype(int); P.append(p); N.append(acc(g, d, a['NORMAL'])); I.append(i + o); M += [q['material']] * len(i); o += len(p)
        P, N, I, M = np.concatenate(P), np.concatenate(N), np.concatenate(I), np.array(M); _, w = np.unique(np.round(P, 4), axis=0, return_inverse=True); w = w.ravel(); J = w[I]; k = groups(J, w.max() + 1)[J[:, 0]]
        v = P[I]; c = np.cross(v[:, 1] - v[:, 0], v[:, 2] - v[:, 0]); s = (c * N[I].sum(1)).sum(1)
        for z in np.unique(k):
            q = k == z; e = np.sort(np.concatenate([J[q][:, [0, 1]], J[q][:, [1, 2]], J[q][:, [2, 0]]]), 1); u, cnt = np.unique(e, axis=0, return_counts=True); closed = (cnt % 2 == 0).all(); b = v[q].reshape(-1, 3); m = b.mean(0); vol = (np.einsum('ij,ij->i', v[q][:, 0] - m, np.cross(v[q][:, 1] - m, v[q][:, 2] - m))).sum() / 6; back = (s[q] < 0).sum()
            glow = g['materials'][M[q][0]]['name'].startswith(('Glow', 'Lens')); dish = not closed and glow and np.einsum('ij,ij->i', v[q].mean(1) - m, c[q]).sum() < 0
            if FIX and (dish or closed and vol < -1e-7): flip(g['meshes'][n['mesh']]['primitives'], q); turned += 1
            if dish or closed and vol < -1e-7 or back > q.sum() * .5: bad += 1; print(os.path.basename(f), n['name'], g['materials'][M[q][0]]['name'], '닫힘' if closed else '열림', '삼각형', int(q.sum()), '부피', round(float(vol), 5), '노멀 반대', int(back), '자리', np.round(b.min(0), 2), np.round(b.max(0), 2))
    if turned: open(f, 'wb').write(raw); print(os.path.basename(f), '바로잡음', turned)
print('뒤집힌 덩어리', bad)
