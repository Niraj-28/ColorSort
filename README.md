# Color Sort Master

A polished, portrait water-sort puzzle for Android/iOS built with **Unity 6 (6000.3.30f1)**.

- 250 solver-verified playable levels with stars, coins, hints, daily rewards, and undo.
- Calm "deep aurora" UI generated entirely in code — no external art dependencies.
- A quiet aurora backdrop, opaque cards and buttons (no see-through glass), plain progress strips, one modal at a time, a compact two-line gameplay HUD, and safe-area support.
- Complete AdMob integration: banners (menus only), capped interstitials (between levels),
  opt-in rewarded ads (hints, coins, double reward), UMP consent, and optional app-open.
- Policy-safe by default: no automatic ads during gameplay (rewarded hints are opt-in and
  player-initiated), no forced rewarded views, and test ads automatically in the Editor and
  every development build. Release builds use production IDs only after you switch
  `useTestAdUnits` off.

## Quick start

1. Open `ColorSort/` with **Unity 6000.3.30f1** through Unity Hub (sign in first).
2. Run **Tools → Color Sort Master → Rebuild Game (Art + Scenes)**.
3. Open `Assets/Scenes/SplashScene.unity` and press **Play** (Game view 1080 × 1920).

The scenes and art are generated, so the rebuild step is required once per checkout.

## Documentation

| Document | What it covers |
| --- | --- |
| [UNITY_SETUP_GUIDE.md](UNITY_SETUP_GUIDE.md) | Opening, rebuilding, play-testing, APK builds, project structure, troubleshooting |
| [ADMOB_SETUP.md](ADMOB_SETUP.md) | App/ad units, SDK install, consent (UMP), test devices, production switch, revenue tips |
| [PRIVACY_POLICY.md](PRIVACY_POLICY.md) | Ready-to-host policy text |
| [RELEASE_CHECKLIST.md](RELEASE_CHECKLIST.md) | Store, policy, ads, and QA checks before submitting |
| [app-ads.txt](app-ads.txt) | Authorized-seller template |

## Important before publishing

- Replace the placeholder contact `support@colorsortmaster.com` with a real address.
- Host the privacy policy and `app-ads.txt`, then set the policy URL in the Home scene's
  `SettingsUI` component.
- Change the package ID if `com.colorsortmaster.game` is not yours.
- Switch `AdSettings.useTestAdUnits` off only for the signed release build (development
  builds always receive test ads, even if the flag is on or off).

## Automation

While the project is open in the Hub-launched Editor, commands can be queued through
`ColorSort/Library/ColorSortAutomation/command.txt` (results in the same folder's
`result.txt`). Supported commands: `rebuild`, `rebuild_scenes`, `art`, `validate`,
`build_android`, `exit`. See the setup guide.
