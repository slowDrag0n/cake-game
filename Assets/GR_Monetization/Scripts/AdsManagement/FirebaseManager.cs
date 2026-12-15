using System.Collections;
using System.Threading.Tasks;
using Firebase;
using Firebase.Analytics;
using Firebase.RemoteConfig;
using GR.Debugger;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace GR.Monetization.AdsManagement
{
    public class FirebaseManager : MonoBehaviour
    {
        public static bool hasInitialized;
        private static FirebaseRemoteConfig _remoteConfig;
        static FirebaseManager instance;
        public  delegate void RemoteConfigDataLoadEvent();
        public static event RemoteConfigDataLoadEvent OnRemoteConfigDataLoad;
        public delegate void RemoteConfigDataFailedEvent();
        public static event RemoteConfigDataLoadEvent OnRemoteConfigDataFailed;
        private void Awake()
        {
            if (instance == null)
            {
                instance = this;

            }
        }
        internal static void Initialize()
        {
            if (instance&&!hasInitialized)
            {
                instance.StartCoroutine(InitFirebase());
            }
        }

      static int InitializerCount;
        

        private static IEnumerator InitFirebase()
        {
            var dependencyTask = FirebaseApp.CheckAndFixDependenciesAsync();
            yield return new WaitUntil(() => dependencyTask.IsCompleted);

            if (dependencyTask.Result == DependencyStatus.Available)
            {
                FirebaseApp app = FirebaseApp.DefaultInstance;
                hasInitialized = true;
                //  Debug.Log("Firebase initialized successfully.");
                System.Threading.Tasks.Task.Run(() =>
                {
                    try
                    {
                        FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                    }
                    catch (System.Exception e)
                    {
                        UnityEngine.Debug.LogWarning($"SetAnalyticsCollectionEnabled failed: {e}");
                    }
                });
                _remoteConfig = FirebaseRemoteConfig.DefaultInstance;
               instance.StartCoroutine(FetchRemoteConfig());
                InitializerCount = 0;
               
            }
            else
            {
                Debug.LogError($"Could not resolve Firebase dependencies: {dependencyTask.Result}");
                if (InitializerCount < 3) // Retry up to 3 times
                {
                    InitializerCount++;
                    yield return new WaitForSeconds(3); // Wait 3 seconds before retrying
                    instance.StartCoroutine(InitFirebase());
                }
            }
        }

        static bool callOnce = false;
        public static void NoInternetRemoteConfig()
        {
            if (instance && !hasInitialized && !callOnce)
            {
                callOnce = true;
                GR_Debugger.LogDebug("No Internet Getching the Remoteconfig");
                OnRemoteConfigDataFailed?.Invoke();
                //instance.StartCoroutine(FetchRemoteConfig());
            }
        }

        private static IEnumerator FetchRemoteConfig()
        {
          
            var dependencyTask = _remoteConfig.FetchAndActivateAsync();
            yield return new WaitUntil(() => dependencyTask.IsCompleted);

            yield return null;

            // A faulted/cancelled task is still IsCompleted == true. Reading
            // dependencyTask.Result in that state re-throws the stored
            // FirebaseException ("The client had an error while calling the
            // backend!") straight out of this coroutine, where it gets logged
            // as a non-fatal crash. Handle the fault path explicitly instead.
            if (dependencyTask.IsFaulted || dependencyTask.IsCanceled)
            {
                GR_Debugger.LogError($"Remote Config fetch failed: {dependencyTask.Exception?.Flatten().InnerException}");
               OnRemoteConfigDataFailed?.Invoke();
            }
            else if (dependencyTask.Result)
            {
                OnRemoteConfigDataLoad?.Invoke();
                GR_Debugger.LogDebug("Remote Config Fetching Complete");
            }
            // Result == false is not an error: the fetch worked but there was nothing new to activate.
            else if (HasRemoteValues())
            {
                OnRemoteConfigDataLoad?.Invoke();
                GR_Debugger.LogDebug("Remote Config is up to date, using the values already on the device");
            }
            else
            {
                OnRemoteConfigDataFailed?.Invoke();
                Debug.LogWarning($"Remote Config has no values for this app (last fetch: {_remoteConfig.Info.LastFetchStatus}). " +
                                 "Check that the parameters are published in the Firebase console. Using the last saved or default values.");
            }

        }


        private static bool HasRemoteValues()
        {
            foreach (var pair in _remoteConfig.AllValues)
            {
                if (pair.Value.Source == ValueSource.RemoteValue)
                    return true;
            }

            return false;
        }

        //private static void GetRemoteConfigurations()
        //{
        //    AdsManager.Instance.RemoteConfigDataLoad();
        //    GR_Debugger.LogDebug("Remote Config Fetching Complete");
        //    // EventsTracker.Instance.SdkIntililze(SdkType.FireBaseRemoteConfig);
        //}

        public static int GetRemoteConfigValue(string key, int defaultValue)
        {
            var exists = _remoteConfig.GetValue(key).Source is ValueSource.RemoteValue;
            return exists ? (int)_remoteConfig.GetValue(key).LongValue : defaultValue;
        }

        public static bool GetRemoteConfigValue(string key, bool defaultValue)
        {
            var exists = _remoteConfig.GetValue(key).Source is ValueSource.RemoteValue;
            return exists ? _remoteConfig.GetValue(key).BooleanValue : defaultValue;
        }

        public static float GetRemoteConfigValue(string key, float defaultValue)
        {
            var exists = _remoteConfig.GetValue(key).Source is ValueSource.RemoteValue;
            return exists ? (float)_remoteConfig.GetValue(key).DoubleValue : defaultValue;
        }

        public static string GetRemoteConfigJsonValue(string key,string defaultValue)
        {
            if (_remoteConfig == null)
            {
                Debug.LogError($"Remote Config is not initialized. Returning default value for key: {key}");
                return defaultValue;
            }

          //  string defaultJson = JsonUtility.ToJson(defaultValue);

            var configValue = _remoteConfig.GetValue(key);
            bool exists = configValue.Source == ValueSource.RemoteValue;

            if (!exists)
            {
                Debug.LogError($"Remote Config key not found or not remote value: {key}");
              //  Debug.Log($"Default JSON used: {defaultJson}");
                return defaultValue;
            }

            string json = configValue.StringValue;

            if (string.IsNullOrEmpty(json))
            {
                Debug.LogError($"Remote Config JSON is empty for key: {key}");
                return defaultValue;
            }

            Debug.Log($"Remote Config JSON Found for key: {key}");
            Debug.Log(json);

                return json;
            //try
            //{
            //    return JsonUtility.FromJson<T>(json);
            //}
            //catch (System.Exception e)
            //{
            //    Debug.LogError($"Failed to parse Remote Config JSON for key: {key}. Error: {e}");
            //    return defaultValue;
            //}
        }
    }
}

