using System.Collections;
using GoogleMobileAds.Common;
using GR.Debugger;
using GR.UserEventsTracker;
using UnityEngine;

namespace GR.Monetization.AdsManagement
{
    public class AdNetworkAppLovin : AdNetworkBase
    {
        private string _interstitialID, _rewardedID, _bannerID, _mrecID,  _appOpenID;
        private string _lastBannerLoadedNetwork, _lastMrecLoadedNetwork;
        internal bool BannerLoaded, MrecLoaded;
        internal AdDetail bannerStatus, mrecStatus, appOpenStatus, interstiatialStatus, rewardedStatus;

        int maxRequestingTries = 2;
        #region SDK Initialize
        internal override void Initialize()
        {
            if (AdsManager.Instance.adsSettings.testAds && AdsManager.Instance.adsSettings.maxTestGoogleAdvIds.Length > 0)
                MaxSdk.SetTestDeviceAdvertisingIdentifiers(AdsManager.Instance.adsSettings.maxTestGoogleAdvIds);

            AssignIDs();

            MaxSdkCallbacks.OnSdkInitializedEvent += MaxSdkCallbacks_OnSdkInitializedEvent;
           // MaxSdk.SetSdkKey(AdsManager.Instance.adsSettings.maxSDKKey);
            MaxSdk.InitializeSdk();

            GR_Debugger.LogDebug("Applovin: Initializing");

            _lastMrecLoadedNetwork = "Undefined";
            _lastBannerLoadedNetwork = "Undefined";
        }

        void OnDisable()
        {
            if (isInitialized)
                MaxSdkCallbacks.OnSdkInitializedEvent -= MaxSdkCallbacks_OnSdkInitializedEvent;
        }

        private void AssignIDs()
        {
            _interstitialID = AdsManager.Instance.adsSettings.maxInterstitial;
            _rewardedID = AdsManager.Instance.adsSettings.maxRewarded;
            _bannerID = AdsManager.Instance.adsSettings.maxBanner;
            _appOpenID = AdsManager.Instance.adsSettings.maxAppOpen;
            _mrecID = AdsManager.Instance.adsSettings.maxMrecId;
        }

        private void MaxSdkCallbacks_OnSdkInitializedEvent(MaxSdkBase.SdkConfiguration obj)
        {
            isInitialized = true;

            GR_Debugger.LogDebug("Applovin: Initialized");

            // Stagger ad format initializations to prevent simultaneous AppLovin
            // mediation signal collection threads from all hitting Facebook SDK's
            // getBidderToken() monitor lock at once, which causes the main thread
            // to deadlock and trigger an ANR.
            InitializeRewardedAds();

           StartCoroutine(DeferHeavyAdLoads());

          //  AdsManager.OnApplovinInitSuccess?.Invoke();
        }

        private IEnumerator DeferHeavyAdLoads()
        {
            if (!AdsManager.AdsRemoved)
            {
                Debug.Log("Applovin Requesting Ads");
                if (AdsManager.Instance.adsSettings.showApplovinAppOpen)
                {
                    yield return new WaitForSecondsRealtime(1f);
                    InitializeAppOpen();
                }
                yield return new WaitForSecondsRealtime(1f);
                InitializeInterstitialAds();
                yield return new WaitForSecondsRealtime(1f);
                InitializeMRec();
                yield return new WaitForSecondsRealtime(1f);
                InitializeBanner();
            }
        }



        #endregion

        #region Banner
        private void InitializeBanner()
        {
            if (!isInitialized)
            {
                GR_Debugger.LogDebug("Applovin: Not Initialized in Banner Request");
                return;
            }

            MaxSdkCallbacks.Banner.OnAdRevenuePaidEvent += Banner_OnAdRevenuePaidEvent;
            MaxSdkCallbacks.Banner.OnAdLoadedEvent += Banner_OnLoadedEvent;
            MaxSdkCallbacks.Banner.OnAdLoadFailedEvent += Bannner_OnAdFailEvent;


            GR_Debugger.LogDebug("Applovin: Initializing & Creating Banner");
            MaxSdk.CreateBanner(_bannerID, AdsManager.Instance.adsSettings.applovinBannerPos);
            MaxSdk.LoadBanner(_bannerID);
            MaxSdk.SetBannerBackgroundColor(_bannerID, new Color(0, 0, 0, 0));
        }

