using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// Picks a frame rate that fits the screen. It asks Android to show this game at 60 Hz. If the phone
    /// stays at 90 Hz it aims for 90, because asking a 90 Hz screen for 60 frames really gives 45.
    /// If the phone cannot hold it for a while, the game takes the next lower even step, down to
    /// about 30. A steady low rate looks better than an uneven high one. After a minute it tries the higher
    /// rate once more, in case something else had slowed the phone.
    /// </summary>
    public class PerformanceGuard : MonoBehaviour
    {
        const float WindowSeconds = 4f, SettleSeconds = 5f, Fastest = 91f, Slowest = 31f;
        float time, settle, screenRate;
        int frames, slowWindows, step;
        float slowTime;
        bool triedAgain;

        int FirstStep { get { return Mathf.Max(1, Mathf.CeilToInt(screenRate / Fastest)); } }
        float Target { get { return screenRate / step; } }

        void Awake()
        {
            QualitySettings.vSyncCount = 0;
            AskFor60();
            Fit(ScreenRate());
        }

        /// <summary>A wish for this game's window only. Android may ignore it, and no phone setting changes.</summary>
        static void AskFor60()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                {
                    var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                    {
                        try
                        {
                            using (activity)
                            using (var window = activity.Call<AndroidJavaObject>("getWindow"))
                            using (var wishes = window.Call<AndroidJavaObject>("getAttributes"))
                            {
                                wishes.Set("preferredRefreshRate", 60f);
                                window.Call("setAttributes", wishes);
                            }
                        }
                        catch (System.Exception e) { Debug.LogWarning("Geeddi speed: could not ask for 60 Hz. " + e.Message); }
                    }));
                }
            }
            catch (System.Exception e) { Debug.LogWarning("Geeddi speed: could not ask for 60 Hz. " + e.Message); }
#endif
        }

        static float ScreenRate()
        {
#if UNITY_2022_2_OR_NEWER
            float rate = (float)Screen.currentResolution.refreshRateRatio.value;
#else
            float rate = Screen.currentResolution.refreshRate;
#endif
            return rate >= 30f && rate <= 500f ? rate : 60f; // some devices report nothing
        }

        void Fit(float rate)
        {
            screenRate = rate;
            step = FirstStep;
            Apply();
        }

        void Apply()
        {
            Application.targetFrameRate = Mathf.RoundToInt(Target);
            settle = SettleSeconds; // starting and changing speed are never smooth, so do not judge them
            time = 0f;
            frames = slowWindows = 0;
            Debug.Log("Geeddi speed: screen " + screenRate.ToString("0") + " Hz, aiming for " + Application.targetFrameRate + " frames per second.");
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.25f) return; // loading or returning from another app
            if (settle > 0f)
            {
                settle -= dt;
                if (settle > 0f) return;
                float now = ScreenRate();
                if (Mathf.Abs(now - screenRate) > 5f) Fit(now);
                return;
            }
            time += dt;
            frames++;
            if (time < WindowSeconds) return;

            float rate = ScreenRate();
            if (Mathf.Abs(rate - screenRate) > 5f) { Fit(rate); return; } // some phones change it by themselves
            slowWindows = frames / time < Target * 0.83f ? slowWindows + 1 : 0;
            time = 0f;
            frames = 0;
            if (step > FirstStep && !triedAgain)
            {
                slowTime += WindowSeconds;
                if (slowTime >= 60f)
                {
                    triedAgain = true;
                    step--;
                    Apply();
                    return;
                }
            }
            if (slowWindows < 2 || Target <= Slowest) return;
            step++;
            Apply();
        }
    }
}
