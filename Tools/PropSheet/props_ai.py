"""이미지 AI가 낡게 그린 소품 그림을 검사하고, 게임에서 쓰는 네 장으로 만든다. OpenCV와 NumPy가 필요하다.

  python props_ai.py out  <폴더>            밑그림을 네 조각(2048)으로 잘라 내보낸다. AI에 줄 그림이다
  python props_ai.py check <폴더>           폴더의 1_철.png 2_상자.png 3_나무.png 4_고무천.png를 검사한다
  python props_ai.py build <폴더> [--force] 검사에 붙은 것만 PRP_AI_*.png로 만든다. --force면 떨어진 칸은 밑그림으로 채운다

  --ok=칸이름                               눈으로 보고 맞다고 판단한 칸은 붙은 것으로 친다

그림의 크기는 달라도 된다. 둘레의 검은 여백은 스스로 잘라낸다(정사각형이어야 한다). 요철은 AI의 밝기가 아니라 밑그림의 높이에서 얻고, AI의 밝기는 잔 요철에만 약하게 쓴다.
글씨(RTC 07)는 마지막에 코드가 찍는다.
"""
import csv, sys, os
from concurrent.futures import ThreadPoolExecutor
import cv2
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__)); ART = os.path.join(HERE, "../../Art/Generated/Field/Props")
PAD = 0.10  # 밑그림에 미리 두르는 검은 여백(한쪽)
NAMES = ["1_철", "2_상자", "3_나무", "4_고무천"]; AT = [(0, 0), (2048, 0), (0, 2048), (2048, 2048)]; Q = 2048
SHIFT, TINT, FOREIGN = 2.0, 22.0, 0.12  # 어긋남(화소), 평균 색의 차이(Lab), 다른 칸의 선이 더 잘 맞는 정도

def read(path, flag=cv2.IMREAD_COLOR):
    if not os.path.exists(path): return None
    return cv2.imdecode(np.fromfile(path, np.uint8), flag)  # 한글 경로
