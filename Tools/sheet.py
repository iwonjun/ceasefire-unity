"""그림 여러 장을 한 장에 모은다. 사용: python sheet.py 출력.png 칸수 너비 그림..."""
import sys
from PIL import Image, ImageDraw
out, cols, w = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]); fs = sys.argv[4:]
ims = [Image.open(f).convert("RGB") for f in fs]; hs = [round(i.height * w / i.width) for i in ims]; h = max(hs); rows = -(-len(ims) // cols)
s = Image.new("RGB", (cols * w, rows * h))
for n, i in enumerate(ims):
    s.paste(i.resize((w, hs[n]), Image.LANCZOS), (n % cols * w, n // cols * h)); ImageDraw.Draw(s).text((n % cols * w + 6, n // cols * h + 4), fs[n].replace("\\", "/").split("/")[-1], fill=(255, 255, 0))
s.save(out)
