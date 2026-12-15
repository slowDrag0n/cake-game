using System;
using System.Collections;
using ByteBrewSDK;
using GoogleMobileAds.Api;
using GR.AbTesting;
using GR.Debugger;
using GR.Essectials;
using GR.UserEventsTracker;
using UnityEngine;

namespace GR.Monetization.AdsManagement
{
    public class AdsManager : MonoBehaviour
    {
        public static AdsManager Instance;
        public static bool BlockInterstitials, BlockBanner, BlockMrec, BlockAppOpen,
            CanCheckAdButtonAdAvailability, ShowingAppOpen, AdsRemoved, CantShowAppOpen;

        #region Fields 
        [SerializeField] internal AdNetworkAdmob admob;
        [SerializeField] internal AdNetworkAppLovin applovin;
        public AdsSetting adsSettings;
        [SerializeField] internal EventsTracker eventsTracker;
        //public IAP_Handler iap_Handler;

        internal int AdsGapTime
        {
            get => adsSettings.interstitialGap;
            set
            {
                adsSettings.interstitialGap = value;
                ResetAdTimer(); //forcely reset ads timer
            }
        }

        [Space(20)]
        [Header("SDK Initialization Timeouts (sec)")]
        [Tooltip("Max time to wait for each SDK to report initialized before moving on anyway.")]
        [SerializeField] private float firebaseInitTimeout = 5f;
        [SerializeField] private float admobInitTimeout = 8f;
        [SerializeField] private float solarEngineInitTimeout = 5f;
        [SerializeField] private float applovinInitTimeout = 8f;
        [SerializeField] private float byteBrewInitTimeout = 5f;
        [SerializeField] private float iapInitTimeout = 8f;

        [Space(20)]
        [Header("Debugs")]
        [SerializeField] internal float adGapTimer;
        [SerializeField] public bool adsGapOver;
        [SerializeField] private bool  splashEnded;
        [SerializeField] private float IdleAdTimer, autoPlayAdTimer;
        [SerializeField] private float _rewardedRecheckingTimer;

        public static bool admobBannerisVisible, applovinBannerisVisible, admobMrecIsVisible, applovinMrecIsVisible;

        internal int AdAtLevel;

        private const string FirstUserSessionDoneKey = "FirstUserSessionDone";
        internal bool IsFirstSession;
        private bool _firstInterstitialShown;
        private int _firstSessionInterDelay;

        private float _rewardedAdStartTime, bannerRecallTimer;
        private bool _mostFrequentRewardWatched, _canShowNextAppOpen, _showAppOpenOnLoad;
        #endregion


        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                transform.SetParent(null);
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            EnableAdButtonAdAvailabilityCheck();
            AdsRemoved = GR_Extensions.AdsRemoved;

            ShowingAppOpen = false;

            _showAppOpenOnLoad = adsSettings.showAppOpenOnStartUp;
            BlockInterstitials = adsSettings.blockInterstitials;
            BlockBanner = adsSettings.blockBanner;
            BlockMrec = false;
            BlockAppOpen = false;

            IsFirstSession = PlayerPrefs.GetInt(FirstUserSessionDoneKey, 0) == 0;
            PlayerPrefs.SetInt(FirstUserSessionDoneKey, 1);
            _firstSessionInterDelay = new MonetizationAbTestJson().firstSessionInterDelay;

            _rewardedRecheckingTimer = adsSettings.rewardedAdRecheckTime;
            bannerRecallTimer = adsSettings.bannerRecheckTimer;
            _canShowNextAppOpen = true;
            admobBannerisVisible = false;
            admobMrecIsVisible = false;

            if ("com.bbc.cake.making.games" != Application.identifier)
            {
                GR_Debugger.LogDebug("Package Id Didn't matched");
                Application.Quit();
            }
            GR_Debugger.debugLogs = adsSettings.debugLogs;
            GR_Debugger.showLogsOnEditor = adsSettings.showLogsOnEditor;
            GR_Debugger.showLogsOnDevice = adsSettings.showLogsOnDevice;
            GR_Debugger.showDebugOnToast = adsSettings.showDebugOnToast;
        }

        private void Start()
        {
            ResetAdTimer();
            AbTestListener.OnAbTestFetched += CheckingForAbTest;

        }

