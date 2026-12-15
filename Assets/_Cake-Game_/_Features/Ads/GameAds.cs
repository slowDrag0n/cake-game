using System;
using GR.Monetization.AdsManagement;
using UnityEngine;

/// <summary>
/// Game side entry point to AdsManager. Safe to call when AdsManager is missing,
/// e.g. when the Gameplay scene is played directly in the editor.
/// </summary>
public static class GameAds
{
    /// <summary>Shows the MREC and hides the banner while it is visible.</summary>
    public static void ShowMrec(AdLocation placement)
    {
        if(AdsManager.Instance == null)
            return;

        AdsManager.Instance.ShowMrec(placement);

        if(AdsManager.admobMrecIsVisible || AdsManager.applovinMrecIsVisible)
            AdsManager.Instance.HideBanner();
    }

    /// <summary>Hides the MREC and brings the banner back.</summary>
    public static void HideMrec()
    {
        if(AdsManager.Instance == null)
            return;

        AdsManager.Instance.HideMrec();
        AdsManager.Instance.ShowBanner();
    }

    /// <summary>
    /// Shows the 3-2-1 "Ad Break" screen and then an interstitial. Does nothing when no ad can play:
    /// none loaded, ad gap not over, or the player has not reached the remote config "adAtLevel".
    /// </summary>
    public static void PlayInterstitial(AdLocation placement)
    {
        if(AdsManager.Instance == null || Profile.Level + 1 < AdsManager.Instance.AdAtLevel)
            return;

        if(!AdsManager.Instance.CanPlayInterstitial)
            return;

        QuickAdScreen.Show(() => AdsManager.Instance.PlayInterstitialAd(placement));
    }

    /// <summary>Plays a rewarded ad. onReward is only called when the ad was completed.</summary>
    public static void PlayRewarded(Action onReward, AdLocation placement)
    {
        if(AdsManager.Instance == null)
        {
            Debug.LogWarning("GameAds: AdsManager not found, start from the Loading scene to test rewarded ads.");
            return;
        }

        AdsManager.Instance.PlayRewardedAd(completed =>
        {
            if(completed)
                onReward?.Invoke();
        }, placement);
    }
}
