# Building

## From the editor

*Larpilla > Build Quest APK* writes `Builds/Larpilla.apk`. *Larpilla > Build PC VR and Desktop* writes `Builds/PCVR/Larpilla.exe`;
it starts in VR if a headset is running and at the desk otherwise. Both assemble the scenes first if you have not.

## Package versions

`Packages/manifest.json` names the versions that ship inside Unity 6000.3.31f1, so most install without a download. Vivox comes from Unity's registry.

## From a terminal

```bash
Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod Larpilla.EditorTools.BuildForge.Apk -logFile -
```

`BuildForge.Assemble` only builds scenes and prefabs, `BuildForge.Windows` makes the PC version, `BuildForge.DevelopmentApk`
a debuggable APK. A failure ends with exit code 1.

## Put it on a headset

Turn on developer mode in the Meta Horizon phone app, connect USB, allow debugging in the headset, then:

```bash
adb install -r Builds/Larpilla.apk
```

It appears under *Library > Unknown sources*.

## Before a store release

- *Project Settings > Player > Publishing Settings*: make your own keystore and keep it safe. Without one, builds are signed with a debug key.
- Raise *Bundle Version Code* for every upload, and set the target API level the store asks for.
- Do steps 1 to 4 in [Online services](Online.md).
- Play a full room on a Quest 2 with the OVR Metrics overlay. See [Status](Status.md) for what has not been measured.

## Settings that matter

`Editor/ProjectForge.cs` sets them all, so they can be read and repeated: IL2CPP, ARM64, Vulkan only, single-pass
instanced, foveation, 4x MSAA, no HDR, no depth or colour copies, no post-processing, ASTC, linear colour.

Vertex compression is limited to normals and tangents on purpose. With Unity's default, textures swim on maps this large.