        internal void RequestApplovinBanner()
        {
            GR_Debugger.LogDebug("Applovin: banner is is not loaded");
            if (bannerStatus.status != AdStatus.showing && bannerStatus.status != AdStatus.requested)
            {
                CancelInvoke(nameof(RequestBannerInTries));
                bannerStatus.RequestCounter = 0;
                Invoke(nameof(RequestBannerInTries), 2);

            }
        }


         void LoadBanner()
        {
            if (!string.IsNullOrEmpty(_bannerID))
                MaxSdk.LoadBanner(_bannerID);
            GR_Debugger.LogDebug("Applovin: Loading Banner");
        }

        void RequestBannerInTries()
        {
            if (bannerStatus.RequestCounter <= maxRequestingTries)
            {
                bannerStatus.RequestCounter++;
                bannerStatus.status = AdStatus.requested;
                LoadBanner();
            }
            else
            {
                bannerStatus.status = AdStatus.not_Found;

            }
        }


        public void ShowBanner()
        {
            GR_Debugger.LogDebug("Applovin: Banner Called");

            if (!isInitialized)
            {
                GR_Debugger.LogDebug("Applovin : Not initialized");
                return;
            }

            //if (!_bannerStatus)
            if (!string.IsNullOrEmpty(_bannerID)&& bannerStatus.isLoaded)
            {
                GR_Debugger.LogDebug("Applovin: Showing Banner");
                bannerStatus.status = AdStatus.showing;
                bannerStatus.RequestCounter = 0;
                CancelInvoke(nameof(RequestBannerInTries));
                AdsManager.applovinBannerisVisible = true;
                AdsManager.admobBannerisVisible = false;
                MaxSdk.ShowBanner(_bannerID);

                EventsTracker.Instance.TrackAdImpressionStatus(AdsImpressionStatusType.Show, AdType.Banner, 0f, _lastBannerLoadedNetwork);
            }
            else
            {
                GR_Debugger.LogDebug("Applovin: banner is is not loaded");
                if (bannerStatus.status != AdStatus.showing && bannerStatus.status != AdStatus.requested)
                {
                    CancelInvoke(nameof(RequestBannerInTries));
                    bannerStatus.RequestCounter = 0;
                    Invoke(nameof(RequestBannerInTries), 2);

                }
            }
        }

        public void HideBanner()
        {
            if (!string.IsNullOrEmpty(_bannerID))
            {
                // _bannerStatus = false;
                bannerStatus.status = AdStatus.None;
                bannerStatus.RequestCounter = 0;
                AdsManager.applovinBannerisVisible = false;
                MaxSdk.HideBanner(_bannerID);
            }
        }

        internal void RepositionBanner()
        {
            // if (BannerLoaded)
            {
                if (!string.IsNullOrEmpty(_bannerID))
                {
                    MaxSdk.UpdateBannerPosition(_bannerID, AdsManager.Instance.adsSettings.applovinBannerPos);
                }
            }
        }

        private void Banner_OnAdRevenuePaidEvent(string arg1, MaxSdkBase.AdInfo adInfo)
        {
            if (adInfo != null)
            {
                RevenueManager.ReportRevenue_Applovin(adInfo, AdType.Banner);
                RevenueManager.ReportRevenue_Applovin_SE(adInfo, SEAdType.Banner_Ads);

            }
        }

