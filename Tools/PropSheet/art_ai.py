"""소품 말고 나머지 그림(인물 표정, 창문, 광고, 피란민의 짐, 장소 그림)의 밑그림을 내보내고, 이미지 AI가 그린 것을 검사해 합친다.

  python art_ai.py out   <폴더>              밑그림을 갈래별 폴더에 내보낸다
  python art_ai.py check <결과 폴더>         결과 폴더(하위 폴더 포함)에 있는 그림만 검사한다
  python art_ai.py build <결과 폴더> <출력>  붙은 것만 게임에 넣을 모양으로 만들어 출력 폴더에 둔다. 게임 폴더는 건드리지 않는다

결과의 이름: kaya_hard, 5_도시창, 6_공장창, 7_피란짐, 8_광고, shore 처럼 밑그림과 같게 한다(png, jpg, webp).
인물은 얼굴 안쪽만 원래 그림에 옮겨 붙인다. 글씨는 AI에 맡기지 않고 원래 그림에서 옮긴다.
"""
import csv, glob, json, os, sys
from concurrent.futures import ThreadPoolExecutor
import cv2
import numpy as np
from props_ai import read, write, crop, lab, edges, match, trim, pad

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../..")); GEN = os.path.join(ROOT, "Art/Generated/Field"); GAME = os.path.join(ROOT, "Unity/Assets/Game")
PEOPLE = ["kaya", "yuri", "nina", "sea", "dora"]; MOODS = ["hard", "soft", "shock"]; GREY = np.array([150, 143, 138], np.float32)
STILLS = {"shore": [], "court": [], "road": [(886, 460, 925, 481)], "thaw_near": [(894, 568, 1044, 600)], "tent": [(922, 577, 968, 623)], "tent_day": [(922, 577, 968, 623)]}  # 글씨가 있는 자리
K = 4  # 창문과 광고는 지금의 네 배로 그린다
folders = {"face": "2_표정", "sheet": "3_배경그림", "still": "4_장소그림"}

