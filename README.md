# Geeddi

An offline 2D platformer for Android about a Somali nomad girl travelling home. "Geeddi" means journey.
Built with Unity 6 (6000.7.1f1), C# and 2D URP.

- **Design preview:** open `docs/design-preview/index.html` in a browser.
- **Status:** all 5 worlds, 15 levels, menus, saving and sound are written. The code compiles against reference
  libraries, and a simulated player finishes every level, but this version has **not yet been run in Unity or on a phone**.
- **Still missing:** Somali text, real payments, and testing by real players. See [docs/RELEASE.md](docs/RELEASE.md).

## Open it on a PC (5 clicks)

1. Install **Unity 6000.7.1f1** with the **Android Build Support** module (Unity Hub > Installs).
2. Clone this repository. In Unity Hub choose **Add > Add project from disk** and pick the cloned folder.
3. Open it. If Unity asks to enable the new Input System and restart, click **Yes**.
4. The first time, the project sets itself up: Android settings, 2D URP, data assets and the scene
   `Assets/_Geeddi/Scenes/Game.unity`. You can run it again from the menu **Geeddi > Set Up Project**.
5. Press **Play**. Keys: **A / D** or arrows to walk, **Space** to jump, **E** to wake,
   **Esc** to pause.

To put it on a phone: **Geeddi > Build Test APK** writes `Builds/Android/Geeddi.apk`.
Or let GitHub build the APK with no PC: see [docs/CLOUD_BUILD.md](docs/CLOUD_BUILD.md).

## Testing

| Menu | What it does |
|---|---|
| **Geeddi > Check All Levels** | A simulated player tries every level. Quick, no Play mode |
| **Geeddi > Run Self Test** | Plays the real game: opens every screen, plays all 15 levels and saves pictures in `Logs/shots` |
| **Geeddi > Check Release Readiness** | Lists what is missing before Google Play |

These find broken levels and errors. They cannot tell you if the game is fun, so let real players try it too.

## Where things are

```
Assets/_Geeddi/
  Scripts/Core      GameManager, camera, input, saving, sound, drawing (Ink, Art, Scenery, Shapes), Loc (all text), Store
  Scripts/Player    PlayerController (movement), Figure (how she looks)
  Scripts/Level     LevelBuilder, hazards, moving platforms, beads, checkpoints, exit
  Scripts/Enemies   PatrolEnemy, Chaser (Qori Ismaris)
  Scripts/Wake      Painting
  Scripts/UI        Screens (menus), Hud (in-game buttons)
  Scripts/Data      ScriptableObject types
  Scripts/Testing   Simulated player and self test
  Data              Worlds, levels, enemies, paintings, PlayerTuning
  Editor            Setup, tests and builds
```

## Tuning and level editing

- **Movement feel:** select `Assets/_Geeddi/Data/PlayerTuning` and change numbers while the game plays.
- **Levels are text.** Select a `Level_world_level` asset in `Assets/_Geeddi/Data` and edit the map. One character is one tile:

| Sign | Tile | Sign | Tile |
|---|---|---|---|
| `#` | ground | `-` | thin platform you can jump up through |
| `^` | thorns or spikes | `v` | wave |
| `P` | start | `C` | checkpoint |
| `E` | exit | `o` | bead |
| `S` | enemy | `Q` | Qori Ismaris starts to chase |
| `1` | cow painting | `2` | antelope painting |
| `3` | dog painting | `4` | herd painting |
| `~` | where the bridge or herd appears | `m` | path of a moving platform |
| `.` | empty | | |

- **Text and Somali:** every sentence is in `Scripts/Core/Loc.cs`. The Somali column is empty on purpose.
  It must be written or checked by a Somali speaker, never invented.

All art, sound and music is made by code in this repository. No third-party art or sound is included.
