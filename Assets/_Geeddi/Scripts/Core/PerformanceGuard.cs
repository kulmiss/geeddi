using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// Picks a frame rate that fits the screen. A 60 Hz screen shows 60 frames, a 120 Hz screen 60
    /// and a 90 Hz screen 90, because asking a 90 Hz screen for 60 really gives 45.
    /// If the phone cannot hold it for a while, the game takes the next lower even step, down to
    /// about 30. A steady low rate looks better than an uneven high one.
    /// </summary>
    public class PerformanceGuard : MonoBehaviour
    {
        const float WindowSeconds = 4f, SettleSeconds = 5f, Fastest = 91f, Slowest = 31f;
        float time, settle, screenRate;
        int frames, slowWindows, step;

        float Target { get { return screenRate / step; } }

        void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Fit(ScreenRate());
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
            step = Mathf.Max(1, Mathf.CeilToInt(rate / Fastest));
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
            if (settle > 0f) { settle -= dt; return; }
            time += dt;
            frames++;
            if (time < WindowSeconds) return;

            float rate = ScreenRate();
            if (Mathf.Abs(rate - screenRate) > 5f) { Fit(rate); return; } // some phones change it by themselves
            slowWindows = frames / time < Target * 0.83f ? slowWindows + 1 : 0;
            time = 0f;
            frames = 0;
            if (slowWindows < 2 || Target <= Slowest) return;
            step++;
            Apply();
        }
    }
}
