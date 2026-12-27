#!/usr/bin/env python3
"""Makes the secret code that turns a player into the owner of LARPILLA.

    Tools/make_owner_code.py OWNER_CODE.txt

Writes the code to the file you name, and what the game needs to recognise it to Assets/Larpilla/Resources/OwnerKey.txt.
The game never contains the code. Whoever knows it is the owner: keep the file out of this folder, and never put it online.
Making a new one ends the old one, together with every role and ban that was given with it. Needs nothing but Python.
"""
import base64, hashlib, os, secrets, sys
P = 2**255 - 19; D = -121665 * pow(121666, P - 2, P) % P; LETTERS = 'ABCDEFGHJKMNPQRSTUVWXYZ23456789'; LENGTH, ROUNDS = 16, 100000   # no I, L, O, 0 or 1: easy to mix up

def add(a, b):
    x1, y1, z1, t1 = a; x2, y2, z2, t2 = b; A = (y1 - x1) * (y2 - x2) % P; B = (y1 + x1) * (y2 + x2) % P; C = 2 * t1 * t2 * D % P; E = 2 * z1 * z2 % P; e, f, g, h = B - A, E - C, E + C, B + A
    return e * f % P, g * h % P, f * g % P, e * h % P
def public(seed):
    """The Ed25519 public key that belongs to a seed (RFC 8032)."""
    h = hashlib.sha512(seed).digest(); k = int.from_bytes(h[:32], 'little') & (1 << 254) - 8 | 1 << 254; y = 4 * pow(5, P - 2, P) % P; x2 = (y * y - 1) * pow(D * y * y + 1, P - 2, P) % P; x = pow(x2, (P + 3) // 8, P)
    if (x * x - x2) % P: x = x * pow(2, (P - 1) // 4, P) % P
    if x & 1: x = P - x
    q, r = (x, y, 1, x * y % P), (0, 1, 1, 0)
    while k: r = add(r, q) if k & 1 else r; q = add(q, q); k >>= 1
    z = pow(r[2], P - 2, P); return (r[1] * z % P | (r[0] * z % P & 1) << 255).to_bytes(32, 'little')
def seed_of(code, salt, rounds): return hashlib.pbkdf2_hmac('sha256', code.encode(), salt, rounds, 32)

if __name__ == '__main__':
    if len(sys.argv) != 2: sys.exit(__doc__)
    code = ''.join(secrets.choice(LETTERS) for _ in range(LENGTH)); salt = os.urandom(16); key = public(seed_of(code, salt, ROUNDS)); root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    if os.path.abspath(sys.argv[1]).startswith(root + os.sep): sys.exit('Not inside the project: it would end up online.')
    with open(os.open(sys.argv[1], os.O_WRONLY | os.O_CREAT | os.O_TRUNC, 0o600), 'w') as f: f.write('-'.join(code[i:i + 4] for i in range(0, LENGTH, 4)) + '\n')
    with open(os.path.join(root, 'Assets/Larpilla/Resources/OwnerKey.txt'), 'w') as f: f.write(f'{base64.b64encode(salt).decode()}\n{ROUNDS}\n{base64.b64encode(key).decode()}\n')
    print('Done. The code is in', sys.argv[1])
