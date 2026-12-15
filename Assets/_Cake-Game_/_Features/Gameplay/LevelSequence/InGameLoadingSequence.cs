using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InGameLoadingSequence : LevelSequence
{
    protected override void Start()
    {
        var canvas = GetComponentInChildren<Canvas>(true);
        canvas.worldCamera = Camera.main;
    }

    private void OnEnable()
    {
        // TODO (Ads): Show MREC / big banner while the in-game loading sequence is visible.
        //BigBanner.instance.bannerBigBannerShow();
        //AdsManager.Ins.ShowBigBannerAd(GoogleMobileAds.Api.AdPosition.Top);
    }

    private void OnDisable()
    {
        // TODO (Ads): Hide MREC / big banner when the in-game loading sequence closes.
        //BigBanner.instance.bannerBigBannerHide();
        //AdsManager.Ins.HideBigBannerAd();
    }
}
