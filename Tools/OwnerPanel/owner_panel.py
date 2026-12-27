#!/usr/bin/env python3
"""LARPILLA owner panel: a window with a button that makes owner codes.

Double-click it, or run:   python owner_panel.py

The first time it asks for your secret master code. After that, every press of the button gives a new owner code of ten
letters and numbers. Type one on the computer in the game (press NAME, type POPVR123567, press ENTER) and that headset is the
owner's. The codes work without internet and without a new version of the game.

There is nothing secret in this file. The secret is your master code: never show it to anybody. Needs nothing but Python 3.
"""
import base64, hashlib, hmac, json, os, sys, time

LETTERS = 'ABCDEFGHJKMNPQRSTUVWXYZ23456789'   # no I, L, O, 0 or 1: they are easy to mix up
LENGTH, COUNT = 10, 100
# What the game knows about the master code: enough to recognise it, not enough to find it. The same as in Resources/OwnerKey.txt.
SALT, ROUNDS, PUBLIC = 'hOJWDLcD++n2avgZ6jXFqg==', 100000, 'AxF4XCYxDa997m+DW2ERyjRZxfYpC2E3tospu2P6VDo='
P = 2**255 - 19; D = -121665 * pow(121666, P - 2, P) % P


def _add(a, b):
    x1, y1, z1, t1 = a; x2, y2, z2, t2 = b
    A = (y1 - x1) * (y2 - x2) % P; B = (y1 + x1) * (y2 + x2) % P; C = 2 * t1 * t2 * D % P; E = 2 * z1 * z2 % P
    e, f, g, h = B - A, E - C, E + C, B + A
    return e * f % P, g * h % P, f * g % P, e * h % P


