using UnityEngine;

public class HapticsManager : MonoBehaviour
{
    public static HapticsManager inst = null;

    private bool IsVibrationOn
    {
        get
        {
            return PlayerPrefs.GetInt("Vibration", 1) == 1;
        }
    }

    private void Awake()
    {
        if (inst != null && inst != this)
        {
            Destroy(gameObject);
            return;
        }
        else
        {
            inst = this;
            DontDestroyOnLoad(gameObject);
        }
    }

    #region Haptics
    public void DoHaptics_Short()
    {
        if (!IsVibrationOn)
            return;

#if UNITY_ANDROID
        AndroidHapticManagerNew.Vibrate(35);
# elif UNITY_IOS || UNITY_IPHONE
        HapticFeedback.DoHaptic(HapticFeedback.HapticForce.Light);
#else
        print("Haptics not supported on this device");
#endif
    }
    public void DoHaptics_Medium()
    {
        if (!inst.IsVibrationOn)
            return;

#if UNITY_ANDROID
        AndroidHapticManagerNew.Vibrate(50);
# elif UNITY_IOS || UNITY_IPHONE
        HapticFeedback.DoHaptic(HapticFeedback.HapticForce.Medium);
#else
        print("Haptics not supported on this device");
#endif
    }
    public void DoHaptics_Heavy()
    {
        if (!inst.IsVibrationOn)
            return;

#if UNITY_ANDROID
        AndroidHapticManagerNew.Vibrate(60);
# elif UNITY_IOS || UNITY_IPHONE
        HapticFeedback.DoHaptic(HapticFeedback.HapticForce.Heavy);
#else
        print("Haptics not supported on this device");
#endif
    }
    #endregion
}
