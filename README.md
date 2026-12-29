# Skyline Escape — 3D Endless Runner (Unity / C#)

Original three-lane endless runner for Android (iOS-ready architecture).

> **Status: nothing here has been compiled, opened in Unity, or play-tested.** Unity is not installed on the machine where the code was written. The steps below that require Unity are marked **[Unity]**.

## First playable: 5-minute setup

1. **[Unity]** Install Unity Hub and a **Unity 6 LTS** editor (add **Android Build Support** with SDK/NDK/OpenJDK if you want to build an APK). `ProjectSettings/ProjectVersion.txt` says `6000.0.40f1`; Hub will offer to use your installed version.
2. **[Unity]** In Hub: *Add > Add project from disk* > `D:\Amna Projects\SkylineEscape`. Open it. First import takes a few minutes and downloads URP, UGUI (includes TextMeshPro) and Input System.
3. **[Unity]** If you get a dialog about the **Input System**: *Project Settings > Player > Other Settings > Active Input Handling* must be **Input System Package (New)** (or *Both*). Accept the editor restart.
4. **[Unity]** If a *TMP Importer* window appears, click **Import TMP Essentials** (or *Window > TextMeshPro > Import TMP Essential Resources*). Without it HUD text will not render.
5. **[Unity]** Menu **Skyline Escape > Build Gameplay Scene (Placeholders)**. This generates everything (see below) and saves `Assets/Scenes/Gameplay.unity`, adds it to Build Settings and sets portrait orientation.
6. **[Unity]** Open `Assets/Scenes/Gameplay.unity` if not already open and press **Play**.

If the Console shows compile errors after step 2, fix them before step 5 (the Skyline Escape menu only appears once everything compiles).

## What the builder creates

| Output | Path |
|---|---|
| Scene | `Assets/Scenes/Gameplay.unity` |
| Placeholder prefabs (ground ×5 worlds, buildings, Low/High/Full obstacles, Coin, Gem, 6 power-ups) | `Assets/Prefabs/Placeholders/` |
| Materials (URP Lit, or Standard if URP can't be set up) | `Assets/Materials/Placeholders/` |
| 5 `WorldTheme` assets (colours differ per world, same placeholder meshes) | `Assets/ScriptableObjects/Worlds/` |
| URP pipeline asset, only if the project had none | `Assets/Settings/` |

Scene hierarchy and wiring (all done by the builder, listed so you can verify or build by hand):

| GameObject | Components | References |
|---|---|---|
| `Managers` | `GameManager`, `SaveManager`, `PowerUpManager`, `SwipeInput`, `RunShortcuts` | `PowerUpManager.player` → Player |
| `Player` (tag **Player**) | `Rigidbody` (kinematic, no gravity), `CapsuleCollider` (r 0.4, h 2, center y 1), `PlayerController` | `input` → Managers/SwipeInput |
| `Main Camera` (tag MainCamera) | `Camera`, `AudioListener`, `FollowCamera` | `target` → Player |
| `LevelSpawner` | `LevelSpawner` | `player` → Player; `worlds` → 5 WorldThemes; `coinPrefab`, `gemPrefab`, `powerUpPrefabs` (6) |
| `Canvas` (1080×1920 scaler) | `HudController`; score, coins, distance, objective, pause button, 6 power-up timer icons, pause / game-over / level-complete panels | all HUD fields wired |
| `EventSystem` | `InputSystemUIInputModule` (works with the new Input System) | — |
| `Directional Light` | soft shadows | — |

Collision model: all obstacles, coins and pickups use **trigger** colliders; the player has a kinematic Rigidbody so triggers fire. *Low* obstacle = 1 m tall (jump clears it); *High* obstacle bar bottom is at 1.2 m (slide collider is 0.8 m tall); *Full* obstacle is 2.2 m tall (change lane).

## Controls

| Action | Android | Editor / desktop |
|---|---|---|
| Lane left / right | swipe left / right | ← → or A D |
| Jump | swipe up | ↑, W or Space |
| Slide | swipe down | ↓ or S |
| Restart | Restart button | **R** (any time), Enter after crash |
| Pause / resume | pause button | **P** or Esc |
| Next level | Next button | **N** or Enter on level-complete |

## Manual test procedure

1. **[Unity]** Press Play. Expect the green capsule on a dark road with 3 lanes, running forward, HUD at top, objective text `0/825 m`.
2. Press ← / → : capsule glides to the adjacent lane; pressing past the outer lane does nothing.
3. Press ↑ / Space: smooth jump arc; press ↓ : capsule's collider shrinks (use Scene view with Gizmos to see it) and you pass under purple bars.
4. Run into an orange (low) block without jumping → camera shake, "CRASHED!" panel; **R** or the button restarts.
5. Jump the orange blocks, slide under the purple bars, change lanes for red blocks. All should pass without a crash.
6. Collect gold coins: HUD coin count goes up, score jumps by 5 per coin.
7. Pick up a coloured sphere (power-up): a radial timer icon appears bottom-left. Red = magnet (coins fly to you), cyan = shield (next hit is absorbed), yellow = speed boost, green = double coins, purple = hoverboard (invulnerable), orange = score ×2.
8. Press P: panel shows, game freezes; P again resumes.
9. Run 825 m (about a minute): "LEVEL COMPLETE" panel; **N** loads level 2 (objective changes, difficulty rises).
10. **[Android]** File > Build Profiles > Android > Build and Run on a phone. Check that swipes feel right (threshold is 5% of screen height, `SwipeInput.thresholdFraction`).

## Known risks / remaining items

- **Never compiled.** Likeliest trouble spots: `InputSystemUIInputModule.AssignDefaultActions()` and the reflection-based URP asset creation in `Assets/Editor/GameplaySceneBuilder.cs`; `Pointer.press` in `SwipeInput`. If the URP auto-setup fails, the builder logs a warning and uses the Standard shader; create a URP asset manually (*Assets > Create > Rendering > URP Asset (with Universal Renderer)*, assign in Project Settings > Graphics), then run the builder again.
- If `Active Input Handling` is left on the legacy Input Manager, keyboard/swipe will not work.
- Star score thresholds in `levels.json` are estimates and need tuning by playing.
- Spawned objects spawn on the straight line only; no gaps/trains-with-ramps yet.
- Not implemented yet: real art, character animation, audio/VFX, menus, level select, shop, missions, achievements, daily rewards, settings, LODs, device profiling.

## Code layout
```
Assets/Editor/GameplaySceneBuilder.cs   menu tool that builds scene + prefabs
Assets/Scripts/
  Core/ GameEvents      Managers/ GameManager, RunShortcuts
  Player/ PlayerController, SwipeInput        Camera/ FollowCamera
  Levels/ LevelDefinition(+DB), WorldTheme, LevelSpawner
  Obstacles/ Obstacle   Collectibles/ Coin     PowerUps/ PowerUpManager, PowerUpPickup
  SaveSystem/ SaveData, SaveManager            UI/ HudController     Gameplay/ ObjectPool
Assets/Resources/Data/levels.json       100 levels (regenerate: node Tools/gen_levels.js)
```

## Browser version (no Unity needed)
Open `Web/index.html` in any browser. One self-contained file, no installs or internet. Progress is saved in that browser.
