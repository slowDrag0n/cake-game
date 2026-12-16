using DG.Tweening;
using GR.AbTesting;
using GR.Monetization.AdsManagement;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LoadingController : MonoBehaviour
{
    public bool WaitForConsent = false;
    public float LoadDelay = 3f;
    [Tooltip("Max extra seconds to wait after LoadDelay for the SDKs to initialize.")]
    public float MaxSdkWait = 5f;
    [Header("Appopen Ad Options")]
    public bool AppopenAdEnabled = false;
    public float AppopenDelay = 7f;

    private void Awake()
    {
        Application.targetFrameRate = 59;

        // Cleared before LoadingPanel reads it, so every launch uses the regular loading screen with its MREC.
        Profile.FirstTimeFlag = false;
    }

    private void Start()
    {
        // Ads, consent (UMP) and analytics start right away, in parallel with the loading screen.
        StartCoroutine(InitializeAdsCo());

        // Manual loading when not requiring user consent for ads
        if(WaitForConsent == false)
        {
            StartLoading();
        }
    }


    IEnumerator InitializeAdsCo()
    {
        // Wait a frame so AdsManager and EventsTracker are subscribed to the ab test data.
        yield return null;

        if(AdsManager.Instance == null)
        {
            Debug.LogWarning("LoadingController: AdsManager not found, ads and analytics are off.");
            yield break;
        }

        // Must run before the SDKs start, it listens for the remote config result.
        var abTestManager = AdsManager.Instance.GetComponentInChildren<AbTestManager>();
        if(abTestManager != null)
            abTestManager.ONStart();

        AdsManager.Instance.Initialize_AdNetworks();
    }

    public void StartLoading()
    {
        StartCoroutine(LoadGameCo());

        SoundController.Instance.PlayBgm();
    }

    IEnumerator LoadGameCo()
    {
        EventManager.DoFireShowUiEvent(UiType.Loading);

        yield return new WaitForSeconds(LoadDelay);

        // Let the SDKs finish so the first level start event is not lost.
        float waited = 0f;
        while(AdsManager.Instance != null && !AdsManager.loadingFinished && waited < MaxSdkWait)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        if(AdsManager.Instance != null && AdsManager.Instance.adsSettings.showAppOpenOnStartUp
            && !AdsManager.Instance.IsFirstSession && AdsManager.isAppOpenReady)
            AdsManager.Instance.ShowAppOpen(AdLocation.SplashEnd, true);

        SceneManager.LoadScene("Gameplay");

        EventManager.DoFireHideUiEvent(UiType.Loading);
    }
}
