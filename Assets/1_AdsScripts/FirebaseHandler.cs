using Firebase;
using Firebase.Analytics;
using Firebase.Crashlytics;
using Firebase.Extensions;
using Firebase.RemoteConfig;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

public class FirebaseHandler : MonoBehaviour
{
    public static FirebaseHandler Instance;

    DependencyStatus dependencyStatus = DependencyStatus.UnavailableOther;

    // Remote Config Variables
    public static bool isRemoteConfigReady = false;
    public static bool isAppOpenEnabled = true;
    public static bool isBannerOn = true;
    public static bool isInterstitialOn = true;
    public static bool isMRecOn = true;

    public string levelOrderJson;
    public static int adTimer = 30;
    public static int userInactivityTimer = 20;
    public static int firstSessionInterDelay = 50;
    public int[] orderLevels;

    FirebaseApp app = null;

    private void Awake()
    {
        if(Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    private void Start()
    {
        // FIX: Use ContinueWithOnMainThread instead of ContinueWith
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            dependencyStatus = task.Result;

            if(dependencyStatus == DependencyStatus.Available)
            {
                InitializeFirebase();
            }
            else
            {
                Debug.LogError("Firebase Dependency Error : " + dependencyStatus);
            }
        });
    }

    void InitializeFirebase()
    {
        app = FirebaseApp.DefaultInstance;

        FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
        FirebaseAnalytics.SetUserProperty(FirebaseAnalytics.UserPropertySignUpMethod, "Google");
        Crashlytics.ReportUncaughtExceptionsAsFatal = true;

        DebugLog("Firebase Initialized");

        InitializeRemoteConfigDefaults();
    }

    private void InitializeRemoteConfigDefaults()
    {
        var defaults = new Dictionary<string, object>()
        {
            { "isAppOpenEnabled"        , true },
            { "isBannerOn"              , false },
            { "isInterstitialOn"        , true },
            { "isMRecOn"                , true },
            { "levelOrderJson"          , "[0,1,2]" },
            { "TakeAdTimer_st"          , "30" },
            { "userInactivityTimer_st"  , "20" },
            { "firstSessionInterDelay"  , "50" }
        };

        FirebaseRemoteConfig.DefaultInstance.SetDefaultsAsync(defaults)
            .ContinueWithOnMainThread(task =>
            {
                DebugLog("RemoteConfig configured and ready!");

                FetchRemoteConfigs(ApplyRemoteConfig);
            });
    }

    void FetchRemoteConfigs(Action onFetchAndActivateSuccessful)
    {
        if(app == null)
        {
            Debug.LogError($"Do not use Firebase until it is properly initialized by calling {nameof(InitializeFirebase)}.");
            return;
        }

        DebugLog("Fetching data...");

        FirebaseRemoteConfig.DefaultInstance.FetchAsync(TimeSpan.FromHours(1))
            .ContinueWithOnMainThread(task =>
            {
                if(!task.IsCompleted || task.IsFaulted)
                {
                    Debug.LogError($"FetchAsync incomplete: Status '{task.Status}'");
                    ApplyRemoteConfig();
                    return;
                }

                ActivateRetrievedRemoteConfigValues(onFetchAndActivateSuccessful);
            });
    }

    private void ActivateRetrievedRemoteConfigValues(Action onFetchAndActivateSuccessful)
    {
        var remoteConfig = FirebaseRemoteConfig.DefaultInstance;
        var info = remoteConfig.Info;
        if(info.LastFetchStatus == LastFetchStatus.Success)
        {
            remoteConfig.ActivateAsync().ContinueWithOnMainThread(
              previousTask =>
              {
                  DebugLog($"Remote data loaded and ready (last fetch time {info.FetchTime}).");
                  onFetchAndActivateSuccessful();
              });
        }
        else
        {
            DebugLog("Remote fetch unsuccessful, using defaults.");
            ApplyRemoteConfig();
        }
    }

    void ApplyRemoteConfig()
    {
        var config = FirebaseRemoteConfig.DefaultInstance;

        isAppOpenEnabled = config.GetValue("isAppOpenEnabled").BooleanValue;
        isBannerOn = config.GetValue("isBannerOn").BooleanValue;
        isInterstitialOn = config.GetValue("isInterstitialOn").BooleanValue;
        isMRecOn = config.GetValue("isMRecOn").BooleanValue;
        levelOrderJson = config.GetValue("levelOrderJson").StringValue;
        adTimer = int.Parse(config.GetValue("TakeAdTimer_st").StringValue);
        userInactivityTimer = int.Parse(config.GetValue("userInactivityTimer_st").StringValue);
        firstSessionInterDelay = int.Parse(config.GetValue("firstSessionInterDelay").StringValue);

        isRemoteConfigReady = true;

        orderLevels = levelOrderJson
            .Trim('[', ']')
            .Split(',')
            .Select(int.Parse)
            .ToArray();

        DebugLog("========= Remote Config =========");
        DebugLog("Appopen : " + isAppOpenEnabled);
        DebugLog("Banner : " + isBannerOn);
        DebugLog("Interstitial : " + isInterstitialOn);
        DebugLog("MRec : " + isMRecOn);
        DebugLog("JSON : " + levelOrderJson);
        DebugLog("Ad Timer : " + adTimer);
        DebugLog("Inactivity Timer : " + userInactivityTimer);
        DebugLog("First Inter Delay : " + firstSessionInterDelay);
    }

    void DebugLog(string message)
    {
        Debug.Log($"Firebase: {message}");
    }
}