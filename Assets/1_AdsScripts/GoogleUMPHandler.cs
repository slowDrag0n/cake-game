using GoogleMobileAds.Ump.Api;
using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Events;

public class GoogleUMPHandler : MonoBehaviour
{
    public UnityEvent OnGathered;

    Action consentGatheredAction;

    // We pass an Action so we know exactly when to initialize the AdMob SDK
    public void GatherConsent(Action onConsentGathered)
    {
        var debugSettings = new ConsentDebugSettings
        {
            // Geography appears as in EEA for debug devices.
            DebugGeography = DebugGeography.EEA,
            TestDeviceHashedIds = new List<string>
            {
                "e7f20ad5-35f4-4e11-9b16-1b450a11f74e" // a50 ld player emulator
            }
        };

        // Create a ConsentRequestParameters object.
        ConsentRequestParameters request = new ConsentRequestParameters
        {
            ConsentDebugSettings = debugSettings,
        };

        consentGatheredAction = onConsentGathered;

        // Check the current consent information status.
        ConsentInformation.Update(request, OnConsentInfoUpdated);
    }

    void OnConsentInfoUpdated(FormError consentError)
    {
        if(consentError != null)
        {
            Debug.LogError($"Consent form update error:{consentError.ErrorCode}-{consentError.Message}");
            Debug.Log($"Consent Status: {ConsentInformation.ConsentStatus.ToString()}");

            // If an error occurs, check if we can still request ads using prior session consent.
            AttemptAdsInitialization();

            return;
        }

        // Load and show the consent form if required.
        ConsentForm.LoadAndShowConsentFormIfRequired((FormError formError) =>
        {
            if(formError != null)
            {
                // Consent gathering failed.
                Debug.LogError($"Consent form error:{formError.ErrorCode}-{formError.Message}");
            }

            // Consent has been gathered or is not required. Check if we can request ads.
            if(ConsentInformation.CanRequestAds())
            {
                AttemptAdsInitialization();
            }
        });
    }


    private void AttemptAdsInitialization()
    {
        if(ConsentInformation.CanRequestAds())
        {
            Debug.Log("Can request ads now.");
            consentGatheredAction?.Invoke();
            //OnGathered?.Invoke();
        }
    }
}