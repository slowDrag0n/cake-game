using System;
using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// The "Ad Break" screen that counts down 3-2-1 before an interstitial.
/// Created from Resources the first time it is needed and kept between scenes.
/// </summary>
public class QuickAdScreen : MonoBehaviour
{
    const string PREFAB_NAME = "QuickAdScreen";

    [SerializeField] TextMeshProUGUI _countText;
    [SerializeField] int _seconds = 3;

    static QuickAdScreen _instance;

    Action _onFinished;

    /// <summary>Shows the countdown, then hides it and calls onFinished. Does nothing if it is already running.</summary>
    public static void Show(Action onFinished)
    {
        if(_instance == null)
        {
            _instance = Instantiate(Resources.Load<QuickAdScreen>(PREFAB_NAME));
            DontDestroyOnLoad(_instance.gameObject);
        }

        if(_instance.gameObject.activeSelf)
            return;

        _instance._onFinished = onFinished;
        _instance.gameObject.SetActive(true);
    }

    private void OnEnable()
    {
        GameAds.ShowMrec(AdLocation.QuickAdBreak);
        StartCoroutine(CountdownCo());
    }

    private void OnDisable()
    {
        GameAds.HideMrec();
    }

    IEnumerator CountdownCo()
    {
        for(int i = _seconds; i > 0; i--)
        {
            _countText.text = i.ToString();
            yield return new WaitForSeconds(1f);
        }

        gameObject.SetActive(false);
        _onFinished?.Invoke();
    }
}
