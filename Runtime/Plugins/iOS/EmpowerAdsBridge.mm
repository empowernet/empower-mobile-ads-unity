//
//  EmpowerAdsBridge.mm
//  Unity bridge for EmpowerMobileAds iOS SDK
//
//  Thin extern "C" wrapper — each function delegates to the Swift
//  EmpowerAdsBridge singleton via the generated bridging header.
//  All SDK interaction happens in EmpowerAdsBridge.swift.
//

#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>

// Import the Swift bridging header.
// In a Unity-generated Xcode project the product module is "UnityFramework".
#if __has_include("UnityFramework-Swift.h")
    #import "UnityFramework-Swift.h"
#elif __has_include("UnityFramework/UnityFramework-Swift.h")
    #import "UnityFramework/UnityFramework-Swift.h"
#elif __has_include("ProductName-Swift.h")
    #import "ProductName-Swift.h"
#else
    // Fallback: the Xcode project may use a different product module name.
    // Update the import to match your build configuration.
    #error "Unable to find the generated Swift header. Update this import."
#endif

// ---------------------------------------------------------------------------
// Utility: NSString from C string
// ---------------------------------------------------------------------------
static NSString* _Nonnull NSStringFromCString(const char* _Nullable cStr) {
    if (cStr == NULL) return @"";
    return [NSString stringWithUTF8String:cStr];
}

// ---------------------------------------------------------------------------
// Extern "C" bridge functions
// ---------------------------------------------------------------------------
extern "C" {

// ===== Initialization =====================================================

void _EmpowerAds_Initialize(const char* appAdIdentifier,
                             bool        debugMode,
                             const char* logLevel,
                             const char* privacyMode,
                             const char* variant) {
    [[EmpowerAdsBridge shared] initializeWithAppAdIdentifier:NSStringFromCString(appAdIdentifier)
                                                   debugMode:debugMode
                                                    logLevel:NSStringFromCString(logLevel)
                                                 privacyMode:NSStringFromCString(privacyMode)
                                                     variant:NSStringFromCString(variant)];
}

bool _EmpowerAds_IsSdkInitialized(void) {
    return [[EmpowerAdsBridge shared] isSdkInitialized];
}

void _EmpowerAds_Shutdown(void) {
    [[EmpowerAdsBridge shared] shutdown];
}

// ===== Settings (no-ops on iOS -- configured at init time) ================

void _EmpowerAds_SetAdsDisabled(bool disabled) {
    [[EmpowerAdsBridge shared] setAdsDisabled:disabled];
}

void _EmpowerAds_SetNonPersonalizedAds(bool nonPersonalized) {
    [[EmpowerAdsBridge shared] setNonPersonalizedAds:nonPersonalized];
}

void _EmpowerAds_SetDebugMode(bool enabled) {
    [[EmpowerAdsBridge shared] setDebugMode:enabled];
}

void _EmpowerAds_SetLogLevel(const char* level) {
    [[EmpowerAdsBridge shared] setLogLevel:NSStringFromCString(level)];
}

// ===== Consent & Privacy ==================================================

void _EmpowerAds_RequestConsent(void) {
    [[EmpowerAdsBridge shared] requestConsent];
}

bool _EmpowerAds_IsPrivacyOptionsRequired(void) {
    return [[EmpowerAdsBridge shared] isPrivacyOptionsRequired];
}

void _EmpowerAds_ShowPrivacyOptionsForm(void) {
    [[EmpowerAdsBridge shared] showPrivacyOptionsForm];
}

// ===== Interstitial Ads ===================================================

void _EmpowerAds_LoadInterstitialAd(const char* zoneId) {
    [[EmpowerAdsBridge shared] loadInterstitialAdWithZoneId:NSStringFromCString(zoneId)];
}

void _EmpowerAds_ShowInterstitial(const char* zoneId) {
    [[EmpowerAdsBridge shared] showInterstitialWithZoneId:NSStringFromCString(zoneId)];
}

// ===== Rewarded Ads =======================================================

void _EmpowerAds_LoadRewardedAd(const char* zoneId) {
    [[EmpowerAdsBridge shared] loadRewardedAdWithZoneId:NSStringFromCString(zoneId)];
}

void _EmpowerAds_ShowRewarded(const char* zoneId) {
    [[EmpowerAdsBridge shared] showRewardedWithZoneId:NSStringFromCString(zoneId)];
}

void _EmpowerAds_ShowRewardedWithCustomData(const char* zoneId, const char* customData) {
    [[EmpowerAdsBridge shared] showRewardedWithZoneId:NSStringFromCString(zoneId)
                                           customData:NSStringFromCString(customData)];
}

// ===== App Open Ads =======================================================

void _EmpowerAds_LoadAppOpenAd(const char* zoneId) {
    [[EmpowerAdsBridge shared] loadAppOpenAdWithZoneId:NSStringFromCString(zoneId)];
}

void _EmpowerAds_ShowAppOpen(const char* zoneId) {
    [[EmpowerAdsBridge shared] showAppOpenWithZoneId:NSStringFromCString(zoneId)];
}

// ===== Banner Ads =========================================================

void _EmpowerAds_LoadBannerAd(const char* zoneId, int width, int height, int position) {
    [[EmpowerAdsBridge shared] loadBannerAdWithZoneId:NSStringFromCString(zoneId)
                                                width:width
                                               height:height
                                            position:position];
}

void _EmpowerAds_PauseBannerZone(const char* zoneId) {
    [[EmpowerAdsBridge shared] pauseBannerZone:NSStringFromCString(zoneId)];
}

void _EmpowerAds_ResumeBannerZone(const char* zoneId) {
    [[EmpowerAdsBridge shared] resumeBannerZone:NSStringFromCString(zoneId)];
}

void _EmpowerAds_DestroyBannerZone(const char* zoneId) {
    [[EmpowerAdsBridge shared] destroyBannerZone:NSStringFromCString(zoneId)];
}

// ===== Preroll Ads ========================================================

void _EmpowerAds_LoadPrerollAd(const char* zoneId, const char* contentUrl, bool muted) {
    [[EmpowerAdsBridge shared] loadPrerollAdWithZoneId:NSStringFromCString(zoneId)
                                            contentUrl:NSStringFromCString(contentUrl)
                                                 muted:muted];
}

void _EmpowerAds_PausePreroll(const char* zoneId) {
    [[EmpowerAdsBridge shared] pausePreroll:NSStringFromCString(zoneId)];
}

void _EmpowerAds_ResumePreroll(const char* zoneId) {
    [[EmpowerAdsBridge shared] resumePreroll:NSStringFromCString(zoneId)];
}

void _EmpowerAds_DestroyPreroll(const char* zoneId) {
    [[EmpowerAdsBridge shared] destroyPreroll:NSStringFromCString(zoneId)];
}

} // extern "C"
