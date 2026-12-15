using System.Collections;
using TMPro;
using UnityEngine;

public class AdCaller : MonoBehaviour
{


    const string FirstUserSessionDoneKey = "FirstUserSessionDone";

    public static AdCaller ins;
    public static int _countAds = 0;
    public float time,takeTime;
    Coroutine co;
    bool isFirstUserSession;
    bool firstInterstitialShown;
    bool firstInterstitialConfirmed;

    private void Awake()
    {
        ins = this;
        isFirstUserSession = PlayerPrefs.GetInt(FirstUserSessionDoneKey, 0) == 0;
        if(isFirstUserSession)
        {
            PlayerPrefs.SetInt(FirstUserSessionDoneKey, 1);
            PlayerPrefs.Save();
        }
    }

    public void Update()
    {
        if(isadshow == false)
        {
            time += Time.deltaTime;
            if(time > RequiredDelay())
            {
                isadshow = true;
            }
        }
    }

    int RequiredDelay()
    {
        if(isFirstUserSession && !firstInterstitialShown)
            return FirebaseHandler.firstSessionInterDelay;
        return FirebaseHandler.adTimer;
    }

    public void NotifyFirstInterstitialShown()
    {
        firstInterstitialShown = true;
    }

    public void NotifyFirstInterstitialFailedToDisplay()
    {
        if(isFirstUserSession && !firstInterstitialConfirmed)
            firstInterstitialShown = false;
    }

    public void ConfirmFirstInterstitialShown()
    {
        firstInterstitialConfirmed = true;
        firstInterstitialShown = true;
    }

    public bool isadshow;
    bool flag = true;

    //fornextlevel
    public void callads()
    {
        if(isadshow == true)
        {
            callads2();
        }
    }
    public void ShowAds(bool val, Ping p)
    {
        if(val)
        {
            try
            {
                callads2();
            }
            catch
            {
                //catch

            }
        }
    }

    public void resetTime()
    {
        time = 0;
        isadshow = false;
        adloadingPanel.SetActive(false);
        Debug.Log(" >>>>>>>>>>>>>>>>>> Reset Time <<<<<<<<<<<<<<<<<<");
    }
    public GameObject adloadingPanel;
    public TextMeshProUGUI loadingtxt;
    public IEnumerator ShowAdAfterCountdownCo()
    {
        Debug.Log("Loading" + isadshow);
        if(isadshow == true)
        {
            if(Application.internetReachability != NetworkReachability.NotReachable)
            {
                //if (AdmobIntilization.Instance.HasAdmobInterstialAvaible() || AdsManager.instance.isMaxReady())
                if(AdsManager.instance.isMaxReady())
                {
                    loadingtxt.text = "3";
                    adloadingPanel.SetActive(true);
                    yield return new WaitForSeconds(1f);
                    loadingtxt.text = "2";
                    yield return new WaitForSeconds(1f);
                    loadingtxt.text = "1";
                    yield return new WaitForSeconds(1);
                    callads2();
                }
            }
        }
    }

    public void AdBreak()
    {
        if(this == null || !isActiveAndEnabled)
            return;

        if(!isadshow)
            return;

        StartCoroutine(ShowAdAfterCountdownCo());
    }

    public static void callads2()
    {
        if(PlayerPrefs.GetInt("NoAds") == 1) return;

        if(PlayerPrefs.GetInt("RemoveAds") == 0)
        {
            if(Application.internetReachability != NetworkReachability.NotReachable)
            {
                AdsManager.instance.ShowInterstitial();
            }
        }
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    private void OnDestroy()
    {
        if(ins == this)
            ins = null;
    }
}
