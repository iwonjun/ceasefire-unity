"""설정화의 헤드와 렌더링을 같은 배율로 나란히 놓는다: cmp_head.py <설정화> <지면 행> <px/스터드> <앞,뒤,왼,오른 중심> <렌더 앞부분> <저장>"""
import sys
from PIL import Image
sheet, g, k, cs, pre, out = sys.argv[1:7]; g, k = float(g), float(k); im = Image.open(sheet).convert('RGB'); W, CY = 1.9, float(sys.argv[7]) if len(sys.argv) > 7 else 9.12
if len(sys.argv) > 8: W = float(sys.argv[8])
Z = 620; r = Image.new('RGB', (Z * 4, Z * 2), 'white')
for i, (c, v) in enumerate(zip(map(float, cs.split(',')), ('hf', 'hb', 'hl', 'hr'))):
    a = W / 2 * k; b = im.crop((int(c - a), int(g - CY * k - a), int(c + a), int(g - CY * k + a))).resize((Z, Z), 3); r.paste(b, (i * Z, 0)); q = Image.open(f"{pre}_{v}.png").convert("RGBA").resize((Z, Z), 3); r.paste(q, (i * Z, Z), q)
r.save(out, quality=93)
