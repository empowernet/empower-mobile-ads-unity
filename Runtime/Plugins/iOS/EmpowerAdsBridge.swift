//
//  EmpowerAdsBridge.swift
//  Unity bridge for EmpowerMobileAds iOS SDK
//
//  This Swift class performs all SDK interaction because most SDK types
//  (EMAManager, EMAConfiguration, EMAPrivacyMode, EMAPrivacyManager,
//  AdStatus, AdStatusDelegate) are not exposed to ObjC.
//  The companion .mm file provides thin extern "C" wrappers that call
//  into the @objc methods below.
//

import Foundation
import UIKit
@preconcurrency import EmpowerMobileAds

// ---------------------------------------------------------------------------
// MARK: - UnitySendMessage declaration
// ---------------------------------------------------------------------------
// Provided by UnityFramework at link time.
@_silgen_name("UnitySendMessage")
func UnitySendMessage(_ obj: UnsafePointer<CChar>,
                      _ method: UnsafePointer<CChar>,
                      _ msg: UnsafePointer<CChar>)

// ---------------------------------------------------------------------------
// MARK: - EmpowerAdsBridge
// ---------------------------------------------------------------------------
@objcMembers
public class EmpowerAdsBridge: NSObject {

    // MARK: Singleton

    @objc public static let shared = EmpowerAdsBridge()

    // MARK: Internal state

    private var adStatusHandler: EmpowerUnityAdStatusHandler?
    private var sdkReadyHandler: EmpowerUnitySdkReadyHandler?
    private var prerollDelegates: [String: EmpowerUnityPrerollDelegate] = [:]
    private var bannerContainers: [String: UIView] = [:]
    private var prerollViews: [String: UIView] = [:]

    /// Track current zone IDs for ad types whose SDK delegates don't include zoneId.
    /// Internal so the delegate classes can read them.
    var currentInterstitialZoneId: String = ""
    var currentRewardedZoneId: String = ""
    var currentAppOpenZoneId: String = ""

    private static let receiverObject = "EmpowerAdsCallbackReceiver"

    private override init() {
        super.init()
    }

    // MARK: - Helpers

    /// Convert native `AdStatus` to the camelCase string the C# `AdStatusExtensions.FromString` expects.
    /// The native SDK's `AdStatus.description` returns UPPERCASE ("READY", "SHOWN", etc.)
    /// which does NOT match the C# parser.
    static func statusString(_ status: AdStatus) -> String {
        switch status {
        case .undefined:       return "undefined"
        case .initializing:    return "initializing"
        case .ready:           return "ready"
        case .failed:          return "failed"
        case .willLeave:       return "willLeave"
        case .skipped:         return "skipped"
        case .shown:           return "shown"
        case .completePlaying: return "completePlaying"
        case .rewarded:        return "rewarded"
        case .clicked:         return "clicked"
        case .closed:          return "closed"
        case .impression:      return "impression"
        @unknown default:      return "undefined"
        }
    }

    /// Send a JSON dictionary back to C# via UnitySendMessage.
    /// The `"type"` key in the payload is used as the method name on the Unity
    /// callback receiver MonoBehaviour (e.g. "OnSdkReady", "OnBannerStatusChanged").
    static func sendToUnity(_ payload: [String: Any]) {
        guard let method = payload["type"] as? String else { return }
        guard let data = try? JSONSerialization.data(withJSONObject: payload, options: []),
              let json = String(data: data, encoding: .utf8) else {
            return
        }
        UnitySendMessage(receiverObject, method, json)
    }

    private func rootViewController() -> UIViewController? {
        // UnityGetGLViewController is resolved at link time from the .mm side;
        // we access it through the helper exposed by the .mm companion.
        // Instead, use UIApplication to get the root VC (works in Unity context).
        if let windowScene = UIApplication.shared.connectedScenes
            .compactMap({ $0 as? UIWindowScene }).first,
           let rootVC = windowScene.windows.first(where: { $0.isKeyWindow })?.rootViewController {
            return rootVC
        }
        // Fallback for older iOS
        return UIApplication.shared.windows.first?.rootViewController
    }

