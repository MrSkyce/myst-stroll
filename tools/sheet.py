import sys
from PIL import Image
d, out, *n = sys.argv[1:]; s = Image.new("RGB", (1920, 360 * -(-len(n) // 3)))
for i, x in enumerate(n): s.paste(Image.open(f"{d}/v_{x}.png").resize((640, 360)), ((i % 3) * 640, (i // 3) * 360))
s.save(out)
