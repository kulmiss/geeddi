using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// Aims for 60 frames per second. If the phone cannot hold it for a while, the game drops to
    /// a steady 30, which looks better than an uneven 45. It tries 60 again on the next start.
    /// </summary>
    public class PerformanceGuard : MonoBehaviour
    {
        const float WindowSeconds = 4f;
        float time;
        int frames, slowWindows;

        void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
        }

        void Update()
        {
            if (Application.targetFrameRate != 60) return;
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.25f) return; // loading or returning from another app
            time += dt;
            frames++;
            if (time < WindowSeconds) return;
            slowWindows = frames / time < 50f ? slowWindows + 1 : 0;
            time = 0f;
            frames = 0;
            if (slowWindows >= 2) Application.targetFrameRate = 30;
        }
    }
}
