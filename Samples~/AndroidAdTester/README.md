# Android Ad Tester

A self-contained test harness for exercising every Empower ad format on Android from on-screen
buttons, with a live event log. Use it to smoke-test the bridge end-to-end on a device or emulator.

## Setup

1. In **Package Manager → Empower Mobile Ads → Samples**, click **Import** next to *Android Ad Tester*.
2. Create an empty scene, add an empty GameObject, and attach **`EmpowerAdTester`** to it.
3. **Player Settings → Android**: set **Minimum API Level to 24+** and scripting backend to **IL2CPP**
   (ARM64). Ensure the External Dependency Manager resolves the native Android dependency
   (`net.empower.mobile.ads:empower-mobile-ads` and `empower-mobile-ads-mediation`) — see the package's `Editor/EmpowerAdsDependencies.xml`.
4. Declare a Google AdMob application ID (Google Mobile Ads refuses every ad request without one —
   "App ID missing (8)" in logcat). Enable **Player Settings → Publishing Settings → Custom Main
   Manifest** (this generates a valid `Assets/Plugins/Android/AndroidManifest.xml`; do NOT hand-write
   a minimal one — the file *replaces* Unity's manifest, so it must keep the Unity activity block),
   then add inside `<application>`, using Google's public **test** app id exactly as the native
   sample does:

   ```xml
   <meta-data
       android:name="com.google.android.gms.ads.APPLICATION_ID"
       android:value="ca-app-pub-3940256099942544~3347511713"/>
   ```
5. Build & Run on an Android device.

## Mock vs live

The **Mock** button (top of the SDK section) defaults to **ON**. While on, tapping **Initialize SDK**
registers the bundled `Resources/mock_appview_response.json` through the bridge, which serves an
appview of **Google AdMob test ad units** for the five zones below — so every format fills reliably,
independent of what the live backend currently serves. Toggle it **OFF before Initialize** to hit the
live Empower backend instead. (The toggle is locked once initialized.)

> Mock mode fakes only the *appview* (ad configuration). The actual test-ad requests still go to
> Google over the network, so a connection is required; it is not a fully offline mode.

## Using it

Tap **Initialize SDK** first and wait for `✅ SDK ready` in the log, then drive each format:

| Format       | Actions                                  |
|--------------|------------------------------------------|
| Banner       | Load Top / Load Bottom / Pause / Resume / Destroy |
| Preroll      | Load (plays before a sample video) / Pause / Resume / Destroy |
| Interstitial | Load / Show                              |
| Rewarded     | Load / Show (grants coins only on the `Rewarded` status) |
| App Open     | Load / Show                              |

> The preroll video renders in a native, full-width 16:9 overlay centered on the screen. Unity
> buttons under that strip can't be tapped while it exists — the Preroll section sits near the top
> of the tester precisely so its Pause/Resume/Destroy stay reachable. Tap **Destroy** to remove the
> overlay when done.

Every SDK callback is appended to the on-screen **Event log** (newest first) and mirrored to
`Debug.Log` / logcat under the tag `EmpowerAdTester`.

## Zone IDs

The app identifier (`test_android`) and zone IDs are Empower's **live test placement**, served by the
backend, so the harness shows real ads out of the box:

| Format       | Zone     |
|--------------|----------|
| Banner       | `159316` |
| Interstitial | `159318` |
| Rewarded     | `159319` |
| App Open     | `161465` |
| Preroll      | `159320` |

> For production testing, replace these constants at the top of `EmpowerAdTester.cs` with your own
> account's app identifier and zone IDs (from the Empower dashboard). With **Mock ON** these same zone
> IDs are defined in `Resources/mock_appview_response.json` (so the toggle just swaps the appview
> source); if you change the constants, mirror them in that JSON to keep mock mode working.
