# Color Sort Master — AdMob Integration & Monetization Guide

This project already contains a complete, policy-safe AdMob integration:

- **Banner** on the Home and Level Select screens only.
- **Interstitial** only on the Victory → Next transition, frequency-capped.
- **Rewarded** for hints, free coins, and doubling victory coins — always opt-in.
- **App-open** support implemented but **disabled by default** (menu-only, real background
  return only).
- **UMP consent** (Google's certified CMP) handled before any ad request.
- **Mock ads** whenever the Google Mobile Ads SDK is not installed, so the game runs
  and is playable in the Editor without the plugin.

Nothing in this document requires code changes. Follow it in order.

---

## 0. What is already wired up

| Placement | Where | Controlled by |
| --- | --- | --- |
| Banner | Home, Level Select | `AdSettings.bannerOnHome`, `bannerOnLevelSelect` |
| Interstitial | Victory → Next | `VictoryUI`, `AdManager.TryShowInterstitial` |
| Rewarded hint | Gameplay → Hint | `GameplayUI` |
| Rewarded coins | Home → Free Coins | `HomeUI` |
| Rewarded double | Victory → Double Coins | `VictoryUI` |
| App-open | Background return on Home/Level Select only | `AdSettings.enableAppOpenAds` (default **off**) |

Frequency caps (all configurable in `Assets/Resources/AdSettings.asset`):

- 3 completed levels between interstitials.
- 75 seconds minimum between interstitials.
- 5 interstitials per app session maximum.
- 18 seconds between any two full-screen ads (interstitial, rewarded, or app-open).
- 45 seconds of quiet after a rewarded ad (never chains ads).
- App-open: 240-second cooldown, 3 completed levels minimum, real background → foreground
  transition required, and only on Home or Level Select (never cold launch, gameplay,
  pause, or victory).
- No interstitial on first launch or immediately after a rewarded ad.
- No automatic or banner ads during gameplay, pause, or while a popup is open.
  The only in-level ad is the **opt-in rewarded hint**, shown only after the player taps
  the hint button and chooses to watch.

The code is in `Assets/Scripts/Ads/`. The central coordinator is `AdManager.cs`.

---

## 1. Create the AdMob app and ad units

1. Sign in at <https://admob.google.com>.
2. **Apps → Add app → Android** (and iOS if you plan to ship there).
3. If the app is already on Google Play, link it; otherwise add it as a new app.
4. Copy the **App ID** (`ca-app-pub-XXXXXXXXXXXXXXXX~YYYYYYYYYY`).
5. Create four ad units:

   | Format | Suggested name | Used for |
   | --- | --- | --- |
   | Banner | `home_banner` | Home + Level Select |
   | Interstitial | `victory_interstitial` | Victory → Next |
   | Rewarded | `rewarded_coins_hint` | Hints, coins, double reward |
   | App open | `app_open_return` | Optional; keep disabled initially |

6. Copy each **ad unit ID** (`ca-app-pub-XXXXXXXXXXXXXXXX/YYYYYYYYYY`).

> Use **one rewarded unit** for all three rewarded placements. AdMob optimizes
> fill per unit; splitting one format into three units usually lowers fill.

---

## 2. Install the Google Mobile Ads Unity plugin

1. Download the latest `.unitypackage` from the official releases page:
   <https://github.com/googleads/googleads-mobile-unity/releases>
2. In Unity: **Assets → Import Package → Custom Package…**, select the package,
   and import everything.
3. When Unity asks to enable the **External Dependency Manager**, allow it.
4. Run **Assets → External Dependency Manager → Android Resolver → Force Resolve**.
   Wait until it finishes without errors. This pulls the Android Gradle dependencies.
5. Open **Assets → Google Mobile Ads → Settings…** and paste:
   - **Android App ID**
   - **iOS App ID** (if applicable)

   For a first test you may use Google's sample app ID:
   `ca-app-pub-3940256099942544~3347511713`.

The project ships an editor validator that detects the SDK and adds the
`GOOGLE_MOBILE_ADS` scripting define automatically:

- **Tools → Color Sort Master → Ads → Sync GOOGLE_MOBILE_ADS Define**
- **Tools → Color Sort Master → Ads → Validate AdMob + Play Setup**

Run the validator after installing the plugin.

> If you install the SDK by copying it into `Assets/GoogleMobileAds` manually,
> the define is added on the next script reload. If it is not, run the Sync menu item.

---

## 3. Configure the ad unit IDs

Open `Assets/Resources/AdSettings.asset` in the Inspector.

- Keep **Use Test Ad Units** **ON** while developing. This forces Google's official
  test units even if production IDs are filled in. The Editor and every development
  build (`Debug.isDebugBuild`) also force test units automatically, so live ads can only
  ever be requested by a non-development release build with this flag off.
- Leave **Enable Ads** on.
- Paste your **production** Android IDs into the four Android fields. They are ignored
  until you turn **Use Test Ad Units** off.
- Leave **Enable App Open Ads** off for the first release. Turn it on later only after
  you have verified it never appears during a puzzle or on first launch.

Register your test phone (recommended):

1. Build and run a development build on the device.
2. Watch Logcat for a line like:
   `Use RequestConfiguration.Builder().setTestDeviceIds(Arrays.asList("33BE2250B43518CCDA7DE426D04EE231"))`
3. Paste that hash into **AdSettings → Test Device Ids**.
4. This device now always receives test ads, even with production units enabled.

---

## 4. Consent (GDPR / UMP) — required before ads

The game calls the UMP SDK on startup:

1. `ConsentInformation.Update` refreshes consent state.
2. `ConsentForm.LoadAndShowConsentFormIfRequired` shows the Google-certified form
   only where consent is required.
3. Ad initialization happens **only** if `ConsentInformation.CanRequestAds()` is true.

Users can reopen their choices from:

- **Settings → Ad Privacy Options** (shown only when UMP says it is required), and
- **Pause → Privacy Options**. The pause card stays compact when this button is hidden and
  grows only when UMP requires the option, so no empty gap is left in the card.

### Testing the consent form

- In the **Editor** (with the SDK installed), the code forces the EEA debug geography,
  so the form appears on Play.
- On device, use a debug build and a registered test device. If the form does not
  appear, clear the app's storage or call `AdManager.ResetConsentForTesting()` from a
  temporary debug button, then relaunch.
- Never ship a build with debug geography forced for all users.

### Privacy policy requirements

AdMob requires a privacy policy that:

- names Google AdMob and links to Google's ad technology policy,
- explains device identifiers and personalized/non-personalized ads,
- explains how to withdraw consent,
- gives a contact method.

This repo contains:

- `PRIVACY_POLICY.md` — ready-to-host policy text.
- `Assets/Resources/PrivacyPolicy.txt` — a condensed version shown in-game
  (regenerated by the setup wizard).
- `app-ads.txt` — template for authorized sellers.

Host the policy at a public HTTPS URL, then set it on the `SettingsUI` component in
`HomeScene` (`_privacyPolicyUrl`). The **Open Online Policy** button appears only when
that field is filled. Use the same URL in the Play Console listing and AdMob app settings.

> **Before publishing:** replace `support@colorsortmaster.com` with a real, monitored
> mailbox. Placeholder contact details can cause a policy rejection.

---

## 5. app-ads.txt

`app-ads.txt` tells ad networks which sellers are authorized to sell your inventory.

1. Replace `pub-0000000000000000` in `app-ads.txt` with your 16-digit AdMob
   publisher ID (the digits between `ca-app-pub-` and `~` in your app ID).
2. Host the file at `https://your-domain.com/app-ads.txt`.
3. Put that **same domain** in the Developer Website field of the Play Store listing.
4. In AdMob: **Apps → app-ads.txt** and click **Check for updates**.
   Crawling can take 24–48 hours.

The file must be plain text, at the domain root, with no redirects.

---

## 6. Switch to production — release checklist

### Unresolved placeholders in this repository

- The Google Mobile Ads SDK is **not installed**; `GOOGLE_MOBILE_ADS` is absent and ads run
  in Editor mock mode.
- `AdSettings.useTestAdUnits` is still **ON**. Production Android and iOS app IDs and all
  eight ad unit IDs are placeholders (`ca-app-pub-0000000000000000/0000000000`).
- `SettingsUI._privacyPolicyUrl` is empty (the editor validator reports this as its one
  warning), so **Open Online Policy** stays hidden and no hosted policy URL exists yet.
- `app-ads.txt` still contains `pub-0000000000000000` and `YOUR-DOMAIN.com`.
- `support@colorsortmaster.com` and package ID `com.colorsortmaster.game` are placeholders
  that must be replaced or verified before publishing.

Do the production switch only after device testing is complete.

- [ ] `AdSettings.useTestAdUnits` is **OFF** and the build is a release (non-development) build.
- [ ] All four production Android ad unit IDs are filled in and match the AdMob app.
- [ ] `AdSettings.enableAds` is **ON**.
- [ ] Test device IDs may stay; they only affect those devices.
- [ ] AdMob **Android App ID** in `Assets/Google Mobile Ads/Settings…` is your real app ID.
- [ ] `GOOGLE_MOBILE_ADS` is present in Android defines (validator confirms).
- [ ] Privacy policy URL is live and set in `SettingsUI`.
- [ ] `PRIVACY_POLICY.md` contact email is real.
- [ ] `app-ads.txt` is live and verified in AdMob.
- [ ] Play Console **Data safety** form declares advertising ID collection.
- [ ] Play Console **Ads** declaration says the app contains ads.
- [ ] App is **not** marked as child-directed unless it truly is; if it is, set
      `AdSettings.childDirectedTreatment` and expect non-personalized ads only.
- [ ] Run **Tools → Color Sort Master → Ads → Validate AdMob + Play Setup**.
- [ ] Install the release build from Play **internal testing** and confirm:
      banner on Home/Level Select, interstitial after level 3/6/9, rewarded hint/coins,
      consent form in an EEA test account, no automatic ads during gameplay (only the
      opt-in rewarded hint), no ads on first launch.
- [ ] Do **not** tap your own live ads. Use test devices for every pre-release build.

---

## 7. Revenue best practices (within policy)

These are deliberate choices in this project; keep them unless you have data.

1. **Banners only on menus.** They earn steadily without hurting puzzle immersion.
   Never place a banner over the tubes or the pour area.
2. **Interstitials at natural breaks only.** Every 3 levels with a 75-second floor
   is sustainable; every level causes uninstalls and "ads everywhere" reviews.
3. **Rewarded is the growth engine.** Three opt-in moments (hint, free coins,
   double victory) give players a reason to watch. Never force or auto-play one.
4. **Keep app-open off at launch.** It is the most complained-about format and is
   restricted to a real background → foreground return on Home or Level Select, with a
   240-second cooldown. Add it only after retention is stable.
5. **Do not add "bonus" ads mid-level.** The one exception is a rewarded ad the
   player explicitly taps; even then, pause the timer and explain the reward first.
6. **Mediation later.** Once banners/interstitials/rewarded are stable, add AdMob
   mediation (Meta, Unity Ads, AppLovin) for more fill. Keep the same placement rules.
7. **Measure.** Use AdMob's ARPDAU and eCPM reports plus Play Console retention.
   Increase frequency only if retention does not drop.

---

## 8. Troubleshooting

| Symptom | Likely cause | Fix |
| --- | --- | --- |
| "AdMob SDK not installed … MOCK mode" in Console | `GOOGLE_MOBILE_ADS` missing or SDK not imported | Import the plugin, run the Sync define menu item |
| Banner never appears on device | No fill, app ID mismatch, or consent denied | Check Logcat; verify App ID and unit IDs; test with test units |
| Interstitial never appears | Caps not met or ad not loaded | Complete 3 levels, wait 75 s, check `CanShowInterstitial` logs |
| Rewarded button does nothing | Ad not ready yet | The game requests a reload when unavailable; try again after a few seconds |
| Consent form does not appear | Region does not require it or state was cached | Use a test device + EEA debug geography, reset consent, reinstall |
| Build fails after importing the SDK | Android Resolver not run | Force Resolve, then rebuild |
| App-open ad appears at the wrong time | Old build or SDK replaying a foreground event | Update to the guarded build: only background → foreground on Home/Level Select after 3 levels and 240 s |
| Live ads showing during testing | A non-development build with `useTestAdUnits` off | Use development builds (always test units) or turn `useTestAdUnits` on |

Logs from the ad layer are prefixed `[Ads]`. Set `AdSettings.verboseLogging = false`
for quieter release logs.
