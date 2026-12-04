# App Store Connect: text to paste (English)

Fields in `[BRACKETS]` are yours to fill in. Character limits are Apple's; every text below is within them.

## App information
| Field | Value |
|---|---|
| Name (max 30) | Odd Order: Midnight Diner |
| Subtitle (max 30) | Serve strange guests all night |
| Bundle ID | `com.oddordergames.midnightdiner` (must match Unity > Player Settings; create it in Certificates, Identifiers & Profiles) |
| SKU | `oddorder-midnight-diner-ios` (any unique text, never shown) |
| Primary category | Games > Simulation |
| Secondary category | Games > Casual |
| Content rights | "Does your app contain, show, or access third-party content?" > No (everything is original and generated in code) |

## Version information
**Promotional text (max 170, editable without a new review)**
`One tiny diner, one very strange night. Read the order, cook it in the right order and serve the right guest before their patience runs out.`

**Description (max 4000)**
```
Welcome to the diner that is only open after midnight.

Your guests are an alien tourist, a raccoon in a hurry, a food critic, an influencer and a very polite ghost. Each has a favourite dish, a different amount of patience and their own way of telling you what went wrong.

HOW IT PLAYS
- Read the order on the ticket.
- Tap the ingredients and cooking stations in the right order.
- Serve the right guest before their patience runs out.
- Perfect orders earn bigger tips. Slow or sloppy service earns less, and the game always tells you why.

SURPRISES, ALWAYS EXPLAINED
Every shift can throw a surprise at you, and each one is explained on screen before and while it affects you: a food critic who watches every plate, a bus of guests arriving at once, a power flicker, a raccoon raid, a photo request, a mixed-up delivery.

PLAY IT YOUR WAY
- Shift 1, "Quiet Night", is free.
- "Midnight Rush" and "Full Moon Frenzy" are two optional, separate one-time purchases. No subscriptions, no accounts.
- Tips, stars and scores are always earned by cooking well. Nothing can be bought to win.
- Optional ad: after a shift that ended below three stars you can watch one short video to replay it with a small head start. It is never forced and never appears during a shift.
- Separate music and sound volume, plus a "reduce flashing and motion" setting.

Your progress is saved on your device. No account needed.
```

**Keywords (max 100, comma-separated, no spaces after commas)**
`diner,restaurant,cooking,chef,tycoon,quirky,night,time management,food,casual,orders,customers,cozy`

**What's new (first release)**
`First release. Welcome to Odd Order: Midnight Diner.`

**Copyright** `© [YEAR] [YOUR NAME OR COMPANY]`

## URLs (all three are required, and the privacy URL must be reachable)
* Support URL: `[A PAGE OR EMAIL FORM YOU CONTROL]`
* Privacy Policy URL: `[WHERE YOU HOST privacy-policy.md]` (a free GitHub Pages page or any website is fine)
* Marketing URL: optional

## Screenshots
`screenshots/` holds five **1290 x 2796** PNGs (the 6.9-inch iPhone size; Apple scales them down for smaller iPhones). They come from the
real game running in the Unity editor on a tall phone-shaped screen, not from mock-ups. Re-take them on a real iPhone or TestFlight
build before you submit if you want the exact look of the final build.

## In-App Purchases (App Store Connect > Monetization > In-App Purchases > "+")
Both are **Non-Consumable**. The Product ID cannot be changed after you create it.

| Reference name | Product ID | Display name (max 30) | Description (max 45) |
|---|---|---|---|
| Midnight Rush | `shift_midnight_rush` | Midnight Rush | Unlock the Midnight Rush shift forever. |
| Full Moon Frenzy | `shift_full_moon_frenzy` | Full Moon Frenzy | Unlock the Full Moon Frenzy shift forever. |

Each also needs a price (your choice), "Cleared for Sale", and a **review screenshot** of the in-game shop (take it on TestFlight:
Start a shift > ALL SHIFTS shows the product with the real price). Add both products to the app version before you submit.

## App Review notes (paste into "Notes")
```
No sign-in is needed. Everything is available from the first screen.

In-app purchases: tap START A SHIFT, then ALL SHIFTS. "Midnight Rush" and "Full Moon Frenzy" are separate non-consumable
purchases that unlock one extra shift each. "Restore Purchases" is on the same screen. Shift 1 is free.

Ads: the only ad is an optional rewarded video, offered on the results screen after a shift that ended below three stars
("Optional ad: head start"). It is never shown during play, and the reward (+8 reputation on a replay) is only given if the
video is completed. Skipping or an ad that fails to load gives nothing and costs nothing.

The game does not ask for App Tracking Transparency; ads use Google's consent form (UMP) where required.
```

## Age rating (questionnaire in App Store Connect)
Answer honestly in the current questionnaire. For this game that means: no violence, no sexual content, no profanity, no horror,
no gambling or simulated gambling, no loot boxes, no user-generated content, no unrestricted web access. "In-app purchases": yes.
Ads: yes (rewarded video by Google AdMob). The expected result is a low rating (4+); the questionnaire decides, not this file.
