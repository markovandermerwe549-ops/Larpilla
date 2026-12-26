"""Packs three open-licensed faces into one signed-distance atlas plus metrics for LarpText."""
from . import paths
import numpy as np, cv2, json
from PIL import Image, ImageDraw, ImageFont
F = paths.FONTS + '/'; OUT = paths.ASSETS + '/UserInterface/'
FACES = [('mono', 'share-tech-mono-400', 46), ('body', 'rubik-700', 46), ('title', 'bungee-400', 54)]; UP = 6; PAD = 6; W, H = 1024, 1024
CH = ''.join(chr(c) for c in range(33, 127)) + '\u2191\u2193\u2190\u2192\u25b6\u2022\u2026'
def main():
    A = np.zeros((H, W), np.uint8); x = y = 2; row = 0; faces = []
    for name, f, px in FACES:
        big = ImageFont.truetype(F + f + '.ttf', px * UP); asc, desc = big.getmetrics(); g = []; cm = {}
        for c in CH:
            m = big.getmask(c); 
            if m.size[0] == 0 or m.size[1] == 0: continue
            bx = big.getbbox(c); w, h = bx[2] - bx[0], bx[3] - bx[1]
            if w <= 0 or h <= 0: continue
            im = Image.new('L', (w + 2 * PAD * UP, h + 2 * PAD * UP)); ImageDraw.Draw(im).text((PAD * UP - bx[0], PAD * UP - bx[1]), c, font=big, fill=255); b = (np.asarray(im) > 127).astype(np.uint8); d = cv2.distanceTransform(b, cv2.DIST_L2, 5) - cv2.distanceTransform(1 - b, cv2.DIST_L2, 5); tw, th = int(np.ceil(im.size[0] / UP)), int(np.ceil(im.size[1] / UP)); s = cv2.resize(d.astype(np.float32), (tw, th), interpolation=cv2.INTER_AREA) / UP; q = np.clip(128 + s / PAD * 127, 0, 255).astype(np.uint8)
            if x + tw + 2 > W: x = 2; y += row + 2; row = 0
            A[y:y + th, x:x + tw] = q; row = max(row, th); g.append(dict(c=ord(c), u0=x / W, v0=1 - (y + th) / H, u1=(x + tw) / W, v1=1 - y / H, x=(bx[0] / UP - PAD) / px, y=(asc / UP - bx[1] / UP + PAD - th) / px, w=tw / px, h=th / px, a=big.getlength(c) / UP / px)); x += tw + 2
        faces.append(dict(name=name, space=big.getlength(' ') / UP / px, line=(asc + desc) / UP / px * 1.05, ascent=asc / UP / px, glyphs=g))
    assert y + row < H, 'atlas full'; cv2.imwrite(OUT + 'T_LarpFont.png', A); json.dump(dict(faces=faces), open(OUT + 'LarpFont.json', 'w'), separators=(',', ':')); print('glyphs', [len(f['glyphs']) for f in faces], 'height used', y + row)
if __name__ == '__main__': main()
