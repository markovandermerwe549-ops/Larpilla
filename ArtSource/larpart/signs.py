"""Hand-made signage atlas: 4x4 cells. Human signs are printed, ape signs are painted on cardboard."""
from . import paths
import numpy as np, cv2
from PIL import Image, ImageDraw, ImageFont
F = paths.FONTS + '/'; N = 1024; C = N // 4
font = lambda n, s: ImageFont.truetype(F + n + '.ttf', s)
CELLS = ['forest', 'city', 'caves', 'mountains', 'backrooms', 'playground', 'props', 'rules', 'larp', 'hours', 'danger', 'wanted', 'computer', 'staff', 'crown', 'quest']
def uv(name):
    """Cell rectangle as (u0, v0, u1, v1) with v up."""
    i = CELLS.index(name); x, y = i % 4, i // 4; p = 3 / N; return x / 4 + p, 1 - (y + 1) / 4 + p, (x + 1) / 4 - p, 1 - y / 4 - p
def text(d, xy, s, f, fill, anchor='mm', spacing=4): d.multiline_text(xy, s, font=f, fill=fill, anchor=anchor, align='center', spacing=spacing)
def fit(d, s, name, w, size=80):
    while size > 8 and max(d.textlength(l, font=font(name, size)) for l in s.split('\n')) > w: size -= 1
    return font(name, size)
def crown(d, cx, cy, w, fill, line=None, lw=4):
    h = w * .62; p = [(cx - w / 2, cy + h / 2), (cx - w / 2 * 1.06, cy - h * .28), (cx - w * .25, cy + h * .06), (cx, cy - h / 2), (cx + w * .25, cy + h * .06), (cx + w / 2 * 1.06, cy - h * .28), (cx + w / 2, cy + h / 2)]; d.polygon(p, fill=fill); 
    if line: d.line(p + [p[0]], fill=line, width=lw, joint='curve')
def ape(d, cx, cy, r, fur, face, ink):
    d.ellipse([cx - r * 1.25, cy - r * .35, cx - r * .75, cy + r * .25], fill=fur); d.ellipse([cx + r * .75, cy - r * .35, cx + r * 1.25, cy + r * .25], fill=fur); d.ellipse([cx - r, cy - r, cx + r, cy + r * .95], fill=fur); d.ellipse([cx - r * .74, cy - r * .55, cx + r * .02, cy + r * .25], fill=face); d.ellipse([cx - r * .02, cy - r * .55, cx + r * .74, cy + r * .25], fill=face); d.ellipse([cx - r * .72, cy - r * .02, cx + r * .72, cy + r * .82], fill=face)
    for s in (-1, 1): d.ellipse([cx + s * r * .36 - r * .22, cy - r * .36, cx + s * r * .36 + r * .22, cy + r * .08], fill=ink); d.ellipse([cx + s * r * .36 - r * .02, cy - r * .28, cx + s * r * .36 + r * .10, cy - r * .16], fill='#ffffff'); d.ellipse([cx + s * r * .10 - r * .04, cy + r * .22, cx + s * r * .10 + r * .04, cy + r * .30], fill=ink)
    d.arc([cx - r * .42, cy + r * .12, cx + r * .42, cy + r * .62], 20, 160, fill=ink, width=max(2, int(r * .06)))
