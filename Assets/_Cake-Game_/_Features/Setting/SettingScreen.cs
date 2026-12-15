using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SettingScreen : UiPanel
{
    public Button CloseBtn;

    private void OnEnable()
    {
        // TODO (Ads): Show MREC / big banner while settings are open.
        //BigBanner.instance.bannerBigBannerShow();
        //AdsManager.Ins.ShowBigBannerAd(GoogleMobileAds.Api.AdPosition.Top);

        CloseBtn.onClick.AddListener(delegate
        {
            EventManager.DoFireHideUiEvent(UiType.Setting);
            SoundController.Instance.PlaySound(SoundType.Click);
        });
    }

    private void OnDisable()
    {
        // TODO (Ads): Hide MREC / big banner when settings close.
        //BigBanner.instance.bannerBigBannerHide();

        //AdsManager.Ins.HideBigBannerAd();
        CloseBtn.onClick.RemoveAllListeners();
    }
}
