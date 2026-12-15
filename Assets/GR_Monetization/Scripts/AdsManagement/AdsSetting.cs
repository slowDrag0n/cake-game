using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using GR.UserEventsTracker;
using UnityEngine;
using static MaxSdkBase;

namespace GR.Monetization.AdsManagement
{
    [CreateAssetMenu(menuName = "ScriptableObjects/AdsSettings")]

    public class AdsSetting : ScriptableObject
    {

        [Space(10)][Header("WARNING: \nDon't Forget to edit Manifest file !!!!! \nsee change log notes")]
        [Space(20)][Header("Admob IDs______________________")]
        public string interstitialId;
        public string rewardedId;
        public string bannerId;
        public string mrecId;
        public string appOpenId;
        
    
        
        [Space(30)] [Header("Applovin Max IDs_______________")]
        public string maxSDKKey = "";
        public string maxBanner, maxMrecId, maxInterstitial, maxRewarded, maxAppOpen;
        public string[] maxTestGoogleAdvIds;

        
        [Space(30)]
        [Header("Admob Banner Settings__________")]
        public BannerWidth admobBannerSize = BannerWidth.Full;
        public AdPosition admobBannerPos = AdPosition.Bottom;
        public AdPosition admobMrecPos = AdPosition.Bottom;

        [Space(30)]
        [Header("Applovin Banner Settings__________")]
        public BannerPosition applovinBannerPos = BannerPosition.BottomCenter;
        public AdViewPosition applovinMrecPos = AdViewPosition.BottomCenter;
        [HideInInspector]public bool useCustomApplovinMrecPos = false;
        [Range(0, 1)]
        [HideInInspector] public float screenRectPointX=0.5f;

        [Range(0, 1)]
        [HideInInspector] public float screenRectPointY=1.0f;

        [Space(30)] [Header("DebugSettings__________")]
        public bool debugLogs;
        public bool showDebugOnToast;
        public bool showLogsOnEditor, showLogsOnDevice;

        [Space(30)] [Header("Ads Settings__________")]
        public int interstitialGap;
        public int IdleAdTime;
        public int autoPlayTimer;
        public bool PlayIdleInterstital, showMediationOn3Gb, autoplayInterstitial, showBannerOnLoad,
                    showAppOpenOnStartUp, testAds, AllowtoCheckRewardedad=true,ShowInterOnUnpause;
        public float rewardedAdRecheckTime = 4;
        public float bannerRecheckTimer = 30;
        public float unPauseInterAdCheckTimer = 20;

        [Space(10)][Header("Sdk Override Permissions")] 
        public bool blockInterstitials;
        public bool blockBanner;

        [Space(10)]
        [Header("Sdk Selection")]
        public AdSdkType bannerAdSdkType;
        public AdSdkType mrecAdSdkType;
        public AdSdkType rewardedAdPriority;
        public AdSdkType interstitialAdPriority;
        public bool showApplovinAppOpen;
        //public bool useAdmobCollapsableBanner = false; //functionality to be tested

        //  [Space(10)][Header("Sdk Priority")] public AdSdkType interstitialAdPriority;

        [Space(20)]
        [Header("Admob Consent Message")]
        public bool showConsentMsg;
        public bool tagForUnderAgeOfConsent;
        public DebugGeography debugGeography;

       // [Space(30)]
      //  [Header("Events Tracker Settings__________")] public UserEventsTracker.EventsTracker.SDKType eventsSdkType;
        
        [Space(20)]
        [Header("References")]
        public Sprite adLoadingIcon;

        public void OverrideAllPrioritiesTo(AdSdkType prioritySdk)
        {
            bannerAdSdkType = prioritySdk;
            interstitialAdPriority = prioritySdk;
            mrecAdSdkType = prioritySdk;
            rewardedAdPriority = prioritySdk;
        }

        [Space(30)]
        [Header("SolarEngine Settings")]
        public bool UseSolarEngine;
        public string SolorEnginAppKey; // Replace with your actual AppKey
    }

    [Serializable]
    public enum AdSdkType
    {
        Applovin, Admob
    }

    //[Serializable]
    //[Flags]
    //public enum PaidEventsSDKs
    //{
    //    Firebase = 1,
    //    SolarEngine= 2
    //}


}
