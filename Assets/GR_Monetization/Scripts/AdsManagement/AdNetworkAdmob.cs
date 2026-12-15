using System;
using System.Collections;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using GR.Debugger;
using GR.Essectials;
using GR.UserEventsTracker;
using UnityEngine;

namespace GR.Monetization.AdsManagement
{
    public class AdNetworkAdmob : AdNetworkBase
    {
        private BannerView _bannerView, _mrecView;
        private InterstitialAd _interstitialAd;
        private RewardedAd _rewardedAd;
        private AppOpenAd _appOpenAd;

        private bool _loadingAppOpen,_mIsShowingAppOpenAd=false;
        private AdmobImpressionData _bannerImp, _mrecImp, _interImp, _rewardedImp, _appOpenImp;
        internal AdDetail bannerStatus, mrecStatus, appOpenStatus,interstiatialStatus,rewardedStatus;
        
        internal bool isAppopenLoaded
        {
            get
            {
                if (isInitialized && _appOpenAd != null)
                {
                    return _appOpenAd.CanShowAd();
                }
                return false;
            }
        }
        int maxRequestingTries = 2;

        #region SDK Initialize
        internal override void Initialize()
        {
            GR_Debugger.LogDebug("Admob: Initializing");

            SetConfigurations();
            MobileAds.Initialize(HandleInitCompleteAction);
        }

        public void ShowConsentAndInitialize()
        {
            if (!AdsManager.Instance.adsSettings.showConsentMsg)
            {
                Initialize();
            }
            else
            {  
                var request = new ConsentRequestParameters
                {
                    TagForUnderAgeOfConsent = AdsManager.Instance.adsSettings.tagForUnderAgeOfConsent,
                    ConsentDebugSettings = new ConsentDebugSettings { DebugGeography = AdsManager.Instance.adsSettings.debugGeography },
                };

                if (AdsManager.Instance.adsSettings.testAds)
                    request.ConsentDebugSettings.TestDeviceHashedIds = new List<string> { "EABE8471BA39C3DC679041472FADBB62" };

                ConsentInformation.Update(request, OnConsentInfoUpdated);
            }
        }

        void OnConsentInfoUpdated(FormError consentError)
        {
            if (consentError != null)
            {
                UnityEngine.Debug.LogError(consentError);
                return;
            }

            // If the error is null, the consent information state was updated.
            // You are now ready to check if a form is available.
            ConsentForm.LoadAndShowConsentFormIfRequired((FormError formError) =>
            {
                if (formError != null)
                {
                    // Consent gathering failed.
                    //  Debug.Log("consentError 2 " + consentError);
                    UnityEngine.Debug.LogError(consentError);
                    return;
                }

                // Consent has been gathered.
                //   Debug.Log("ConsentInformation.CanRequestAds " + ConsentInformation.CanRequestAds());
                if (ConsentInformation.CanRequestAds())
                {
                    Initialize();
                }
                GR_Debugger.LogDebug("Debug Consent=>" + ConsentInformation.ConsentStatus);
                // StartCoroutine(FirebaseAndAdjustInitialized());
            });

        }

        private static void SetConfigurations() => MobileAds.SetRequestConfiguration(new RequestConfiguration());

        private void HandleInitCompleteAction(InitializationStatus status)
        {
            isInitialized = true;
            GR_Debugger.LogDebug("Admob: Initialized");
            if (!AdsManager.AdsRemoved)
                RequestAppOpenAd();

            RequestRewardedAd();

            StartCoroutine(DeferHeavyAdLoads());
        }

        private IEnumerator DeferHeavyAdLoads()
        {
            if (!AdsManager.AdsRemoved)
            {
                Debug.Log("admob Requesting Ads");
                RequestInterstitial();
                yield return new WaitForSecondsRealtime(2f);
                RequestMrec();
                yield return new WaitForSecondsRealtime(2f);
                RequestBanner();
            }
        }

        #endregion

        #region Banner Ad

