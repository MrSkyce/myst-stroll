# Myst Stroll

Walk freely around Myst Island in Unity, using **your own installed copy** of *realMyst: Masterpiece Edition*.

This repository contains only tools and scripts: **no models, textures or other game files**. Everyone extracts those from their own installation, for personal use. This project is not affiliated with Cyan.

## Requirements

- *realMyst: Masterpiece Edition*, installed
- Unity 6 (6000.0 LTS)
- Python 3.12

## Setup

```sh
python3 -m venv tools/venv
tools/venv/bin/pip install UnityPy numpy Pillow
tools/venv/bin/python tools/export_gltf.py "<game folder>/realMyst_Data" MystExplorer/Assets/Island
```

Then open `MystExplorer` in Unity, run **Island > Build Scene**, open `Assets/Scenes/Island.unity` and press **Play**.

When the scene is older than its builder or the extracted files, **Play** offers to build it again. Building the scene again replaces it, including any change made by hand in the editor.

## Controls

| Key | Action |
|---|---|
| WASD / ZQSD, mouse | move, look around |
| Shift | run |
| Space | jump |
| E | use what is at hand: doors, elevator, ladders, the map in the library (turns the tower towards the ship, the log cabin, the rocket or the great gears; a red line shows where it faces), the sunken ship (from the dock or its model in the pool), the planetarium's lights (the blue switch by its door: stars come up on the dome, best seen from the chair), the bridge to the clock tower (red button on the shore), the planetarium's chair (E again, or walking, to get up) and, from it, the panel overhead (E while looking at it tips it out of the way of the sky, or back) |
| F | fly through walls |
| R | return to the start |
| Esc | menu: follow the computer's clock or pick an hour, and how loud it is; in the standalone app, also how finely it draws, and *Quit*. Esc again, or a click outside, goes back to the walk |

## Standalone app

In Unity, *Island > Build Linux App* writes `build/MystExplorer.x86_64`, which runs full screen without Unity; to leave, press Esc, then click *Quit*. It contains the game's files: keep it to yourself (`build/` is ignored by Git).

It draws in 1440p at first, which is about twice as fast as 4K. The menu (Esc) offers the sizes the screen can show (1080p, 1440p, 4K) and remembers the choice. Under Wayland with a scaled desktop, an app without access to X11 is told a smaller screen, and the menu may then offer a single size: start it from a terminal opened in the current session.

It shows about 60 frames a second even on a faster screen, so that each stays up equally long and moving feels even.

`-benchmark <folder>` measures the frame rate in fixed places at the screen's full size (or that of `-screen-width` and `-screen-height`), then with lighter settings (add `tour` to skip those), and writes `results.csv` and pictures in the folder.

## Layout

- `tools/export_gltf.py`: extraction to glTF (scenery, collisions, lights, doors)
- `tools/make_sounds.py`: makes the sounds (sea, wind, steps, doors) from noise and sines; they are this project's own, not the game's, so they are in the repository
- `tools/check_*.py`, `tools/*Check.cs`: checks (holes, invisible walls, routes, doorsteps). Copy the `.cs` files into `MystExplorer/Assets/Editor` while testing.
- `MystExplorer/`: Unity project (scene builder, player, doors, zones, shaders)
