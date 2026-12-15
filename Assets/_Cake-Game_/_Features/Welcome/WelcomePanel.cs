using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Welcome / privacy consent panel shown only to new users.
/// Pauses the game (timeScale 0) while open; Agree closes it and resumes (timeScale 1);
/// Policy opens the privacy policy URL.
/// It starts nothing itself: LoadingController waits until it is closed, then starts the SDKs and the loading.
/// Lives on the root of the WelcomeCanvas prefab.
/// </summary>
public class WelcomePanel : MonoBehaviour
{
    [SerializeField] private Button agreeButton;
    [SerializeField] private Button policyButton;
    [Tooltip("Opened by the Policy button.")]
    [SerializeField] private string privacyPolicyUrl = "";

    /// <summary>True while the panel is on screen. LoadingController waits on this before starting anything.</summary>
    public static bool IsOpen { get; private set; }

    /// <summary>Raised once when the user agrees and the panel closes.</summary>
    public static event Action Closed;

    private void Awake()
    {
        // Decided in Awake so IsOpen is set before LoadingController.Start runs.
        if(Profile.FirstTimeFlag)
        {
            Profile.WelcomePending = true;
            // Nothing else clears it, so without this the panel would come back on every launch.
            Profile.FirstTimeFlag = false;
        }

        if(!Profile.WelcomePending)
        {
            IsOpen = false;
            gameObject.SetActive(false);
            return;
        }

        if(agreeButton != null)
            agreeButton.onClick.AddListener(OnClickAgree);

        if(policyButton != null)
            policyButton.onClick.AddListener(OnClickPolicy);

        Show();
    }

    private void Show()
    {
        IsOpen = true;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        Time.timeScale = 0f;
    }

    private void OnClickAgree()
    {
        if(!IsOpen)
            return;

        Profile.WelcomePending = false;
        IsOpen = false;
        Time.timeScale = 1f;
        gameObject.SetActive(false);
        Closed?.Invoke();
    }

    private void OnClickPolicy()
    {
        if(string.IsNullOrWhiteSpace(privacyPolicyUrl))
        {
            Debug.LogWarning("WelcomePanel: privacy policy URL is not set.");
            return;
        }

        Application.OpenURL(privacyPolicyUrl.Trim());
    }

    private void OnDestroy()
    {
        if(agreeButton != null) agreeButton.onClick.RemoveListener(OnClickAgree);
        if(policyButton != null) policyButton.onClick.RemoveListener(OnClickPolicy);

        // Never leave the game frozen if the panel goes away while open.
        if(IsOpen)
        {
            IsOpen = false;
            Time.timeScale = 1f;
        }
    }
}
