#!/usr/bin/env python3
"""Every component and asset class needs a file of its own name, or Unity saves it into scenes as a missing script."""
import re, sys, pathlib
root = pathlib.Path(__file__).resolve().parents[2] / 'Assets'; bad = 0
for f in root.rglob('*.cs'):
    s = re.sub(r'//.*|/\*.*?\*/', '', f.read_text(), flags=re.S if False else 0)
    for n in re.findall(r'class\s+(\w+)\s*(?:<[^>]*>)?\s*:\s*(?:MonoBehaviour|ScriptableObject|NetworkBehaviour|ScriptableRendererFeature)\b', s):
        if n != f.stem: print(f'{f.relative_to(root)}: {n} must be in {n}.cs'); bad += 1
print('components ok' if not bad else f'{bad} misplaced'); sys.exit(bool(bad))