    private func unityView() -> UIView? {
        return rootViewController()?.view
    }

    // MARK: - Initialization

    @objc public func initialize(appAdIdentifier: String,
                                  debugMode: Bool,
                                  logLevel: String,
                                  privacyMode: String,
                                  variant: String) {
        DispatchQueue.main.async { [weak self] in
            guard let self = self else { return }

            let nativeLogLevel: LogLevel
            if debugMode {
                nativeLogLevel = .all
            } else {
                switch logLevel.lowercased() {
                case "all":     nativeLogLevel = .all
                case "error":   nativeLogLevel = .error
                case "warning": nativeLogLevel = .warning
                case "none":    nativeLogLevel = .none
                default:        nativeLogLevel = .normal
                }
            }

            let nativePrivacyMode: EMAPrivacyMode
            switch privacyMode.lowercased() {
            case "nonpersonalized": nativePrivacyMode = .nonPersonalized
            case "manual":          nativePrivacyMode = .manual
            default:                nativePrivacyMode = .automatic
            }

            let configuration = EMAConfiguration(
                appAdIdentifier: appAdIdentifier,
                variant: variant,
                logLevel: nativeLogLevel,
                privacyMode: nativePrivacyMode
            )

            // Create delegates before initializing
            self.adStatusHandler = EmpowerUnityAdStatusHandler()
            self.sdkReadyHandler = EmpowerUnitySdkReadyHandler()

            // Set the SDK ready delegate so we get notified when init completes
            EMAManager.shared.setSdkReadyDelegate(self.sdkReadyHandler)

            EMAManager.shared.initialize(configuration: configuration)
        }
    }

    @objc public func isSdkInitialized() -> Bool {
        var result = false
        if Thread.isMainThread {
            result = MainActor.assumeIsolated {
                EMAManager.shared.isSdkInitialized
            }
        } else {
            DispatchQueue.main.sync {
                result = MainActor.assumeIsolated {
                    EMAManager.shared.isSdkInitialized
                }
            }
        }
        return result
    }

    @objc public func shutdown() {
        DispatchQueue.main.async { [weak self] in
            self?.destroyAll()
            self?.adStatusHandler = nil
        }
    }

    // MARK: - Settings
    // EMASettings is main-actor isolated (native 9.7+); Unity calls these on the main thread, so the
    // hop is immediate in practice.

    @objc public func setAdsDisabled(_ disabled: Bool) {
        DispatchQueue.main.async { EMASettings.shared.isAdsDisabled = disabled }
    }

    @objc public func setNonPersonalizedAds(_ nonPersonalized: Bool) {
        // No-op on iOS. Privacy mode is set at initialization via EMAConfiguration.
    }

    @objc public func setDebugMode(_ enabled: Bool) {
        DispatchQueue.main.async { EMASettings.shared.debugMode = enabled }
    }

    @objc public func setLogLevel(_ level: String) {
        let nativeLogLevel: LogLevel
        switch level.lowercased() {
        case "all":     nativeLogLevel = .all
        case "error":   nativeLogLevel = .error
        case "warning": nativeLogLevel = .warning
        case "none":    nativeLogLevel = .none
        default:        nativeLogLevel = .normal
        }
        DispatchQueue.main.async { EMASettings.shared.logLevel = nativeLogLevel }
    }

    // MARK: - Consent & Privacy

    @objc public func requestConsent() {
        DispatchQueue.main.async { [weak self] in
            guard let vc = self?.rootViewController() else {
                EmpowerAdsBridge.sendToUnity([
                    "type": "OnConsentComplete",
                    "result": false
                ])
                return
            }
            EMAPrivacyManager.shared.showPrivacyOptionsForm(from: vc) { error in
                DispatchQueue.main.async {
                    EmpowerAdsBridge.sendToUnity([
                        "type": "OnConsentComplete",
                        "result": error == nil
                    ])
                }
            }
        }
    }

