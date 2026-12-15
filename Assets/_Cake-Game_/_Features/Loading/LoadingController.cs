using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LoadingController : MonoBehaviour
{
    public bool WaitForConsent = false;
    public float LoadDelay = 3f;
    [Header("Appopen Ad Options")]
    public bool AppopenAdEnabled = false;
    public float AppopenDelay = 7f;

    private void Awake()
    {
        Application.targetFrameRate = 59;
    }

    private void Start()
    {
        // Manual loading when not requiring user consent for ads
        if(WaitForConsent == false)
        {
            // TODO (Ads): Initialize AdMob when consent is not required.
            //AdmobIntilization.Instance.InitializeAdmob();
            StartLoading();
        }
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

        SceneManager.LoadScene("Gameplay");

        EventManager.DoFireHideUiEvent(UiType.Loading);
    }
}
