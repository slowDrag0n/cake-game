using Lofelt.NiceVibrations;
using UnityEngine;

/// <summary>
/// Short tap vibration. On Android it uses the system vibrator, because the Nice Vibrations native library
/// (LofeltHaptics.aar) does not support 16 KB memory pages, which Google Play requires. That library is
/// therefore left out of Android builds: do not call HapticPatterns/HapticController directly on Android.
/// </summary>
public static class GameHaptics
{
#if UNITY_ANDROID && !UNITY_EDITOR
    const long TAP_MS = 50;
    const int MAX_AMPLITUDE = 255;

    static bool _ready;
    static AndroidJavaObject _vibrator;
    static AndroidJavaObject _tapEffect; // Null below Android 8, which has no VibrationEffect.

    static void Init()
    {
        _ready = true;

        try
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");

            if(vibrator == null || !vibrator.Call<bool>("hasVibrator"))
                return;

            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            if(version.GetStatic<int>("SDK_INT") >= 26)
            {
                using var effect = new AndroidJavaClass("android.os.VibrationEffect");
                int amplitude = vibrator.Call<bool>("hasAmplitudeControl") ? MAX_AMPLITUDE : effect.GetStatic<int>("DEFAULT_AMPLITUDE");
                _tapEffect = effect.CallStatic<AndroidJavaObject>("createOneShot", TAP_MS, amplitude);
            }

            _vibrator = vibrator;
        }
        catch(AndroidJavaException e)
        {
            Debug.LogWarning("GameHaptics: vibration is not available. " + e.Message);
        }
    }
#endif

    public static void PlayTap()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if(!_ready)
            Init();

        if(_vibrator == null)
            return;

        if(_tapEffect != null)
            _vibrator.Call("vibrate", _tapEffect);
        else
            _vibrator.Call("vibrate", TAP_MS);
#else
        HapticPatterns.PlayEmphasis(1.0f, 0.0f);
#endif
    }
}
