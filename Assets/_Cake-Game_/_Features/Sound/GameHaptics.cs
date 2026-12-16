/// <summary>
/// Short tap vibration, played through the Haptics_IOS_Android package.
/// Callers check Profile.HapticsEnabled first. Does nothing in the editor.
/// </summary>
public static class GameHaptics
{
#if UNITY_ANDROID && !UNITY_EDITOR
    const long TAP_MS = 50;
#endif

    public static void PlayTap()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidHapticManagerNew.Vibrate(TAP_MS);
#elif UNITY_IOS && !UNITY_EDITOR
        HapticFeedback.DoHaptic(HapticFeedback.HapticForce.Heavy);
#endif
    }
}