    @objc public func isPrivacyOptionsRequired() -> Bool {
        var result = false
        if Thread.isMainThread {
            result = MainActor.assumeIsolated {
                EMAPrivacyManager.shared.isPrivacyOptionsRequired
            }
        } else {
            DispatchQueue.main.sync {
                result = MainActor.assumeIsolated {
                    EMAPrivacyManager.shared.isPrivacyOptionsRequired
                }
            }
        }
        return result
    }

    @objc public func showPrivacyOptionsForm() {
        DispatchQueue.main.async { [weak self] in
            guard let vc = self?.rootViewController() else {
                EmpowerAdsBridge.sendToUnity([
                    "type": "OnPrivacyFormComplete",
                    "result": false
                ])
                return
            }
            EMAPrivacyManager.shared.showPrivacyOptionsForm(from: vc) { error in
                DispatchQueue.main.async {
                    EmpowerAdsBridge.sendToUnity([
                        "type": "OnPrivacyFormComplete",
                        "result": error == nil
                    ])
                }
            }
        }
    }

    // MARK: - Interstitial Ads

    @objc public func loadInterstitialAd(zoneId: String) {
        currentInterstitialZoneId = zoneId
        DispatchQueue.main.async { [weak self] in
            EMAManager.shared.loadInterstitialAd(
                zoneId: zoneId,
                delegate: self?.adStatusHandler
            )
        }
    }

    @objc public func showInterstitial(zoneId: String) {
        DispatchQueue.main.async { [weak self] in
            guard let vc = self?.rootViewController() else {
                return
            }
            EMAManager.shared.showInterstitial(zoneId: zoneId, from: vc)
        }
    }

    // MARK: - Rewarded Ads

    @objc public func loadRewardedAd(zoneId: String) {
        currentRewardedZoneId = zoneId
        DispatchQueue.main.async { [weak self] in
            EMAManager.shared.loadRewardedAd(
                zoneId: zoneId,
                delegate: self?.adStatusHandler
            )
        }
    }

    @objc public func showRewarded(zoneId: String) {
        showRewarded(zoneId: zoneId, customData: nil)
    }

    /// `customData` is sent with the server side reward callback of AdMob, Ad Manager and
    /// AppLovin MAX (`custom_data` / `{CUSTOM_DATA}`). `nil` or empty sends none.
    @objc public func showRewarded(zoneId: String, customData: String?) {
        DispatchQueue.main.async { [weak self] in
            guard let vc = self?.rootViewController() else {
                return
            }
            // The SDK reads a zone's SSV customData when the ad is shown. Written on every show,
            // so a show without customData does not send the previous show's.
            EMAManager.shared.setRewardedSSVCustomData(customData, zoneId: zoneId)
            EMAManager.shared.showRewarded(zoneId: zoneId, from: vc, onComplete: nil)
        }
    }

    // MARK: - App Open Ads

    @objc public func loadAppOpenAd(zoneId: String) {
        currentAppOpenZoneId = zoneId
        DispatchQueue.main.async { [weak self] in
            EMAManager.shared.loadAppOpen(
                zoneId: zoneId,
                delegate: self?.adStatusHandler
            )
        }
    }

    @objc public func showAppOpen(zoneId: String) {
        DispatchQueue.main.async { [weak self] in
            guard let vc = self?.rootViewController() else {
                return
            }
            EMAManager.shared.showAppOpen(zoneId: zoneId, from: vc, onComplete: nil)
        }
    }

    // MARK: - Banner Ads