def write(path, img, level=3): cv2.imencode(".png", img, [cv2.IMWRITE_PNG_COMPRESSION, level])[1].tofile(path)
def trim(img):
    """둘레에 검은 여백을 두고 그린 그림에서 가운데만 잘라낸다. 여백이 없으면 그대로 둔다"""
    h, w = img.shape[:2]; lit = img.max(2) > 12; k = max(2, w // 100)
    if max(lit[:k].mean(), lit[:, :k].mean(), lit[:, -k:].mean(), lit[-k:].mean()) > 0.02: return img
    x = int(np.argmax(lit.mean(0) > 0.3)) / w; y = int(np.argmax(lit.mean(1) > 0.3)) / h  # 왼쪽과 위만 잰다. 아래에는 표시가 있거나 그림 자체가 검을 수 있다
    low = lit[: round(h * 0.85)]
    if low[: round(h * 0.09)].mean() < 0.02 and low[:, : round(w * 0.09)].mean() < 0.02 and lit[round(h * 0.105):round(h * 0.115), round(w * 0.105):round(w * 0.895)].mean() > 0.04: x = y = PAD  # 여백을 미리 넣은 밑그림. 어두운 그림도 정확히 자른다
    x, y = (round(v * 200) / 200 if abs(v * 200 - round(v * 200)) < 0.12 else v for v in (x, y))  # 0.15처럼 딱 떨어지는 여백은 화소보다 잘게 맞춘다
    W, H = round(w * (1 - 2 * x)), round(h * (1 - 2 * y)); sx, sy = w * (1 - 2 * x) / W, h * (1 - 2 * y) / H; print(f"  여백 {x:.3f}, {y:.3f}을 잘랐다: {w}x{h} -> {W}x{H}")
    return cv2.warpAffine(img, np.float32([[sx, 0, x * w + (sx - 1) / 2], [0, sy, y * h + (sy - 1) / 2]]), (W, H), flags=cv2.INTER_CUBIC | cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REPLICATE)
def pad(img):
    """AI 서비스가 찍는 표시가 그림에 닿지 않게 둘레에 검은 여백을 두른다"""
    h, w = img.shape[:2]; x, y = (round(v * PAD / (1 - 2 * PAD)) for v in (w, h)); return cv2.copyMakeBorder(img, y, y, x, x, cv2.BORDER_CONSTANT, value=(0, 0, 0))
def cells():
    with open(os.path.join(ART, "PRP_Cells.csv"), encoding="utf-8") as f: return [{k: (v if k in ("name", "base") else float(v)) for k, v in r.items()} for r in csv.DictReader(f)]
def under(): return read(os.path.join(ART, "PRP_Under_Color.png"))
def quad(c): return next(i for i, (x, y) in enumerate(AT) if x <= c["x"] < x + Q and y <= c["y"] < y + Q)
def lab(img): return cv2.cvtColor(img.astype(np.float32) / 255, cv2.COLOR_BGR2LAB)

def edges(img, s=1.6):
    """밝기의 기울기. 큰 얼룩은 빼고 선만 남긴다"""
    g = cv2.cvtColor(img, cv2.COLOR_BGR2GRAY).astype(np.float32); g = cv2.GaussianBlur(g, (0, 0), s); g -= cv2.GaussianBlur(g, (0, 0), 14)
    return cv2.magnitude(cv2.Sobel(g, cv2.CV_32F, 1, 0), cv2.Sobel(g, cv2.CV_32F, 0, 1))
def match(line, got, reach=14):
    """밑그림의 선을 조금씩 옮겨 가며 가장 잘 맞는 자리와 점수를 찾는다"""
    r = reach; t = line[r:-r, r:-r]; m = cv2.matchTemplate(got, t, cv2.TM_CCOEFF_NORMED); _, best, _, at = cv2.minMaxLoc(m); return at[0] - r, at[1] - r, float(best), float(m[r, r])

def check(folder):
    """칸마다 (이름, 문제 목록)"""
    U = under(); all_cells = cells(); report = {}; got = {}
    for q, n in enumerate(NAMES):
        img = read(os.path.join(folder, n + ".png"))
        if img is None: img = read(os.path.join(folder, n + ".jpg"))
        if img is None: print(f"없음: {n}.png"); continue
        img = trim(img); h, w = img.shape[:2]
        if abs(h - w) > 0.01 * w: print(f"{n}: 정사각형이 아니다({w}x{h}). 잘리지 않았는지 본다"); report[n] = [("전체", ["정사각형이 아니다"])]; continue
        got[q] = cv2.resize(img, (Q, Q), interpolation=cv2.INTER_AREA if w > Q else cv2.INTER_CUBIC)
    lines = {c["name"]: edges(crop(U, c)) for c in all_cells}
    def one(c):
        q = quad(c)
        if q not in got: return None
        x, y = int(c["x"]) - AT[q][0], int(c["y"]) - AT[q][1]; w, h = int(c["w"]), int(c["h"]); a = got[q][y:y + h, x:x + w]; bad = []; L = lines[c["name"]]; e = edges(a)
        dx, dy, best, here = match(L, e); strong = float(np.percentile(L, 98)) > 6 and int(c["kind"]) != 12  # 긴 널은 못 자국뿐이라 색만 본다
        # 선이 뚜렷한 칸만 어긋남을 잰다. 회전체와 긴 띠는 한 방향의 선뿐이라 그 방향은 재지 않는다
        gx = float(np.abs(cv2.Sobel(cv2.cvtColor(crop(U, c), cv2.COLOR_BGR2GRAY).astype(np.float32), cv2.CV_32F, 1, 0)).mean()); gy = float(np.abs(cv2.Sobel(cv2.cvtColor(crop(U, c), cv2.COLOR_BGR2GRAY).astype(np.float32), cv2.CV_32F, 0, 1)).mean())
        sx = abs(dx) if gx > 0.12 * gy else 0; sy = abs(dy) if gy > 0.12 * gx else 0
        if strong and best > 0.15 and best - here > 0.06 and max(sx, sy) > SHIFT: bad.append(f"선이 ({dx}, {dy})화소 어긋났다")
        if strong and best < 0.06: bad.append("밑그림의 선이 보이지 않는다")
        d = lab(a).reshape(-1, 3); u = lab(crop(U, c)).reshape(-1, 3); m = np.median(d, 0) - np.median(u, 0); tint = float(np.hypot(m[1], m[2]) + 0.35 * abs(m[0]))
        if tint > TINT: bad.append(f"바탕색이 달라졌다({tint:.0f})")
        for o in all_cells:  # 같은 종류의 다른 칸 색으로 칠했는지
            if o["kind"] == c["kind"] and o["base"] != c["base"]:
                v = np.median(d, 0) - np.median(lab(crop(U, o)).reshape(-1, 3), 0); other = float(np.hypot(v[1], v[2]) + 0.35 * abs(v[0]))
                if tint > 10 and other < tint - 8: bad.append(f"{o['name']}의 색이다"); break
        for o in all_cells:
            if o["kind"] == c["kind"] or (o["w"], o["h"]) != (c["w"], c["h"]) or float(np.percentile(lines[o["name"]], 98)) <= 6: continue
            f = match(lines[o["name"]], e, 6)[2]
            if f > max(best, here) + FOREIGN and f > 0.2: bad.append(f"다른 칸({o['name']})의 무늬가 있다"); break
        return c["name"], q, bad, (dx, dy, best, tint)
    with ThreadPoolExecutor(8) as pool: res = [r for r in pool.map(one, all_cells) if r]
    return got, res
def crop(img, c): x, y, w, h = (int(c[k]) for k in "xywh"); return img[y:y + h, x:x + w]

def mend(got):
    """검사에 붙은 그림을 메시에 맞게 다듬는다: 널 사이의 검은 틈, 자리가 옮겨진 쇠 띠, 둥글게 말리는 칸의 이음매"""
    by = {c["name"]: c for c in cells()}
    def place(c): q = quad(c); return q, int(c["x"]) - AT[q][0], int(c["y"]) - AT[q][1], int(c["w"]), int(c["h"])
    for c in by.values():
        q, x, y, w, h = place(c); kind = int(c["kind"])
        if q not in got: continue
        if kind == 12:  # 널: 위아래의 어두운 틈을 빼고 판만 칸에 채운다
            v = np.median(cv2.cvtColor(got[q][y:y + h, x:x + w], cv2.COLOR_BGR2GRAY), axis=1); ok = np.where(v > 0.6 * np.median(v))[0]; a, b = ok[0] + 1, ok[-1]
            if b - a > h * 0.6: got[q][y:y + h, x:x + w] = cv2.resize(got[q][y + a:y + b, x:x + w].copy(), (w, h), interpolation=cv2.INTER_CUBIC)
        if kind in (0, 2, 14):  # 드럼통, 가스통, 바닥 무늬: 오른쪽 끝이 왼쪽 끝으로 이어지게 섞는다. 무늬 자체는 옮기지 않는다
            cell = got[q][y:y + h, x:x + w].astype(np.float32); P = 8; n = 72 if kind != 14 else 10; L, R = cell[:, P:P + n].copy(), cell[:, w - P - n:w - P].copy(); t = np.linspace(0.5, 1, n)[None, :, None]
            cell[:, P:P + n] = L * t + R[:, ::-1] * (1 - t); cell[:, w - P - n:w - P] = R * t[:, ::-1] + L[:, ::-1] * (1 - t[:, ::-1]); cell[:, :P] = cell[:, w - 2 * P:w - P]; cell[:, w - P:] = cell[:, P:2 * P]; got[q][y:y + h, x:x + w] = np.clip(cell, 0, 255).astype(np.uint8)
    strips = [by[f"Strip{i}"] for i in range(4)]; q, x, y, w, _ = place(strips[0])
    if q in got:  # 쇠 띠: 밑그림에 선이 없어 AI가 자리를 스스로 정했다. 어두운 테두리 쌍을 찾아 안쪽만 가져온다
        area = got[q][y:y + 384, x:x + w].copy(); v = cv2.GaussianBlur(np.median(cv2.cvtColor(area, cv2.COLOR_BGR2GRAY), axis=1).astype(np.float32).reshape(-1, 1), (1, 5), 0).ravel(); dark = v < np.median(v) - 8; run = []; i = 0
        while i < len(dark):
            j = i
            while j < len(dark) and dark[j]: j += 1
            if j > i: run.append((i, j)); i = j
            else: i += 1
        bars = [(a[1], b[0]) for a, b in zip(run, run[1:]) if 34 < b[0] - a[1] < 62]
        if len(bars) == 4:
            for c, (a, b) in zip(strips, bars): _, x, yy, w, h = place(c); got[q][yy:yy + h, x:x + w] = cv2.resize(area[a:b, 40:-40], (w, h), interpolation=cv2.INTER_CUBIC)
        else: print("쇠 띠의 자리를 찾지 못했다. 그대로 쓴다:", run)
    return got

def out(folder):
    os.makedirs(folder, exist_ok=True); U = under()
    for n, (x, y) in zip(NAMES, AT): write(os.path.join(folder, n + ".png"), U[y:y + Q, x:x + Q], 9)
    print("밑그림 네 장:", folder)

def show(res):
    for name, q, bad, v in res: print(f"{'떨어짐' if bad else '통과  '} {NAMES[q]:6} {name:16} 어긋남({v[0]:+d},{v[1]:+d}) 선 {v[2]:.2f} 색 {v[3]:4.1f}  {' / '.join(bad)}")
    print(f"통과 {sum(not r[2] for r in res)} / {len(res)}")

def build(folder, force, fine=()):
    got, res = check(folder); res = [(n, q, [] if n in fine else bad, v) for n, q, bad, v in res]; show(res); fails = {r[0] for r in res if r[2]}
    if (fails or len(got) < 4) and not force: print("만들지 않았다. 떨어진 조각을 다시 그리거나 --force를 붙인다"); return 1
    got = mend(got); U = under(); C = U.copy(); by = {c["name"]: c for c in cells()}
    for name, q, bad, _ in res:
        if bad: continue
        c = by[name]; x, y, w, h = (int(c[k]) for k in "xywh"); a, b = x - AT[q][0], y - AT[q][1]; C[y:y + h, x:x + w] = got[q][b:b + h, a:a + w]
    N = read(os.path.join(ART, "PRP_Under_Normal.png")).astype(np.float32)[..., ::-1] / 127.5 - 1; R = read(os.path.join(ART, "PRP_Under_Rough.png"), 0).astype(np.float32); M = read(os.path.join(ART, "PRP_Under_Metal.png"), 0).astype(np.float32)
    g = cv2.cvtColor(C, cv2.COLOR_BGR2GRAY).astype(np.float32); f = np.clip(g - cv2.GaussianBlur(g, (0, 0), 5), -18, 18); f[np.abs(f) < 2] = 0  # 잔 요철만, 약하게. 큰 명암은 요철이 아니다
    for c in by.values():  # 칸을 넘어 번지지 않게 칸마다 따로 한다
        x, y, w, h = (int(c[k2]) for k2 in "xywh"); kind = int(c["kind"]); k = 0.0045 if 9 <= kind <= 12 else 0.0022 if kind == 15 else 0.0032; s = cv2.GaussianBlur(f[y:y + h, x:x + w], (0, 0), 1.2); gx = cv2.Sobel(s, cv2.CV_32F, 1, 0, borderType=cv2.BORDER_REPLICATE) * k; gy = cv2.Sobel(s, cv2.CV_32F, 0, 1, borderType=cv2.BORDER_REPLICATE) * k; N[y:y + h, x:x + w, 0] -= gx; N[y:y + h, x:x + w, 1] += gy
        if int(c["kind"]) <= 8:  # 쇠: 바탕색에서 멀어진 밝은 잿빛은 맨쇠, 붉은 갈색은 녹으로 본다
            p = lab(C[y:y + h, x:x + w]); u = np.median(p.reshape(-1, 3), 0); hsv = cv2.cvtColor(C[y:y + h, x:x + w], cv2.COLOR_BGR2HSV).astype(np.float32); far = np.linalg.norm(p - u, axis=2); bare = np.clip((far - 14) / 10, 0, 1) * (hsv[..., 1] < 45) * (hsv[..., 2] > 95); rust = np.clip((far - 14) / 10, 0, 1) * ((hsv[..., 0] < 16) & (hsv[..., 1] > 90)); M[y:y + h, x:x + w] = 215 * bare; R[y:y + h, x:x + w] += (110 - R[y:y + h, x:x + w]) * bare + (225 - R[y:y + h, x:x + w]) * rust
    ink = read(os.path.join(ART, "PRP_Text.png"), 0).astype(np.float32)[..., None] / 255; wear = np.clip((np.abs(f) - 6) / 8, 0, 1)[..., None]; C = C * (1 - ink * 0.86 * (1 - 0.7 * wear)) + np.array([178, 194, 198], np.float32) * ink * 0.86 * (1 - 0.7 * wear)
    N[..., 2] = np.maximum(N[..., 2], 0.05); N /= np.linalg.norm(N, axis=2, keepdims=True); jobs = {"Color": np.clip(C, 0, 255).astype(np.uint8), "Normal": np.clip(N[..., ::-1] * 127.5 + 127.5, 0, 255).astype(np.uint8), "Rough": np.clip(R, 0, 255).astype(np.uint8), "Metal": np.clip(M, 0, 255).astype(np.uint8)}
    with ThreadPoolExecutor(4) as pool: list(pool.map(lambda kv: write(os.path.join(ART, f"PRP_AI_{kv[0]}.png"), kv[1], 1), jobs.items()))
    print("PRP_AI 네 장을 만들었다:", os.path.normpath(ART)); return 0

if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    if len(sys.argv) < 3 or sys.argv[1] not in ("out", "check", "build"): print(__doc__); sys.exit(1)
    if sys.argv[1] == "out": out(sys.argv[2]); sys.exit(0)
    if sys.argv[1] == "check": r = check(sys.argv[2])[1]; show(r); sys.exit(1 if any(x[2] for x in r) or len(r) < len(cells()) else 0)
    sys.exit(build(sys.argv[2], "--force" in sys.argv, [a[5:] for a in sys.argv if a.startswith("--ok=")]))
