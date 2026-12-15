using System;
using GR.Monetization.AdsManagement;
using UnityEngine;
using UnityEngine.UI;
using GR.Debugger;

public class AdTesting : MonoBehaviour
{
    public Text Text;
    //public void ShowBanner() => AdsManager.Instance.ShowBanner();
 
    //public void Hide() => AdsManager.Instance.HideBanner();
 
    //public void DestroyBanner() => AdsManager.Instance.DestroyBanner();
 
    public void ShowInterstitial() => AdsManager.Instance.PlayInterstitialAd(AdLocation.Testing);
 
    public void ShowRewarded()
    {
        AdsManager.Instance.PlayRewardedAd((status)=>
        {
            GR_Debugger.ShowAndroidToast(status ? "Rewarded Ad Completed" : "Rewarded Ad NOT Completed");
        }, AdLocation.UnDefine);
    }
 
    //public void ShowMrec() => AdsManager.Instance.ShowMrec(AdLocation.Testing);
 
    //public void HideMrec() => AdsManager.Instance.HideMrec();
 
    //public void DestroyMrec() => AdsManager.Instance.DestroyMrec();
 
    public void ShowAppOpen() => AdsManager.Instance.ShowAppOpen(AdLocation.Testing);

    public void SwitchToAdmob()
    {
        GR_Debugger.LogDebug("Switching to Admob");
        AdsManager.Instance.adsSettings.OverrideAllPrioritiesTo(AdSdkType.Admob);
    }
    
    public void SwitchToApplovin()
    {
        GR_Debugger.LogDebug("Switching to Applovin");
        AdsManager.Instance.adsSettings.OverrideAllPrioritiesTo(AdSdkType.Applovin);
    }
    private void Update()
    {
        Text.text="  "+AdsManager.Instance.adGapTimer.ToString("F2");
    }
}