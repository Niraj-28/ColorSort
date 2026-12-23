# Color Sort Master — Release Checklist

Use this before every store submission. Items marked **[blocker]** can cause rejection,
account suspension, or a broken build.

---

## 1. Build & signing

- [ ] **[blocker]** Version and bundle version code are incremented.
- [ ] **[blocker]** Bundle ID is final and unique (`com.colorsortmaster.game` by default —
      change it if it is taken).
- [ ] **[blocker]** Release keystore is configured and backed up securely.
- [ ] Build is a **signed AAB**, not an APK, for Google Play.
- [ ] `Scripting Backend = IL2CPP`, `Target Architectures = ARM64` (ARMv7 optional).
- [ ] Target API level meets the current Play requirement.
- [ ] `Development Build` and `Script Debugging` are **off**.
- [ ] No test-only scenes, debug buttons, or cheat menus are reachable.
- [ ] Build size and startup time checked on a low-end device.

## 2. Store listing assets

- [ ] App icon 512 × 512 PNG (32-bit, no transparency).
- [ ] Adaptive icon foreground/background configured in Player Settings.
- [ ] Feature graphic 1024 × 500.
- [ ] At least 4 phone screenshots at 1080 × 1920 (Home, gameplay mid-pour, victory,
      level select). No device frames with notches that hide UI.
- [ ] Short description (80 characters) and full description.
- [ ] App category, tags, and contact email are set.
- [ ] Content rating questionnaire completed.
- [ ] **Developer website** set to the domain that hosts `app-ads.txt`.

## 3. Policy & declarations **[blocker]**

- [ ] Privacy policy is live at a public HTTPS URL.
- [ ] The same URL is set in `SettingsUI._privacyPolicyUrl` (Home scene) and in the
      Play Console listing.
- [ ] `PRIVACY_POLICY.md` contact email is real and monitored.
- [ ] Play Console **Ads** declaration: "Yes, contains ads".
- [ ] Play Console **Data safety** form declares the advertising ID and ad-related data.
- [ ] Target audience is set correctly. Do **not** opt into Families unless the game and
      ad configuration are genuinely child-directed.
- [ ] If child-directed: `AdSettings.childDirectedTreatment = true`, and the store listing
      does not claim otherwise.
- [ ] `app-ads.txt` is hosted at the developer website root and verified in AdMob.
- [ ] AdMob app is linked to the Play listing.
- [ ] No misleading ads, fake close buttons, or ads that overlap gameplay controls.

## 4. Ads QA (on a real device)

- [ ] AdMob **Android App ID** matches the production app.
- [ ] **Release** (non-development) build with `useTestAdUnits` off. Editor and
      development builds always use Google TEST units, so live ads cannot be served early.
- [ ] Test device is registered; you have not tapped a live ad.
- [ ] Banner appears on Home and Level Select, and **disappears** during gameplay,
      pause, victory, and while Settings is open.
- [ ] Banner does not cover buttons or the bottom safe area.
- [ ] Interstitial appears only on Victory → Next, at most every 3 levels, with the
      75-second floor and 5-per-session cap.
- [ ] No interstitial on first launch, during a level, or immediately after a rewarded ad.
- [ ] Rewarded hint works only after a **completed** view; closing early gives no hint.
- [ ] Rewarded free coins and double-victory coins pay out exactly once.
- [ ] Consent form appears for a fresh EEA/UK test install; declining still allows play
      with non-personalized ads.
- [ ] Privacy Options reopens the form and changes are respected after restart.
- [ ] When UMP does not require Privacy Options, the button is hidden and the Pause card
      stays compact; when it is required, the card expands so the button fits cleanly.
- [ ] Airplane mode: the game is fully playable, ads fail gracefully, no crashes.
- [ ] App background/foreground during a level does not lose progress or show a bad ad.
- [ ] App-open ads are off by default. If enabled for a later release: they appear only on
      a real background → foreground return on Home or Level Select, never on cold launch,
      never during gameplay/pause/victory, with the 240-second cooldown.

## 5. Game QA

- [ ] Splash → Home → Level Select → Gameplay → Victory → Next loop works.
- [ ] Gameplay HUD shows level number over `DIFFICULTY · PAR n · m MOVES` and updates live.
- [ ] Pause, restart, undo, and hint work at all board sizes.
- [ ] Save survives force-close; stars, coins, and settings persist.
- [ ] Daily reward can be claimed once per day and the timer is correct.
- [ ] All 250 levels load; no level is unsolvable (the loader validates them).
- [ ] Long-press, rapid taps, and multi-touch do not corrupt the board.
- [ ] Audio ducks/pauses during ads and resumes correctly.
- [ ] Haptics follow the vibration setting.
- [ ] Safe areas: 20:9, 19.5:9, 16:9, and tablet 4:3. Nothing clipped by notches.
- [ ] Text is readable at small sizes; no missing glyphs.
- [ ] Back button/gesture behaves correctly on every screen and modal.
- [ ] Cards and buttons are opaque; no underlying text shows through any panel.
- [ ] Only one modal is visible at a time: Pause blocked during entrance/pour/completion/
      victory; Victory closes Pause and restores normal time; HUD toasts hidden under
      modals; Settings deactivates after closing and reopens cleanly.
- [ ] Level Select builds all 250 cards and starts with the current row centered; the
      first row is not clipped under the header when progress is in levels 1–4.
- [ ] Offline start, low storage, and low memory do not crash.

## 6. Post-launch monitoring

- [ ] AdMob reports show impressions for all three formats.
- [ ] Play Console crash/ANR rates are stable.
- [ ] Retention (D1/D7) and ARPDAU are tracked; ad frequency is adjusted from data,
      not guesses.
- [ ] `app-ads.txt` remains reachable; renew the domain.
- [ ] Respond to privacy requests within the stated 30 days.

---

### Quick validation command

With the project open in Unity, write `validate` to
`ColorSort/Library/ColorSortAutomation/command.txt` and read
`ColorSort/Library/ColorSortAutomation/result.txt`, or use
**Tools → Color Sort Master → Ads → Validate AdMob + Play Setup**.
