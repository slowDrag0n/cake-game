using System;
using System.Collections.Generic;
using Firebase.Analytics;
using GoogleMobileAds.Api;
using GR.Debugger;
using GR.Essectials;
using GR.UserEventsTracker;
using SolarEngine;

namespace GR.Monetization.AdsManagement
{
    public static class RevenueManager
    {
        public static void ReportRevenue_Admob(AdValue admobAd, AdmobImpressionData data)
        {
            double revenue = (admobAd.Value / 1000000f);

            // EventsTracker.Instance.TrackAdImpressionStatus(AdsImpressionStatusType.Complete, data.adType, revenue, "Simple_Admob", data.adUnit);

            //if (AdsManager.Instance.adsSettings.paidEventsSDKs.HasFlag(PaidEventsSDKs.Firebase))
            {
                if (FirebaseManager.hasInitialized)
                {
                    var impressionParameters = new[]
                    {
                        new Parameter("ad_platform", "Admob"),
                        new Parameter("ad_source", "Simple Admob"),
                        new Parameter("ad_unit_name", data.adUnit),
                        new Parameter("ad_format", $"Admob_{data.adType}"),
                        new Parameter("value", revenue),
                        new Parameter("currency", admobAd.CurrencyCode),
                    };

                    FirebaseAnalytics.LogEvent("ad_impression", impressionParameters);
                    EventsTracker.Instance.TrackCustomAdImpressionEvent(revenue, admobAd.CurrencyCode);
                    EventsTracker.Instance.TrackImpressionForRevenue(revenue);
                    GR_Debugger.LogDebug("Ad" + impressionParameters);
                }
            }


            //if (AdsManager.Instance.adsSettings.paidEventsSDKs.HasFlag(PaidEventsSDKs.None))
            //{
            //    PS_Extensions.LogError("No SDK was selected to send Ads Paid Events");
            //}
        }

        public static void ReportRevenue_Applovin(MaxSdkBase.AdInfo maxAd, AdType adType)
        {
            var revenue = maxAd.Revenue;

            // EventsTracker.Instance.TrackAdImpressionStatus(AdsImpressionStatusType.Complete, adType,
            // revenue, maxAd.NetworkName, maxAd.AdUnitIdentifier);

            // if (AdsManager.Instance.adsSettings.paidEventsSDKs.HasFlag(PaidEventsSDKs.Firebase))
            {
                if (FirebaseManager.hasInitialized)
                {
                    var impressionParameters = new[]
                    {
                        new Parameter("ad_platform", "AppLovin"),
                        new Parameter("ad_source", maxAd.NetworkName),
                        new Parameter("ad_unit_name", maxAd.AdUnitIdentifier),
                        new Parameter("ad_format", $"Applovin_{adType}"),
                        new Parameter("value", revenue),
                        new Parameter("currency", "USD"),
                    };

                    FirebaseAnalytics.LogEvent("ad_impression", impressionParameters);
                    EventsTracker.Instance.TrackCustomAdImpressionEvent(revenue, "USD");
                    EventsTracker.Instance.TrackImpressionForRevenue(revenue);
                    GR_Debugger.LogDebug("Ad" + impressionParameters);

                }
            }


            //if (AdsManager.Instance.adsSettings.paidEventsSDKs.HasFlag(PaidEventsSDKs.None))
            //{
            //    PS_Extensions.LogError("No SDK was selected to send Ads Paid Events");
            //}
        }



        public static void ReportRevenue_Applovin_SE(MaxSdkBase.AdInfo maxAd, SEAdType format)
        {
            if (!EventsTracker.Instance.SolarEngineInitialized)
            {
                return;
            }
            //  if (AdsManager.Instance.adsSettings.paidEventsSDKs.HasFlag(PaidEventsSDKs.SolarEngine))
            // {

            ImpressionAttributes impressionAttributes = new ImpressionAttributes();
            impressionAttributes.ad_platform = maxAd.NetworkName;
            impressionAttributes.ad_id = maxAd.AdUnitIdentifier;
            impressionAttributes.ad_type = (int)format;
            impressionAttributes.currency_type = "USD";
            impressionAttributes.ad_ecpm = maxAd.Revenue * 1000.00;
            impressionAttributes.mediation_platform = "max";
            impressionAttributes.is_rendered = true;
            Analytics.trackAdImpression(impressionAttributes);
            //  }
        }

