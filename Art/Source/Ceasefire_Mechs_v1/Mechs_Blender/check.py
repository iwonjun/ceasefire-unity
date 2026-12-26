"""두 GLB의 구조를 견준다: 관절 이름과 위치, 크기, 삼각형, UV, 노멀, 텍스처."""
import json, struct, sys, os, numpy as np
def load(p):
    b = open(p, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; g = json.loads(b[20:20 + n]); return g, b[28 + n:]
def acc(g, d, i):
    a = g['accessors'][i]; v = g['bufferViews'][a['bufferView']]; t = {5126: 'f4', 5125: 'u4', 5123: 'u2', 5121: 'u1'}[a['componentType']]; k = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]
    o = v.get('byteOffset', 0) + a.get('byteOffset', 0); st = v.get('byteStride', 0); s = np.dtype(t).itemsize * k
    if st and st != s: return np.stack([np.frombuffer(d, t, k, o + st * j) for j in range(a['count'])])
    return np.frombuffer(d, t, a['count'] * k, o).reshape(-1, k)
if __name__ == "__main__":
    R = []
    for p in sys.argv[1:]:
        g, d = load(p); J, tri, lo, hi, bad, uvout, deg = {}, 0, np.full(3, 9e9), np.full(3, -9e9), 0, 0, 0; verts = 0
        for n in g['nodes']:
            if 'mesh' not in n: continue
            t = np.array(n.get('translation', [0, 0, 0])); J[n['name']] = t
            for q in g['meshes'][n['mesh']]['primitives']:
                a = q['attributes']; P, N, U = acc(g, d, a['POSITION']), acc(g, d, a['NORMAL']), acc(g, d, a['TEXCOORD_0']); I = acc(g, d, q['indices']).ravel().reshape(-1, 3); tri += len(I); verts += len(P); lo = np.minimum(lo, (P + t).min(0)); hi = np.maximum(hi, (P + t).max(0)); bad += int((~np.isfinite(P)).sum() + (abs(np.linalg.norm(N, axis=1) - 1) > .02).sum()); uvout += int(((U < -1e-4) | (U > 1.0001)).sum()); c = np.cross(P[I[:, 1]] - P[I[:, 0]], P[I[:, 2]] - P[I[:, 0]]); deg += int((np.linalg.norm(c, axis=1) < 1e-10).sum()); assert I.max() < len(P); assert 'TANGENT' in a or '_LOD' in p or 'Glow' in g['materials'][q['material']]['name'], 'tangent'
        R.append(J); print(f"{os.path.basename(p)}: {os.path.getsize(p) / 1e6:.1f} MB, 부품 {len(J)}, 삼각형 {tri:,}, 정점 {verts:,}, 크기 {np.round(hi - lo, 3)}, 바닥 {lo[1]:.3f}, 잘못된 값 {bad}, UV 벗어남 {uvout}, 넓이 0 삼각형 {deg}, 재질 {[m['name'] for m in g['materials']]}, 그림 {len(g.get('images', []))}")
    if len(R) == 2 and set(R[0]) == set(R[1]): print('관절 이름 같음', set(R[0]) == set(R[1]), '| 최대 위치 차이', max(float(abs(R[0][k] - R[1][k]).max()) for k in R[0]))
