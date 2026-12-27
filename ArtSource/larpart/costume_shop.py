"""python -m larpart.costume_shop export|preview|table [keys]: builds the big wardrobe from costumes.py and its other shelves."""
from . import paths
import sys, json, os
from . import cosmetics as C_, costumes as K
for shelf in ('costumes_face', 'costumes_body', 'costumes_back', 'costumes_hold'):
    try: __import__('larpart.' + shelf)
    except ModuleNotFoundError as e:
        if shelf not in str(e): raise
def sheets(cmd, keys, jobs=3, out=None, cols=6):
    from concurrent.futures import ProcessPoolExecutor
    parts = [keys[i::jobs] for i in range(jobs)] if cmd == 'export' else [keys[i:i + cols * 3] for i in range(0, len(keys), cols * 3)]
    with ProcessPoolExecutor(jobs) as ex: return list(ex.map(work, [cmd] * len(parts), parts, [f'{out}.{i}.png' if out else None for i in range(len(parts))]))
def work(cmd, keys, out):
    import traceback; C_.C.clear(); C_.C.update(K.W); r = []
    if cmd == 'export':
        for k in keys:
            try: r += C_.export([k])
            except Exception as e: tb = traceback.extract_tb(e.__traceback__); r.append((k, repr(e)[:150] + ' at ' + ' < '.join(f'{os.path.basename(f.filename)}:{f.lineno} {f.name}' for f in tb[::-1][:4])))
    else: C_.preview([k for k in keys if K.INFO[k]['slot'] != 'Aura'], out); r = out
    return r
if __name__ == '__main__':
    cmd = sys.argv[1]; ks = sys.argv[2].split(',') if len(sys.argv) > 2 and sys.argv[2] else list(K.W)
    if len(ks) == 1 and ks[0].endswith('*'): ks = [k for k in K.W if k.startswith(ks[0][:-1])]
    if cmd == 'export': r = [x for p in sheets('export', ks) for x in p]; bad = [x for x in r if isinstance(x[1], str)]; good = [x[1] for x in r if not isinstance(x[1], str)]; print(len(good), 'made, triangles', min(good or [0]), '..', max(good or [0]), 'heavy:', [x for x in r if not isinstance(x[1], str) and x[1] > 3200]); [print('BAD', *b) for b in bad]
    if cmd == 'preview': print(sheets('preview', ks, out=sys.argv[3]))
    if cmd == 'table': print(len(K.INFO))
    if cmd == 'table':
        q = lambda s: '"' + s.replace('"', '\\"') + '"'; rows = []
        for d in sorted(K.INFO.values(), key=lambda d: d['id']): stat, n = (d['need'].split(':') + ['0'])[:2] if d['need'] else ('FishCaught', '0'); rows.append(f"            new CosmeticDef({d['id']}, {q(d['key'])}, {q(d['name'])}, CosmeticSlot.{d['slot']}, {d['rarity']}, {d['price']}, {q(d['set'])}, Stat.{stat}, {n}" + ''.join(f', CosmeticSlot.{c}' for c in d['covers']) + '),')
        out = os.environ.get('LARP_CODE', K.paths.ASSETS) + '/Cosmetics/Data/CosmeticShelf.cs'; open(out, 'w').write('// Written by "python -m larpart.costume_shop table" from the models themselves. Change prices and names there.\nusing Larpilla.Economy;\n\nnamespace Larpilla.Cosmetics\n{\n    /// <summary>The big wardrobe: number, model, name, place, rarity, price, costume, and what has to be done for the ones that are not for sale.</summary>\n    static class CosmeticShelf\n    {\n        public static readonly CosmeticDef[] All =\n        {\n' + '\n'.join(rows) + '\n        };\n    }\n}\n'); print(out, len(rows), 'pieces,', sum(d['price'] for d in K.INFO.values()), 'LarpBux for all')