        public void ShowBanner()
        {
            GR_Debugger.LogDebug("Admob: Show Banner Called " + bannerStatus.status.ToString());

            if (!isInitialized)
            {
                GR_Debugger.LogDebug("Admob: Not Initialized");
                return;
            }

            if (bannerStatus.isLoaded)
            {
                if (_bannerView != null)
                {
                    GR_Debugger.LogDebug("Admob: Showing Banner");
                    bannerStatus.status = AdStatus.showing;
                    _bannerView.Show();
                    AdsManager.admobBannerisVisible = true;
                    AdsManager.applovinBannerisVisible = false;
                    EventsTracker.Instance.TrackAdImpressionStatus(AdsImpressionStatusType.Show, AdType.Banner, 0f, "Simple_Admob", "Banner");

                }
                else
                {
                    GR_Debugger.LogDebug("Admob: bannerView is null");
                    if (bannerStatus.status != AdStatus.showing && bannerStatus.status != AdStatus.requested)
                    {
                        CancelInvoke(nameof(RequestBannerInTries));
                        bannerStatus.RequestCounter = 0;
                        Invoke(nameof(RequestBannerInTries), 2);

                    }
                }
            }
            else
            {
                GR_Debugger.LogDebug("Admob: banner is is not loaded");
                if (bannerStatus.status != AdStatus.showing && bannerStatus.status != AdStatus.requested)
                {
                    CancelInvoke(nameof(RequestBannerInTries));
                    bannerStatus.RequestCounter = 0;
                    Invoke(nameof(RequestBannerInTries), 2);

                }
            }
        }

        public void RequestAdmobBanner()
        {
            GR_Debugger.LogDebug("Admob: banner is Requesting");
            if (bannerStatus.status != AdStatus.showing && bannerStatus.status != AdStatus.requested)
            {
                CancelInvoke(nameof(RequestBannerInTries));
                bannerStatus.RequestCounter = 0;
                Invoke(nameof(RequestBannerInTries), 2);

            }
        }
        

        void RequestBannerInTries()
        {
            if (bannerStatus.RequestCounter <= maxRequestingTries)
            {
                bannerStatus.RequestCounter++;
                bannerStatus.status= AdStatus.requested;
                RequestBanner();
            }
            else
            {
                bannerStatus.status= AdStatus.not_Found;

            }
        }

        internal void RepositionBanner()
        {
            if (_bannerView != null)
            {
                _bannerView.SetPosition(AdsManager.Instance.adsSettings.admobBannerPos);
            }
        }

         void RequestBanner()
        {
            GR_Debugger.LogDebug($"Admob: Creating Banner");
            if (!base.isInitialized)
            {
                GR_Debugger.LogDebug("Admob: Not banner Initialized");
                return;
            }

            var adUnitId = AdsManager.Instance.adsSettings.testAds ? GR_Extensions.GetAdmobTestID(AdType.Banner) : AdsManager.Instance.adsSettings.bannerId;

            if (string.IsNullOrEmpty(adUnitId))
                return;


            GR_Debugger.LogDebug($"Admob: Creating Banner ");

            AdSize adSize = new AdSize(320, 50);
            if (_bannerView != null)
            {
                _bannerView.OnBannerAdLoaded -= BannerView_OnAdLoaded;
                _bannerView.OnAdFullScreenContentOpened -= BannerView_OnAdOpening;
                _bannerView.OnAdFullScreenContentClosed -= BannerView_OnAdClosed;
                _bannerView.OnBannerAdLoadFailed -= BannerView_OnAdFailedToLoad;
                _bannerView.OnAdPaid -= BannerView_OnPaidEvent;
                _bannerView.Destroy();
                _bannerView = null;
            }

            _bannerImp = new AdmobImpressionData(adUnitId, AdType.Banner);
            _bannerView = new BannerView(adUnitId, adSize, AdsManager.Instance.adsSettings.admobBannerPos);

            _bannerView.OnBannerAdLoaded += BannerView_OnAdLoaded;
            _bannerView.OnAdFullScreenContentOpened += BannerView_OnAdOpening;
            _bannerView.OnAdFullScreenContentClosed += BannerView_OnAdClosed;
            _bannerView.OnBannerAdLoadFailed += BannerView_OnAdFailedToLoad;
            _bannerView.OnAdPaid += BannerView_OnPaidEvent;
            _bannerView.LoadAd(NewAdRequest);

        }

