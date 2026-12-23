# Color Sort Master — Unity 6 Setup & Run Guide

Color Sort Master is a portrait water-sort puzzle with 250 solver-verified levels, a calm
"deep aurora" UI, procedural art, and a complete (policy-safe) AdMob integration.

This guide covers opening the project, regenerating the art and scenes, play-testing,
building an APK, and where to tune things.

---

## Project at a glance

| Item | Value |
| --- | --- |
| Unity version | **6000.3.30f1** (Unity 6.3 LTS) |
| Project folder | `D:\Projects\Color Sort\ColorSort` |
| Render pipeline | URP 17.3 (game renders through a Screen Space – Overlay canvas) |
| Input | Input System 1.20.1 (`InputSystemUIInputModule`) |
| UI text | uGUI `Text` with `LegacyRuntime.ttf` (no TMP Essentials needed) |
| Levels | 250 in `Assets/Resources/Levels/levels.json` |
| Scenes | Splash, Home, Level Selection, Gameplay |
| Canvas reference | 1080 × 1920, `matchWidthOrHeight = 0.5` |
| Package ID | `com.colorsortmaster.game` (change before publishing) |

---

## 1. Requirements

- **Unity Hub** with **Unity 6000.3.30f1** installed.
- **Android Build Support** with SDK/NDK Tools and OpenJDK (for device builds).
- Windows 10/11 or macOS.

The project already contains `Packages/manifest.json`, `ProjectSettings/`, and all scripts.
Do not create a new project and copy files; open this folder directly.

---

## 2. Open the project (licence note)

1. Open **Unity Hub** and sign in.
2. **Projects → Add → Add project from disk**, select `D:\Projects\Color Sort\ColorSort`.
3. Open it with **6000.3.30f1**.

> **Important:** Unity Personal licensing in Unity 6 is supplied by the Hub session.
> Launching `Unity.exe -batchmode` directly (without the Hub) can fail with
> `No valid Unity Editor license found`. Always open the project through the Hub, or use
> the Hub-launched Editor together with the command queue described in section 5.

The first import compiles the scripts and may take a minute.

---

## 3. Rebuild the art, prefab, and scenes (required once)

The art, prefab, and scenes are generated assets. After a fresh checkout, or any time the
Library is cleared, rebuild them once from the menu:

**Tools → Color Sort Master → Rebuild Game (Art + Scenes)**

This single command:

1. Generates 41 sprites in `Assets/Resources/Art/` (gradients, opaque panels and buttons,
   tubes, liquids, stars, coins, icons, confetti). All art is code-generated; there are no
   external texture dependencies.
2. Creates `Assets/Prefabs/TubePrefab.prefab`.
3. Recreates all four scenes with fully bound serialized references:
   - `Assets/Scenes/SplashScene.unity`
   - `Assets/Scenes/HomeScene.unity`
   - `Assets/Scenes/LevelSelectionScene.unity`
   - `Assets/Scenes/GameplayScene.unity`

   Overlay roots (Settings, Privacy, Confirm, Pause, Victory) are saved inactive with
   transparent CanvasGroups, and toasts start at alpha 0. Runtime code activates only the
   modal currently in use.
4. Writes `Assets/Resources/AdSettings.asset` (test ad units) and
   `Assets/Resources/PrivacyPolicy.txt`.
5. Configures Build Settings scene order and Android player settings
   (portrait, IL2CPP, ARM64, package name, API level).

Other menu items:

- **Rebuild Scenes Only** — keeps the generated art, rebuilds scenes.
- **Regenerate Art Only** — regenerates sprites (scenes keep their references).

After the rebuild, the Console should end with:

```
[Wizard] Rebuild complete: art, prefab and 4 scenes are up to date.
```

> If Unity asks to save a modified scene, choose **Don't Save**. The wizard replaces the
> scenes anyway. The automation path skips this prompt.

---

## 4. Play-test checklist