        public void CheckingForAbTest(AbTestType testType, TestJsonBase abTest)
        {
            if (testType != AbTestType.Monetization_Test)
            {
                return;
            }
            var test = (MonetizationAbTestJson)(abTest);
            GR_Debugger.LogDebug("--------------Test Values Fetched------------------------------");
            GR_Debugger.LogDebug("Ad Test Variant:" + test.testVariant);
            GR_Debugger.LogDebug("Ad Gap:" + test.adGap);
            GR_Debugger.LogDebug("Ad Level_NumberForAd:" + test.adAtLevel);
            GR_Debugger.LogDebug("App Open:" + test.isAppOpenEnabled + " Banner:" + test.isBannerOn +
                                 " Interstitial:" + test.isInterstitialOn + " Mrec:" + test.isMRecOn);
            GR_Debugger.LogDebug("First Session Inter Delay:" + test.firstSessionInterDelay);
            GR_Debugger.LogDebug("User Inactivity Timer:" + test.userInactivityTimer);
            adsSettings.interstitialGap = test.adGap;
            adsSettings.IdleAdTime = test.userInactivityTimer;
            AdAtLevel = test.adAtLevel;
            _firstSessionInterDelay = test.firstSessionInterDelay;

            BlockAppOpen = !test.isAppOpenEnabled;
            BlockInterstitials = adsSettings.blockInterstitials || !test.isInterstitialOn;
            BlockBanner = adsSettings.blockBanner || !test.isBannerOn;
            BlockMrec = !test.isMRecOn;
            if (BlockBanner) HideBanner();
            if (BlockMrec) HideMrec();

            ResetAdTimer();
        }

        public void SplashEnd()
        {
            splashEnded = true;
        }

        float timerforbanner;
        private void Update()
        {
            if (AdsRemoved)
            {
                return;
            }
            if (!AllSDKsInitialized)
            {
                return;
            }

            timerforbanner += Time.deltaTime;

            if (timerforbanner > bannerRecallTimer)
            {
                timerforbanner = 0;
                ShowBanner();
            }

            if (adsSettings.PlayIdleInterstital)
            {
                if (Input.GetMouseButton(0))
                {
                    ResetIdleTimer();
                }

                
                    IdleAdTimer -= Time.deltaTime;
                    if (IdleAdTimer <= 0)
                    {
                        if (adsGapOver)
                        {
                            ResetIdleTimer();
                            PlayInterstitialAd(AdLocation.IdleInterAd);
                            GR_Debugger.LogDebug("AdsManager: Idle interstitial Called");
                        }
                        else
                        {
                            IdleAdTimer += 5;
                        }
                    }
                
            }

            if (!adsGapOver)
            {
                adGapTimer -= Time.deltaTime;

                if (adGapTimer  <= 0 )
                {
                    adsGapOver = true;
                }
            }

            if (adsSettings.autoplayInterstitial)
            {
                autoPlayAdTimer -= Time.deltaTime;
                if (adsGapOver)
                {

                    if (autoPlayAdTimer <= 3 && !autoplayTriggerOnce)
                    {
                        autoplayTriggerOnce = true;
                        OnAutoInterstitialTimerStarted?.Invoke();
                        GR_Debugger.LogDebug("AdsManager: AutoPlay interstitial Timer Called");
                    }

                    if (autoPlayAdTimer <= 0)
                    {
                        GR_Debugger.LogDebug("AdsManager: AutoPlay interstitial Called");
                        ResetAutoPlayAdTimer();
                        AutoplayInterstitial();
                    }
                }
            }

            if (adsSettings.AllowtoCheckRewardedad)
            {
                _rewardedRecheckingTimer -= Time.deltaTime;

                if (_rewardedRecheckingTimer <= 0)
                {
                    _rewardedRecheckingTimer = adsSettings.rewardedAdRecheckTime;
                    if (RewardedAdAvailable)
                    {
                        return;
                    }
                    _rewardedRecheckingTimer = adsSettings.rewardedAdRecheckTime;
                    if (adsSettings.rewardedAdPriority == AdSdkType.Admob)
                    {
                        if (!Instance.admob.HasRewarded(false))
                        {
                            Instance.admob.HasRewarded(true);
                        }
                    }
                    else
                    {
                        if (!Instance.applovin.HasRewarded(false))
                        {
                            Instance.applovin.HasRewarded(true);
                        }
                    }
                }

            }


        }



