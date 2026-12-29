using UnityEngine;

namespace Geeddi
{
    /// <summary>Keeps a box clear of the notch, also after the phone is turned the other way round.</summary>
    public class SafeAreaBox : MonoBehaviour
    {
        Rect shown;
        int width, height;

        void Awake() { Fit(); }
        void Update() { Fit(); }

        void Fit()
        {
            Rect area = Screen.safeArea;
            int w = Screen.width, h = Screen.height;
            if (w <= 0 || h <= 0 || area.width <= 0f || area == shown && w == width && h == height) return;
            shown = area;
            width = w;
            height = h;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(area.xMin / w, area.yMin / h);
            rt.anchorMax = new Vector2(area.xMax / w, area.yMax / h);
        }
    }
}
