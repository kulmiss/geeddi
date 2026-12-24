using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Geeddi
{
    /// <summary>
    /// A touch button that knows when a finger goes down and when it lifts.
    /// Several can be held at once, so the player can run and jump together.
    /// </summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Action onDown, onUp;
        public Color normal = new Color(0.12f, 0.04f, 0.18f, 0.38f);
        public Color pressed = new Color(1f, 0.94f, 0.8f, 0.4f);
        public Color ready = new Color(1f, 0.81f, 0.36f, 0.85f);

        Image image;
        bool held, isReady;

        void Awake()
        {
            image = GetComponent<Image>();
            Paint();
        }

        public void OnPointerDown(PointerEventData e)
        {
            held = true;
            Paint();
            if (onDown != null) onDown();
        }

        public void OnPointerUp(PointerEventData e)
        {
            held = false;
            Paint();
            if (onUp != null) onUp();
        }

        void OnDisable()
        {
            if (held && onUp != null) onUp();
            held = false;
        }

        /// <summary>Makes the button glow, for example when a painting is close.</summary>
        public void SetReady(bool value)
        {
            if (isReady == value) return;
            isReady = value;
            Paint();
        }

        void Paint()
        {
            if (image != null) image.color = held ? pressed : isReady ? ready : normal;
        }
    }
}