    /// - Parameter position: Banner position on screen.
    ///   0=TopLeft, 1=TopCenter, 2=TopRight,
    ///   3=CenterLeft, 4=Centered, 5=CenterRight,
    ///   6=BottomLeft, 7=BottomCenter (default), 8=BottomRight
    @objc public func loadBannerAd(zoneId: String, width: Int, height: Int, position: Int) {
        DispatchQueue.main.async { [weak self] in
            guard let self = self else { return }

            // Destroy any existing banner for this zone
            self.destroyBanner(zoneId: zoneId)

            guard let unityView = self.unityView() else {
                return
            }

            // Determine banner dimensions
            let bannerWidth: CGFloat  = width  > 0 ? CGFloat(width)  : unityView.bounds.width
            let bannerHeight: CGFloat = height > 0 ? CGFloat(height) : 50.0

            let safeArea = unityView.safeAreaInsets
            let viewW = unityView.bounds.width
            let viewH = unityView.bounds.height

            // --- Horizontal origin ---
            let xOrigin: CGFloat
            switch position {
            case 0, 3, 6:          // Left
                xOrigin = safeArea.left
            case 2, 5, 8:          // Right
                xOrigin = viewW - bannerWidth - safeArea.right
            default:               // Center (1, 4, 7 and fallback)
                xOrigin = (viewW - bannerWidth) / 2.0
            }

            // --- Vertical origin ---
            let yOrigin: CGFloat
            switch position {
            case 0, 1, 2:          // Top
                yOrigin = safeArea.top
            case 3, 4, 5:          // Center
                yOrigin = (viewH - bannerHeight) / 2.0
            default:               // Bottom (6, 7, 8 and fallback)
                yOrigin = viewH - bannerHeight - safeArea.bottom
            }

            // --- Autoresizing mask ---
            var autoMask: UIView.AutoresizingMask = []
            switch position {
            case 0, 1, 2:   autoMask.insert(.flexibleBottomMargin)
            case 3, 4, 5:   autoMask.insert([.flexibleTopMargin, .flexibleBottomMargin])
            default:         autoMask.insert(.flexibleTopMargin)
            }
            switch position {
            case 0, 3, 6:   autoMask.insert(.flexibleRightMargin)
            case 2, 5, 8:   autoMask.insert(.flexibleLeftMargin)
            default:         autoMask.insert([.flexibleLeftMargin, .flexibleRightMargin])
            }

            let container = EmpowerBannerContainer(frame: CGRect(x: xOrigin, y: yOrigin,
                                                                 width: bannerWidth, height: bannerHeight))
            container.anchor = position <= 2 ? .top : (position <= 5 ? .center : .bottom)
            container.backgroundColor = .clear
            container.clipsToBounds = true
            container.autoresizingMask = autoMask

            unityView.addSubview(container)
            self.bannerContainers[zoneId] = container

            EMAManager.shared.loadBannerAd(
                zoneId: zoneId,
                container: container,
                delegate: self.adStatusHandler
            )
        }
    }

    @objc public func pauseBannerZone(_ zoneId: String) {
        DispatchQueue.main.async {
            EMAManager.shared.pauseBannerZone(zoneId: zoneId)
        }
    }

    @objc public func resumeBannerZone(_ zoneId: String) {
        DispatchQueue.main.async {
            EMAManager.shared.resumeBannerZone(zoneId: zoneId)
        }
    }

    @objc public func destroyBannerZone(_ zoneId: String) {
        DispatchQueue.main.async { [weak self] in
            self?.destroyBanner(zoneId: zoneId)
        }
    }

    private func destroyBanner(zoneId: String) {
        if let container = bannerContainers[zoneId] {
            container.removeFromSuperview()
            bannerContainers.removeValue(forKey: zoneId)
        }
    }

    // MARK: - Preroll Ads

    @objc public func loadPrerollAd(zoneId: String, contentUrl: String, muted: Bool) {
        DispatchQueue.main.async { [weak self] in
            guard let self = self else { return }

            // Destroy any existing preroll for this zone
            self.destroyPrerollInternal(zoneId: zoneId)

            guard let unityView = self.unityView() else {
                return
            }

            // Create a player view sized to fit the top portion of the screen (16:9 aspect)
            let viewWidth = unityView.bounds.width
            let viewHeight = viewWidth * (9.0 / 16.0)
            var yOrigin: CGFloat = 0.0

            // Account for safe area at the top (notch)
            let safeArea = unityView.safeAreaInsets
            yOrigin = safeArea.top

            let playerView = UIView(frame: CGRect(x: 0, y: yOrigin,
                                                   width: viewWidth, height: viewHeight))
            playerView.backgroundColor = .black
            playerView.clipsToBounds = true
            playerView.autoresizingMask = [.flexibleWidth, .flexibleBottomMargin]

            unityView.addSubview(playerView)
            self.prerollViews[zoneId] = playerView

            let prerollDelegate = EmpowerUnityPrerollDelegate(zoneId: zoneId)
            self.prerollDelegates[zoneId] = prerollDelegate

            EMAManager.shared.loadPrerollAd(
                zoneId: zoneId,
                playerView: playerView,
                muted: muted,
                delegate: prerollDelegate
            )
        }
    }

