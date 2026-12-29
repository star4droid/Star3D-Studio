# Star3D Studio

> **Not affiliated with Unity.** Star3D Studio is an independent project. It is not made, sponsored, approved or supported by Unity Technologies or any of its affiliates, and it contains no code of the Unity engine or editor. "Unity" and related names are trademarks of Unity Technologies, used here only to describe compatibility.

A complete 3D and 2D game engine and editor that runs **on an Android phone**. Build scenes, write C#, press Play, and export a signed APK or AAB, all without a computer.

Scripts use the class names Unity developers already know (`using UnityEngine;` is read as the engine's own namespace), and existing Unity projects can be opened.

![The editor on a phone held sideways: scene, tools and inspector](docs/images/editor-landscape.jpg)

| Inspector | Playing | Code | Animator |
| :---: | :---: | :---: | :---: |
| ![Inspector in portrait](docs/images/inspector.jpg) | ![A game running inside the editor](docs/images/play-islands.jpg) | ![C# code editor](docs/images/code.jpg) | ![Animator states and parameters](docs/images/animator.jpg) |

| 3D | 2D |
| :---: | :---: |
| ![A dungeon game running in the editor](docs/images/play-dungeon.jpg) | ![A 2D platformer running in the editor](docs/images/play-2d.jpg) |

| Effect graph | Publishing |
| :---: | :---: |
| ![Effect graph with its preview](docs/images/effect-graph.jpg) | <img src="docs/images/publish.jpg" alt="Export page with APK and AAB" width="260"> |

<sub>Pictures come from the desktop build of the same editor at phone size. Models and sprites in them are by Kenney, KayKit and the Godot demo projects.</sub>

## Contents

- [Features](#features)
- [Requirements](#requirements)
- [Building](#building)
- [Tests](#tests)
- [Repository layout](#repository-layout)
- [Opening Unity projects](#opening-unity-projects)
- [Known limits](#known-limits)
- [Contributing](#contributing)
- [Third-party software](#third-party-software)

## Features

| Area | What is there |
| --- | --- |
| Editor | Scene view, hierarchy, inspector, project files, console, undo and redo, prefabs, English and Arabic, portrait and landscape |
| Rendering | OpenGL ES 3, PBR materials, cascaded shadows, baked light, post-processing volumes, terrain, shaders as text or as a graph |
| Physics | PhysX 4.1 in 3D, Box2D 3 in 2D, cloth |
| Animation | Animator, FBX, GLB and OBJ models, IK and rigging, Timeline, Cinemachine-style cameras |
| Interface | Canvas, TextMeshPro-style text with Arabic shaping, automatic layout, UI Toolkit (UXML and USS) |
| Building levels | ProBuilder-style modelling, tilemaps with rules, hexagonal and isometric tiles, terrain painting |
| Scripting | C# compiled on the phone, visual scripting, debugger with breakpoints, profiler |
| Editor extensions | `EditorWindow`, custom inspectors, property drawers, menu items, overlays, scripted importers |
| More | Audio and mixer, video, particles, effect graph, NavMesh, sprite atlases, input system and gamepads, ECS and jobs, networking |
| Publishing | Signed APK, AAB for Google Play, signing keys, quality levels |

## Requirements

**To run the app:** Android 8 or newer, a 64-bit (arm64) processor, OpenGL ES 3.1.

**To build it:**

| Tool | Version |
| --- | --- |
| .NET SDK | 11.0.101 |
| .NET `android` workload | 11.0.101.2 |
| JDK | 21 |
| Android SDK | Platform 37 (`platforms;android-37.0`) and `build-tools;37.0.0` |
| Python | 3 |

The native library is already built and stored in `native/lib`, so no NDK is needed unless you change C++ code.

## Building

### The Android app

```bash
dotnet workload install android --version 11.0.101.2
bash tools/build-apk.sh -p:AndroidSdkDirectory="$ANDROID_HOME" -p:JavaSdkDirectory="$JAVA_HOME"
```

Result: `src/Editor.Android/bin/Release/net11.0-android/publish/com.star4droid.studio-Signed.apk`

Use the script rather than building `Editor.Android` alone. It builds the player first (the shell exported games are made from) and packs it into the editor as `player.kit`. Without that step the app opens but can't export games.

### On GitHub

**Actions → Build APK → Run workflow.** It only runs when started by hand. The APK appears at the bottom of the run's page.

Without a signing key in the repository secrets, each run signs with a temporary key, so its APK can't be installed over one signed with another key. To keep one key, add the secret `ANDROID_KEYSTORE_BASE64`: a `debug.keystore` file in base64, with alias `androiddebugkey` and password `android`.

### The desktop editor

The same editor in a desktop window, for development and testing on Linux:

```bash
dotnet run --project src/Editor.Desktop -c Release -- --projects ~/Star3D
```

### The native library

Needed only after a change in `native/`. Get the sources of PhysX 4.1, Box2D 3.1.1 and HarfBuzz 10.1.0 and the Android NDK r28c, then:

```bash
PHYSX=/path/PhysX-4.1 BOX2D=/path/box2d HB=/path/harfbuzz/src NDK=/path/android-ndk-r28c OUT=/tmp/native bash native/build.sh
```

This needs `clang`, `cmake` and `ninja`. It builds for Linux, arm64 and armv7 and replaces the files in `native/lib`; commit all of them together.

## Tests

```bash
tools/test.sh                 # every suite, one line each
tools/test.sh Physics Render  # only these, with their last lines
```

Each folder in `tests` is a program of its own. The tests that draw need `xvfb-run` and Mesa on a machine without a screen. `Model`, `Render`, `Toolkit` and `UI` also read sample files that are not in the repository: put them in one folder and name it in `STAR3D_MODELS`. The list is in [tests/models.txt](tests/models.txt).

To check a screen of the editor in every size, direction, language and text size:

```bash
tools/check-screen.sh ~/Star3D MyProject "Menu" "Publish the game"
```

Every new or changed screen has to pass this. See [AGENTS.md](AGENTS.md).

## Repository layout

| Folder | Contents |
| --- | --- |
| `src/Engine` | The runtime, with no editor code in it. Exported games use it too |
| `src/Scripting` | Script compilation, visual scripting, debugger |
| `src/Packing` | Writes and signs APK and AAB files without Android tools |
| `src/Editor` | The editor, made with Avalonia |
| `src/Editor.Android` | The editor as an Android app |
| `src/Editor.Desktop` | The editor on a desktop, and the driver for interface tests |
| `src/Player.Android` | The player that exported games are made from |
| `native` | C++ library (PhysX, Box2D, ufbx, HarfBuzz, miniaudio, Recast) and its built files |
| `tests` | One test program for each area |
| `tools` | Build, test and check scripts |
| `labs` | Early speed experiments |
| `docs` | Pictures for this page |

## Opening Unity projects

The editor reads a Unity project folder packed as a `.zip`, or a `.unitypackage`. It converts scenes, prefabs, materials, animations, scripts, project settings, ShaderLab shaders and Shader Graph files into its own formats and leaves the original untouched. When the import ends, a report lists whatever could not be converted.

Only import projects and assets you have the right to use. Their own licences still apply.

## Known limits

- Exported games run on Android arm64 only.
- ShaderLab and HLSL are translated to GLSL. Geometry and tessellation shaders and HDRP shaders don't work.
- The effect graph runs on the processor, not on the graphics chip, and doesn't open Unity's `.vfx` files.
- Ready-made DLLs work when they are pure C# and only use parts of the API that exist here. Native `.so` libraries come over if they are arm64; `.jar` and `.aar` files don't.
- There is no scriptable render pipeline, HDRP, XR, or motion blur of single objects.

## Contributing

Read [AGENTS.md](AGENTS.md) first. It holds the rules for people and coding agents alike: how the code is laid out, how to test a screen, and what must be true before a change is merged.

## Third-party software

| Part | Licence |
| --- | --- |
| PhysX 4.1 | [BSD-3-Clause](native/licenses/PhysX.md) |
| Box2D 3.1.1 | [MIT](native/licenses/Box2D.txt) |
| HarfBuzz 10.1.0 | [Old MIT](native/licenses/HarfBuzz.txt) |
| Recast and Detour | [zlib](native/recast/License.txt) |
| ufbx | [MIT or public domain](native/ufbx/LICENSE) |
| miniaudio | [Public domain or MIT-0](native/audio/LICENSE-miniaudio.txt) |
| astcenc | [Apache 2.0](native/astc/LICENSE.txt) |
| stb_truetype | Public domain or MIT, in the file itself |
| Avalonia, AvaloniaEdit, Roslyn, Mono.Cecil, .NET libraries | MIT |
| Clipper2 | Boost Software License 1.0 |
| Icons, fonts and smaller parts | [src/Editor/Assets/licenses.txt](src/Editor/Assets/licenses.txt) |

This repository has no licence file of its own, so all rights are reserved by its owner.