        #region Properties
        public bool InterstitialAdAvailable => (Instance.admob.HasInterstitial(false) || Instance.applovin.HasInterstitial(false));
        public bool InterstitialAdAvailableIfNotDoRequest => (Instance.admob.HasInterstitial(true) || Instance.applovin.HasInterstitial(true));
        /// <summary>True when PlayInterstitialAd would show an ad right now. Requests one if none is loaded.</summary>
        public bool CanPlayInterstitial => !BlockInterstitials && !AdsRemoved && InterstitialAdAvailableIfNotDoRequest && adsGapOver;
        public bool RewardedAdAvailable => (Instance.admob.HasRewarded(false) || Instance.applovin.HasRewarded(false));
        private Action<bool> RewardCompleted { get; set; }

        #endregion

        #region Delegates

        public delegate void AutoInterstitialTimerStarted();
        public event AutoInterstitialTimerStarted OnAutoInterstitialTimerStarted;
        public delegate void AutoInterstitialEnded();
        public event AutoInterstitialEnded OnAutoInterstitialEnded;


        #endregion

        #region Initialization

        [ContextMenu("Initialize_AdNetworks")]
        public void Initialize_AdNetworks()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            StartCoroutine(AdsInitializationRoutine());
        }
        internal static float RamSize;
        internal static bool RamSizeChecked;
        internal static bool AllSDKsInitialized, loadingFinished;
        private static bool _ramQueried;
        bool adsinitializationStarted;
        /// <summary>True while ads init is parked waiting for connectivity; loading UI can poll this.</summary>
        internal bool checkForInternet;
        private bool _routineRunning;
        private const float InternetRetryDelay = 5f;
        private IEnumerator AdsInitializationRoutine()
        {
            RamSize = GetTotalRAMInGB();
            if (_routineRunning || adsinitializationStarted)
            {
                yield break;
            }
            _routineRunning = true;

            if (RamSize <= 2f)
            {
                adsinitializationStarted = true;
                loadingFinished = true;
                _routineRunning = false;
                //iap_Handler.Initialize();
                //yield return WaitForSdkInit(() => iap_Handler.IsInitialized, iapInitTimeout, "IAP");
                yield break;
            }

            GR_Debugger.LogDebug("AdsInitializationRoutine_start");
            RamSizeChecked = true;

            // Don't hold the loading screen while we're offline; park here until internet is back.
            if (!GR_Extensions.InternetAvailable)
            {
                FirebaseManager.NoInternetRemoteConfig();
                yield return WaitForInternet();
            }

            adsinitializationStarted = true;

            FirebaseManager.Initialize();
            yield return WaitForSdkInit(() => FirebaseManager.hasInitialized, firebaseInitTimeout, "Firebase");
            yield return EnsureInternet();

            admob.ShowConsentAndInitialize();
            yield return WaitForSdkInit(() => admob.isInitialized, admobInitTimeout, "Admob");
            yield return EnsureInternet();

            eventsTracker.PreInitSolarEngine();
            yield return new WaitForSecondsRealtime(0.5f); // Allow UserAgent pre-warm before init
            eventsTracker.InitSolarEngine();
            if (adsSettings.UseSolarEngine)
                yield return WaitForSdkInit(() => eventsTracker.SolarEngineInitialized, solarEngineInitTimeout, "SolarEngine");
            yield return EnsureInternet();

            if (CheckApplovinInitialization(RamSize))
                yield return WaitForSdkInit(() => applovin.isInitialized, applovinInitTimeout, "Applovin");
            yield return EnsureInternet();

            eventsTracker.InitializeTracker();
            yield return WaitForSdkInit(() => ByteBrew.IsInitilized, byteBrewInitTimeout, "ByteBrew");
            yield return new WaitForSeconds(.5f);
            yield return EnsureInternet();

            //iap_Handler.Initialize();
            //yield return WaitForSdkInit(() => iap_Handler.IsInitialized, iapInitTimeout, "IAP");

            AllSDKsInitialized = true;
            loadingFinished = true;
            _routineRunning = false;
            GR_Debugger.LogDebug("All SDKs Initialized");
            GR_Debugger.LogDebug("AdsInitializationRoutine_complete");
        }

        /// <summary>
        /// Blocks the init sequence until connectivity returns. Uses realtime waits so it keeps
        /// ticking while the splash holds timeScale at 0.
        /// </summary>
        private IEnumerator WaitForInternet()
        {
            checkForInternet = true;
            loadingFinished = true; // never hold the loading screen on connectivity
            GR_Debugger.LogDebug("AdsInit: waiting for internet...");
            while (!GR_Extensions.InternetAvailable)
                yield return new WaitForSecondsRealtime(InternetRetryDelay);
            checkForInternet = false;
            GR_Debugger.LogDebug("AdsInit: internet back, continuing initialization");
        }

        /// <summary>Parks the routine between SDK steps if connectivity dropped mid-init.</summary>
        private IEnumerator EnsureInternet()
        {
            if (!GR_Extensions.InternetAvailable)
                yield return WaitForInternet();
        }

        /// <summary>
        /// Yields until <paramref name="isInitialized"/> returns true or <paramref name="timeout"/>
        /// seconds elapse, then returns either way so initialization can continue.
        /// Uses unscaled time so it works while the game is paused (timeScale == 0) during the splash.
        /// </summary>
        /// 
        private IEnumerator WaitForSdkInit(Func<bool> isInitialized, float timeout, string sdkName)
        {
            var elapsed = 0f;
            while (!isInitialized() && elapsed < timeout && GR_Extensions.InternetAvailable)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (isInitialized())
                GR_Debugger.LogDebug($"{sdkName} initialized in {elapsed:F2}s");
            else if (!GR_Extensions.InternetAvailable)
                GR_Debugger.LogDebug($"{sdkName} init interrupted by connectivity loss after {elapsed:F2}s");
            else
                GR_Debugger.LogDebug($"{sdkName} init timed out after {timeout}s, continuing anyway");
        }

        /// <returns>True if AppLovin initialization was actually started (so the caller should wait for it).</returns>
        private bool CheckApplovinInitialization(float ramSize)
        {
            if (ramSize <= 3 && GR_Extensions.AndroidPlatform)
            {
                if (ramSize >= 3 && adsSettings.showMediationOn3Gb)
                {
                    applovin.Initialize();
                    return true;
                }

                GR_Debugger.LogDebug("Not Enough Memory to Initialize Applovin, switching all priorities to Admob");
                adsSettings.OverrideAllPrioritiesTo(AdSdkType.Admob);
                return false;
            }

            applovin.Initialize();
            return true;
        }

        public static float GetTotalRAMInGB()
        {
            if (_ramQueried) return RamSize;
            _ramQueried = true;

            if (!GR_Extensions.UnityEditor && GR_Extensions.AndroidPlatform)
            {
                try
                {
                    using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    {
                        AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                        if (activity == null)
                        {
                            RamSize = -1f;
                            return RamSize;
                        }

                        AndroidJavaObject activityManager = activity.Call<AndroidJavaObject>("getSystemService", "activity");
                        if (activityManager == null)
                        {
                            activityManager = activity.Call<AndroidJavaObject>("getSystemService", "activity_service");
                        }

                        if (activityManager == null)
                        {
                            RamSize = -1f;
                            return RamSize;
                        }

                        using (AndroidJavaObject memoryInfo = new AndroidJavaObject("android.app.ActivityManager$MemoryInfo"))
                        {
                            activityManager.Call("getMemoryInfo", memoryInfo);
                            long totalRamBytes = memoryInfo.Get<long>("totalMem");
                            RamSize = totalRamBytes / (1024f * 1024f * 1024f);
                            return RamSize;
                        }
                    }
                }
                catch (Exception e)
                {
                    RamSize = -1f;
                    return RamSize;
                }
            }
            else
            {
                RamSize = 5;
                return RamSize;
            }
        }
        #endregion

        #region Banner
        bool isLoadAdmob;
        public void ShowBanner()
        {

            if (BlockBanner)
            {
                GR_Debugger.LogDebug("Banner is blocked from Ads Settings");
                return;
            }
            if (AdsRemoved)
            {
                GR_Debugger.LogDebug("Banner: Ads Remove Purchased");
                HideBanner();
                return;
            }

            if (applovinBannerisVisible)
            {
                GR_Debugger.LogDebug("AdsManager: Applovin Banner is visible ");
                return;
            }


            GR_Debugger.LogDebug("AdsManager: ShowBanner Called");

            if (applovin.bannerStatus.isLoaded)
            {
                if (admobBannerisVisible)
                {
                    admob.HideBanner();
                    applovin.ShowBanner();
                }
                else if (!applovinBannerisVisible)
                {
                    applovin.ShowBanner();
                }

            }
            else if (admob.bannerStatus.isLoaded)
            {
                if (!applovinBannerisVisible)
                {
                    admob.ShowBanner();
                }
                else if (!admobBannerisVisible)
                {
                    admob.ShowBanner();
                }
            }
            else
            {
                if (isLoadAdmob)
                {
                    isLoadAdmob = false;
                    admob.RequestAdmobBanner();
                }
                else
                {
                    isLoadAdmob = true;
                    applovin.RequestApplovinBanner();
                }
            }

        }
        public void RepositionBanner(AdPosition newPos, MaxSdkBase.BannerPosition newpos)
        {

            adsSettings.applovinBannerPos = newpos;
            applovin.RepositionBanner();

            adsSettings.admobBannerPos = newPos;
            admob.RepositionBanner();
        }
        public void HideBanner()
        {

            applovin.HideBanner();

            admob.HideBanner();
        }
        internal void CheckShowBannerOnLoad()
        {
            if (!adsSettings.showBannerOnLoad)
                return;

            ShowBanner();
        }

        public void HideAndBlockBanner()
        {
            BlockBanner = true;
            HideBanner();
        }

        public void DestroyBanner()
        {
            applovin.DestroyBanner();
            admob.DestroyBanner();
        }

        #endregion

        #region MREC
        bool isAdmobMrec;
        public void ShowMrec(AdLocation Placement)
        {
            if (BlockMrec)
            {
                GR_Debugger.LogDebug("Mrec is blocked from Remote Config");
                return;
            }

            if (AdsRemoved)
            {
                GR_Debugger.LogDebug("Mrec: Ads Remove Purchased");
                HideMrec();
                return;
            }

            if (applovinMrecIsVisible)
            {
                GR_Debugger.LogDebug("AdsManager: Applovin Mrec is visible ");
                return;
            }

            GR_Debugger.LogDebug("AdsManager: ShowMrec Called");

            if (applovin.mrecStatus.isLoaded)
            {
                if (admobMrecIsVisible)
                {
                    admob.HideMrec();
                    applovin.ShowMrec(Placement);
                }
                else if (!applovinMrecIsVisible)
                {
                    applovin.ShowMrec(Placement);
                }
            }
            else if (admob.mrecStatus.isLoaded)
            {
                if (!applovinMrecIsVisible)
                {
                    admob.showmrec(Placement);
                }
                else if (!admobMrecIsVisible)
                {
                    admob.showmrec(Placement);
                }
            }
            else
            {
                if (isAdmobMrec)
                {
                    isAdmobMrec = false;
                    admob.RequestAdmonMrec();
                }
                else
                {
                    isAdmobMrec = true;
                    applovin.RequestApplovingMrec();
                }
            }

        }

        public void HideMrec()
        {
            applovin.HideMrec();
            admob.HideMrec();
        }

        public void DestroyMrec()
        {
            admob.DestroyMrec();
            applovin.DestroyMrec();
        }
        public void RepositionMrec(AdPosition newPos, MaxSdkBase.AdViewPosition newpos)
        {
            adsSettings.applovinMrecPos = newpos;
            applovin.RepositionMrec();

            adsSettings.admobMrecPos = newPos;
            admob.RepositionMrec();
        }


        #endregion

        #region Banners Status

        public void HideAllBanners()
        {

            if (admobBannerisVisible || applovinBannerisVisible)
            {
                if (adsSettings.admobBannerPos == AdPosition.Top)
                {
                    bannerWasVisible = true;
                    admob.HideBanner();
                }
                if (adsSettings.applovinBannerPos == MaxSdkBase.BannerPosition.TopCenter)
                {
                    bannerWasVisible = true;
                    applovin.HideBanner();
                }
            }
            if (admobMrecIsVisible || applovinMrecIsVisible)
            {
                mrecWarVisible = true;
            }

                admob.HideMrec();
            applovin.HideMrec();
            ShowingAppOpen = true;
        }
        public void HideAllBannersForecfully()
        {
            admob.HideBanner();

            applovin.HideBanner();

            admob.HideMrec();
            applovin.HideMrec();
        }

        #endregion

        #region InterstitialAd

        bool autoplayTriggerOnce;


        public void PlayInterstitialAd(AdLocation placement)
        {
            if (BlockInterstitials)
            {
                GR_Debugger.LogDebug("Interstitial is blocked");
                return;
            }

            if (!InterstitialAdAvailableIfNotDoRequest)
            {
                GR_Debugger.LogDebug("Interstitial is not a available");

                return;
            }

            if (AdsRemoved)
            {
                GR_Debugger.LogDebug("Interstitial: Ads Removed");
                return;
            }

            if (adsGapOver)
            {
                BlockNextAppOpen();
                _firstInterstitialShown = true;

                if (adsSettings.interstitialAdPriority is AdSdkType.Admob)
                {
                    if (admob.HasInterstitial(true))
                    {
                        admob.ShowInterstitial(placement);
                        ResetAdTimer();

                        return;
                    }
                    else if (applovin.HasInterstitial(true))
                    {
                        applovin.ShowInterstitial(placement);
                        ResetAdTimer();
                        return;
                    }
                }
                else
                {
                    if (applovin.HasInterstitial(true))
                    {
                        applovin.ShowInterstitial(placement);
                        ResetAdTimer();
                        return;
                    }
                    else if (admob.HasInterstitial(true))
                    {
                        admob.ShowInterstitial(placement);
                        ResetAdTimer();
                        return;
                    }
                }
            }
        }

        public void InterstitialDismissed()
        {
          CancelInvoke(nameof(  ResetAppOpen));
          Invoke(nameof(  ResetAppOpen),2f);
            Time.timeScale = 1;
            ResetAdTimer();
        }

         void ResetAppOpen()
        {
            _canShowNextAppOpen = true;
        }

        private void AutoplayInterstitial()
        {
            PlayInterstitialAd(AdLocation.AutoPlayInterAd);
        }


        public void ResetAdTimer()
        {
            GR_Debugger.LogDebug("Ad Timer Reset");
            adGapTimer = IsFirstSession && !_firstInterstitialShown ? _firstSessionInterDelay : adsSettings.interstitialGap;
            adsGapOver = false;
            ResetIdleTimer();
            ResetAutoPlayAdTimer();
        }

        void ResetIdleTimer()
        {
            IdleAdTimer = adsSettings.IdleAdTime;
        }

        void ResetAutoPlayAdTimer()
        {
            autoplayTriggerOnce = false;
            autoPlayAdTimer = adsSettings.autoPlayTimer;
            OnAutoInterstitialEnded?.Invoke();
        }


        #endregion

        #region RewardedAd
        internal void PauseAdButtonCheck(float pauseTime)
        {
            CanCheckAdButtonAdAvailability = false;
            CancelInvoke(nameof(EnableAdButtonAdAvailabilityCheck));
            Invoke(nameof(EnableAdButtonAdAvailabilityCheck), pauseTime);
        }

        private void EnableAdButtonAdAvailabilityCheck() => CanCheckAdButtonAdAvailability = true;

        public void SetSavedRewardNull()
        {
            RewardCompleted = null;
        }

        internal void PlayRewardedAd(Action<bool> userReward, AdLocation Placement)
        {
            if (!GR_Extensions.InternetAvailable)
            {
                GR_Debugger.ShowAndroidToast("No Internet Connection!");
                userReward.Invoke(false);
                RewardCompleted = null;
                return;
            }

            if (RewardCompleted != null)
            {
                GR_Debugger.LogError("Already in a rewarded ad");
                return;
            }

            PauseAdButtonCheck(3);

            RewardCompleted = null;
            RewardCompleted = userReward;

            BlockNextAppOpen();

            var showing = true;

            if (adsSettings.rewardedAdPriority is AdSdkType.Admob)
            {
                if (admob.HasRewarded(true))
                {
                    admob.ShowRewardedAd(Placement);
                }
                else if (applovin.HasRewarded(true))
                {

                    applovin.ShowRewardedAd(Placement);
                }
                else
                {
                    showing = false;
                    GR_Debugger.ShowAndroidToast("Sorry, No Ad is available right now");
                }
            }
            else
            {
                if (applovin.HasRewarded(true))
                {
                    applovin.ShowRewardedAd(Placement);
                }
                else if (admob.HasRewarded(true))
                {
                    admob.ShowRewardedAd(Placement);
                }
                else
                {
                    GR_Debugger.ShowAndroidToast("Sorry, No Ad is available right now");
                    showing = false;
                }
            }

            if (showing)
            {
                _mostFrequentRewardWatched = false;
                _rewardedAdStartTime = Time.unscaledTime;
            }
            else
            {
                userReward.Invoke(false);
                RewardCompleted = null;
                GR_Debugger.ShowAndroidToast("Sorry, No Ad is available right now");
            }
        }
        public void OnRewardedAdDismissed(bool isCompleted)
        {
            CancelInvoke(nameof(ResetAppOpen));
            Invoke(nameof(ResetAppOpen), 2f);
            if (_mostFrequentRewardWatched)
                return;

            Time.timeScale = 1;

            _mostFrequentRewardWatched = isCompleted;

            if (_rewardedAdStartTime + 25 < Time.unscaledTime && !_mostFrequentRewardWatched)
            {
                _mostFrequentRewardWatched = true;
            }

            RewardCompleted?.Invoke(_mostFrequentRewardWatched);
            RewardCompleted = null;
            ResetAdTimer();
            _rewardedRecheckingTimer = adsSettings.rewardedAdRecheckTime;
        }
        #endregion

        #region AppOpen
        private void BlockNextAppOpen() => _canShowNextAppOpen = false;

        public void ShowAppOpen(AdLocation Placement,bool isStartup=false)
        {
#if UNITY_EDITOR
            return;
#endif
            if (CantShowAppOpen || BlockAppOpen) return;

            if (AdsRemoved)
            {
                GR_Debugger.LogDebug("AdsManager: ShowApp open RemoveAds Purchased");
                return;
            }

            GR_Debugger.LogDebug("AdsManager: ShowApp open Called");
            if (_canShowNextAppOpen)
            {

                GR_Debugger.LogDebug("AdsManager: Calling admob ShowAppOpen");
                if (adsSettings.showApplovinAppOpen&&!isStartup)
                {
                    if (applovin.HasAppOpen(true))
                    {
                        applovin.ShowAppOpen(Placement);
                        return;
                    }

                }


                admob.ShowAppOpen(Placement);

            }
            else if (!_canShowNextAppOpen)
            {
                _canShowNextAppOpen = true;
                GR_Debugger.LogDebug("AdsManager: App Open Can't Show Turned on");
            }
        }

        float lastClosed; 

        private void OnApplicationPause(bool pauseStatus)
        {
            if (Time.time < 3 || ShowingAppOpen)
            {
                return;
            }

            GR_Debugger.LogDebug($"Application Paused: {pauseStatus}");

            if (!pauseStatus)
            {
                if (adsSettings.ShowInterOnUnpause)
                {
                    if ((Time.time - lastClosed) >= adsSettings.unPauseInterAdCheckTimer)
                    {
                        if (InterstitialAdAvailable)
                        {
                            adGapTimer = 0;
                            adsGapOver = true;
                            PlayInterstitialAd(AdLocation.UnPause);
                            return;
                        }
                    }
                }
                ShowAppOpen(AdLocation.UnPause);
            }
            else
            {
                lastClosed = Time.time;
            }
        }

        public void ShowAppOpenForceFully()
        {
            CantShowAppOpen = false;
            ShowAppOpen(AdLocation.SplashEnd,true);
        }
        internal static bool isAppOpenReady
        {
            get
            {
                var IsReady = false;
                if (Instance)
                {
                    if (Instance.adsSettings.showApplovinAppOpen)
                    {
                        if (Instance.applovin.isInitialized)
                        {
                            if (Instance.applovin.IsApplovinAppOpenReady)
                            {
                                GR_Debugger.LogDebug("Appopen Can Show  Aplovin InSplash");
                                return true;
                            }
                        }
                    }
                    if (Instance.admob.isInitialized)
                    {
                        if (Instance.admob.isAppopenLoaded)
                        {
                            GR_Debugger.LogDebug("Appopen Can Show  admob InSplash");
                            return true;
                        }
                    }
                }
                return IsReady;
            }
        }
        bool bannerWasVisible,mrecWarVisible;
        internal void AppOpenDismissed()
        {
            GR_Debugger.LogDebug("Ads Manager: App open Dismissed");

            if (bannerWasVisible)
            {
                bannerWasVisible = false;
            ShowBanner();
            }

            if (mrecWarVisible)
            {
                mrecWarVisible = false;
                ShowMrec(AdLocation.UnPause);
            }

            CancelInvoke(nameof(ReleaseAppOpenAgain));
            Invoke(nameof(ReleaseAppOpenAgain), 5f);
        }

        private void ReleaseAppOpenAgain()
        {
            ShowingAppOpen = false;
        }

        #endregion

    }
}