        private void Banner_OnLoadedEvent(string s, MaxSdkBase.AdInfo adInfo)
        {
            _lastBannerLoadedNetwork = adInfo.NetworkName;
             BannerLoaded = true;
            bannerStatus.isLoaded = true;
            CancelInvoke(nameof(RequestBannerInTries));
            bannerStatus.RequestCounter = 0;
            bannerStatus.status= AdStatus.None;

             MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                Debug.Log("applovin banner is initialized");
                if (AdsManager.Instance.adsSettings.bannerAdSdkType is AdSdkType.Applovin)
                {
                    Debug.Log("applovin banner is showing");
                    if(AdsManager.Instance.adsSettings.showBannerOnLoad)
                        AdsManager.Instance.admob.DestroyBanner();

                    AdsManager.Instance.CheckShowBannerOnLoad();
                }
            });
        }

        private void Bannner_OnAdFailEvent(string arg1, MaxSdkBase.ErrorInfo erInfo)
        {
            BannerLoaded = false;
            bannerStatus.isLoaded = false;
            CancelInvoke(nameof(RequestBannerInTries));
            Invoke(nameof(RequestBannerInTries),1);


            GR_Debugger.LogError($"MAX Banner FAILED  : {erInfo}");
        }

        public void DestroyBanner()
        {
            if (bannerStatus.status==AdStatus.showing|| bannerStatus.isLoaded)
            {
                BannerLoaded = false;

                bannerStatus.isLoaded = false;
                bannerStatus.status = AdStatus.None;
                AdsManager.applovinBannerisVisible = false;
                MaxSdk.DestroyBanner(_bannerID);
            }
            else
            {
                GR_Debugger.LogError("Banner is not visible, still trying to Destroy it");
            }
        }

        #endregion

        #region Mrec
        private void InitializeMRec()
        {
            if (!isInitialized)
            {
                GR_Debugger.LogDebug("Applovin: Not Initialized in MREC Request");
                return;
            }

            //MaxSdkCallbacks.MRec.OnAdExpandedEvent += MREC_OnAdExpandedEvent;
            //MaxSdkCallbacks.MRec.OnAdClickedEvent += MREC_OnAdClickedEvent;
            //MaxSdkCallbacks.MRec.OnAdCollapsedEvent += MREC_OnAdCollapsedEvent;
            MaxSdkCallbacks.MRec.OnAdRevenuePaidEvent += MREC_OnAdRevenuePaidEvent;
            MaxSdkCallbacks.MRec.OnAdLoadFailedEvent += MREC_OnAdFailEvent;
            MaxSdkCallbacks.MRec.OnAdLoadedEvent += MREC_OnAdLoadedEvent;

            GR_Debugger.LogDebug("Applovin: Initializing & Creating MRec");

            if (AdsManager.Instance.adsSettings.useCustomApplovinMrecPos)
            {
                float yPivotRatio = AdsManager.Instance.adsSettings.screenRectPointY;//it is the percentage ration to the screen at height where you want to place the mrec
                float xPivotRatio = AdsManager.Instance.adsSettings.screenRectPointX;
                var density = MaxSdkUtils.GetScreenDensity();
                var wdp = (Screen.width * xPivotRatio) / density;
                var hdp = (Screen.height * yPivotRatio) / density;
                Vector2 pos = Vector2.zero;
                pos.x = (wdp) - (150 * xPivotRatio);//300 is the default width of the mrec
                var diff = Screen.height - Screen.safeArea.height;
                diff /= 4;
                diff *= density;

                pos.y = (hdp) + Mathf.Lerp(-diff, diff, yPivotRatio) + (250 * yPivotRatio);//250 is the default height of the mrec
                MaxSdk.CreateMRec(_mrecID, pos.x, pos.y);
            }
            else
            {
                MaxSdk.CreateMRec(_mrecID, AdsManager.Instance.adsSettings.applovinMrecPos);
            }
        }

        void RequestMrecInTries()
        {
            if (mrecStatus.RequestCounter <= maxRequestingTries)
            {
                mrecStatus.RequestCounter++;
                mrecStatus.status = AdStatus.requested;
                LoadMrec();
            }
            else
            {
                mrecStatus.status = AdStatus.not_Found;

            }
        }

        public void RequestApplovingMrec()
        {
            GR_Debugger.LogDebug("Applovin: Mrec not Loaded");
            if (mrecStatus.status != AdStatus.showing && mrecStatus.status != AdStatus.requested)
            {
                CancelInvoke(nameof(RequestMrecInTries));
                mrecStatus.RequestCounter = 0;
                Invoke(nameof(RequestMrecInTries), .5f);

            }
        }

        void LoadMrec()
        {
            if (!string.IsNullOrEmpty(_mrecID))
                MaxSdk.LoadMRec(_mrecID);
            GR_Debugger.LogDebug("Applovin: Loading Mrec");
        }

        internal void RepositionMrec()
        {
            if (MrecLoaded)
            {
                if (!string.IsNullOrEmpty(_mrecID))
                {
                    MaxSdk.UpdateMRecPosition(_mrecID, AdsManager.Instance.adsSettings.applovinMrecPos);
                }
            }
        }


        public void HideMrec()
        {

            if (!string.IsNullOrEmpty(_mrecID))
            {
               mrecStatus.status= AdStatus.None;
                AdsManager.applovinMrecIsVisible = false;
                MaxSdk.HideMRec(_mrecID);
            }
            else
            {
                GR_Debugger.LogError("Mrec is not visible, still trying to Hide it");
            }
        }


        private void MREC_OnAdRevenuePaidEvent(string arg1, MaxSdkBase.AdInfo adInfo)
        {
            if (adInfo != null)
            {
                RevenueManager.ReportRevenue_Applovin(adInfo, AdType.Mrec);
                RevenueManager.ReportRevenue_Applovin_SE(adInfo, SEAdType.Mrec);
            }
        }

        private void MREC_OnAdFailEvent(string arg1, MaxSdkBase.ErrorInfo erInfo)
        {
            MrecLoaded = false;
            mrecStatus.isLoaded = false;
            CancelInvoke(nameof(RequestMrecInTries));
            Invoke(nameof(RequestMrecInTries),1);

            GR_Debugger.LogError($"MAX MREC FAILED : {erInfo}");
        }


        private void MREC_OnAdLoadedEvent(string arg1, MaxSdkBase.AdInfo adInfo)
        {
            _lastMrecLoadedNetwork = adInfo.NetworkName;
            MrecLoaded = true;
            mrecStatus.status = AdStatus.None;
            mrecStatus.isLoaded=true;
            mrecStatus.RequestCounter = 0;
            CancelInvoke(nameof(RequestMrecInTries));
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                AdsManager.Instance.admob.DestroyMrec();
            });
        }


        public void DestroyMrec()
        {
            if (mrecStatus.status== AdStatus.showing||mrecStatus.isLoaded)
            {
                AdsManager.applovinMrecIsVisible = false;

                mrecStatus.status= AdStatus.None;
                mrecStatus.isLoaded = false;
                mrecStatus.RequestCounter=0;
                MaxSdk.DestroyMRec(_mrecID);
                MrecLoaded = false;


            }
            else
            {
                GR_Debugger.LogError("MREC is not visible, still trying to Destroy it");
            }
        }

        public void ShowMrec(AdLocation Placement)
        {
            if (!string.IsNullOrEmpty(_mrecID)&&mrecStatus.isLoaded)
            {

                mrecStatus.status = AdStatus.showing;
                mrecStatus.RequestCounter = 0;
                CancelInvoke(nameof(RequestMrecInTries));
                AdsManager.applovinMrecIsVisible = true;
                AdsManager.admobMrecIsVisible = false;

                MaxSdk.ShowMRec(_mrecID);
                EventsTracker.Instance.TrackAdImpressionStatus(AdsImpressionStatusType.Show, AdType.Mrec, 0, _lastMrecLoadedNetwork, "None", Placement);

            }
            else
            {
                GR_Debugger.LogDebug("Applovin: Mrec not Loaded");
                if (mrecStatus.status != AdStatus.showing && mrecStatus.status != AdStatus.requested)
                {
                    CancelInvoke(nameof(RequestMrecInTries));
                    mrecStatus.RequestCounter = 0;
                    Invoke(nameof(RequestMrecInTries), .5f);

                }
            }
        }




        #endregion

        #region Interstitial Ad

        private void InitializeInterstitialAds()
        {
            MaxSdkCallbacks.Interstitial.OnAdHiddenEvent += Interstitial_OnAdHiddenEvent;
            MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent += Interstitial_OnAdRevenuePaidEvent;
            //MaxSdkCallbacks.Interstitial.OnAdDisplayedEvent += Interstitial_OnAdDisplayed;
            //MaxSdkCallbacks.Interstitial.OnAdClickedEvent += Interstitial_OnAdClicked;
            MaxSdkCallbacks.Interstitial.OnAdLoadedEvent += Interstitial_OnAdLoaded;
            MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent += OnInterstitialLoadFailed;
            MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent += Interstitial_OnAdDisplayFailed;

            RequestInterstitial();
        }



        public override bool HasInterstitial(bool doRequest)
        {
            if (!isInitialized)
                return false;

            var isReady = MaxSdk.IsInterstitialReady(_interstitialID);
            if (!isReady && doRequest)
            {
                GR_Debugger.LogDebug("Applovin: No Interstitial is available");
                if (interstiatialStatus.status != AdStatus.requested)
                {
                    CancelInvoke(nameof(RequestInterstitalInTries));
                    interstiatialStatus.RequestCounter = 0;
                    Invoke(nameof(RequestInterstitalInTries), 2);

                }
            }

            return isReady;
        }

        void RequestInterstitalInTries()
        {
            if (interstiatialStatus.RequestCounter <= maxRequestingTries)
            {
                interstiatialStatus.RequestCounter++;
                interstiatialStatus.status = AdStatus.requested;
                RequestInterstitial();
            }
            else
            {
                interstiatialStatus.status = AdStatus.not_Found;

            }
        }


        public void ShowInterstitial(AdLocation Placement) // You must check HasInterstitialAd() method before calling this function...
        {
            MaxSdk.ShowInterstitial(_interstitialID);
            EventsTracker.Instance.TrackAdImpressionStatus(AdsImpressionStatusType.Show, AdType.Interstitial, 0, "SimpleMax", "None", Placement);

        }

        private void Interstitial_OnAdLoaded(string adUnitId, MaxSdk.AdInfo adInfo)
        {
            CancelInvoke(nameof(RequestInterstitalInTries));
            interstiatialStatus.status = AdStatus.None;
            interstiatialStatus.RequestCounter = 0;
        }
        private void OnInterstitialLoadFailed(string adUnitId, MaxSdk.ErrorInfo errorInfo)
        {
            GR_Debugger.LogError($"Interstitial NOT loaded: {errorInfo.Code} - {errorInfo.Message}");
            CancelInvoke(nameof(RequestInterstitalInTries));
            Invoke(nameof(RequestInterstitalInTries), 1);
        }

        private void Interstitial_OnAdDisplayFailed(string adUnitId, MaxSdkBase.ErrorInfo errorInfo, MaxSdkBase.AdInfo adInfo)
        {
            if (adUnitId != _interstitialID)
                return;

            GR_Debugger.LogError($"AppLovin interstitial failed to display: {errorInfo.Code} - {errorInfo.Message}");
            interstiatialStatus.RequestCounter = 0;
            interstiatialStatus.status = AdStatus.requested;
            CancelInvoke(nameof(RequestInterstitalInTries));
            RequestInterstitalInTries();
            AdsManager.Instance.InterstitialDismissed();
        }

        private void RequestInterstitial()
        {
            MaxSdk.LoadInterstitial(_interstitialID);
        }


        private void Interstitial_OnAdHiddenEvent(string arg1, MaxSdkBase.AdInfo adInfo)
        {
            AdsManager.Instance.InterstitialDismissed();

            EventsTracker.Instance.TrackAdImpressionStatus(AdsImpressionStatusType.Close, AdType.Interstitial, 0f, adInfo.NetworkName);
            interstiatialStatus.RequestCounter = 0;
            interstiatialStatus.status = AdStatus.None;
            CancelInvoke(nameof(RequestInterstitalInTries));
            RequestInterstitalInTries();
        }

        private void Interstitial_OnAdRevenuePaidEvent(string arg1, MaxSdkBase.AdInfo adInfo)
        {

            if (adInfo != null)
            {
                RevenueManager.ReportRevenue_Applovin(adInfo, AdType.Interstitial);
                RevenueManager.ReportRevenue_Applovin_SE(adInfo, SEAdType.Interstitial_Ads);

            }
        }


        #endregion

        #region Rewarded Ad

        void InitializeRewardedAds()
        {
            MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent += Rewarded_OnAdReceivedRewardEvent;
            MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent += Rewarded_OnAdRevenuePaidEvent;
            MaxSdkCallbacks.Rewarded.OnAdLoadedEvent += OnRewardedAdLoaded;
            MaxSdkCallbacks.Rewarded.OnAdHiddenEvent += Rewarded_OnAdHiddenEvent;
            MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent += OnRewardedAdLoadFailedEvent;
            MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent += Rewarded_OnDisplayFailed;



        RequestRewardedAd();
        }

        public void ShowRewardedAd(AdLocation Placement) //You must check HasRewardedAd() method before calling this function...
        {
            if (!HasRewarded(true))
            {
                GR_Debugger.LogError("Rewarded Ad is not available");
                return;
            }
            MaxSdk.ShowRewardedAd(_rewardedID);
            EventsTracker.Instance.TrackAdImpressionStatus(AdsImpressionStatusType.Show, AdType.Rewarded, 0, "SimpleMax", "None", Placement);

            GR_Debugger.LogDebug("Applovin : Showing RewardedAd");
        }

        public override bool HasRewarded(bool doRequest)
        {
            if (!isInitialized)
                return false;

            var isReady = MaxSdk.IsRewardedAdReady(_rewardedID);

            if (!isReady && doRequest)
            {
                if (rewardedStatus.status != AdStatus.requested)
                {
                    CancelInvoke(nameof(RequestRewardedInTries));
                    rewardedStatus.RequestCounter = 0;
                    Invoke(nameof(RequestRewardedInTries), 2);

                }
            }

            return isReady;
        }

        void RequestRewardedInTries()
        {
            if (rewardedStatus.RequestCounter <= maxRequestingTries)
            {
                rewardedStatus.RequestCounter++;
                rewardedStatus.status = AdStatus.requested;
                RequestRewardedAd();
            }
            else
            {
                rewardedStatus.status = AdStatus.not_Found;
            }
        }

        private void OnRewardedAdLoaded(string adUnitId, MaxSdk.AdInfo adInfo)
        {
            GR_Debugger.LogDebug("Rewarded Ad Loaded Successfully");
            CancelInvoke(nameof(RequestRewardedInTries));
            rewardedStatus.status = AdStatus.None;
            rewardedStatus.RequestCounter = 0;
        }

        private void RequestRewardedAd()
        {
            MaxSdk.LoadRewardedAd(_rewardedID);
        }


        private void Rewarded_OnAdHiddenEvent(string arg1, MaxSdkBase.AdInfo adInfo)
        {
            rewardedStatus.RequestCounter = 0;
            rewardedStatus.status = AdStatus.requested;
            CancelInvoke(nameof(RequestRewardedInTries));
            RequestRewardedInTries();

            AdsManager.Instance.OnRewardedAdDismissed(false);

        }


        private void Rewarded_OnAdReceivedRewardEvent(string arg1, MaxSdkBase.Reward arg2, MaxSdkBase.AdInfo arg3)
        {

            AdsManager.Instance.OnRewardedAdDismissed(true);
            rewardedStatus.RequestCounter = 0;
            rewardedStatus.status = AdStatus.requested;
            CancelInvoke(nameof(RequestRewardedInTries));
            RequestRewardedInTries();
        }

        private void OnRewardedAdLoadFailedEvent( string adUnitId,MaxSdk.ErrorInfo errorInfo)
        {
            GR_Debugger.LogError($"Rewarded NOT loaded: {errorInfo.Code} - {errorInfo.Message}");

            CancelInvoke(nameof(RequestRewardedInTries));
            Invoke(nameof(RequestRewardedInTries),1);
        }

        private void Rewarded_OnDisplayFailed(string adUnitId, MaxSdkBase.ErrorInfo errorInfo, MaxSdkBase.AdInfo adInfo)
        {
            GR_Debugger.LogError($"Rewarded failed to display: {errorInfo.Code} - {errorInfo.Message}");
            AdsManager.Instance.OnRewardedAdDismissed(false);
            rewardedStatus.RequestCounter = 0;
            CancelInvoke(nameof(RequestRewardedInTries));
            RequestRewardedInTries();
        }

        private void Rewarded_OnAdRevenuePaidEvent(string arg1, MaxSdkBase.AdInfo adInfo)
        {

            if (adInfo != null)
            {
                RevenueManager.ReportRevenue_Applovin(adInfo, AdType.Rewarded);
                RevenueManager.ReportRevenue_Applovin_SE(adInfo, SEAdType.Rewarded_Video_Ads);

            }

        }

        #endregion

        #region AppOpen

        private void InitializeAppOpen()
        {
            MaxSdkCallbacks.AppOpen.OnAdLoadedEvent += OnAppOpenAdLoaded;
            MaxSdkCallbacks.AppOpen.OnAdRevenuePaidEvent += AppOpen_OnAdRevenuePaidEvent;
            MaxSdkCallbacks.AppOpen.OnAdHiddenEvent += AppOpen_OnAdHiddenEvent;
            MaxSdkCallbacks.AppOpen.OnAdLoadFailedEvent += OnAppOpenLoadFailed;
            MaxSdkCallbacks.AppOpen.OnAdDisplayFailedEvent += OnAppOpenAdDisplayFailed;



            RequestAppOpen();
        }

        public bool HasAppOpen(bool doRequest)
        {
            if (!isInitialized)
                return false;

            var isReady = MaxSdk.IsAppOpenAdReady(_appOpenID);
            if (!isReady && doRequest)
            {
                if (appOpenStatus.status != AdStatus.requested)
                {
                    CancelInvoke(nameof(RequestAppOpenInTries));
                    appOpenStatus.RequestCounter = 0;
                    Invoke(nameof(RequestAppOpenInTries), 2);

                }
            }

            return isReady;
        }

        void RequestAppOpenInTries()
        {
            if (appOpenStatus.RequestCounter <= maxRequestingTries)
            {
                appOpenStatus.RequestCounter++;
                appOpenStatus.status = AdStatus.requested;
                RequestAppOpen();
            }
            else
            {
                appOpenStatus.status = AdStatus.not_Found;

            }
        }

        private void RequestAppOpen()
        {
            if (!string.IsNullOrEmpty(_appOpenID))
                MaxSdk.LoadAppOpenAd(_appOpenID);
            GR_Debugger.LogDebug("Applovin: Loading App open");
        }


        public void ShowAppOpen(AdLocation Placement) // You must check HasAppOpen() method before calling this function...
        {
            GR_Debugger.LogDebug("Applovin: Show App open Called");

            if (AdsManager.ShowingAppOpen)
                return;

            if (!isInitialized)
            {
                GR_Debugger.LogDebug("Applovin : Not initialized");
                return;
            }

            if (!string.IsNullOrEmpty(_appOpenID) && MaxSdk.IsAppOpenAdReady(_appOpenID))
            {
                GR_Debugger.LogDebug("Applovin: Showing App open");
                appOpenStatus.status = AdStatus.showing;
                appOpenStatus.RequestCounter = 0;
                CancelInvoke(nameof(RequestAppOpenInTries));
                AdsManager.Instance.HideAllBanners();
                MaxSdk.ShowAppOpenAd(_appOpenID);

                EventsTracker.Instance.TrackAdImpressionStatus(AdsImpressionStatusType.Show, AdType.AppOpen, 0, "SimpleMax", "None", Placement);
            }
            else
            {
                GR_Debugger.LogDebug("Applovin: App open not ready");
                if (appOpenStatus.status != AdStatus.showing && appOpenStatus.status != AdStatus.requested)
                {
                    CancelInvoke(nameof(RequestAppOpenInTries));
                    appOpenStatus.RequestCounter = 0;
                    Invoke(nameof(RequestAppOpenInTries), 2);
                }
            }
        }

        internal bool IsApplovinAppOpenReady => !string.IsNullOrEmpty(_appOpenID) && MaxSdk.IsAppOpenAdReady(_appOpenID);

        private void OnAppOpenAdLoaded(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            GR_Debugger.LogDebug("Applovin: App open Loaded");
            CancelInvoke(nameof(RequestAppOpenInTries));
            appOpenStatus.isLoaded = true;
            appOpenStatus.RequestCounter = 0;
            appOpenStatus.status = AdStatus.None;

        }

        private void OnAppOpenLoadFailed(string adUnitId, MaxSdk.ErrorInfo errorInfo)
        {
            appOpenStatus.isLoaded = false;
            CancelInvoke(nameof(RequestAppOpenInTries));
            Invoke(nameof(RequestAppOpenInTries), 1);

            GR_Debugger.LogError($"App open NOT loaded: {errorInfo.Code} - {errorInfo.Message}");
        }

        private void AppOpen_OnAdHiddenEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            appOpenStatus.isLoaded = false;
            appOpenStatus.RequestCounter = 0;
            appOpenStatus.status = AdStatus.None;
            CancelInvoke(nameof(RequestAppOpenInTries));
            RequestAppOpenInTries();

            AdsManager.Instance.AppOpenDismissed();
        }

        private void OnAppOpenAdDisplayFailed(string adUnitId, MaxSdk.ErrorInfo errorInfo, MaxSdk.AdInfo adInfo)
        {
            appOpenStatus.isLoaded = false;
            appOpenStatus.RequestCounter = 0;
            appOpenStatus.status = AdStatus.None;
            CancelInvoke(nameof(RequestAppOpenInTries));
            RequestAppOpenInTries();

            AdsManager.Instance.AppOpenDismissed();
            GR_Debugger.LogError($"App Open Ad failed to load: {errorInfo.Code} - {errorInfo.Message}");
        }


        private void AppOpen_OnAdRevenuePaidEvent(string arg1, MaxSdkBase.AdInfo adInfo)
        {
            if (adInfo != null)
            {
                RevenueManager.ReportRevenue_Applovin(adInfo, AdType.AppOpen);
                RevenueManager.ReportRevenue_Applovin_SE(adInfo, SEAdType.Other);
            }
        }

        #endregion

    }
}
