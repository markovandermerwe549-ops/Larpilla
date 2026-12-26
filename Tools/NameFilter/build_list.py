"""Builds NameFilter.bytes from the LDNOOBW word lists (npm: naughty-words, CC-BY-4.0). Only hashes are shipped.
Usage: build_list.py <folder with *.json> <output>"""
import json, sys, glob, os, struct
LEET = dict(zip('01345789$@!|+', 'OIEASTBGSAIIT'))
def norm(s): return ''.join(c for c in (LEET.get(ch, ch) for ch in s.upper()) if 'A' <= c <= 'Z')
def collapse(s): return ''.join(c for i, c in enumerate(s) if i == 0 or c != s[i - 1])
def fnv(s):
    h = 0xcbf29ce484222325
    for c in s: h = ((h ^ ord(c)) * 0x100000001b3) & 0xffffffffffffffff
    return h
token, inside = set(), set()
SAFE = {'ANUS', 'TIT', 'TITS', 'SEX', 'SEXY', 'NUDE', 'NUDITY', 'BUTT', 'POOF', 'SUCK', 'SUCKS', 'STRAPON', 'ECCHI', 'BASTARD', 'DOMINATRIX', 'ACROTOMOPHILIA', 'HORNY', 'SEXUAL', 'SEXO', 'KINKY', 'PANTY', 'PANTIES', 'THONG', 'VOYEUR', 'ESCORT', 'BIMBOS', 'SADISM', 'SNATCH', 'SWINGER', 'TWINK', 'TUSHY', 'TOPLESS', 'BONDAGE', 'BULLET', 'CAMEL'}
for lang in ('en', 'es', 'fr', 'de', 'pt', 'it'):
    f = os.path.join(sys.argv[1], lang + '.json')
    if not os.path.exists(f): continue
    for w in json.load(open(f, encoding='utf8')):
        if ' ' in w.strip() or '-' in w: continue
        n = norm(w)
        if len(n) < 3 or len(n) > 14: continue
        token.add(fnv(n)); c = collapse(n)
        if lang == 'en' and n not in SAFE and (len(n) >= 5 and len(c) >= 4): inside.add(fnv(c))
for h in (0x0,): pass
strong = [w for w in json.load(open(os.path.join(sys.argv[1], 'en.json'))) if len(norm(w)) == 4 and norm(w)[0] in 'FCS' and norm(w)[-2:] in ('CK', 'NT', 'IT')]
for w in strong: inside.add(fnv(collapse(norm(w))))
with open(sys.argv[2], 'wb') as o:
    for s in (sorted(token), sorted(inside)): o.write(struct.pack('<i', len(s))); o.write(b''.join(struct.pack('<Q', h) for h in s))
print(len(token), 'whole-word and', len(inside), 'embedded entries')