1. Set the Game view to **1080 × 1920 Portrait** (or 9:16).
2. Open `Assets/Scenes/SplashScene.unity` and press **Play**.
3. Verify:
   - Splash → Home transition; the splash is a quiet wordmark, and the Home screen has a
     small static tube trio, plain progress strip, and compact top bar.
   - **PLAY** opens the current level; **LEVELS** opens the level grid. The in-game top bar
     is two lines (level number, then difficulty · PAR · moves).
   - Tap a tube to lift it, tap another to pour; invalid pours shake and return.
   - **UNDO**, **RESTART**, and **HINT** behave correctly (3 free hints, then rewarded).
   - Completing a level shows the Victory modal with 3 stars, coins, and confetti.
   - **NEXT** advances; after 3 completed levels an interstitial is attempted
     (mock in the Editor).
   - **Settings**: music/sound/vibration toggles, privacy policy panel, version label.
   - **Pause** during gameplay: resume, restart, privacy options (when required). The pause
     card stays compact when UMP does not require Privacy Options and expands to fit the
     button only when it is shown.
   - **Modals**: only one is visible at a time. Pause is blocked during level entrance,
     pouring, completion, and Victory. Victory closes Pause, restores normal time, and hides
     HUD toasts. Settings is inactive until opened, deactivates after closing, and reopens
     cleanly; Privacy Policy opens inside Settings and closes back to it.
   - **Opaque surfaces**: cards and buttons fully cover what is behind them — no underlying
     text shows through any panel.
   - **Level Select**: all 250 cards build; the current row is centered without scrolling
     the first row under the header.
   - **Daily Reward** and **Free Coins** on Home.
   - Banner space is reserved at the bottom on Home and Level Select and disappears
     during gameplay.
4. Ads without the SDK are simulated. Console lines look like:
   `[Ads] AdMob SDK not installed ... MOCK mode` and banner/interstitial/rewarded logs.

---

## 5. Driving the Editor from outside (command queue)

Opening the project through the Hub gives the Editor a valid licence. While that Editor is
open, an editor-only poller watches a file and executes commands. This is how the project
can be rebuilt or validated without clicking menus.

Write a command to:

```
ColorSort\Library\ColorSortAutomation\command.txt
```

Read the report from:

```
ColorSort\Library\ColorSortAutomation\result.txt
```

| Command | Action |
| --- | --- |
| `rebuild` | Regenerate art + prefab + all scenes + player settings |
| `rebuild_scenes` | Rebuild scenes only (keeps art) |
| `art` | Regenerate procedural sprites |
| `validate` | Run AdMob/Play readiness checks |
| `build_android` | Build `Builds/ColorSortMaster-dev.apk` (development) |
| `exit` | Close the Editor |

The queue also works from a script or CI agent. It is compiled only in the Editor and is
inert in player builds. Commands never run while the Editor is compiling or in Play Mode.

---

## 6. Build a development APK

Fastest path:

- **Tools → Color Sort Master → Build Development APK**, or write `build_android` to the
  command queue.

Output: `Builds/ColorSortMaster-dev.apk`.

The builder:

- lets the build pipeline switch to Android if the active platform is different,
- uses all enabled scenes from Build Settings,
- forces `Build App Bundle = false` so the APK can be sideloaded (the previous value is
  restored afterwards),
- builds with `BuildOptions.Development`.

For a **store build**:

1. **File → Build Profiles → Android**.
2. Enable **Build App Bundle (Google Play)**.
3. Set **Version** and **Bundle Version Code**.
4. Configure a keystore in **Player Settings → Publishing Settings**.
5. Build a signed `.aab` and upload it to the Play Console (internal testing first).

---

## 7. Ads

Out of the box the game runs in **mock ad mode**: no SDK, no network calls, and ad
placements are hidden in release builds. This is intentional so the project always
compiles and is playable.

Editor and development builds always request Google's TEST ad units (even if
`useTestAdUnits` is switched off), so you cannot accidentally serve live ads while testing.

To integrate real AdMob:

1. Follow **[ADMOB_SETUP.md](ADMOB_SETUP.md)**.
2. After importing the plugin, run
   **Tools → Color Sort Master → Ads → Validate AdMob + Play Setup**.
3. Keep **Use Test Ad Units** on until you are ready to publish.

The ad layer lives in `Assets/Scripts/Ads/`:

| File | Responsibility |
| --- | --- |
| `AdManager.cs` | UMP consent, init, caps, banner/interstitial/rewarded/app-open orchestration |
| `AdSettings.cs` | IDs, test flags, frequency caps, audience flags |
| `BannerAdManager.cs` | Adaptive anchored banner + retry |
| `InterstitialAdManager.cs` | Load/show with retry |
| `RewardedAdManager.cs` | Completion-gated rewards |
| `AppOpenAdManager.cs` | Background-return app-open on menu screens (disabled by default) |
| `AdRevenueLogger.cs` | Paid-event logging (development diagnostics) |

---

## 8. Project structure

| Path | Purpose |
| --- | --- |
| `Assets/Scripts/Core/` | `GameManager`, `GameState`, `SceneLoader` |
| `Assets/Scripts/Data/` | `GameSettings` (palette, motion, economy), level data |
| `Assets/Scripts/Gameplay/` | Board, tubes, liquid, pour, win check, hint solver, `LevelManager` |
| `Assets/Scripts/Systems/` | Save data, coins, audio, haptics, daily rewards, back handling |
| `Assets/Scripts/UI/` | Screens, modals, toasts, animated background, safe areas, FX, tweening |
| `Assets/Scripts/Ads/` | AdMob integration |
| `Assets/Scripts/Editor/` | Setup wizard, procedural art, command queue, validator, APK builder |
| `Assets/Resources/Art/` | Generated sprites (created by the wizard) |
| `Assets/Resources/Levels/levels.json` | 250 levels (solver-verified) |
| `Assets/Prefabs/TubePrefab.prefab` | Tube prefab (created by the wizard) |
| `Assets/Scenes/` | Four scenes (created by the wizard) |

### Visual system

- `AnimatedBackground` slowly drifts a limited aurora gradient (4 glow washes, 10 soft
  bubbles) so the puzzle stays the focus.
- Buttons use flat fills with faint edge highlights and soft shadows; the splash is a
  quiet wordmark with no hero tubes, and the Home screen keeps only a small static trio.
- `UITween` / `UILoops` / `ButtonFX` provide restrained pop and press feedback.
- Level cards show stars only on completed unlocked levels; the current level is a single
  accent card with no pulsing glow.
- `ConfettiBurst` and `CoinFlyFX` celebrate victories and rewards.
- `SafeAreaFitter` and `BannerSafeArea` keep content clear of notches and banners.
- Stars are sprite images, not font glyphs, so the UI does not depend on TMP.

### Tuning

- **Colors, motion, economy:** `Assets/Scripts/Data/GameSettings.cs`.
- **Ad frequency and formats:** `Assets/Resources/AdSettings.asset` in the Inspector.
- **Levels:** `Assets/Resources/Levels/levels.json` (validated at load).
- **Version string:** `GameSettings.VersionLabel`.

---

## 9. Troubleshooting

| Problem | Fix |
| --- | --- |
| `No valid Unity Editor license found` in batch mode | Open the project through Unity Hub (signed in), or use the command queue |
| Scenes look wrong / missing references | Run **Rebuild Game (Art + Scenes)** |
| Sprites are missing (pink squares) | Run **Regenerate Art Only**, then **Rebuild Scenes Only** |
| `GOOGLE_MOBILE_ADS` errors after importing the SDK | Run **Ads → Sync GOOGLE_MOBILE_ADS Define** |
| Android build fails on dependencies | **Assets → External Dependency Manager → Android Resolver → Force Resolve** |
| UI touches not registering | Ensure the scene has an `EventSystem` with `InputSystemUIInputModule` (the wizard creates it) |
| Banner overlaps content | Increase `GameSettings.BannerReservedHeight` or check `BannerSafeArea` on the `Content` node |
| Consent form never appears | Expected outside regulated regions; test in the Editor (EEA debug geography) or with a test device |
| Want to reset consent | Call `AdManager.ResetConsentForTesting()` from a temporary debug button, then relaunch |

For ad-specific issues, see the troubleshooting table in [ADMOB_SETUP.md](ADMOB_SETUP.md).