def cell(i, bg): im = Image.new('RGB', (C, C), bg); return im, ImageDraw.Draw(im)
def build():
    A = Image.new('RGB', (N, N)); cb = Image.open(paths.CACHE + '/tex/layers/cardboard_c.png').convert('RGB'); pw = Image.open(paths.CACHE + '/tex/layers/plywood_c.png').convert('RGB'); rng = np.random.default_rng(3)
    def printed(name, big, small, bg, fg, band=None):
        im, d = cell(0, bg); d.rectangle([8, 8, C - 9, C - 9], outline=fg, width=5)
        if band: d.rectangle([8, 176, C - 9, C - 9], fill=fg)
        text(d, (C / 2, 98), big, fit(d, big, 'bungee-400', C - 40, 92), fg); text(d, (C / 2, 213), small, fit(d, small, 'rubik-700', C - 46, 34), bg if band else fg); return im
    def painted(lines, base, ink='#2a1c12', tape=True, extra=None):
        x, y = rng.integers(0, 1024 - C, 2); im = (cb if base == 'c' else pw).crop((x, y, x + C, y + C)); d = ImageDraw.Draw(im); yy = 0
        if extra: extra(d)
        for s, sz, y0, colr in lines: text(d, (C / 2 + rng.integers(-3, 4), y0), s, fit(d, s, 'permanent-marker-400', C - 34, sz), colr or ink)
        if tape:
            for cx, cy in ((22, 14), (C - 26, 12)): d.rectangle([cx - 24, cy - 9, cx + 24, cy + 9], fill='#b9b6ac')
        return im
    G = '#1b5e3a'; S = {}
    S['forest'] = printed('forest', 'FOREST', 'EXIT  ↑', '#f2efe6', G, True); S['city'] = printed('city', 'CITY', 'LINE 7', '#f2efe6', '#a51e63', True); S['caves'] = printed('caves', 'CAVES', 'MIND THE GAP', '#15181d', '#58d7e6', True); S['mountains'] = printed('mountains', 'MOUN\nTAINS', 'COLD STORE', '#eef4f8', '#2b6a97', True); S['playground'] = printed('playground', 'PLAY\nGROUND', 'TEST AREA', '#f2efe6', '#d07a17', True)
    S['backrooms'] = painted([('do NOT\nopen', 60, 92, '#7d1712'), ('(seriously)', 34, 200, None)], 'c'); S['props'] = painted([('PROP\nDEPT', 74, 96, '#0e6a60'), ('free hats!', 40, 208, None)], 'p', extra=None)
    im, d = cell(0, '#efe9da'); d.rectangle([0, 0, C, 44], fill='#17a596'); text(d, (C / 2, 23), 'HOUSE RULES', font('bungee-400', 27), '#ffffff'); y = 66
    for s in ('1. Be kind. Everyone is new once.', '2. No slurs, no harassment.', '3. Give people space.', '4. Never share personal info.', '5. Tag hands-only, no punching.', '6. Report it, then mute it.', '7. Losing the crown is fine.', '8. Hydrate. Take breaks.'): d.text((12, y), s, font=font('rubik-500', 14), fill='#22262b'); y += 22
    S['rules'] = im; S['larp'] = painted([('LARP', 88, 78, '#0e6a60'), ('NIGHT', 74, 152, '#0e6a60'), ('bring a sword (foam)', 30, 218, None)], 'c')
    im, d = cell(0, '#f3f0e6'); text(d, (C / 2, 40), 'SITE 7', font('bungee-400', 40), '#1d2127'); d.line([20, 68, C - 20, 68], fill='#1d2127', width=4)
    for j, s in enumerate(('DAYS WITHOUT', 'AN INCIDENT')): text(d, (C / 2, 92 + j * 24), s, font('rubik-700', 21), '#1d2127')
    d.rectangle([70, 134, 186, 232], fill='#1d2127'); text(d, (C / 2, 182), '0', font('bungee-400', 82), '#e3281d'); S['hours'] = im
    im, d = cell(0, '#e9b51b'); d.polygon([(C / 2, 22), (C - 26, 178), (26, 178)], fill='#1d2127'); d.polygon([(C / 2, 52), (C - 52, 163), (52, 163)], fill='#e9b51b'); text(d, (C / 2, 120), '!', font('bungee-400', 78), '#1d2127'); text(d, (C / 2, 216), 'APES IN AREA', font('bungee-400', 28), '#1d2127'); S['danger'] = im
    im, d = cell(0, '#dfcfa8'); text(d, (C / 2, 28), 'WANTED', font('bungee-400', 40), '#3a2415'); ape(d, C / 2, 124, 58, '#6d5a43', '#cdb68c', '#2a1b10'); text(d, (C / 2, 212), 'for stealing the\nother half of the banana', font('rubik-700', 15), '#3a2415'); S['wanted'] = im
    im, d = cell(0, '#0d1f1c'); text(d, (C / 2, 70), 'TERMINAL', fit(d, 'TERMINAL', 'bungee-400', C - 30, 60), '#3ff0c8'); text(d, (C / 2, 150), 'NAME   ROOM   COLOR\nMODE   VOICE   FRIENDS', font('share-tech-mono-400', 18), '#3ff0c8', spacing=10); text(d, (C / 2, 216), 'press the keys', font('rubik-500', 22), '#9ad9cc'); S['computer'] = im
    S['staff'] = printed('staff', 'STAFF\nONLY', 'NO COSTUMES', '#f3f0e6', '#a3231a', True); S['crown'] = painted([('KEEP\nTHE CROWN', 46, 190, None)], 'c', extra=lambda d: crown(d, C / 2, 84, 128, '#e9b51b', '#2a1c12', 6)); S['quest'] = painted([('QUEST:', 54, 48, '#7d1712'), ('get to the\ntop of the\nold tree', 42, 152, None)], 'p')
    for i, n in enumerate(CELLS): A.paste(S[n].resize((C, C)), ((i % 4) * C, (i // 4) * C))
    a = np.asarray(A)[..., ::-1].astype(np.float32); from . import noise as Z; g = Z.smooth(Z.warped(Z.spectral(N, 2.2, 77, 3, 120), 30, 78, 1, 5), .62, .86); sc = Z.lines(N, 130, 79, (.02, .12), (1, 1.6), (0, 180), (.1, .5)); a = a * (1 - .24 * g[..., None]) * (.94 + .12 * Z.spectral(N, 1.4, 80, 8)[..., None]); a = a * (1 - .25 * sc[..., None]) + 200 * .25 * sc[..., None]; n = np.dstack([np.full((N, N), 128), np.full((N, N), 128), np.full((N, N), 178), np.full((N, N), 128)]); L = paths.CACHE + '/tex/layers/'; cv2.imwrite(L + 'signs_c.png', np.clip(a, 0, 255).astype(np.uint8)); cv2.imwrite(L + 'signs_n.png', n.astype(np.uint8)[..., [2, 1, 0, 3]])
if __name__ == '__main__': build()