    @objc public func pausePreroll(_ zoneId: String) {
        DispatchQueue.main.async {
            EMAManager.shared.pausePreroll(zoneId: zoneId)
        }
    }

    @objc public func resumePreroll(_ zoneId: String) {
        DispatchQueue.main.async {
            EMAManager.shared.resumePreroll(zoneId: zoneId)
        }
    }

    @objc public func destroyPreroll(_ zoneId: String) {
        DispatchQueue.main.async { [weak self] in
            self?.destroyPrerollInternal(zoneId: zoneId)
        }
    }

    private func destroyPrerollInternal(zoneId: String) {
        if let view = prerollViews[zoneId] {
            view.removeFromSuperview()
            prerollViews.removeValue(forKey: zoneId)
        }
        prerollDelegates.removeValue(forKey: zoneId)
    }

    // MARK: - Cleanup

    private func destroyAll() {
        for zoneId in bannerContainers.keys {
            destroyBanner(zoneId: zoneId)
        }
        for zoneId in prerollViews.keys {
            destroyPrerollInternal(zoneId: zoneId)
        }
    }
}

// ---------------------------------------------------------------------------
// MARK: - EmpowerUnityAdStatusHandler
// ---------------------------------------------------------------------------

class EmpowerUnityAdStatusHandler: NSObject, AdStatusDelegate {

    func bannerStatusChanged(status: AdStatus, zoneId: String, adUnitId: String) {
        let s = EmpowerAdsBridge.statusString(status)
        DispatchQueue.main.async {
            EmpowerAdsBridge.sendToUnity([
                "type": "OnBannerStatusChanged",
                "status": s,
                "zoneId": zoneId,
                "adUnitId": adUnitId
            ])
        }
    }

    func empowerInterstitialStatusChanged(adStatus: AdStatus) {
        let s = EmpowerAdsBridge.statusString(adStatus)
        let zoneId = EmpowerAdsBridge.shared.currentInterstitialZoneId
        DispatchQueue.main.async {
            EmpowerAdsBridge.sendToUnity([
                "type": "OnInterstitialStatusChanged",
                "status": s,
                "zoneId": zoneId
            ])
        }
    }

    func rewardedStatusChanged(adStatus: AdStatus) {
        let s = EmpowerAdsBridge.statusString(adStatus)
        let zoneId = EmpowerAdsBridge.shared.currentRewardedZoneId
        DispatchQueue.main.async {
            EmpowerAdsBridge.sendToUnity([
                "type": "OnRewardedStatusChanged",
                "status": s,
                "zoneId": zoneId
            ])
        }
    }

    func empowerAppOpenStatusChanged(adStatus: AdStatus) {
        let s = EmpowerAdsBridge.statusString(adStatus)
        let zoneId = EmpowerAdsBridge.shared.currentAppOpenZoneId
        DispatchQueue.main.async {
            EmpowerAdsBridge.sendToUnity([
                "type": "OnAppOpenStatusChanged",
                "status": s,
                "zoneId": zoneId
            ])
        }
    }

    func prerollStatusChanged(adStatus: AdStatus) {
        let s = EmpowerAdsBridge.statusString(adStatus)
        DispatchQueue.main.async {
            EmpowerAdsBridge.sendToUnity([
                "type": "OnPrerollStatusChanged",
                "status": s
            ])
        }
    }
}

