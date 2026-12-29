# Packs rendered pictures into one .bin file per dragon, shrunk to 600x500 and cropped to what is visible.
# Run: python pack_frames.py [--consume] <out> <folder> [<folder>...]     --consume deletes the source pictures just before writing
import sys, glob, io, os, struct
import numpy as np
from PIL import Image
args = sys.argv[1:]; consume = args[0] == '--consume'; args = args[consume:]
out, items, used = args[0], [], []
for d in args[1:]:
    for f in sorted(glob.glob(os.path.join(d, '*.png'))):
        im = Image.open(f).convert('RGBA'); assert im.size == (720, 600), (f, im.size)
        im = im.convert('RGBa').resize((600, 500), Image.LANCZOS).convert('RGBA')
        a = np.array(im); a[a[..., 3] < 4] = 0; a[..., :3] &= 0xFC; im = Image.fromarray(a)     # drop invisible noise; it compresses far better
        x0, y0, x1, y1 = im.getchannel('A').getbbox()
        if x0 == 0 or y0 == 0 or x1 == 600 or y1 == 500: print('touches the edge:', os.path.basename(f), (x0, y0, x1, y1))
        b = io.BytesIO(); im.crop((x0, y0, x1, y1)).save(b, 'PNG', compress_level=9); items.append((os.path.basename(f)[:-4], x0, y0, x1 - x0, y1 - y0, b.getvalue())); used.append(f)
assert len(items) > 0
blob = struct.pack('<i', len(items)) + b''.join(bytes([len(n)]) + n.encode() + struct.pack('<5i', x, y, w, h, len(p)) + p for n, x, y, w, h, p in items)
print(len(items), 'pictures,', len(blob) // 1024, 'KB')
if consume:
    for f in used: os.remove(f)
with open(out, 'wb') as w: w.write(blob)