# ---- 그림 장
def rows(prefix, names):
    """맵의 그림 장에서 창문 줄만 모아 4:3 장으로 바꾼다. (이름, 장의 자리, 원래 자리)"""
    c = [(names[0], (0, 0, 2048, 384), (0, 768, 512, 96)), (names[1], (0, 384, 2048, 384), (512, 768, 512, 96))]
    for i, n in enumerate(names[2:]): c.append((n, (i % 8 * 256, 768 + i // 8 * 384, 256, 384), (i * 64, 864, 64, 96)))
    return {"atlas": prefix, "size": (2048, 1536), "cells": c}
SHEETS = {
    "5_도시창": rows("CTY_WALL", ["glassA", "glassB"] + [f"win{i}" for i in range(10)] + ["shopA", "shopB", "shutter", "louver", "door", "dock"]),
    "6_공장창": rows("FAC_WALL", ["sashA", "sashB"] + [f"win{i}" for i in range(5)] + ["off0", "off1", "louver", "door", "shutter", "dock", "fold0", "fold1", "grate", "gauge", "ebox"]),
    "7_피란짐": {"atlas": None, "size": (2048, 2048)},
    "8_광고": {"atlas": "CTY_ATL", "size": (2048, 2048), "cells": [(f"ad{i}{s}", (i % 2 * 1024, i // 2 * 512 + 1024 * k, 1024, 512), (i * 256, 384, 256, 128)) for k, s in enumerate(("", "_old")) for i in range(4)]},
}
def cut(img, r): x, y, w, h = r; return img[y:y + h, x:x + w]
def atlas(p, kind="Color"): return read(os.path.join(GEN, f"Textures/{p}_{kind}.png"), cv2.IMREAD_COLOR if kind in ("Color", "Normal") else 0)
def letters(cell, i):
    """광고 칸의 글씨만 0~1로. 바탕색에서 글씨 색까지 얼마나 갔는지를 네 배로 키워 매끈하게 자른다. (세기, 글씨 색)"""
    a = cell.astype(np.float32); bg = np.median(a.reshape(-1, 3), 0); area = np.zeros(a.shape[:2], bool); area[:, [118, 0, 150, 134][i]:] = True; parts = [area]
    if i == 1: top = area.copy(); top[76:] = False; low = area & ~top; parts = [top, low]
    A = np.zeros((a.shape[0] * K, a.shape[1] * K), np.float32); C = np.zeros((*A.shape, 3), np.float32)
    for m in parts:
        d = np.linalg.norm(a - bg, axis=2) * m; ink = np.median(a[d > 0.85 * d.max()], 0); t = np.clip(d / np.linalg.norm(ink - bg), 0, 1)
        t = cv2.GaussianBlur(cv2.resize(t.astype(np.float32), None, fx=K, fy=K, interpolation=cv2.INTER_CUBIC), (0, 0), 1.6); t = np.clip((t - 0.38) / 0.24, 0, 1); C[t > 0] = ink; A = np.maximum(A, t)
    return A, C, bg
def smooth(cell):
    """납작한 그림을 네 배로. 비스듬한 테두리의 계단을 없앤다"""
    return cv2.medianBlur(cv2.medianBlur(cv2.resize(cell, None, fx=K, fy=K, interpolation=cv2.INTER_NEAREST), 9), 9)
def under(name):
    s = SHEETS[name]; W, H = s["size"]
    if name == "7_피란짐": return read(os.path.join(GEN, "Props/BAG_Under_Color.png"))
    src = atlas(s["atlas"]); U = np.zeros((H, W, 3), np.uint8)
    for n, to, at in s["cells"]:
        c = cut(src, at)
        if name == "8_광고": A, _, bg = letters(c, int(n[2])); big = smooth(c); big[cv2.dilate(A, np.ones((13, 13))) > 0] = bg
        else:
            big = cv2.resize(c, None, fx=K, fy=K, interpolation=cv2.INTER_NEAREST)
            if n == "gauge": big = smooth(c)
        x, y, w, h = to; U[y:y + h, x:x + w] = big
    return U
def cells(name):
    if name == "7_피란짐":
        with open(os.path.join(GEN, "Props/BAG_Cells.csv"), encoding="utf-8") as f: return [(r["name"], tuple(int(r[k]) for k in "xywh")) for r in csv.DictReader(f)]
    return [(n, to) for n, to, _ in SHEETS[name]["cells"]]

# ---- 인물
def person(n, mood="calm"): return read(os.path.join(GAME, f"Portraits/{n}_{mood}.png"), cv2.IMREAD_UNCHANGED)
def frame(n):
    h = json.load(open(os.path.join(GAME, "Resources/Data/portraits.json"), encoding="utf-8"))[n]; im = person(n); H, W = im.shape[:2]; top, chin = h["top"] * H, h["chin"] * H; head = chin - top; s = int(head * 1.9); return int(h["x"] * W - s / 2), max(0, int(top - head * 0.1)), s, (h["x"] * W, top, chin)
def flat(im, bg=GREY): a = im[..., 3:].astype(np.float32) / 255; return np.clip(im[..., :3] * a + bg * (1 - a), 0, 255).astype(np.uint8)
def face(n): x, y, s, _ = frame(n); return cv2.resize(flat(person(n))[y:y + s, x:x + s], (1024, 1024), interpolation=cv2.INTER_LANCZOS4)
def oval(n, grow=1.0):
    """바꿔도 되는 자리: 눈썹에서 턱까지"""
    x, y, s, (cx, top, chin) = frame(n); k = 1024 / s; head = chin - top; m = np.zeros((1024, 1024), np.float32); c = (int((cx - x) * k), int((top + head * 0.70 - y) * k)); cv2.ellipse(m, c, (int(head * 0.40 * k * grow), int(head * 0.33 * k * grow)), 0, 0, 360, 1, -1); return m
def settle(U, a, keep):
    """AI가 조금 옮기거나 키운 그림을 원래 자리에 맞춘다. keep은 바뀌지 않아야 할 자리"""
    g = lambda i: cv2.GaussianBlur(cv2.cvtColor(i, cv2.COLOR_BGR2GRAY), (0, 0), 2).astype(np.float32); M = np.eye(2, 3, dtype=np.float32)
    try: _, M = cv2.findTransformECC(g(U), g(a), M, cv2.MOTION_AFFINE, (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 80, 1e-5), (keep * 255).astype(np.uint8), 5)
    except cv2.error: return a, None
    return cv2.warpAffine(a, M, (a.shape[1], a.shape[0]), flags=cv2.INTER_CUBIC | cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REPLICATE), M
def do_face(key, img):
    n, mood = key.rsplit("_", 1); U = face(n); a = cv2.resize(img, (1024, 1024), interpolation=cv2.INTER_AREA if img.shape[0] > 1024 else cv2.INTER_CUBIC); inside = oval(n, 1.15); b, M = settle(U, a, 1 - inside); bad = []
    if abs(img.shape[0] - img.shape[1]) > 0.02 * img.shape[1]: bad.append("정사각형이 아니다")
    if M is None: return ["원래 그림과 맞춰지지 않는다"], None, ""
    move = float(np.hypot(M[0, 2] + (M[0, 0] - 1) * 512 + M[0, 1] * 512, M[1, 2] + M[1, 0] * 512 + (M[1, 1] - 1) * 512)); ring = (cv2.dilate(inside, np.ones((61, 61))) - inside) > 0.5; d = lab(b) - lab(U); off = np.median(d[ring], 0); d -= off; rest = float(np.abs(d[ring]).mean()); change = float(np.abs(d[oval(n) > 0.5]).mean())
    if move > 60: bad.append(f"자리가 많이 옮겨졌다({move:.0f}화소)")
    if rest > 7: bad.append(f"얼굴 밖의 머리카락까지 달라졌다({rest:.1f})")
    if change < 1.2: bad.append("표정이 거의 바뀌지 않았다")
    return bad, (b, off), f"옮김 {move:.0f} 밖 {rest:.1f} 안 {change:.1f}"
def make_face(key, data, out):
    n, _ = key.rsplit("_", 1); b, off = data; x, y, s, _ = frame(n); im = person(n).copy(); L = lab(b) - off; b = np.clip(cv2.cvtColor(L.astype(np.float32), cv2.COLOR_LAB2BGR) * 255, 0, 255); m = cv2.GaussianBlur(oval(n, 0.96), (0, 0), 26)
    b = cv2.resize(b, (s, s), interpolation=cv2.INTER_AREA); m = cv2.resize(m, (s, s), interpolation=cv2.INTER_AREA)[..., None] * (im[y:y + s, x:x + s, 3:] > 250); im[y:y + s, x:x + s, :3] = np.clip(im[y:y + s, x:x + s, :3] * (1 - m) + b * m, 0, 255); write(os.path.join(out, key + ".png"), im)

# ---- 장소 그림
def still(n): return read(os.path.join(GAME, f"Resources/Stills/{n}.jpg"))
def plain(n):
    """글씨를 지운 그림과, 다시 얹을 글씨(원래 그림 / 지운 그림의 밝기 비)"""
    im = still(n); m = np.zeros(im.shape[:2], np.uint8)
    for x0, y0, x1, y1 in STILLS[n]:
        g = cv2.cvtColor(im[y0:y1, x0:x1], cv2.COLOR_BGR2GRAY).astype(np.float32); d = g - cv2.medianBlur(g.astype(np.uint8), 31); t = 7 if n == "thaw_near" else -4 if n != "tent" else -2; m[y0:y1, x0:x1] = ((d > t) if t > 0 else (d < t)) * 255
    if not m.any(): return im, None
    U = cv2.inpaint(im, cv2.dilate(m, np.ones((5, 5), np.uint8)), 5, cv2.INPAINT_TELEA); return U, None if n == "thaw_near" else np.clip((im.astype(np.float32) + 4) / (U.astype(np.float32) + 4), 0, 1.0)  # thaw_near의 글씨는 널 뒤에 가려 깨져 있으므로 되돌리지 않는다
def do_still(n, img):
    U, _ = plain(n); h, w = U.shape[:2]; bad = []; H, W = img.shape[:2]
    if abs(W / H - w / h) > 0.04: bad.append(f"16:9가 아니다({W}x{H})")
    a = cv2.resize(img, (w, h), interpolation=cv2.INTER_AREA if W > w else cv2.INTER_CUBIC); f = lambda i, s: cv2.GaussianBlur(cv2.cvtColor(i, cv2.COLOR_BGR2GRAY).astype(np.float32), (0, 0), s); dx, dy, best, _ = match(edges(U, 4), edges(a, 4), 40); near = float(np.corrcoef(f(U, 24).ravel(), f(a, 24).ravel())[0, 1])
    if best < 0.25: bad.append("구도가 달라졌다")
    elif max(abs(dx), abs(dy)) > 12: bad.append(f"({dx}, {dy})화소 옮겨졌다")
    d = np.median(lab(a).reshape(-1, 3), 0) - np.median(lab(U).reshape(-1, 3), 0); tint = float(np.hypot(d[1], d[2]) + 0.5 * abs(d[0]))
    if tint > 14: bad.append(f"밝기나 색이 달라졌다({tint:.0f}). 낮과 밤을 바꿔 넣지 않았는지 본다")
    if near < 0.8: bad.append(f"빛의 자리가 달라졌다({near:.2f})")
    return bad, img, f"옮김({dx:+d},{dy:+d}) 선 {best:.2f} 빛 {near:.2f} 색 {tint:.0f}"
def make_still(n, img, out):
    U, ink = plain(n); h, w = U.shape[:2]; a = cv2.resize(img, (w, h), interpolation=cv2.INTER_AREA if img.shape[1] > w else cv2.INTER_CUBIC)
    if ink is not None: a = np.clip(a * ink, 0, 255).astype(np.uint8)
    cv2.imencode(".jpg", a, [1, 95])[1].tofile(os.path.join(out, n + ".jpg"))

# ---- 배경 그림 장
def do_sheet(name, img):
    W, H = SHEETS[name]["size"]; h, w = img.shape[:2]
    if abs(w / h - W / H) > 0.02: return ["비율이 다르다(%dx%d, %s이어야 한다)" % (w, h, "1:1" if W == H else "4:3")], None, ""
    a = cv2.resize(img, (W, H), interpolation=cv2.INTER_AREA if w > W else cv2.INTER_CUBIC); U = under(name); bad = []; good = []
    def one(c):
        n, r = c; u, g = cut(U, r), cut(a, r); L = edges(u); dx, dy, best, here = match(L, edges(g), 16); why = []; gray = cv2.cvtColor(u, cv2.COLOR_BGR2GRAY).astype(np.float32); gx, gy = (float(np.abs(cv2.Sobel(gray, cv2.CV_32F, *o)).mean()) for o in ((1, 0), (0, 1))); lined = np.percentile(L, 98) > 6 and not n.startswith("ad")
        move = max(abs(dx) if gx > 0.12 * gy else 0, abs(dy) if gy > 0.12 * gx else 0)
        if lined and best > 0.15 and best - here > 0.06 and move > 4: why.append(f"선이 ({dx}, {dy})화소 어긋났다")
        if lined and best < 0.06: why.append("밑그림의 선이 보이지 않는다")
        d = np.median(lab(g).reshape(-1, 3), 0) - np.median(lab(u).reshape(-1, 3), 0); tint = float(np.hypot(d[1], d[2]) + 0.35 * abs(d[0]))
        if tint > (30 if n.endswith("_old") else 24): why.append(f"바탕색이 달라졌다({tint:.0f})")
        return n, r, why
    with ThreadPoolExecutor(8) as pool: res = list(pool.map(one, cells(name)))
    for n, r, why in res: (bad.append(f"{n}: {', '.join(why)}") if why else good.append((n, r)))
    return bad, (a, good), f"칸 {len(good)}/{len(res)}"
def make_sheet(name, data, out):
    a, good = data; ok = {n for n, _ in good}
    if name == "7_피란짐":
        U = under(name)
        for _, r in good: x, y, w, h = r; U[y:y + h, x:x + w] = a[y:y + h, x:x + w]
        write(os.path.join(out, "BAG_AI_Color.png"), U); return
    p = SHEETS[name]["atlas"]; both = [("", "")] if name != "8_광고" else [("", ""), ("_old", "_Old")]
    for tail, mark in both:
        path = os.path.join(out, f"{p}_AI{mark}_Color.png"); C = cv2.resize(atlas(p), None, fx=K, fy=K, interpolation=cv2.INTER_CUBIC)
        for n, r, at in SHEETS[name]["cells"]:
            if n not in ok or n.endswith("_old") != (tail == "_old"): continue
            g = cut(a, r).astype(np.float32)
            if name == "8_광고": A, ink, _ = letters(cut(atlas(p), at), int(n[2])); A = A[..., None] * (0.82 if tail else 0.96); g = g * (1 - A) + ink * A
            x, y, w, h = (v * K for v in at); C[y:y + h, x:x + w] = np.clip(g, 0, 255)
        write(path, C)

# ---- 명령
def out(folder):
    for k in folders.values(): os.makedirs(os.path.join(folder, k), exist_ok=True)
    jobs = [(os.path.join(folder, folders["face"], f"{n}_원본.png"), lambda n=n: face(n)) for n in PEOPLE] + [(os.path.join(folder, folders["sheet"], f"{n}.png"), lambda n=n: pad(under(n))) for n in SHEETS] + [(os.path.join(folder, folders["still"], f"{n}.png"), lambda n=n: pad(plain(n)[0])) for n in STILLS]
    with ThreadPoolExecutor(6) as pool: list(pool.map(lambda j: write(j[0], j[1](), 6), jobs))
    print(f"밑그림 {len(jobs)}장:", folder)
def check(folder):
    found = {}
    for p in sorted(glob.glob(os.path.join(glob.escape(folder), "**", "*"), recursive=True)):
        k, e = os.path.splitext(os.path.basename(p))
        if e.lower() in (".png", ".jpg", ".jpeg", ".webp"): found[k] = p
    def one(k):
        kind = "face" if k in {f"{n}_{m}" for n in PEOPLE for m in MOODS} else "sheet" if k in SHEETS else "still" if k in STILLS else None
        return None if not kind else (k, kind, *{"face": do_face, "sheet": do_sheet, "still": do_still}[kind](k, trim(read(found[k]))))
    with ThreadPoolExecutor(4) as pool: res = [r for r in pool.map(one, found) if r]
    for k, kind, bad, _, note in res: print(f"{'떨어짐' if bad else '통과  '} {k:12} {note}  {' / '.join(bad)}")
    for k in found:
        if k not in {r[0] for r in res}: print("모르는 이름(건너뜀):", k)
    print(f"통과 {sum(not r[2] for r in res)} / {len(res)}"); return res
def build(folder, to):
    os.makedirs(to, exist_ok=True)
    for k, kind, bad, data, _ in check(folder):
        if data is None or bad and kind != "sheet": continue  # 그림 장은 붙은 칸만 넣는다
        {"face": make_face, "sheet": make_sheet, "still": make_still}[kind](k, data, to)
    print("만든 곳:", os.path.normpath(to), sorted(os.listdir(to)))

if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    if len(sys.argv) < 3 or sys.argv[1] not in ("out", "check", "build") or sys.argv[1] == "build" and len(sys.argv) < 4: print(__doc__); sys.exit(1)
    if sys.argv[1] == "out": out(sys.argv[2])
    elif sys.argv[1] == "check": sys.exit(any(r[2] for r in check(sys.argv[2])))
    else: build(sys.argv[2], sys.argv[3])
