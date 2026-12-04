# App Privacy ("nutrition label") answers for App Store Connect

App Store Connect > your app > **App Privacy**. Apple asks about everything the app **and the SDKs inside it** collect. This is the
honest picture of this game as built, with Google Mobile Ads for the optional rewarded ad.

**The game itself:** no accounts, no analytics, no tracking code of ours, progress stays on the device.

**Google Mobile Ads SDK:** Google publishes exactly what it collects and how to declare it. Use their current table, because it changes
between SDK versions: https://developers.google.com/admob/ios/privacy/data-disclosure (SDK 11.x / the plugin version in this project).
As of the plugin used here, Google lists data such as: **Device ID**, **Coarse location**, **Product interaction**, **Advertising data**,
**Crash data**, **Performance data** and **Other diagnostic data**, used for **third-party advertising**, **analytics** and
**app functionality**. Declare every row on that page for the SDK version you ship.

Notes that depend on your choices:
* **"Do you or your third-party partners use data for tracking?"** The game never shows Apple's App Tracking Transparency prompt, so the
  advertising identifier (IDFA) is not available to the SDK. Whether you answer "tracking: yes" for the other data is a legal judgement
  about Apple's definition of tracking; if unsure, ask Apple's guidance or a lawyer, and answer the way Google's page tells you for ads.
* If you later ask for personalised ads you must add `NSUserTrackingUsageDescription` and the ATT prompt, and update this label.
* **Purchases:** Apple handles payment. You do not collect payment info, so do not declare it. Your own server stores nothing.
* Link the label to the same facts as `privacy-policy.md`. They must agree.

Never copy a label from another app; Apple can reject or pull an update if the label does not match what the SDK does.
