
using System.Collections.Generic;
using System.Diagnostics;
using Firebase.Analytics;
using GR.Essectials;
using GR.Monetization.AdsManagement;
using UnityEngine;
using static GR.UserEventsTracker.EventsTracker;
using Debug = UnityEngine.Debug;

namespace GR.Debugger
{
    public class GR_Debugger
    {
        public static bool debugLogs, showLogsOnEditor, showLogsOnDevice, showDebugOnToast;

        public static void LogDebug(string obj)
        {
            if (!debugLogs)
                return;

            if (showLogsOnEditor && GR_Extensions.UnityEditor)
                Debug.Log($"<color=#0AC395>{obj}</color>");

            if (showLogsOnDevice && GR_Extensions.NotEditor)
                Debug.Log(obj);

            if (AdsManager.Instance.adsSettings.showDebugOnToast)
                ShowAndroidToast(obj.ToString(), false);
        }

        public static void LogError(string obj)
        {
            if (!debugLogs)
                return;


            if (showLogsOnEditor && GR_Extensions.UnityEditor)
            {
                if (GR_Extensions.UnityEditor)
                    Debug.Log($"<color=#F5380F>{obj}</color>");
                else
                    Debug.LogError(obj);
            }

            if (showLogsOnDevice && GR_Extensions.NotEditor)
            {

                Debug.LogError(obj);
            }
        }

        // JNI handles are created once and reused for the lifetime of the app. Creating
        // them per-call produces finalizable AndroidJavaObject instances that pile up in
        // the GC finalizer queue, stalling all threads at artJniMethodEnd safepoints (ANR).
        private static AndroidJavaClass _toastUnityPlayerClass;
        private static AndroidJavaObject _toastActivity;
        private static AndroidJavaClass _toastClass;
        private static AndroidJavaRunnable _toastRunnable;
        private static readonly Queue<string> _pendingToasts = new Queue<string>();

        [Conditional("UNITY_ANDROID")]
        public static void ShowAndroidToast(string message, bool logOnDebug = true)
        {
            if (GR_Extensions.UnityEditor)
            {
                if (logOnDebug)
                    Debug.Log($"ANDROID TOAST: {message}");
                return;
            }

            if (_toastUnityPlayerClass == null)
                _toastUnityPlayerClass = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            if (_toastActivity == null)
                _toastActivity = _toastUnityPlayerClass.GetStatic<AndroidJavaObject>("currentActivity");
            if (_toastClass == null)
                _toastClass = new AndroidJavaClass("android.widget.Toast");

            // Reuse a single runnable instead of allocating a new AndroidJavaRunnable
            // (and its JNI proxy) on every call. The message travels through a managed
            // queue so nothing is dropped if several toasts are posted before the UI
            // thread drains them.
            _toastRunnable ??= ShowNextToast;

            lock (_pendingToasts)
                _pendingToasts.Enqueue(message);

            _toastActivity?.Call("runOnUiThread", _toastRunnable);
        }

        private static void ShowNextToast()
        {
            string message;
            lock (_pendingToasts)
            {
                if (_pendingToasts.Count == 0)
                    return;
                message = _pendingToasts.Dequeue();
            }

            // Dispose the Toast handle immediately so it does not sit in the finalizer
            // queue waiting for GC.
            using var toastObject =
                _toastClass.CallStatic<AndroidJavaObject>("makeText", _toastActivity, message, 0);
            toastObject.Call("show");
        }

        public static void DebugLogEvent(SDKType _sdkType, string key)
        {
            if (!debugLogs)
                return;

            var eventMessage = $"EventsTracker: EventLogged({_sdkType}):{key}";

            if (showLogsOnEditor && GR_Extensions.UnityEditor)
                Debug.Log($"<color=#00A67D>{eventMessage}</color>");

            if (showLogsOnDevice && GR_Extensions.NotEditor)
                Debug.Log(eventMessage);

            if (showDebugOnToast && GR_Extensions.AndroidPlatform)
                ShowAndroidToast(eventMessage);
        }

        public static void DebugLogEvent(SDKType _sdkType, string key, Dictionary<string, string> parameters)
        {
            if (!debugLogs)
                return;

            var eventMessage =
                $"EventsTracker: EventLogged({_sdkType}):{key} with properties: {parameters.DictionaryToString()}";

            if (showLogsOnEditor && GR_Extensions.UnityEditor)
                Debug.Log($"<color=#0AC395>{eventMessage}</color>");

            if (showLogsOnDevice && GR_Extensions.NotEditor)
                Debug.Log(eventMessage);

            if (showDebugOnToast && GR_Extensions.AndroidPlatform)
                ShowAndroidToast(eventMessage);
        }
        public static void DebugLogEventfb(string key, Parameter[] parameters)
        {
            if (!debugLogs)
                return;

            var eventMessage =
                $"EventsTracker: EventLogged:{key} with properties: {parameters.ToString()}";

            if (showLogsOnEditor && GR_Extensions.UnityEditor)
                Debug.Log($"<color=#0AC395>{eventMessage}</color>");

            if (showLogsOnDevice && GR_Extensions.NotEditor)
                Debug.Log(eventMessage);

            if (showDebugOnToast && GR_Extensions.AndroidPlatform)
                ShowAndroidToast(eventMessage);
        }

    }
}
