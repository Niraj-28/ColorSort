using UnityEngine;

namespace ColorSortMaster.Systems
{
    /// <summary>
    /// Short, crisp haptic ticks (Android VibrationEffect when available).
    /// Always respects the player's vibration setting.
    /// </summary>
    public static class HapticsManager
    {
        public static void VibrateLight() => Vibrate(12);

        public static void VibrateMedium() => Vibrate(28);

        public static void VibrateSuccess()
        {
            if (!SaveManager.IsVibrationEnabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator == null) return;
                    if (!vibrator.Call<bool>("hasVibrator")) return;

                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        int sdkInt = version.GetStatic<int>("SDK_INT");
                        if (sdkInt >= 26)
                        {
                            using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                            {
                                long[] timings = { 0L, 18L, 46L, 28L };
                                int[] amplitudes = { 0, 140, 0, 220 };
                                var effect = effectClass.CallStatic<AndroidJavaObject>(
                                    "createWaveform", timings, amplitudes, -1);
                                vibrator.Call("vibrate", effect);
                                effect.Dispose();
                            }
                        }
                        else
                        {
                            long[] timings = { 0L, 18L, 46L, 28L };
                            vibrator.Call("vibrate", timings, -1);
                        }
                    }
                }
            }
            catch
            {
                Handheld.Vibrate();
            }
#endif
        }

        private static void Vibrate(int milliseconds)
        {
            if (!SaveManager.IsVibrationEnabled) return;

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator == null) return;
                    if (!vibrator.Call<bool>("hasVibrator")) return;

                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        int sdkInt = version.GetStatic<int>("SDK_INT");
                        if (sdkInt >= 26)
                        {
                            using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                            {
                                int defaultAmplitude = effectClass.GetStatic<int>("DEFAULT_AMPLITUDE");
                                var effect = effectClass.CallStatic<AndroidJavaObject>(
                                    "createOneShot", (long)milliseconds, defaultAmplitude);
                                vibrator.Call("vibrate", effect);
                                effect.Dispose();
                            }
                        }
                        else
                        {
                            vibrator.Call("vibrate", (long)milliseconds);
                        }
                    }
                }
            }
            catch
            {
                // Some devices block vibration permission; never let haptics break gameplay.
            }
#endif
        }
    }
}
