# Geeddi

An offline 2D platformer for Android about a Somali nomad girl travelling home. "Geeddi" means journey.
Built with Unity 6 (6000.7.1f1), C# and 2D URP.

- **Design preview:** open `docs/design-preview/index.html` in a browser.
- **Status:** phases 2 to 9 are written (one playable World 1 level). They compile against Unity's
  reference libraries but have **not yet been run inside the Unity Editor**.

## Open it on a PC (5 clicks)

1. Install **Unity 6000.7.1f1** with the **Android Build Support** module (Unity Hub > Installs).
2. Clone this repository. In Unity Hub choose **Add > Add project from disk** and pick the cloned folder.
3. Open it. If Unity asks to enable the new Input System and restart, click **Yes**.
4. The first time, the project sets itself up: Android settings, 2D URP, data assets and the scene
   `Assets/_Geeddi/Scenes/Game.unity`. You can run it again from the menu **Geeddi > Set Up Project**.
5. Press **Play**. Keys: **A / D** or arrows to walk, **Space** to jump, **E** to wake.

To put it on a phone: **Geeddi > Build Test APK** writes `Builds/Android/Geeddi.apk`.
Or let GitHub build the APK with no PC: see [docs/CLOUD_BUILD.md](docs/CLOUD_BUILD.md).

## What to test

| Check | Expected |
|---|---|
| Run and stop | She builds speed, and skids a little when you let go or turn |
| Jump | One heavy arc, about 3 tiles high and 3 tiles far |
| Late jump | Jump still works a moment after walking off a ledge (coyote time) |
| Early jump | A press just before landing still jumps (jump buffer) |
| Thorns, scorpion, pits | Each costs 1 life and returns you to the last lit campfire |
| 3 lives lost | "Out of lives" screen, and Try again restarts the level |
| Painting | Near the rock the Wake button glows. Wake makes a cow bridge for 8 seconds; it blinks before it ends |
| Exit | Walking into the glowing doorway shows "Level complete" |

## Where things are

```
Assets/_Geeddi/
  Scripts/Core      GameManager, GameInput, CameraFollow, Shapes (placeholder art), Loc (all text)
  Scripts/Player    PlayerController
  Scripts/Level     LevelBuilder, Hazard, Bead, Checkpoint, ExitGate
  Scripts/Enemies   PatrolEnemy
  Scripts/Wake      Painting
  Scripts/UI        Hud, HoldButton
  Scripts/Data      ScriptableObject types: PlayerTuning, WorldData, LevelData, EnemyData, PaintingData
  Data              The ScriptableObject assets (made by Set Up Project)
  Editor            Project setup and APK build
  Art, Audio, Prefabs, Scenes, Settings
```

## Tuning and level editing

- **Movement feel:** select `Assets/_Geeddi/Data/PlayerTuning` and change numbers while the game plays.
- **Levels are text.** Select `Assets/_Geeddi/Data/Level_1_1` and edit the map. One character is one tile:

  `#` ground, `^` thorns, `o` bead, `P` player start, `C` checkpoint, `E` exit, `S` enemy,
  `W` painting, `~` the bridge that painting makes, `.` empty.

- **Text and Somali:** every sentence is in `Scripts/Core/Loc.cs`. The Somali column is empty on purpose.
  It must be written or checked by a Somali speaker, never invented.

## Phases

1. Questions and approved summary (done)
2. Android setup and folders
3. Player run and jump
4. Touch controls
5. Camera and Tilemap level
6. Spikes, lives, checkpoints, beads
7. Wake mechanic with one painting
8. Enemy AI
9. One finished World 1 level, then friends test it
10. Menus, saving, languages, sound
11. The other worlds, one at a time
12. Performance, testing and Google Play release

All art is placeholder shapes made in code. No third-party assets are included yet.
