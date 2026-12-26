"""PNG 여러 장을 한 장으로. sheet.py <출력> <칸 수> <그림...>  배경은 옅은 회색."""
import sys
from PIL import Image
out, cols, files = sys.argv[1], int(sys.argv[2]), sys.argv[3:]
ims = [Image.open(f).convert('RGBA') for f in files]; w = ims[0].width; h = max(i.height for i in ims); rows = -(-len(ims) // cols)
c = Image.new('RGBA', (w * cols, h * rows), (226, 228, 231, 255))
for n, i in enumerate(ims): c.alpha_composite(i, (n % cols * w, n // cols * h))
c.convert('RGB').save(out, quality=92)
