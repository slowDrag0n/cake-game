using ByteBrewSDK;
using Firebase.Analytics;
using GR.AbTesting;
using GR.Debugger;
using GR.Essectials;
using GR.Monetization.AdsManagement;
using SolarEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace GR.UserEventsTracker
{
    public class EventsTracker : MonoBehaviour
    {
        [Header("Settings")][SerializeField] private SDKType sdkType;
        internal static EventsTracker Instance;
        public bool SolarEngineInitialized;
        //--private getters
        public bool LogOnGoogleAnalytics;
        public bool LogOnByteBrewAnalytics = true;
        //-------------------
        #region UnityEventFunctions

        
        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            AbTestListener.OnAbTestFetched += CheckingForAbTest;
        }
        public void CheckingForAbTest(AbTestType testType, TestJsonBase baseTest)
        {
            if (testType != AbTestType.Revenue_Test)
            {
                return;
            }
            var test = (RevenueAbTestJson)(baseTest);
            GR_Debugger.LogDebug("--------------Test Values Fetched------------------------------");
            GR_Debugger.LogDebug("test Variant:" + test.testVariant);
            GR_Debugger.LogDebug("Max Rev:" + test.adRevThreshold);
            GR_Debugger.LogDebug("AminRevenueThershold:" + test.minRevThreshold);
            GR_Debugger.LogDebug("impressionValue_ForRevenue:" + test.impThreshold);
            MaxAdRevenueThershold = test.adRevThreshold;
            minRevenueThershold = test.minRevThreshold;
            impressionValue_ForRevenue = test.impThreshold;
        }
        public void InitializeTracker()
        {
#if !UNITY_EDITOR
                        ByteBrew.InitializeByteBrew();
#endif
            if (AdsManager.RamSize >= 1)
            {
                StartCoroutine(AdsInitializationRoutine());
            }
        }


       
        private IEnumerator AdsInitializationRoutine()
        {

            var wait = new WaitForSecondsRealtime(1);
            yield return wait;
            while (!GR_Extensions.InternetAvailable)
            {
                DebugLog("No Internet Re-Running Initialization");
                yield return wait;
            }

            while (!FirebaseManager.hasInitialized)
            {
                DebugLog("Firebase not Initialized, waiting for Initialization");
                yield return wait;
            }
            while (!ByteBrew.IsInitilized)
            {
                DebugLog("ByteBrew not Initialized, waiting for Initialization");
                yield return wait;
            }


            while (AdsManager.Instance.adsSettings.UseSolarEngine && !SolarEngineInitialized)
            {
                DebugLog("SolarEngine not Initialized, waiting for Initialization");
                yield return wait;
            }


            DebugLog("Events SDKs Initialized");
        }

        public void PreInitSolarEngine()
        {

#if !UNITY_EDITOR
            if (AdsManager.Instance.adsSettings.UseSolarEngine)
            {
              // Pre-warm WebView user agent on a background thread to avoid ANR
              // caused by DeviceInfoManager.getUserAgent blocking the main thread
              PreWarmUserAgent();
              SolarEngine.Analytics.preInitSeSdk(AdsManager.Instance.adsSettings.SolorEnginAppKey);
            }
            else
            {
                SolarEngineInitialized = false;
            }
#endif
        }

#if !UNITY_EDITOR && UNITY_ANDROID
        private void PreWarmUserAgent()
        {
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                    {
                        try
                        {
                            using (var webSettings = new AndroidJavaClass("android.webkit.WebSettings"))
                            {
                                using (var context = new AndroidJavaClass("com.unity3d.player.UnityPlayer")
                                    .GetStatic<AndroidJavaObject>("currentActivity"))
                                {
                                    webSettings.CallStatic<string>("getDefaultUserAgent", context);
                                }
                            }
                        }
                        catch (Exception e)
                        {
                            Debug.LogWarning("PreWarmUserAgent failed: " + e.Message);
                        }
                    }));
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("PreWarmUserAgent setup failed: " + e.Message);
            }
        }
#else
        private void PreWarmUserAgent() { }