// ---------------------------------------------------------------------------
// MARK: - EmpowerUnitySdkReadyHandler
// ---------------------------------------------------------------------------

class EmpowerUnitySdkReadyHandler: NSObject, EMASdkReadyDelegate {

    func onReady() {
        EmpowerAdsBridge.sendToUnity(["type": "OnSdkReady"])
    }

    func onFailed(error: (any Error)?) {
        EmpowerAdsBridge.sendToUnity([
            "type": "OnSdkFailed",
            "error": error?.localizedDescription ?? "Unknown error"
        ])
    }
}

// ---------------------------------------------------------------------------
// MARK: - EmpowerUnityPrerollDelegate
// ---------------------------------------------------------------------------

class EmpowerUnityPrerollDelegate: NSObject, PrerollAdDelegate {

    private let zoneId: String

    init(zoneId: String) {
        self.zoneId = zoneId
        super.init()
    }

    func onAdReady() {
        EmpowerAdsBridge.sendToUnity([
            "type": "OnPrerollStatusChanged",
            "status": "ready",
            "zoneId": zoneId
        ])
    }

    func onAdStarted() {
        EmpowerAdsBridge.sendToUnity([
            "type": "OnPrerollEvent",
            "event": "started",
            "zoneId": zoneId,
            "error": ""
        ])
    }

    func onAdCompleted() {
        EmpowerAdsBridge.sendToUnity([
            "type": "OnPrerollEvent",
            "event": "completed",
            "zoneId": zoneId,
            "error": ""
        ])
    }

    func onAdSkipped() {
        EmpowerAdsBridge.sendToUnity([
            "type": "OnPrerollEvent",
            "event": "skipped",
            "zoneId": zoneId,
            "error": ""
        ])
    }

    func onAdFailed(error: String) {
        EmpowerAdsBridge.sendToUnity([
            "type": "OnPrerollStatusChanged",
            "status": "failed",
            "zoneId": zoneId
        ])
        EmpowerAdsBridge.sendToUnity([
            "type": "OnPrerollEvent",
            "event": "failed",
            "zoneId": zoneId,
            "error": error
        ])
    }

    func onAdClicked() {
        EmpowerAdsBridge.sendToUnity([
            "type": "OnPrerollStatusChanged",
            "status": "clicked",
            "zoneId": zoneId
        ])
    }
}

// ---------------------------------------------------------------------------
// MARK: - EmpowerBannerContainer
// ---------------------------------------------------------------------------
/// The banner container laid over the Unity view. It takes the height of the ad on display.
///
/// The SDK sizes the ad view to the creative it won (an adaptive banner is 61 pt tall on a
/// 393 pt wide iPhone, a native ad is the zone's `nativeSize`), but it resizes a container only
/// through Auto Layout constraints, and this one is placed by frame. At the fixed height Unity
/// passed (50 pt by default) an adaptive creative, which the SDK centers vertically, was cut at
/// the top and bottom, and a native ad was cut at the bottom. The container now follows the ad
/// view's height, keeping its top, center or bottom edge where its position put it.
final class EmpowerBannerContainer: UIView {
    enum Anchor { case top, center, bottom }
    var anchor: Anchor = .bottom

    override func didAddSubview(_ subview: UIView) {
        super.didAddSubview(subview)
        setNeedsLayout()
    }

    override func layoutSubviews() {
        super.layoutSubviews()
        // The ad view's frame *height*, not its maxY: an adaptive banner is centered, so in a
        // 50 pt container a 61 pt ad sits at y = -5.5.
        let content = subviews.filter { !$0.isHidden && $0.alpha > 0 }
        let height = content.reduce(CGFloat(0)) { max($0, $1.frame.height) }
        // No ad view yet, or torn down: keep the current height rather than collapse.
        guard height > 0, abs(height - frame.height) > 1 else { return }
        var f = frame
        switch anchor {
        case .top:    break
        case .center: f.origin.y += (f.height - height) / 2
        case .bottom: f.origin.y += f.height - height
        }
        f.size.height = height
        frame = f
    }
}