def public(seed):
    """The Ed25519 public key that belongs to a secret one (RFC 8032)."""
    h = hashlib.sha512(seed).digest(); k = int.from_bytes(h[:32], 'little') & (1 << 254) - 8 | 1 << 254
    y = 4 * pow(5, P - 2, P) % P; x2 = (y * y - 1) * pow(D * y * y + 1, P - 2, P) % P; x = pow(x2, (P + 3) // 8, P)
    if (x * x - x2) % P: x = x * pow(2, (P - 1) // 4, P) % P
    if x & 1: x = P - x
    q, r = (x, y, 1, x * y % P), (0, 1, 1, 0)
    while k: r = _add(r, q) if k & 1 else r; q = _add(q, q); k >>= 1
    z = pow(r[2], P - 2, P)
    return (r[1] * z % P | (r[0] * z % P & 1) << 255).to_bytes(32, 'little')


def clean(code): return ''.join(c for c in code.upper() if c.isalnum())
def stretch(code, salt, rounds): return hashlib.pbkdf2_hmac('sha256', clean(code).encode(), salt, rounds, 32)


def master(code):
    """The secret behind the master code, or None if this is not the master code."""
    seed = stretch(code, base64.b64decode(SALT), ROUNDS)
    return seed if base64.b64encode(public(seed)).decode() == PUBLIC else None


def owner_code(secret, number):
    """Owner code number 1 to 100. Always the same for the same number; impossible to guess without the master code."""
    n = int.from_bytes(hmac.new(secret, b'LARPILLA owner code %d' % number, hashlib.sha256).digest(), 'big'); out = ''
    for _ in range(LENGTH): n, r = divmod(n, len(LETTERS)); out += LETTERS[r]
    return out


def nice(code): return code[:5] + '-' + code[5:]


# ---- what the panel remembers, on this computer only --------------------------------------------------------------

FILE = os.path.join(os.path.expanduser('~'), '.larpilla_owner.json')


def remembered():
    try:
        with open(FILE, encoding='utf-8') as f: d = json.load(f)
        return d if isinstance(d, dict) else {}
    except (OSError, ValueError): return {}


def remember(d):
    with open(os.open(FILE, os.O_WRONLY | os.O_CREAT | os.O_TRUNC, 0o600), 'w', encoding='utf-8') as f: json.dump(d, f)


# ---- the window ---------------------------------------------------------------------------------------------------

def window():
    import tkinter as tk
    INK, DARK, BONE, TEAL, GOLD, RED, STEEL = '#1d2127', '#14171b', '#e9ddc6', '#17a596', '#ffc42e', '#e3281d', '#3a3f47'
    root = tk.Tk(); root.title('LARPILLA owner panel'); root.configure(bg=INK); root.geometry('560x640'); root.minsize(480, 560)
    kept = remembered(); state = dict(secret=None, used=kept.get('used', []))
    big, mid, small = ('Consolas', 40, 'bold'), ('Segoe UI', 14, 'bold'), ('Segoe UI', 11)

    def button(parent, text, color, act, font=mid, fg='#ffffff'):
        return tk.Button(parent, text=text, command=act, bg=color, fg=fg, activebackground=color, activeforeground=fg, font=font, relief='flat', bd=0, padx=18, pady=10, cursor='hand2')

    def clear():
        for w in root.winfo_children(): w.destroy()
        tk.Label(root, text='LARPILLA', bg=INK, fg=TEAL, font=('Segoe UI Black', 26, 'bold')).pack(pady=(22, 0)); tk.Label(root, text='OWNER PANEL', bg=INK, fg=GOLD, font=mid).pack(pady=(0, 14))

    def ask(problem=''):
        clear(); tk.Label(root, text='Type your secret master code.\nIt is in the file "OWNER CODE - KEEP SECRET.txt".', bg=INK, fg=BONE, font=small, justify='center').pack(pady=10)
        box = tk.Entry(root, font=('Consolas', 18), justify='center', bg=DARK, fg=BONE, insertbackground=BONE, relief='flat', width=24); box.pack(pady=8, ipady=8); box.focus_set()
        keep = tk.BooleanVar(value=True); tk.Checkbutton(root, text='Remember it on this computer', variable=keep, bg=INK, fg=BONE, selectcolor=DARK, activebackground=INK, activeforeground=BONE, font=small).pack(pady=6); note = tk.Label(root, text=problem, bg=INK, fg=RED, font=small); note.pack(pady=4)

        def go(_=None):
            secret = master(box.get())
            if secret is None: note.config(text='That is not the master code. Check every letter.'); return
            state['secret'] = secret
            if keep.get(): kept['master'] = clean(box.get()); remember(kept)
            main()
        button(root, 'OPEN', TEAL, go).pack(pady=10); root.bind('<Return>', go)

    def main():
        clear(); root.unbind('<Return>'); show = tk.Label(root, text='-----  -----', bg=DARK, fg=GOLD, font=big, padx=16, pady=14); show.pack(pady=8, padx=24, fill='x'); note = tk.Label(root, text='Press the button to make an owner code.', bg=INK, fg=BONE, font=small); note.pack()

        def make():
            n = (state['used'][-1]['number'] if state['used'] else 0) % COUNT + 1; code = nice(owner_code(state['secret'], n)); state['used'].append(dict(number=n, made=time.strftime('%d.%m.%Y %H:%M'))); kept['used'] = state['used'] = state['used'][-200:]; remember(kept); show.config(text=code); note.config(text=f'Code number {n}. It works right away, also without internet.'); fill()

        def copy(): root.clipboard_clear(); root.clipboard_append(show['text']); note.config(text='Copied.')
        row = tk.Frame(root, bg=INK); row.pack(pady=12); button(row, 'GENERATE OWNER CODE', TEAL, make).pack(side='left', padx=6); button(row, 'COPY', STEEL, copy).pack(side='left', padx=6)
        tk.Label(root, text='In the game, on the computer: press NAME, type POPVR123567, press ENTER. Then type the code and press ENTER.', bg=INK, fg=BONE, font=small, justify='center', wraplength=480).pack(pady=6)
        tk.Label(root, text='Everybody with one of these codes is an OWNER. Only make them for yourself, and never show this window in a video.', bg=INK, fg=RED, font=small, justify='center', wraplength=480).pack(pady=4)
        tk.Label(root, text='CODES YOU MADE', bg=INK, fg=GOLD, font=small).pack(pady=(10, 2)); box = tk.Listbox(root, bg=DARK, fg=BONE, font=('Consolas', 12), relief='flat', height=7, activestyle='none', highlightthickness=0, selectbackground=STEEL); box.pack(padx=24, fill='both', expand=True)

        def fill():
            box.delete(0, 'end')
            for u in reversed(state['used']): box.insert('end', f"  {nice(owner_code(state['secret'], u['number']))}    number {u['number']:3}    {u['made']}")

        def pick(_):
            if box.curselection(): show.config(text=box.get(box.curselection()[0]).split()[0])

        def forget(): kept.pop('master', None); remember(kept); state['secret'] = None; ask()
        box.bind('<<ListboxSelect>>', pick); button(root, 'FORGET MY MASTER CODE ON THIS COMPUTER', STEEL, forget, small).pack(pady=12); fill()

    state['secret'] = master(kept['master']) if kept.get('master') else None
    main() if state['secret'] else ask(); return root


if __name__ == '__main__':
    if len(sys.argv) > 1 and sys.argv[1] == '--text':   # for a computer without windows
        import getpass
        s = master(getpass.getpass('Master code: ')) or sys.exit('That is not the master code.'); number = int(sys.argv[2]) if len(sys.argv) > 2 else 1; print(nice(owner_code(s, number)))
    else:
        try: window().mainloop()
        except ImportError: sys.exit('This Python has no windows (tkinter). Install Python from python.org, or run: python owner_panel.py --text 1')
