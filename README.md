# Empower Mobile Ads for Unity

Show banner, interstitial, rewarded, app open and preroll ads in your Unity game with Empower's built in mediation.

An Empower account is required. Contact your Empower account manager for your app identifier and zone ids.

## Requirements

- Unity 6000.0.45f1 or newer, or 6000.1 or newer
- Android Minimum API Level 24 and Target API Level 35 or higher
- iOS 13.0 or higher

## Installation

### OpenUPM

```bash
openupm add net.empower.mobile.ads
```

Or add the registry to `Packages/manifest.json` yourself:

```json
{
  "scopedRegistries": [
    {
      "name": "package.openupm.com",
      "url": "https://package.openupm.com",
      "scopes": ["net.empower.mobile.ads"]
    }
  ],
  "dependencies": {
    "net.empower.mobile.ads": "1.2.4"
  }
}
```

### Git URL

Open **Window > Package Manager**, click **+**, choose **Add package from git URL...** and enter:

```
https://github.com/empowernet/empower-mobile-ads-unity.git#v1.2.4
```

## Documentation

The setup guide and the API for every ad format are at [developers.empower.net](https://developers.empower.net/docs/empower-mobile-ads-unity-sdk/unity/getting-started/).

## License

MIT. See [LICENSE.md](LICENSE.md).
