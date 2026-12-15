using UnityEngine;

public class QuickAdScreen : MonoBehaviour
{
    private void OnEnable()
    {
        BigBanner.instance.bannerBigBannerShow();
    }

    private void OnDisable()
    {
        BigBanner.instance.bannerBigBannerHide();
    }
}
