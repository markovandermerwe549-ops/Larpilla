# Making art

Every model, texture, sound and light map is produced by the Python code in `ArtSource/larpart`, using Blender as a library.
Nothing was taken from another game. `ArtSource/ART_BIBLE.md` says what things should look like and why.

```bash
cd ArtSource
python3.13 -m venv .venv
. .venv/bin/activate
pip install bpy==5.3.1 numpy scipy opencv-python-headless xatlas pillow soundfile
```

Intermediate files go to `ArtSource/.cache`; set `LARP_CACHE` to keep them somewhere else. The cache is not part of the
delivery, so make the texture layers once before anything else: `python -m larpart.textures`, then `python -m larpart.signs`.
After changing one, `python -m larpart.textures pack` writes the sheets Unity slices into texture arrays.

## Change a map

Maps are code in `larpart/maps`. A map says what is where; the kit makes sure what you see, what you touch and what you hear agree.

| Step | Command |
|---|---|
| Build geometry and collision | `python -m larpart.bake geo Forest` |
| Check it can be climbed | `Tools/HeadlessTests/run.sh` |
| Bake the light (steady group, moving group) | `python -m larpart.bake bake Forest 0 64` and `... bake Forest 1 32`, then `... bake encode Forest` |
| Light for moving things, reflections | `python -m larpart.export_map volume Forest`, `python -m larpart.bake reflect Forest` |
| Look at it | `python -m larpart.bake preview Forest` |
| Write the Unity files | `python -m larpart.export_map pack Forest`, `python -m larpart.facts` |

Then *Larpilla > Build Everything* in Unity. If only markers moved, skip the bake.

You can of course also edit scenes by hand. *Build Everything* overwrites them, so keep hand-made additions in prefabs or in
a scene of your own.

## Other parts

`ape*.py` the character, `cosmetics.py`, `gameprops.py`, `audio.py`, `textures.py`, `fxtex.py`, `signs.py`. Each has an
`export` command, most a `preview`.
