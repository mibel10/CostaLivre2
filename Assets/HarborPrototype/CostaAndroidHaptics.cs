using UnityEngine;

namespace CostaLivre
{
    /// <summary>Android device haptics; actual support is hardware/OS dependent.</summary>
    internal sealed class CostaAndroidHaptics
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject vibrator;
        private AndroidJavaClass effects;
        private bool initialized, amplitudeControl;
        private float activeUntil, nextProbeAt;

        private bool EnsureVibrator()
        {
            if (initialized)
                return vibrator != null;
            float now = Time.realtimeSinceStartup;
            if (now < nextProbeAt)
                return false;
            nextProbeAt = now + 1f;
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                // A focus transition can briefly leave Unity without an Activity.
                // Do not cache that transient state as "no vibrator".
                if (activity == null)
                    return false;
                using var context = activity.Call<AndroidJavaObject>("getApplicationContext");
                if (context == null)
                    return false;
                initialized = true;
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                int sdk = version.GetStatic<int>("SDK_INT");
                if (sdk >= 31)
                {
                    try
                    {
                        using var manager = context.Call<AndroidJavaObject>("getSystemService", "vibrator_manager");
                        vibrator = manager?.Call<AndroidJavaObject>("getDefaultVibrator");
                    }
                    catch (AndroidJavaException)
                    {
                        // Try the legacy service on devices without a working manager bridge.
                    }
                }
                vibrator ??= context.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (vibrator?.Call<bool>("hasVibrator") != true)
                {
                    Disable();
                    initialized = true; // Sem vibrador: não repetir a sondagem.
                    return false;
                }
                if (sdk >= 26)
                {
                    try { effects = new AndroidJavaClass("android.os.VibrationEffect"); }
                    catch (AndroidJavaException) { effects = null; }
                    if (effects != null)
                    {
                        try { amplitudeControl = vibrator.Call<bool>("hasAmplitudeControl"); }
                        catch (AndroidJavaException) { amplitudeControl = false; }
                    }
                }
                return true;
            }
            catch (AndroidJavaException)
            {
                Disable();
                return false;
            }
        }

        private void Disable()
        {
            effects?.Dispose();
            vibrator?.Dispose();
            effects = null;
            vibrator = null;
            activeUntil = 0f;
            amplitudeControl = false;
            initialized = false; // Falha transitória: a próxima sondagem retorna após nextProbeAt.
        }
#endif

        internal void Play(int milliseconds, float amplitude)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Application.isFocused || !EnsureVibrator())
                return;
            long duration = Mathf.Clamp(milliseconds, 12, 100);
            try
            {
                if (effects != null)
                {
                    int level = amplitudeControl ? Mathf.Clamp(Mathf.RoundToInt(amplitude * 255f), 1, 255) : -1;
                    using var effect = effects.CallStatic<AndroidJavaObject>("createOneShot", duration, level);
                    vibrator.Call("vibrate", effect);
                }
                else
                    vibrator.Call("vibrate", duration);
                activeUntil = Time.realtimeSinceStartup + duration * .001f;
            }
            catch (AndroidJavaException) { Disable(); }
#endif
        }

        internal void Release()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            Stop();
            Disable();
            initialized = true;
#endif
        }

        internal void Stop()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (vibrator == null || Time.realtimeSinceStartup >= activeUntil)
                return;
            activeUntil = 0f;
            try { vibrator.Call("cancel"); }
            catch (AndroidJavaException) { Disable(); }
#endif
        }
    }
}