        private void BannerView_OnAdLoaded()
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                bannerStatus.isLoaded = true;
                GR_Debugger.LogDebug("admob: Banner Ad Loaded");
                if (_bannerView != null)
                {
                    _bannerView.Hide();
                }
                bannerStatus.status= AdStatus.None;
                bannerStatus.RequestCounter = 0;
                CancelInvoke(nameof(RequestBannerInTries));
                CheckOnBannerLoadActions();
            });
        }
       
        private void BannerView_OnAdOpening()
        {
           
        }

        private void BannerView_OnAdClosed()
        {
            bannerStatus.isLoaded = false;
        }
        private void BannerView_OnAdFailedToLoad(LoadAdError error)
        {

            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
            bannerStatus.isLoaded = false;
                        CancelInvoke(nameof(RequestBannerInTries));
                        Invoke(nameof(RequestBannerInTries), 1f);

                    
                  GR_Debugger.LogError( "Admob "+ AdType.Banner.ToString()+" "+ error.GetResponseInfo().ToString());
                

            });
        }
       
        private void BannerView_OnPaidEvent(AdValue adValue)
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                RevenueManager.ReportRevenue_Admob(adValue, _bannerImp);
                RevenueManager.ReportRevenue_AdMob_SE(adValue, SEAdType.Banner_Ads, _bannerImp);
            });
        }
       
        private void CheckOnBannerLoadActions()
        {
            if (AdsManager.Instance)
            {
                AdsManager.Instance.CheckShowBannerOnLoad();
            }
        }

        public void HideBanner()
        {
            _bannerView?.Hide();

            if (bannerStatus.status == AdStatus.showing)
            {
                AdsManager.admobBannerisVisible = false;
                bannerStatus.status = AdStatus.None;
            }
        }
       

        public void DestroyBanner()
        {
            if (bannerStatus.status == AdStatus.showing)
            {
                AdsManager.admobBannerisVisible = false;
            }
            if (_bannerView != null)
            {
                _bannerView.OnBannerAdLoaded -= BannerView_OnAdLoaded;
                _bannerView.OnAdFullScreenContentOpened -= BannerView_OnAdOpening;
                _bannerView.OnAdFullScreenContentClosed -= BannerView_OnAdClosed;
                _bannerView.OnBannerAdLoadFailed -= BannerView_OnAdFailedToLoad;
                _bannerView.OnAdPaid -= BannerView_OnPaidEvent;
                _bannerView?.Destroy();
            }

            _bannerView = null;
            bannerStatus.status = AdStatus.None;
            bannerStatus.isLoaded = false;

        }

        #endregion

        #region MREC Ad

        public void showmrec(AdLocation placement)
        {
            if (!isInitialized) return;

            if (mrecStatus.isLoaded)
            {
                if (_mrecView != null)
                {


                    EventsTracker.Instance.TrackAdImpressionStatus(AdsImpressionStatusType.Show, AdType.Mrec, 0f, "simple_admob", "none", placement);

                    mrecStatus.status = AdStatus.showing;
                    AdsManager.admobMrecIsVisible = true;
                    AdsManager.applovinMrecIsVisible = false;
                    _mrecView.Show();
                }
                else
                {
                    GR_Debugger.LogDebug("Admob: MrecView  is null");
                    if (mrecStatus.status != AdStatus.showing && mrecStatus.status != AdStatus.requested)
                    {
                        CancelInvoke(nameof(RequestMrecInTries));
                        mrecStatus.RequestCounter = 0;
                        Invoke(nameof(RequestMrecInTries), .5f);

                    }
                }
            }
            else
            {
                GR_Debugger.LogDebug("Admob: Mrec not Loaded");
                if (mrecStatus.status != AdStatus.showing && mrecStatus.status != AdStatus.requested)
                {
                    CancelInvoke(nameof(RequestMrecInTries));
                    mrecStatus.RequestCounter = 0;
                    Invoke(nameof(RequestMrecInTries), .5f);

                }
            }
        }

        public void RequestAdmonMrec()
        {
            GR_Debugger.LogDebug("Admob: Mrec is Requested");
            if (mrecStatus.status != AdStatus.showing && mrecStatus.status != AdStatus.requested)
            {
                CancelInvoke(nameof(RequestMrecInTries));
                mrecStatus.RequestCounter = 0;
                Invoke(nameof(RequestMrecInTries), .5f);

            }
        }
        

        void RequestMrecInTries()
        {
            if (mrecStatus.RequestCounter <= maxRequestingTries)
            {
                mrecStatus.RequestCounter++;
                mrecStatus.status = AdStatus.requested;
                RequestMrec();
            }
            else
            {
                mrecStatus.status = AdStatus.not_Found;

            }
        }

         void RequestMrec()
        {
            if (isInitialized)
            {
                var adUnitId = AdsManager.Instance.adsSettings.testAds ? GR_Extensions.GetAdmobTestID(AdType.Banner) :
               AdsManager.Instance.adsSettings.mrecId;

                if (string.IsNullOrEmpty(adUnitId)) return;

                if (_mrecView != null)
                {
                    _mrecView.OnBannerAdLoadFailed -= MrecView_OnAdFailedToLoad;
                    _mrecView.OnBannerAdLoaded -= MrecView_Loaded;
                    _mrecView.OnAdPaid -= MrecView_OnPaidEvent;
                    _mrecView.Destroy();
                    _mrecView = null;
                }

                _mrecImp = new AdmobImpressionData(adUnitId, AdType.Mrec);
                _mrecView = new BannerView(adUnitId, new AdSize(300, 250), AdsManager.Instance.adsSettings.admobMrecPos);

                _mrecView.OnBannerAdLoaded += MrecView_Loaded;
                _mrecView.OnBannerAdLoadFailed += MrecView_OnAdFailedToLoad;
                _mrecView.OnAdPaid += MrecView_OnPaidEvent;
                _mrecView.LoadAd(NewAdRequest);
            }
        }




        void MrecView_Loaded()
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                mrecStatus.isLoaded = true;
                _mrecView?.Hide();
                mrecStatus.status = AdStatus.None;
                mrecStatus.RequestCounter = 0;
                CancelInvoke(nameof(RequestMrecInTries));
            });
        }
        private void MrecView_OnAdFailedToLoad(LoadAdError error)
        {
            mrecStatus.isLoaded = false;
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                        CancelInvoke(nameof(RequestMrecInTries));
                        Invoke(nameof(RequestMrecInTries), 1f);
            });
            if (error != null)
            {

               GR_Debugger.LogError("Admob "+ AdType.Mrec.ToString()+" " + error.GetResponseInfo().ToString());
            }
        }

        private void MrecView_OnPaidEvent(AdValue adValue)
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                RevenueManager.ReportRevenue_Admob(adValue, _mrecImp);
                RevenueManager.ReportRevenue_AdMob_SE(adValue, SEAdType.Mrec, _mrecImp);

            });
        }

        public void HideMrec()
        {
            _mrecView?.Hide();
            if (mrecStatus.status == AdStatus.showing)
            {
                AdsManager.admobMrecIsVisible = false;
                mrecStatus.status= AdStatus.None;
            }
        }

        public void DestroyMrec()
        {
            if (mrecStatus.status == AdStatus.showing)
            {
                AdsManager.admobMrecIsVisible = false;
            }
            if (_mrecView != null)
            {
                _mrecView.OnBannerAdLoaded -= MrecView_Loaded;
                _mrecView.OnBannerAdLoadFailed -= MrecView_OnAdFailedToLoad;
                _mrecView.OnAdPaid -= MrecView_OnPaidEvent;
                _mrecView.Destroy();
            }
            _mrecView = null;
            mrecStatus.isLoaded = false;
            mrecStatus.status = AdStatus.None;


        }
        internal void RepositionMrec()
        {
            if (_mrecView != null)
            {
                _mrecView.SetPosition(AdsManager.Instance.adsSettings.admobMrecPos);
            }

        }

        #endregion

        #region Interstitial Ad
        public void ShowInterstitial(AdLocation placement)
        {
            EventsTracker.Instance.TrackAdImpressionStatus(AdsImpressionStatusType.Show, AdType.Interstitial, 0f, "Simple_Admob", "none", placement);
            _interstitialAd.Show();
            

        }
       
        public override bool HasInterstitial(bool doRequest)
        {
            if (!isInitialized) return false;

            if (_interstitialAd != null && _interstitialAd.CanShowAd())
                return true;

            if (doRequest)
            {
                GR_Debugger.LogDebug("Admob: No Interstitial is available");
                if (interstiatialStatus.status != AdStatus.requested)
                {
                    CancelInvoke(nameof(RequestInterstitalInTries));
                    interstiatialStatus.RequestCounter = 0;
                    Invoke(nameof(RequestInterstitalInTries), 2);

                }

            }
            return false;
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



        private void RequestInterstitial()
        {
            var adUnitId = AdsManager.Instance.adsSettings.testAds
                ? GR_Extensions.GetAdmobTestID(AdType.Interstitial)
                : AdsManager.Instance.adsSettings.interstitialId;

            if (string.IsNullOrEmpty(adUnitId)) return;

            _interImp = new AdmobImpressionData(adUnitId, AdType.Interstitial);

            if (_interstitialAd != null)
            {
                _interstitialAd.OnAdFullScreenContentOpened -= InterstitialAd_OnAdOpening;
                  _interstitialAd.OnAdFullScreenContentClosed -= InterstitialAd_OnAdClosed;
                _interstitialAd.OnAdFullScreenContentFailed -= InterstitialAd_OnDisplayFailed;
                _interstitialAd.OnAdPaid -= InterstitialAd_OnPaidEvent;

                _interstitialAd.Destroy();
                _interstitialAd = null;
            }

            InterstitialAd.Load(adUnitId, NewAdRequest, OnInterstitialAdLoaded);

        }


        private void OnInterstitialAdLoaded(InterstitialAd ad, LoadAdError error)
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {

                if (error != null || ad == null)
                {
                    InterstitialAd_OnAdFailedToLoad(error);
                    return;
                }

                interstiatialStatus.RequestCounter = 0;
                interstiatialStatus.status = AdStatus.None;
                CancelInvoke(nameof(RequestInterstitalInTries));
                _interstitialAd = ad;
                _interstitialAd.OnAdFullScreenContentOpened += InterstitialAd_OnAdOpening;
                _interstitialAd.OnAdFullScreenContentClosed += InterstitialAd_OnAdClosed;
                _interstitialAd.OnAdFullScreenContentFailed += InterstitialAd_OnDisplayFailed;
                _interstitialAd.OnAdPaid += InterstitialAd_OnPaidEvent;
            });
        }

        private void InterstitialAd_OnAdOpening()
        {
        }

        private void InterstitialAd_OnAdClosed()
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                AdsManager.Instance.InterstitialDismissed();
                interstiatialStatus.RequestCounter = 0;
                interstiatialStatus.status = AdStatus.requested;
                RequestInterstitalInTries();
                CancelInvoke(nameof(RequestInterstitalInTries));
            });
        }

        private void InterstitialAd_OnPaidEvent(AdValue adValue)
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                RevenueManager.ReportRevenue_Admob(adValue, _interImp);
                RevenueManager.ReportRevenue_AdMob_SE(adValue, SEAdType.Interstitial_Ads, _interImp);
            });
        }
        private void InterstitialAd_OnAdFailedToLoad(AdError error)
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (error != null)
                {
                    GR_Debugger.LogError("Admob" + AdType.Interstitial.ToString() + " " + error.ToString());
                }
                  CancelInvoke(nameof(RequestInterstitalInTries));
                  Invoke(nameof(RequestInterstitalInTries), 1.2f);
            });
        }

        private void InterstitialAd_OnDisplayFailed(AdError error)
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                GR_Debugger.LogError($"AdMob interstitial failed to display: {error}");
                interstiatialStatus.RequestCounter = 0;
                interstiatialStatus.status = AdStatus.requested;
                RequestInterstitalInTries();
                CancelInvoke(nameof(RequestInterstitalInTries));
                AdsManager.Instance. InterstitialDismissed();
            });
        }

        #endregion

        #region Rewarded Ad
        public void ShowRewardedAd(AdLocation Placement)
        {


            _rewardedAd.Show(RewardedAd_OnUserEarnedReward);

            EventsTracker.Instance.TrackAdImpressionStatus(AdsImpressionStatusType.Show, AdType.Rewarded,
             0f, "Simple_Admob", "none", Placement);


            GR_Debugger.LogDebug("Admob : Showing RewardedAd");
        }

        public override bool HasRewarded(bool doRequest)
        {
            if (!isInitialized) return false;

            if (_rewardedAd != null && _rewardedAd.CanShowAd())
                return true;

            if (doRequest)
            {
                GR_Debugger.LogDebug("Admob: Reward  is not Available");
                if (rewardedStatus.status != AdStatus.requested)
                {
                    CancelInvoke(nameof(RequestRewardedInTries));
                    rewardedStatus.RequestCounter = 0;
                    Invoke(nameof(RequestRewardedInTries), 2);

                }
            }

            return false;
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

        private void RequestRewardedAd()
        {
            var adUnitId = AdsManager.Instance.adsSettings.testAds ? GR_Extensions.GetAdmobTestID(AdType.Rewarded) :
                AdsManager.Instance.adsSettings.rewardedId;

            if (string.IsNullOrEmpty(adUnitId)) return;


            _rewardedImp = new AdmobImpressionData(adUnitId, AdType.Rewarded);

            if (_rewardedAd != null)
            {
                _rewardedAd.OnAdFullScreenContentOpened -= RewardedAd_OnAdOpening;
                _rewardedAd.OnAdFullScreenContentClosed -= RewardedAd_OnAdClosed;
                _rewardedAd.OnAdFullScreenContentFailed -= RewardedAd_OnDisplayFailed;
                _rewardedAd.OnAdPaid -= RewardedAd_OnPaidEvent;

                _rewardedAd.Destroy();
                _rewardedAd = null;
            }


            RewardedAd.Load(adUnitId, NewAdRequest, OnRewardedAdLoaded);

        }

        private void OnRewardedAdLoaded(RewardedAd ad, LoadAdError error)
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {

                if (error != null || ad == null)
                {
                    //Debug.LogError("Rewarded ad failed to load an ad with error : " + error);
                    RewardedAd_OnAdFailedToLoad(error);
                    return;
                }
                rewardedStatus.RequestCounter = 0;
                rewardedStatus.status = AdStatus.None;
                CancelInvoke(nameof(RequestRewardedInTries));
                _rewardedAd = ad;
                _rewardedAd.OnAdFullScreenContentOpened += RewardedAd_OnAdOpening;
                _rewardedAd.OnAdFullScreenContentClosed += RewardedAd_OnAdClosed;
                _rewardedAd.OnAdFullScreenContentFailed += RewardedAd_OnDisplayFailed;
                _rewardedAd.OnAdPaid += RewardedAd_OnPaidEvent;
            });
        }

        private void RewardedAd_OnAdOpening()
        {
        }

        private void RewardedAd_OnAdClosed()
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                rewardedStatus.RequestCounter = 0;
                CancelInvoke(nameof( RequestRewardedInTries));
                RequestRewardedInTries();
                AdsManager.Instance.OnRewardedAdDismissed(false);
            });
        }
        private void RewardedAd_OnPaidEvent(AdValue adValue)
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {

                RevenueManager.ReportRevenue_Admob(adValue, _rewardedImp);
                RevenueManager.ReportRevenue_AdMob_SE(adValue, SEAdType.Rewarded_Video_Ads, _rewardedImp);

            });
        }
        private void RewardedAd_OnAdFailedToLoad(AdError error)
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (error != null)
                    GR_Debugger.LogError("Admob" + AdType.Rewarded.ToString() + error.ToString());

                CancelInvoke(nameof(RequestRewardedInTries));
                Invoke(nameof(RequestRewardedInTries), 1.2f);


            });
        }
        private void RewardedAd_OnDisplayFailed(AdError error)
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (error != null)
                    GR_Debugger.LogError("Admob " + AdType.Rewarded + " failed to display " + error);

                AdsManager.Instance.OnRewardedAdDismissed(false);
                rewardedStatus.RequestCounter = 0;
                CancelInvoke(nameof(RequestRewardedInTries));
                RequestRewardedInTries();
            });
        }
        private void RewardedAd_OnUserEarnedReward(Reward reward)
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                AdsManager.Instance.OnRewardedAdDismissed(true);
            });
        }

        #endregion

        #region AppOpen

        private void RequestAppOpenAd()
        {
            var adUnitId = AdsManager.Instance.adsSettings.testAds ? GR_Extensions.GetAdmobTestID(AdType.AppOpen) :
                AdsManager.Instance.adsSettings.appOpenId;

            if (string.IsNullOrEmpty(adUnitId)) return;

            if (_appOpenAd != null)
            {

                _appOpenAd.OnAdFullScreenContentFailed -= AppOpenAd_OnAdFailedToPresentFullScreenContent;

                _appOpenAd.OnAdFullScreenContentFailed -= AppOpenAd_OnAdFailedToPresentFullScreenContent;

                _appOpenAd.OnAdFullScreenContentClosed -= AppOpenAd_OnAdDidDismissFullScreenContent;

                _appOpenAd.OnAdPaid -= AppOpenAd_OnPaidEvent;

                _appOpenAd.Destroy();
                _appOpenAd = null;
            }

            GR_Debugger.LogDebug("Admob: Loading App open");


            _loadingAppOpen = true;
            _appOpenImp = new AdmobImpressionData(adUnitId, AdType.AppOpen);
            AppOpenAd.Load(adUnitId, NewAdRequest, AppOpenResponse);
        }

        private void AppOpenResponse(AppOpenAd ad, LoadAdError error)
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {

                _loadingAppOpen = false;

                if (error == null && ad != null)
                {
                    GR_Debugger.LogDebug("Admob: App open Loaded");
                    _appOpenAd = ad;

                    _appOpenAd.OnAdFullScreenContentOpened += AppOpenAd_OnAdDidPresentFullScreenContent;

                    _appOpenAd.OnAdFullScreenContentFailed += AppOpenAd_OnAdFailedToPresentFullScreenContent;

                    _appOpenAd.OnAdFullScreenContentClosed += AppOpenAd_OnAdDidDismissFullScreenContent;

                    _appOpenAd.OnAdPaid += AppOpenAd_OnPaidEvent;

                    appOpenStatus.status = AdStatus.None;
                    appOpenStatus.RequestCounter = 0;
                    CancelInvoke(nameof(RequestAppOpenInTries));
                }
                else
                {
                    GR_Debugger.LogDebug($"Admob: App open Not Loaded");

                    if (error != null)
                    {
                        GR_Debugger.LogDebug($"App open error is {error}");
                    }

                    if (ad != null)
                    {
                        GR_Debugger.LogDebug($"App open responseInfo is {ad.GetResponseInfo()}");
                    }
                    CancelInvoke(nameof(RequestAppOpenInTries));
                    Invoke(nameof(RequestAppOpenInTries), 1.2f);

                    LoadNextAppOpen();
                }
            });

        }


        public void ShowAppOpen(AdLocation Placement)
        {
            GR_Debugger.LogDebug("Admob: Show App open Called");

            if (AdsManager.ShowingAppOpen)
            {
                return;
            }

            if (!isInitialized || _mIsShowingAppOpenAd)
            {
                GR_Debugger.LogDebug("Admob: Either Not Initialized or Already Showing App open");
                return;
            }

            if (_appOpenAd != null)
            {
                if (!_appOpenAd.CanShowAd())
                {
                    DestroyAppOpen();
                    return;
                }
                GR_Debugger.LogDebug("Admob: Showing App open");
                AdsManager.Instance.HideAllBanners();
                EventsTracker.Instance.TrackAdImpressionStatus(AdsImpressionStatusType.Show, AdType.AppOpen, 0f, "Simple_Admob", "None", Placement);

                _appOpenAd.Show();
            }
            else if (!_loadingAppOpen)
            {
                GR_Debugger.LogDebug("Admob: App open was null");
                if (appOpenStatus.status != AdStatus.requested)
                {
                    appOpenStatus.RequestCounter = 0;
                    CancelInvoke(nameof(RequestAppOpenInTries));
                    RequestAppOpenInTries();
                }
            }

        }

        private void AppOpenAd_OnPaidEvent(AdValue adValue)
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {

                RevenueManager.ReportRevenue_Admob(adValue, _appOpenImp);
                RevenueManager.ReportRevenue_AdMob_SE(adValue, SEAdType.Other, _appOpenImp);

            });
        }

        private void AppOpenAd_OnAdDidDismissFullScreenContent()
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                DestroyAppOpen();
                AdsManager.Instance.AppOpenDismissed();
                _mIsShowingAppOpenAd = false;
                CancelInvoke(nameof(RequestAppOpenInTries));
                appOpenStatus.RequestCounter = 0;
                Invoke(nameof(RequestAppOpenInTries),1.2f);
            });
        }
        private void AppOpenAd_OnAdFailedToPresentFullScreenContent(AdError error)
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {

                if (error != null)
                    GR_Debugger.LogError("Admob" + AdType.AppOpen.ToString() + error.ToString());

                LoadNextAppOpen();
                Invoke(nameof(RequestAppOpenInTries), 1.2f);
                CancelInvoke(nameof(RequestAppOpenInTries));
                appOpenStatus.RequestCounter = 0;

                AdsManager.Instance.AppOpenDismissed();
                _mIsShowingAppOpenAd = false;
            });
        }
        private void AppOpenAd_OnAdDidPresentFullScreenContent()
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {

                _mIsShowingAppOpenAd = true;
            });
        }

        private void LoadNextAppOpen()
        {
            GR_Debugger.LogDebug($"Loading Next App open ");
            DestroyAppOpen();
        }

        void RequestAppOpenInTries()
        {
            if (appOpenStatus.RequestCounter <= maxRequestingTries)
            {
                appOpenStatus.RequestCounter++;
                appOpenStatus.status = AdStatus.requested;
                RequestAppOpenAd();
            }
            else
            {
                appOpenStatus.status = AdStatus.not_Found;

            }
        }

        private void DestroyAppOpen()
        {
            GR_Debugger.LogDebug("Admob: Destroying App open");
            _mIsShowingAppOpenAd = false;
            if (_appOpenAd != null)
            {
                _appOpenAd.OnAdFullScreenContentOpened -= AppOpenAd_OnAdDidPresentFullScreenContent;
                _appOpenAd.OnAdFullScreenContentFailed -= AppOpenAd_OnAdFailedToPresentFullScreenContent;
                _appOpenAd.OnAdFullScreenContentClosed -= AppOpenAd_OnAdDidDismissFullScreenContent;
                _appOpenAd.OnAdPaid -= AppOpenAd_OnPaidEvent;
                _appOpenAd.Destroy();
            }
            _appOpenAd = null;
            
        }

        #endregion

        private static AdRequest NewAdRequest => new AdRequest();
    }
}
