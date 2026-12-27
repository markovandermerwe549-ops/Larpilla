#!/usr/bin/env python3
"""Makes the secret master code that turns a player into the owner of LARPILLA, and teaches the game to recognise it.

    Tools/make_owner_code.py OWNER_CODE.txt          a new master code, written to the file you name
    Tools/make_owner_code.py --keep OWNER_CODE.txt   the same master code again, for example to renew the short codes

It writes Assets/Larpilla/Resources/OwnerKey.txt for the game and three lines in Tools/OwnerPanel/owner_panel.py, which then
makes short owner codes from the master code. Neither contains a code. Whoever knows one is the owner: keep the file out of
this folder, and never put it online. A new master code ends the old one, with every role and ban that was given with it.
"""
import base64, hashlib, os, re, secrets, sys
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); PANEL = ROOT + '/Tools/OwnerPanel/owner_panel.py'; LOCK = ROOT + '/Assets/Larpilla/Resources/OwnerKey.txt'
sys.path.insert(0, os.path.dirname(PANEL)); sys.dont_write_bytecode = True
LENGTH, ROUNDS, SHORT_ROUNDS = 16, 100000, 200000


def fill_panel(salt, key):
    with open(PANEL, encoding='utf-8') as f: s = f.read()
    s, n = re.subn(r"^SALT, ROUNDS, PUBLIC = .*$", f"SALT, ROUNDS, PUBLIC = '{base64.b64encode(salt).decode()}', {ROUNDS}, '{base64.b64encode(key).decode()}'", s, flags=re.M); assert n == 1
    with open(PANEL, 'w', encoding='utf-8', newline='\n') as f: f.write(s)


def box(job):
    """One short code's box: four bytes to recognise it by, then the owner's secret, scrambled with the code."""
    import owner_panel as panel; code, salt, secret = job; k = panel.stretch(code, salt, SHORT_ROUNDS)
    return hashlib.sha256(k + b'\x01').digest()[:4] + bytes(a ^ b for a, b in zip(secret, hashlib.sha256(k + b'\x02').digest()))


if __name__ == '__main__':
    keep = sys.argv[1:2] == ['--keep']; name = sys.argv[-1]
    if len(sys.argv) != 2 + keep: sys.exit(__doc__)
    if os.path.abspath(name).startswith(ROOT + os.sep): sys.exit('Not inside the project: it would end up online.')
    import owner_panel as panel
    from concurrent.futures import ProcessPoolExecutor
    if keep: code = panel.clean(open(name).read()); salt = base64.b64decode(open(LOCK).read().split()[0])
    else: code = ''.join(secrets.choice(panel.LETTERS) for _ in range(LENGTH)); salt = os.urandom(16)
    secret = panel.stretch(code, salt, ROUNDS); key = panel.public(secret)
    if keep and base64.b64encode(key).decode() != open(LOCK).read().split()[2]: sys.exit('That is not the master code this game knows.')
    if not keep:
        with open(os.open(name, os.O_WRONLY | os.O_CREAT | os.O_TRUNC, 0o600), 'w') as f: f.write('-'.join(code[i:i + 4] for i in range(0, LENGTH, 4)) + '\n')
    with ProcessPoolExecutor() as ex: boxes = b''.join(ex.map(box, [(panel.owner_code(secret, n), salt, secret) for n in range(1, panel.COUNT + 1)]))
    with open(LOCK, 'w') as f: f.write(f'{base64.b64encode(salt).decode()}\n{ROUNDS}\n{base64.b64encode(key).decode()}\n{SHORT_ROUNDS}\n{base64.b64encode(boxes).decode()}\n')
    fill_panel(salt, key); print('Done.', panel.COUNT, 'short codes can be made with Tools/OwnerPanel/owner_panel.py.', '' if keep else 'The master code is in ' + name)
