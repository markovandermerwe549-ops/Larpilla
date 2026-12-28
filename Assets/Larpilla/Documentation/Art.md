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

## Change the room

The room is code in `larpart/maps/den.py`. It says what is where; the kit makes sure what you see, what you touch and what you hear agree.

| Step | Command |
|---|---|
| Build geometry and collision | `python -m larpart.bake geo Den` |
| Check it can be climbed | `Tools/HeadlessTests/run.sh` |
| Bake the light (steady group, moving group) | `python -m larpart.bake bake Den 0 64` and `... bake Den 1 32`, then `... bake encode Den` |
| Light for moving things, reflections | `python -m larpart.export_map volume Den`, `python -m larpart.bake reflect Den` |
| Look at it | `python -m larpart.bake preview Den` |
| Write the Unity files | `python -m larpart.export_map pack Den`, `python -m larpart.facts` |

Then *Larpilla > Build Everything* in Unity. If only markers moved, skip the bake.

You can of course also edit scenes by hand. *Build Everything* overwrites them, so keep hand-made additions in prefabs or in
a scene of your own.

## Other parts

`ape*.py` the character, `legs.py` the legs it can wear (`python -m larpart.legs`), `icon.py` the app's icon, `cover.py` the store covers, `cosmetics.py`, `coach.py` packs the films of the coach, `yardgear.py` the bell, `costumes*.py` the big wardrobe (`python -m larpart.costume_shop export|preview|table`: the last one writes the game's catalogue, prices included), `fish.py`, `fishgear.py`, `clean.py` the painted surfaces, `gameprops.py`, `audio.py`, `textures.py`, `fxtex.py`, `signs.py`. Each has an
`export` command, most a `preview`.
