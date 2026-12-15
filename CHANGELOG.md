# Changelog

## [1.2.7] - 2026-12-15

### Fixed (Android)
- When a full screen ad is still on screen, `EmpowerAds.ShowInterstitial`, `EmpowerAds.ShowRewarded` and `EmpowerAds.ShowAppOpen` report `Closed` without showing and keep the loaded ad. This happens for example when the game shows an app open ad as soon as it comes back from a rewarded ad. Before, the second ad failed to show and the loaded ad was thrown away.

### Changed (Android)
- Upgraded the native Android SDK from 5.12.2 to 5.12.3.

## [1.2.6] - 2026-12-15

### Fixed (iOS)
- Without the External Dependency Manager, the Podfile the package writes now asks for the native iOS SDK this release needs. Before, it still asked for `~> 9.9.0`, so it never required the 9.9.8 that 1.2.5 depends on.

### Changed (iOS)
- Upgraded the native iOS SDK from 9.9.8 to 9.9.10 (`~> 9.9.10`). No code change is needed in your game. Run **Assets > External Dependency Manager > iOS Resolver > Install Cocoapods**, or `pod update EmpowerMobileAds` in the exported Xcode project.
- Personalized Google ads come back in the same session once the user allows tracking. Before, the first launch after an install sent every AdMob and Ad Manager request as non-personalized until the app closed, even after the user allowed tracking.
- AppLovin under an AdMob or Ad Manager ad unit is ready within a second of the start. Before, Google often gave it up after 30 seconds, and AppLovin was missing from Ad Manager waterfalls for that session. AppLovin now always starts with Empower's key.
- AdMob and Ad Manager mediation networks (DT Exchange, InMobi, Liftoff, Meta, Mintegral, Pangle, Unity) are started even when AppLovin MAX's Google adapter starts Google first.

## [1.2.5] - 2026-12-15

### Added
- `EmpowerAds.ShowRewarded` takes an optional `customData`. It is sent with the server side reward callback of AdMob, Ad Manager and AppLovin MAX, as `custom_data` or `{CUSTOM_DATA}`. A show without it sends none. Keep `&` and `+` out of it: AppLovin MAX does not escape them, so a `&` cuts the value and a `+` arrives as a space. Separate fields with `:` or `|`.

### Changed (iOS)
- Upgraded the native iOS SDK to 9.9.8 (`~> 9.9.8`), which adds the server side verification `customData`.

### Changed (Android)
- Upgraded the native Android SDK from 5.9.19 to 5.12.2.
- AdMob and Ad Manager can now mediate AppLovin and DT Exchange too. AppLovin under an AdMob or Ad Manager ad unit and AppLovin MAX zones work side by side in the same app.
- Native ads can take a separate size for video when the server sends one for the zone, and the SDK's own native layout is rearranged with the AdChoices icon in the top left corner.
- The SDK now reports app version 57 to Empower, so your zones can get the settings made for this version.

## [1.2.4] - 2026-11-28

### Fixed (Android)
- A centered banner sits in the middle of the screen on phones with a camera cutout on one side, such as landscape games. Before, it was pushed sideways by the cutout and a full width banner ran off the edge of the screen.
- A banner from AppLovin MAX keeps the width you give it. Before, it always spread across the whole screen.
- On tablets a banner from AppLovin MAX with a phone width such as 320 shows a 728 wide leaderboard when the screen has room.

### Changed (Android)
- Upgraded the native Android SDK from 5.9.17 to 5.9.19.

## [1.2.3] - 2026-11-27

### Fixed (iOS)
- Your AdMob app ID reaches the iOS build. Set it in **Project Settings > Empower Mobile Ads > AdMob App ID**. Package updates keep it.

### Changed (iOS)
- Upgraded the native iOS SDK from 9.8.11 to 9.9.0.

## [1.2.2] - 2026-11-26

### Added
- The package is available from OpenUPM and from its public GitHub repository. See the README for the install steps.

### Changed
- The documentation lives at [developers.empower.net](https://developers.empower.net/docs/empower-mobile-ads-unity-sdk/unity/getting-started/). The Package Manager links to it.
- The native Android SDK stays at 5.9.17.

## [1.2.1] - 2026-11-26

### Changed (Android)
- Upgraded the native Android SDK from 5.9.16 to 5.9.17. Native ads in boxes of 200dp and taller are shown in their final arrangement from the first frame.

### Fixed (Android)
- A video inside a banner or native ad plays. Before, it stayed black in the Unity player. This works with both the Activity and the GameActivity entry point.

## [1.2.0] - 2026-11-26

### Requirements (Android)
- Unity 6000.0.45f1 or newer, or 6000.1 or newer. On an older editor the Android build stops with an error that names the required version.
- Minimum API Level 24 (Android 7.0), up from 21.
- Target API Level 35 or higher, or "Automatic (highest installed)" with API 35 or higher installed.

### Changed (Android)
- Upgraded the native Android SDK from 5.7.28 to 5.9.16. Highlights, with no change needed in your game:
  - Zones can be preloaded, so the first ad shows at once. Empower turns this on for each zone.
  - Banners are kept across scenes.
  - Banner zones can serve native ads.
  - A status listener hears `Failed` once, when a zone has really given up.
  - `OnSdkReady` can follow `OnSdkFailed`, because the SDK keeps trying to start.
  - Several memory leaks and crashes are fixed.
- The package adds the Empower mediation bundle with the AppLovin MAX and Google adapters. You no longer add adapters yourself.
- `PauseBannerZone` also stops the refresh of the zone. `ResumeBannerZone` starts it again.
- A banner is placed inside the safe area, clear of the status bar, the navigation bar and the display cutout.
- A banner container takes the height of the ad on display. `height` is now the smallest height of the container.
- `PrivacyMode.Automatic` runs the consent flow before the SDK starts.

### Added (Android)
- `EmpowerAds.OnAdRevenuePaid` reports the revenue of every paid impression as an `EmpowerAdRevenue`. Forward it to your analytics or attribution SDK.
- A `LoadBannerAd` overload takes `customParameters` for Google banner targeting.
- **Validate Setup** checks the Unity version and the minimum API level.
- A build with **Minify** on keeps the package's Android bridge.

### Fixed (Android)
- The `Rewarded` status reaches the game.
- Banners load with the **Activity** entry point as well as **GameActivity**.
- Builds with EDM4U no longer fail with "requires core library desugaring to be enabled".

## [1.1.2] - 2026-11-24

### Changed (iOS)
- Upgraded the native iOS SDK to `~> 9.8.11`. Re-resolve your iOS dependencies and run `pod update EmpowerMobileAds` in the exported Xcode project.

### Fixed (iOS)
- Unity 6 iOS builds compile again. The game's own minimum iOS version is kept.
- A banner takes the height of the ad on display.
- A game without EDM4U gets the same native SDK version as a game with it.

## [1.1.1] - 2026-08-09

### Changed (iOS)
- Upgraded the native iOS SDK to `~> 9.6.3`.

## [1.0.0] - 2026-06-18

### Added
- Banner, interstitial, rewarded, app open and preroll ads.
- GDPR privacy and consent management.
- Android Ad Tester sample for trying every ad format on a device.
