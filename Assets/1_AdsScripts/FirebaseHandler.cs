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
    public static bool isArrangeByOrder = true;
    public static bool isBannerOn = true;
    public static bool isInterstitialOn = true;
    public static bool isMRecOn = true;
    public static bool isUserInActivity = true;

    public string jsonValue;
    public static int adTimer = 30;
    public static int userInactivityTimer = 20;
    public int[] orderLevels;

    FirebaseApp app = null;

    private void Awake()
    {
        Instance = this;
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
            { "isArrangeByOrder_Remote" , true },
            { "isBannerOn"              , false },
            { "isInterstitialOn"        , true },
            { "isMRecOn"                , true },
            { "isUserInActivity"        , true },
            { "jsonValue"               , "[19,13,2,3,4,5,6,7,8,9,10,11,12,1,14,15,16,17,18,0]" },
            { "TakeAdTimer_st"          , "30" },
            { "userInactivityTimer_st"  , "20" }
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
                if(!task.IsCompleted)
                {
                    Debug.LogError($"FetchAsync incomplete: Status '{task.Status}'");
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
    }

    void ApplyRemoteConfig()
    {
        var config = FirebaseRemoteConfig.DefaultInstance;

        isArrangeByOrder = config.GetValue("isArrangeByOrder_Remote").BooleanValue;
        isBannerOn = config.GetValue("isBannerOn").BooleanValue;
        isInterstitialOn = config.GetValue("isInterstitialOn").BooleanValue;
        isMRecOn = config.GetValue("isMRecOn").BooleanValue;
        isUserInActivity = config.GetValue("isUserInActivity").BooleanValue;

        jsonValue = config.GetValue("jsonValue").StringValue;
        orderLevels = jsonValue
            .Trim('[', ']')
            .Split(',')
            .Select(int.Parse)
            .ToArray();

        adTimer = int.Parse(config.GetValue("TakeAdTimer_st").StringValue);
        userInactivityTimer = int.Parse(config.GetValue("userInactivityTimer_st").StringValue);

        DebugLog("========= Remote Config =========");
        DebugLog("Arrange By Order : " + isArrangeByOrder);
        DebugLog("Banner : " + isBannerOn);
        DebugLog("Interstitial : " + isInterstitialOn);
        DebugLog("MRec : " + isMRecOn);
        DebugLog("User Inactivity : " + isUserInActivity);
        DebugLog("JSON : " + jsonValue);
        DebugLog("Ad Timer : " + adTimer);
        DebugLog("User Inactivity Timer : " + userInactivityTimer);
    }

    void DebugLog(string message)
    {
        Debug.Log($"Firebase: {message}");
    }
}