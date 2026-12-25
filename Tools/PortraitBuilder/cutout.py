"""인물 그림의 단색 배경을 지워 게임에 넣는다.
쓰는 법: Art/Characters/이름_표정.(webp|png|jpg)를 두고  python Tools/PortraitBuilder/cutout.py [--sheet 확인.png]
이름: kaya yuri dora sea marta nina  /  표정: calm hard soft shock (calm만 있어도 된다)
이미 배경이 투명한 그림은 그대로 쓴다."""
import sys, os, glob
import numpy as np, cv2
from PIL import Image
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC, OUT = os.path.join(ROOT, 'Art', 'Characters'), os.path.join(ROOT, 'Unity', 'Assets', 'Game', 'Portraits')

def cut(path):
    im = Image.open(path).convert('RGBA'); a = np.asarray(im).astype(np.float32); rgb, alpha = a[..., :3], a[..., 3]
    if (alpha < 8).mean() > 0.05: return im
    h, w = alpha.shape
    # 배경색은 가장자리에서 잡고 천천히 변하는 밝기까지 맞춘다
    ys, xs = np.mgrid[0:h, 0:w].astype(np.float32); X = np.stack([np.ones(h * w), xs.ravel() / w, ys.ravel() / h, (xs * ys).ravel() / w / h], 1)
    edge = np.zeros((h, w), bool); edge[:12] = edge[:, :12] = edge[:, -12:] = True
    fit = lambda m: (X @ np.linalg.lstsq(X[m.ravel()], rgb[m], rcond=None)[0]).reshape(h, w, 3)
    med = np.median(rgb[edge], 0); edge &= np.abs(rgb - med).max(-1) < 14; back = fit(edge)
    for _ in range(2): back = fit(np.abs(rgb - back).max(-1) < 5)
    d = np.abs(cv2.GaussianBlur(rgb, (0, 0), 0.7) - back).max(-1)
    near = (d < 7).astype(np.uint8); n, lab, st, _ = cv2.connectedComponentsWithStats(near, connectivity=4); bg = np.zeros((h, w), bool)
    border = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    for i in range(1, n):
        x, y, bw, bh, area = st[i]
        if i in border: bg |= lab == i; continue
        if area < 40: continue
        m = lab[y:y+bh, x:x+bw] == i # 머리카락 사이에 갇힌 배경: 아주 고르고 배경색과 거의 같다
        if (d[y:y+bh, x:x+bw][m] < 3).mean() > 0.5: bg[y:y+bh, x:x+bw] |= m
    k = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (5, 5)); wide = cv2.dilate(bg.astype(np.uint8), k) > 0; solid = ~wide
    # 경계 두세 칸은 안쪽 색을 기준으로 반투명 정도를 계산하고 회색 물을 뺀다
    s = solid.astype(np.float32); near_w = cv2.GaussianBlur(s, (0, 0), 2.2) + 1e-4; fg = cv2.GaussianBlur(rgb * s[..., None], (0, 0), 2.2) / near_w[..., None]
    v = fg - back; t = ((rgb - back) * v).sum(-1) / np.maximum((v * v).sum(-1), 60); far = np.abs(rgb - back).max(-1) / 60
    soft = np.where(near_w > 0.02, np.clip(t, 0, 1), np.clip(far, 0, 1)); out = np.where(solid, 1, np.where(bg, 0, soft)).astype(np.float32)
    clean = np.where((out > 0.02)[..., None] & ~solid[..., None], (rgb - (1 - out[..., None]) * back) / np.maximum(out[..., None], 0.02), rgb)
    n, lab, st, _ = cv2.connectedComponentsWithStats((out > 0.1).astype(np.uint8), connectivity=8) # 떨어진 먼지 제거
    for i in range(1, n):
        if st[i][4] < 60: out[lab == i] = 0
    # 투명한 곳에도 가까운 색을 채워 축소할 때 테두리가 생기지 않게 한다
    keep = (out > 0.5).astype(np.float32); f = clean * keep[..., None]; ww = keep.copy()
    for r in (2, 6, 18): b = cv2.GaussianBlur(keep, (0, 0), r) + 1e-5; g = cv2.GaussianBlur(clean * keep[..., None], (0, 0), r) / b[..., None]; use = (ww < 0.5) & (b > 0.01); f[use] = g[use]; ww[use] = 1
    final = np.where((out > 0.02)[..., None], clean, f)
    return Image.fromarray(np.dstack([np.clip(final, 0, 255), out * 255]).astype(np.uint8), 'RGBA')

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); done = []
    for p in sorted(sum((glob.glob(os.path.join(SRC, '*.' + e)) for e in ('webp', 'png', 'jpg')), [])):
        name = os.path.splitext(os.path.basename(p))[0]; r = cut(p); r.save(os.path.join(OUT, name + '.png')); done.append(r); print(name, r.size, f'투명 {(np.asarray(r)[..., 3] < 8).mean():.0%}')
    if '--sheet' in sys.argv:
        s = Image.new('RGB', (sum(r.width // 2 for r in done), 1216)); x = 0
        for r in done:
            for y, c in ((0, (18, 24, 34)), (608, (196, 110, 52))):
                t = r.resize((r.width // 2, r.height // 2), Image.LANCZOS); s.paste(c, (x, y, x + t.width, y + t.height)); s.paste(t, (x, y), t)
            x += t.width
        s.save(sys.argv[sys.argv.index('--sheet') + 1])
