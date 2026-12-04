# Odd Order: Midnight Diner

A small, polished 3D mobile restaurant game prototype built with **Unity 6 (6000.2.6f2)** and **C#**.
You run a late-night diner for strange customers. Read the order, tap the ingredients and cooking
stations in the right order, then serve the right guest before their patience runs out.

No subscriptions, no accounts, no loot boxes, no streak pressure, and no ads unless the player asks for one (an optional rewarded ad after a shift, see [Ads](#ads-optional-rewarded)). Shift 1 is free; shifts 2 and 3 are two separate, optional **one-time purchases** (see [Purchases](#purchases-google-play)). Tips, stars and scores are always earned by cooking well.

> **Status, honestly:** the project was generated and tested with Unity 6000.2.6f2 in batch mode on Windows
> (compiles, content and scene generate, automated EditMode and PlayMode tests run, screenshots were reviewed).
> It has **not** been run on a physical phone, and **Android Build Support is not installed** on the machine it
> was built on, so no APK has been produced yet.

---

## Open it in Unity Hub

1. Install **Unity 6000.2.6f2** from Unity Hub (other Unity 6 versions usually work; you may be asked to upgrade the project).
2. Hub > **Add > Add project from disk** and pick this folder.
3. Open the project. On first open, Unity compiles scripts and imports packages (URP, Input System, uGUI, TextMeshPro).
4. The scene and data are already generated and saved in the project. To regenerate everything, use the menu
   **Odd Order > Build Everything (content + scene)** (see below).
5. Open `Assets/OddOrder/Scenes/MidnightDiner.unity` (menu **Odd Order > Open Diner Scene**) and press **Play**.
6. In the Game view choose a portrait resolution, e.g. **1080 x 1920** (or "Simulator" with a phone).

Mouse clicks and touch both work.

### The Odd Order menu

| Menu item | What it does |
| --- | --- |
| Build Everything (content + scene) | Creates all ScriptableObject data, procedural meshes/materials, bakes icons, builds the scene, sets player and build settings. Safe to re-run. |
| Rebuild Diner Scene Only | Rebuilds just the scene from the existing data. |
| Open Diner Scene | Opens the generated scene. |
| Delete Local Save Data | Resets best scores, settings and the offline purchase cache (Google Play still remembers real purchases). |
| Show Save File Location | Prints where the save JSON lives. |

Batch mode: `Unity.exe -batchmode -projectPath <path> -executeMethod OddOrder.EditorTools.OddOrderBuilder.BuildEverythingBatch`

---

## How to play

1. A guest sits at the counter and shows an order bubble (dish and ingredient icons).
2. **Tap the guest** (or their bubble) to take the order. The ticket at the bottom lists the steps.
3. **Tap the stations in order.** Ingredient bins add the ingredient, cookers (stove, fryer, grill) need a short wait,
   the garnish bar finishes the dish. The next step is highlighted on easier shifts.
4. **Tap the guest again to serve.** Serving the wrong guest or skipping a step is explained on screen and costs a little tip.
5. Fast, correct, patient-friendly service earns tips and reputation. Reputation sets your stars (0 to 3).

Guests' patience is the only timer in the game. Nothing counts down against you otherwise.

### Content in the first playable

* **Dishes (4):** Zero-Gravity Soup, Bandit Fries, Comet Burger, Inside-Out Noodles.
* **Customers (5):** Zorp the alien tourist (zero-gravity soup), Rascal the raccoon fry thief, Lady Quill the food critic,
  Pixel the influencer, Wisp the ghost with noodles. Each has a different patience and tipping personality.
* **Events (5):** Power outage, Raccoon at the stove (blocks a station), Surprise critic bonus, Influencer photo-plating challenge,
  Delivery ticket mix-up. Each shows a banner explaining what changed and for how long. Shifts cap how many can happen.
* **Shifts (3):** Quiet Night (8 guests, free), Midnight Rush (11, one-time purchase), Full Moon Frenzy (14, no hints, one-time purchase).
* **Screens:** main menu, level select, HUD, pause/settings (sound, music, reduce flashing and motion), results, how to play.
* **Save:** local JSON only (best scores/stars, settings, and a cached copy of what Google Play says you own).

All gameplay values are data-driven ScriptableObjects under `Assets/OddOrder/Data`.

---

## Project layout

```
Assets/OddOrder/
  Scripts/        Runtime code (assembly OddOrder.Runtime)
    Core/         GameManager, state machine, shift flow
    Data/         ScriptableObject definitions (stations, dishes, customers, events, shifts, database)
    Orders/       Order model, recipe rules, OrderManager
    Kitchen/      Stations, cooking, serving (KitchenController)
    Customers/    Spawning, behaviour, patience
    Events/       Event manager + one class per event
    Scoring/      Tips, reputation, results
    Save/         SaveSystem (JSON in persistentDataPath)
    Audio/        Procedural placeholder audio + settings
    Visual/       Camera rig, lighting, procedural art helpers
    UI/           Code-built uGUI screens and input
  Editor/         Generators and the Odd Order menu (assembly OddOrder.Editor)
  Tests/          EditMode and PlayMode tests
  Data/ Generated/ Materials/ Scenes/   Generated assets
```

Menus and HUD are built from code on a 1080 x 1920 reference canvas with large touch targets.
Input goes through Unity's EventSystem (Input System package), so touch and mouse share one path.

## Tests

Window > General > Test Runner, or from the command line (do not pass `-quit`):

```
Unity.exe -batchmode -projectPath <path> -runTests -testPlatform EditMode -testResults Logs\editmode.xml
Unity.exe -batchmode -projectPath <path> -runTests -testPlatform PlayMode -testResults Logs\playmode.xml
```

* **EditMode:** recipe rules, scoring, orders, save system, content integrity.
* **PlayMode:** loads the real scene and plays it with a bot: menus, locked shifts, full shifts to the results screen,
  mistakes explained, pause/resume, restart, quit to menu, every event starting and ending cleanly, no double payment,
  reduce-motion. It also saves screenshots to `Verification/shots/` (git-ignored).

---

## Build for Android

1. Unity Hub > Installs > your 6000.2.6f2 > **Add modules** > **Android Build Support** (include OpenJDK and Android SDK & NDK Tools).
2. **File > Build Profiles > Android > Switch Platform.** The scene list is already set by the Build Everything step.
3. Player Settings are pre-set: portrait only, bundle id `com.oddordergames.midnightdiner`, ARM64 and IL2CPP.
   Change the company and bundle id before publishing.
4. Plug in an Android phone with USB debugging, then **Build And Run**.
5. For Play Store you will need your own keystore (Player Settings > Publishing Settings) and an AAB build.

Performance notes: one scene, procedural low-poly meshes, a URP Mobile asset and two simple shaders (`OddOrder/Toon`, `OddOrder/Glow`).
Frame rate and memory have **not** been measured on a device. Profile on a real low-end Android phone before shipping.

---

## Purchases (Google Play)

Two shifts are separate, permanent, one-time purchases on Android. Everything else, including Shift 1 "Quiet Night",
is free. There are no subscriptions. Neither product removes ads: the game only has optional rewarded ads, so there is nothing to remove.

| Item the player sees | Product ID (create exactly this in Play Console) | Type | Unlocks |
| --- | --- | --- | --- |
| Midnight Rush (Shift 2) | `shift_midnight_rush` | One-time, non-consumable | The shift "Midnight Rush": 11 guests, 3 dishes, up to 2 surprise events |
| Full Moon Frenzy (Shift 3) | `shift_full_moon_frenzy` | One-time, non-consumable | The shift "Full Moon Frenzy": 14 guests, 4 dishes, up to 3 surprise events, no hints |

The IDs live in `Assets/OddOrder/Scripts/Purchasing/ProductIds.cs` and in each shift's **Product Id** field
(`Assets/OddOrder/Data/Shifts`). Never rename them after release. Prices are **not** in the code: the game shows
whatever price and currency Google Play returns for the player's country.

### How it works in the game

* **Package:** Unity In-App Purchasing 5.6.1 (`com.unity.purchasing`), using the current `PurchasingController` API
  (no deprecated `UnityPurchasing.Initialize` / `IStoreListener`). Google Play Billing is built into that package.
* **Where:** Main menu > Start a shift. Each paid shift card shows what it contains, the Google Play price on the
  buy button ("BUY  <store price>") and "One-time purchase. Unlocks this shift forever." A **Restore Purchases**
  button sits at the bottom of the same screen.
* **Unlocking:** tapping Buy only asks Google Play to open its payment sheet. A shift unlocks only when Google Play
  confirms the payment (the order is acknowledged and comes back as a confirmed order) or when Google Play's list of
  owned products includes it. Tapping a button never unlocks anything.
* **States handled:** loading (no price until the store answers), unavailable ("Purchases are not available yet",
  with a retry when the screen is reopened), success, cancelled, declined, failed, already owned, and **pending**
  payments (slow payment methods: shown as PENDING, unlocked automatically when Google confirms).
* **Persistence:** Google Play is the source of truth. On every start, when the screen opens and when the app returns to the foreground
  the game asks Google Play what the account owns. That also covers reinstalling or a new phone. The last answer is cached in the save
  file so owned shifts work offline; the cache is replaced whenever Google answers (a refunded purchase locks again).
  Resetting progress never removes purchases.
* **Not Android / no Google Play:** in the Unity Editor, desktop builds and sideloaded builds the shop says
  "Purchases are not available yet" and no purchase can start. No fake store is ever used outside development.
* **Receipt validation:** purchases are acknowledged on the device. This is fine for a small offline game, but
  anyone who wants stronger protection against tampering should add server-side validation of the purchase token.

### Create the products in Play Console

1. Create the app in [Google Play Console](https://play.google.com/console) with the package name that matches Unity's
   **Player Settings > Other Settings > Package Name** (default `com.oddordergames.midnightdiner`; change both together).
2. Set up a merchant (payments) profile: **Setup > Payments profile** / **Monetize with Play**. Paid features need it.
3. Upload at least one build (Internal testing is enough, see below). The Billing library in the build is what lets the
   console enable in-app products for the app.
4. Go to **Monetize with Play > Products > In-app products** (newer consoles call this **One-time products**) and click **Create**:
   * Product ID: `shift_midnight_rush`, then again for `shift_full_moon_frenzy`. IDs can never be changed afterwards.
   * Name: `Midnight Rush` / `Full Moon Frenzy`. Description: for example "Unlocks the Midnight Rush shift forever. One-time purchase."
   * Price: set your price (Google converts it for other countries; you can edit each country).
   * Type: a one-time product that the app does **not** consume (the game never consumes it, so it is permanent).
   * Save, then make the product **Active**.
5. Wait a few minutes to a few hours for new products to reach devices.

### Add license testers (test without being charged)

1. Play Console home (all apps) > **Settings > License testing**.
2. Add the Gmail addresses that will test, set the license response to **RESPOND_NORMALLY**, save.
3. Those Google accounts must be the account signed into the Play Store on the test phone. Purchases made by license testers
   use test payment methods ("Test card, always approves") and are not charged.
4. Also add the same addresses as testers on the testing track (next section).

### Test purchases through a testing track

1. In Unity: **File > Build Profiles > Android**, make sure **Build App Bundle (Google Play)** is on, create a keystore under
   **Player Settings > Publishing Settings**, and build an `.aab`. Raise the **Bundle Version Code** for every upload.
   Do **not** tick *Development Build*: that would enable the mock store.
2. Play Console > your app > **Testing > Internal testing > Create new release**, upload the `.aab`, save and roll out.
3. **Testers** tab: create an email list with your license testers and select it. Copy the **opt-in link**.
4. On the phone, signed in with a tester account: open the opt-in link, accept, then install the game **from the Play Store**.
   Billing does not work in builds installed through USB or sideloading.
5. Test: price shows on both cards; buy each shift (it unlocks only after the Google sheet completes); cancel a purchase; restart the game
   (still unlocked); uninstall and reinstall from the Play Store (unlocked again after the start-up check, or tap Restore Purchases);
   try Restore Purchases on a tester account that owns nothing ("No earlier purchases found").
   Refund a test order in Play Console > Order management to see the shift lock again the next time the game checks.

### Development mock store (testing the screens without Google Play)

Only exists in the Unity Editor and in builds made with **Development Build** ticked. It is compiled out of release builds,
cannot be turned on there, charges nothing, shows a "MOCK - free" price and an orange "DEVELOPMENT MOCK STORE" banner,
and keeps its pretend purchases in a separate PlayerPrefs key that is never copied into the save file.

1. Main menu > **Settings**, use the orange row at the bottom: **DEV MOCK STORE** (turn on, restart Play mode),
   **NEXT BUY** (Succeed, Cancel, Fail, Pending) and **CLEAR MOCK BUYS**.
2. Never upload a Development Build to Google Play.

### Manual setup that only you can do

* Play Console: create the app, merchant profile, the two products (Active), license testers, testing track and tester list.
* Unity: install **Android Build Support** (with OpenJDK and SDK/NDK), switch platform to Android, make a keystore. The package
  may log a warning that no Google Play license key is configured in the Unity Dashboard; that only concerns optional local receipt
  validation and purchases still work. If you want that validation, link the Unity project (Edit > Project Settings > Services),
  and paste the Google Play license key under **Services > In-App Purchasing > Configure**. Do not commit the key's generated files to a public repository.
* No Unity Dashboard setup is required for the purchases themselves.
* Store listing, privacy policy and the Data safety form (mention Google Play Billing) before going to production.

---
## Audio

All sound is generated in code (no audio files), through one `AudioManager` with three buses: **Music**, **Gameplay SFX** and
**UI**. Settings has a mute switch and a volume slider for Music and for Sound (gameplay + UI); both are saved with the game.
No Unity `AudioMixer` asset is used on purpose: the mixing (per-bus gain, repeat throttling, per-sound copy limits, crowd gain,
music ducking under stingers, a calm menu music bed that crossfades to the shift bed) is done in code so it needs no asset setup.
Cues exist for taking an order, cooking loops, serving, happy/upset customers, a hurry warning when a guest is nearly out of
patience, tips, rush bell, critic sting, event end and toggles. To use recorded audio, assign clips on the `GameDatabase > Audio`
library (`menuMusic`, `music` for shift music, plus the existing per-sound slots); empty slots keep the generated sound.

## Ads (optional, rewarded)

* **What the player sees:** on the results screen, only when the shift ended with fewer than 3 stars, an *Optional ad: head start*
  row offers to replay the shift starting with **+8 reputation** (`headStartReputation` in the Ads Settings asset). "Play again" is
  always free. The reward is applied **only** when the ad provider confirms the ad was completed. Skipped, failed, no-fill and
  offline all say so on screen and grant nothing. Ads can never start during a shift, an order, cooking, serving or an event.
* **No interstitials and no banners.** An interstitial would only be acceptable if a "remove ads" product existed. Neither
  existing product (`shift_midnight_rush`, `shift_full_moon_frenzy`) is one, and neither was repurposed.
* **Code:** `Scripts/Ads`: `IAdsProvider` (contract), `AdMobProvider` (Google Mobile Ads, compiled only when the package is
  installed), `UnavailableAdsProvider`, `MockAdsProvider` (development only), `AdsService` (rules: load/retry/backoff, duplicate
  callbacks, late reward confirmation, pause/resume), `AdsManager` (scene side), `AdsSettings` (ScriptableObject).
* **SDK:** `com.google.ads.mobile` 11.7.0 (Google Mobile Ads Unity plugin) via the OpenUPM scoped registry in `Packages/manifest.json`
  (the scope is limited to that package). It pulls in `com.unity.external-dependency-manager`.

### Test mode (default) and how to verify ads
1. Open the project; Unity resolves the package. The `Odd Order > Ads` menu creates/selects
   `Assets/OddOrder/Resources/OddOrderAdsSettings.asset` (Mode **Test**) and fills the Google Mobile Ads app IDs with
   **Google's published sample IDs** if they are empty.
2. In **Test** mode only Google's official sample rewarded ad units are used (never your production IDs). On a phone a clearly
   marked test ad plays. Finish a shift with fewer than 3 stars and tap **WATCH AD (TEST)**.
3. To test every outcome without any SDK: Settings (pause menu), in the Editor or a *Development Build*, has **DEV MOCK ADS** and
   **NEXT AD** buttons (complete / skip early / show fails / no fill). Restart play mode after switching the mock on. These controls and
   the mock provider are compiled out of release builds.
4. Consent: the Google UMP form runs at start-up when your AdMob account has a privacy message. Use *Consent Region Test* on the Ads
   Settings asset (Editor and development builds only) to see it without travelling. In regulated regions an **AD PRIVACY OPTIONS**
   button appears in Settings.

### Going live (setup only you can do)
* AdMob: create an app for Android and one for iOS, then one **Rewarded** ad unit each. Copy the app IDs
  (`ca-app-pub-…~…`) into **Assets > Google Mobile Ads > Settings**, and the ad unit IDs (`ca-app-pub-…/…`) into the Ads Settings asset.
  Set **Mode = Live**. A release build fails with a clear message if Live is selected with empty, malformed or Google sample IDs.
  Set *Mode = Disabled* to ship without ads.
* AdMob > Privacy & messaging: create the GDPR message and the US states message.
* Set *Child Directed* / *Under Age Of Consent* in the Ads Settings asset honestly for your audience, and add your test device IDs.
* Google Play Console > App content > **Ads: yes**, and the **Data safety** form must declare what the Google Mobile Ads SDK collects.
  Apple App Store: App Privacy details, and the App Tracking Transparency prompt (`NSUserTrackingUsageDescription`) if you want
  personalised ads, plus the SKAdNetwork items Google lists for AdMob.
* Nothing in the repository contains production IDs, keys or secrets.

---

## Placeholder art and the asset list for an art pass

Everything visual and audible is **original and procedural** (primitives, generated meshes, code-drawn UI, synthesized sounds).
Nothing is copied from another game or brand. Replace these when you have an artist:

**3D models**
* Five customer characters (alien, raccoon, critic, influencer, ghost) with idle, sit, eat, angry and leave animations.
* Diner room: counter, stools, tables, booths, windows, door, jukebox, neon sign, plants, menu board.
* Kitchen: stove, fryer, grill, ingredient bins, pass window, garnish bar, plates and utensils.
* Food: four dishes plus each ingredient, with stage variants (raw, cooked, plated).

**2D**
* Icons: 6 ingredients, 4 stations, 4 dishes, 5 portraits (currently baked from the 3D placeholders to `Generated/Icons`).
* UI skin: panels, buttons, stars, patience bars, ticket paper (currently SDF sprites made in code).
* Logo and app icon, splash screen.

**Audio**
* Music loops: a calm menu bed and the busy shift bed (the generated ones are placeholders), results sting.
* SFX (all currently synthesised; replace with recorded ones): order taken, hurry warning, customer happy/upset, tip jar, rush bell, critic sting, tap, add ingredient, sizzle, fry, ding, serve, tip coin, mistake, customer arrive, customer leave, event start and end, star reveal.
* Ambient: diner hum, rain, neon buzz.

**VFX**
* Steam, sizzle sparks, tip coins, star burst, ghost trail, photo flash (must respect the reduce-flashing setting).

---

## Accessibility and safety

* **Reduce flashing & motion** setting disables screen flashes, camera sway/shake and flicker. It is tested.
* Mistakes always show a plain-language reason. No hidden rules.
* The game collects no personal data and has no accounts. The only network use is Google Play Billing on Android (prices and purchases) and, if you enable it, the Google Mobile Ads SDK for the optional rewarded ad (see [Ads](#ads-optional-rewarded)), which collects what Google's SDK requires and asks for consent in regulated regions.