#endif

        internal void InitSolarEngine()
        {
#if !UNITY_EDITOR
            if (AdsManager.Instance.adsSettings.UseSolarEngine)
            {
                SEConfig seconfig = new SEConfig();
                seconfig.logEnabled = true;
                seconfig.initCompletedCallback = onInitCallback;     //here put initcallback into seconfig.
                SolarEngine.Analytics.initSeSdk(AdsManager.Instance.adsSettings.SolorEnginAppKey, seconfig);
            }
            else
            {
                SolarEngineInitialized = false;
            }
#endif
        }


        private void onInitCallback(int code)
        {
            GR_Debugger.LogDebug("Solar Engine is initialized......................");
            SolarEngineInitialized = true;
        }



        #endregion

        //-------------------

        #region Tracking_EventsHeaders

        internal void TrackEvent(string eventName, Dictionary<string, string> parameters = null)
        {

            if (LogOnByteBrewAnalytics)
            {
                if (!ByteBrew.IsInitilized)
                {
                    DebugLogError("LogEvent: Byte Brew Not Initialized");

                    if (parameters == null)
                    {
                        GR_Debugger.DebugLogEvent(SDKType.ByteBrewAnalytics, eventName);
                    }
                    else
                    {
                        GR_Debugger.DebugLogEvent(SDKType.ByteBrewAnalytics, eventName, parameters);
                    }
                }
                else
                {
                    if (parameters == null)
                    {
                        if (GR_Extensions.NotEditor)
                            if (ByteBrew.IsInitilized)
                                ByteBrew.NewCustomEvent(eventName);

                        GR_Debugger.DebugLogEvent(SDKType.ByteBrewAnalytics, eventName);
                    }
                    else
                    {
                        if (GR_Extensions.NotEditor)
                            if (ByteBrew.IsInitilized)
                                ByteBrew.NewCustomEvent(eventName, parameters);

                        GR_Debugger.DebugLogEvent(SDKType.ByteBrewAnalytics, eventName, parameters);
                        //DebugLogEvent(SDKType.ByteBrewAnalytics, eventName, parameters);
                    }
                }
            }
            
        }

        #endregion

        //-------------------

        //-------------------

        #region Tracking_ImpressionRevenue

        internal float MaxAdRevenueThershold;
        internal float minRevenueThershold;
        const string totalRevenueKey = "fb_revenue";
        int impressionCount;
        double currentAccumulatedRevenue_OnImpression, custom_revenue_forImpressrion;
        internal int impressionValue_ForRevenue;

        public void TrackImpressionForRevenue(double _rev)
        {
            Debug.Log("RevenueAds:" + _rev);
            impressionCount = PlayerPrefs.GetInt("ImpressionCount", 0);
            impressionCount++;
            if (!double.TryParse(PlayerPrefs.GetString("revenue_add_OnImpression", "0"), NumberStyles.Float, CultureInfo.InvariantCulture, out custom_revenue_forImpressrion))
            {
                custom_revenue_forImpressrion = 0.0;
            }
            currentAccumulatedRevenue_OnImpression = (custom_revenue_forImpressrion + _rev);
            if (impressionCount >= impressionValue_ForRevenue && currentAccumulatedRevenue_OnImpression >= minRevenueThershold)
            {
                Parameter[] customParams = {
                        new("value", currentAccumulatedRevenue_OnImpression),
                        new("currency", "USD"),
                };
                FirebaseAnalytics.LogEvent("count_ad_impression", customParams);
                var parameters = new Dictionary<string, string>
                {
                    { "value", currentAccumulatedRevenue_OnImpression.ToString() },
                    //{ "value", currentAccumulatedRevenue_OnImpression.ToString() },
                    { "currency", "USD" },
                };
                TrackEvent("count_ad_impression", parameters);
                GR_Debugger.DebugLogEventfb("count_ad_impression", customParams);

                PlayerPrefs.SetString("revenue_add_OnImpression", "0");
                impressionCount = 0;
                PlayerPrefs.SetInt("ImpressionCount", impressionCount);
            }
            else
            {
                PlayerPrefs.SetString("revenue_add_OnImpression", currentAccumulatedRevenue_OnImpression.ToString(CultureInfo.InvariantCulture));
                PlayerPrefs.SetInt("ImpressionCount", impressionCount);
            }

        }
        string AdsTotalRevenueValue
        {
            get => PlayerPrefs.GetString(totalRevenueKey, "0");
            set => PlayerPrefs.SetString(totalRevenueKey, value);
        }
        double customEventAdsTotalRevenue
        {
            get
            {
                double previousrev = 0;
                double.TryParse(AdsTotalRevenueValue, out previousrev);
                return previousrev;
            }
        }
        internal void TrackNotifications(string notification)
        {
            var parameters = new Dictionary<string, string>
                {
                      { "notification", notification }
                 };

            TrackEvent($"notificationInteraction", parameters);
        }
        internal void TrackCustomAdImpressionEvent(double currentRevenue, string currencyCode)
        {
            if (currentRevenue < 0 || !FirebaseManager.hasInitialized)
                return;

            double TotalCaluclatedRev = customEventAdsTotalRevenue + currentRevenue;
            if (TotalCaluclatedRev >= MaxAdRevenueThershold)
            {
                Parameter[] customParams = {
                   new("value",TotalCaluclatedRev),
                   new("currency",currencyCode)
                };
                FirebaseAnalytics.LogEvent("custom_ad_impression", customParams);
                var parameters = new Dictionary<string, string>
                {
                 { "value", TotalCaluclatedRev.ToString()},
                 { "currency", currencyCode.ToString()},
                };
                TrackEvent("custom_ad_impression", parameters);
                TotalCaluclatedRev = 0;
                GR_Debugger.DebugLogEventfb("custom_ad_impression", customParams);
            }
            AdsTotalRevenueValue = TotalCaluclatedRev.ToString();
        }

        void TrackAdImpressionCompleted(AdType adType, string mainNetwork, string subNetwork = "none", AdLocation Placement = AdLocation.None)
        {
            var parameters = new Dictionary<string, string>
            {
                { "adType ", adType.ToString() },
                { "mainNetwork", mainNetwork },
                { "subNetwork", subNetwork  },
                { "placement", Placement.ToString()  },
            };
            TrackEvent($"adImpressionCompleted", parameters);
        }

        internal void TrackAdImpressionStatus(AdsImpressionStatusType adsImpressionStatusType, AdType adType, float xyz, string network, string subNetwork = "none", AdLocation Placement = AdLocation.None)
        {
            if (adsImpressionStatusType is AdsImpressionStatusType.Show)
            {
                TrackAdImpressionCompleted(adType, network, subNetwork, Placement);
            }


        }

        //internal void InAppPurchased(InAppPurchasing_Type purchasing_Type, double ProductPrice)
        //{
        //    var parameters = new Dictionary<string, string>
        //    {
        //        { "productName", purchasing_Type.ToString() },
        //        { "productPrice", ProductPrice.ToString("F2") },
        //    };
        //    TrackEvent("inAppsPurchased", parameters);
        //}

        #endregion

        //-------------------

        //-------------------
        #region Tracking_CustomEvents

       
        internal void TrackLevelProgressionStatus(ByteBrewProgressionTypes levelProgStatusType, int lvlIndex)
        {
            var parameters = new Dictionary<string, string>
            {
                { "levNum", lvlIndex.ToString() }
            };

            TrackEvent($"level{levelProgStatusType.ToString()}", parameters);
        }

      

        




        #endregion

        //-------------------

        //-------------------

        #region Supporting Methods

        private void DebugLogError(string error)
        {
            var msg = "Event Tracker: Error: " + error;
            GR_Debugger.LogError(msg);
        }
        private void DebugLog(string message)
        {
            var msg = "EventsTracker: Log: " + message;
            GR_Debugger.LogDebug(msg);
        }

        #endregion

        //-------------------

        //-------------------

        #region Enums&Structs

        [Serializable]
        [Flags]
        public enum SDKType
        {
            None = 0,
            ByteBrewAnalytics = 1,
            GoogleAnalytics = 2
        }


        #endregion
    }
}

public enum AdLocation
{
    None,
    Testing,
    UnDefine,
    UnPause,
    SplashEnd,
    IdleInterAd,
    AutoPlayInterAd,
    WinPanel,
    FailPanel,
    QuickAdBreak,
    InGameLoading,
    LoadingPanel,
    SettingPanel,
    HudRetry,
    SkipLevel,
    Hint,
    RewardButton,
}