        public static void ReportRevenue_AdMob_SE(AdValue admobAd, SEAdType format, AdmobImpressionData data)
        {
            if (!EventsTracker.Instance.SolarEngineInitialized)
            {
                return;
            }
            //if (AdsManager.Instance.adsSettings.paidEventsSDKs.HasFlag(PaidEventsSDKs.SolarEngine))
            //{
            ImpressionAttributes impressionAttributes = new ImpressionAttributes();
            impressionAttributes.ad_platform = "admob";
            impressionAttributes.ad_id = data.adUnit;
            impressionAttributes.ad_type = (int)format;
            impressionAttributes.currency_type = admobAd.CurrencyCode;
            impressionAttributes.ad_ecpm = admobAd.Value / 1000.00;
            impressionAttributes.mediation_platform = "admob";
            impressionAttributes.is_rendered = true;
            Analytics.trackAdImpression(impressionAttributes);
            // }

        }


        public static void ReportInappPurchasedEvent(string Product_Name, string Product_id, string Product_CurrencyType,
                                                        PayStatus Status, double Product_Amount)
        {
            if (FirebaseManager.hasInitialized && IsInstalledFromTrustedStore())
            {
                if (Status == (PayStatus)1 && FirebaseManager.hasInitialized)
                {
                    var purchaseParameters = new[]
                    {
                    new Parameter( "product_name", Product_Name),

                    new Parameter( "product_id", Product_id),

                    new Parameter( FirebaseAnalytics.ParameterValue, Product_Amount),

                    new Parameter( FirebaseAnalytics.ParameterCurrency,Product_CurrencyType),

                    new Parameter( "quantity", 1L)
                };

                    FirebaseAnalytics.LogEvent("in_app_purchase", purchaseParameters);

                    GR_Debugger.LogDebug(
                    $"Firebase IAP Purchase => " +
                    $"{Product_id} | " +
                    $"{Product_Amount} {Product_CurrencyType}");
                }
            }

           
                ProductsAttributes productsAttributes = new()
                {
                    product_name = Product_Name,
                    product_id = Product_id,
                    currency_type = Product_CurrencyType,
                    paystatus = Status, // 1 means success, 2 means fail
                    pay_amount = Product_Amount
                };
                Analytics.trackPurchase(productsAttributes);
            //Analytics.trackIAP(productsAttributes);
        }

        // The only installer accepted as a genuine install: Google Play Store.
        private const string GooglePlayStoreInstaller = "com.android.vending";

        private static bool? _isTrustedInstallCache;

        /// <summary>
        /// Returns true only when the app was installed from the Google Play Store.
        /// Sideloaded / modded builds return false so their purchase events are not reported.
        /// Always true in the Editor and on non-Android platforms.
        /// </summary>
        public static bool IsInstalledFromTrustedStore()
        {
            if (_isTrustedInstallCache.HasValue)
                return _isTrustedInstallCache.Value;

#if UNITY_ANDROID && !UNITY_EDITOR
            string installer = GetAndroidInstallerPackageName();
            _isTrustedInstallCache = installer == GooglePlayStoreInstaller;
            GR_Debugger.LogDebug($"Install source => {(string.IsNullOrEmpty(installer) ? "unknown" : installer)} | trusted: {_isTrustedInstallCache.Value}");
#else
            _isTrustedInstallCache = true;
#endif
            return _isTrustedInstallCache.Value;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static string GetAndroidInstallerPackageName()
        {
            try
            {
                using var unityPlayer = new UnityEngine.AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<UnityEngine.AndroidJavaObject>("currentActivity");
                using var packageManager = activity.Call<UnityEngine.AndroidJavaObject>("getPackageManager");
                using var buildVersion = new UnityEngine.AndroidJavaClass("android.os.Build$VERSION");

                string packageName = activity.Call<string>("getPackageName");
                int sdkInt = buildVersion.GetStatic<int>("SDK_INT");

                if (sdkInt >= 30)
                {
                    using var sourceInfo = packageManager.Call<UnityEngine.AndroidJavaObject>("getInstallSourceInfo", packageName);
                    return sourceInfo?.Call<string>("getInstallingPackageName");
                }

                return packageManager.Call<string>("getInstallerPackageName", packageName);
            }
            catch (Exception e)
            {
                GR_Debugger.LogDebug($"Failed to read install source: {e.Message}");
                return null;
            }
        }
#endif
    }
}