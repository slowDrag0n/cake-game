using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Firebase.Analytics;
using GR.Monetization.AdsManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace GR.Essectials
{
    public static class GR_Extensions
    {
        // Cache internet reachability to avoid repeated JNI calls into Android's
        // ConnectivityManager, which deliver callbacks on the main thread and can
        // block it when SDK background threads hold Java monitors.
        private static bool _cachedInternetAvailable;
        private static float _internetCacheTime = -10f;
        private const float InternetCacheInterval = 3f;

        public static bool InternetAvailable
        {
            get
            {
                if (UnityEditor)
                    return true;

                float now = Time.realtimeSinceStartup;
                if (now - _internetCacheTime >= InternetCacheInterval)
                {
                    _cachedInternetAvailable = Application.internetReachability != NetworkReachability.NotReachable;
                    _internetCacheTime = now;
                }
                return _cachedInternetAvailable;
            }
        }


        internal static bool AdsRemoved
        {
            get => PlayerPrefs.GetInt("AdsRemoved", 0) is 1;
            set
            {
                AdsManager.AdsRemoved = value;
                PlayerPrefs.SetInt("AdsRemoved", value ? 1 : 0);
            }
        }

        public static string GetAdmobTestID(AdType type)
        {
#if UNITY_ANDROID
            switch (type)
            {
                case AdType.Banner:
                    return "ca-app-pub-3940256099942544/6300978111";
                case AdType.Mrec:
                    return "ca-app-pub-3940256099942544/6300978111";
                case AdType.Interstitial:
                    return "ca-app-pub-3940256099942544/1033173712";
                case AdType.Rewarded:
                    return "ca-app-pub-3940256099942544/5224354917";
                case AdType.AppOpen:
                    return "ca-app-pub-3940256099942544/9257395921";
                case AdType.NativeAd:
                    return "ca-app-pub-3940256099942544/2247696110";
                default:
                    return null;
            }
#elif UNITY_IOS
        switch (type)
        {
            case AdType.Banner: return "ca-app-pub-3940256099942544/2934735716";
            case AdType.Mrec: return "ca-app-pub-3940256099942544/2934735716";
            case AdType.Interstitial: return "ca-app-pub-3940256099942544/4411468910";
            case AdType.Rewarded: return "ca-app-pub-3940256099942544/1712485313";
            case AdType.AppOpen: return "ca-app-pub-3940256099942544/5662855259";
            case AdType.NativeAd: return "ca-app-pub-3940256099942544/3986624511";
            default: return null;
        }
#else
        return "unexpected_platform";
#endif
        }

        internal static bool UnityEditor
        {
            get
            {
#if UNITY_EDITOR
                return true;
#endif
                return false;
            }
        }

        internal static bool IOSPlatform
        {
            get
            {
#if UNITY_IOS
            return true;
#endif
                return false;
            }
        }

        internal static bool AndroidPlatform
        {
            get
            {
#if UNITY_ANDROID
                return true;
#endif
                return false;
            }
        }

        internal static bool NotEditor => AndroidPlatform || IOSPlatform;


       

        internal static string DictionaryToString(this Dictionary<string, string> dictionary)
        {
            var dictionaryString = dictionary.Aggregate("{", (current, keyValues) => current +
                (keyValues.Key + " : " + keyValues.Value + ", "));
            return dictionaryString.TrimEnd(',', ' ') + "}";
        }

        public static int EnumIndex<T>(this T value) where T : Enum
            => Array.IndexOf(Enum.GetValues(typeof(T)), value);
    }
}

public struct AdmobImpressionData
{
    public readonly string adUnit;
    public readonly AdType adType;

    public AdmobImpressionData(string adUnit, AdType adType)
    {
        this.adUnit = adUnit;
        this.adType = adType;
    }
}

public enum AdType { Banner, Mrec, Interstitial, Rewarded, AppOpen, NativeAd, Interstitial2 }


public enum SEAdType
{
    Other,
    Rewarded_Video_Ads,
    Splash_Ads,
    Interstitial_Ads,
    Full_Screen_Videos,
    Banner_Ads,
    In_Feed_Ads,
    Native_Video_Ads,
    Playable_Ads,
    Pre_movie_Ads,
    Mrec
}
public enum BannerWidth { Full, Half }



public enum AdsImpressionStatusType
{
    Load,
    Show,
    Click,
    Close,
    Complete
}

public enum InteractionStatusType
{
    Shown,
    Clicked,
    Completed
}