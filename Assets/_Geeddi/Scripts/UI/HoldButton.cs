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
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        public Action onDown, onUp;
        /// <summary>The other arrow. A thumb may slide between the two.</summary>
        public HoldButton partner;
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

        public void OnPointerDown(PointerEventData e) { Press(true); }

        public void OnPointerUp(PointerEventData e)
        {
            Press(false);
            if (partner != null) partner.Press(false);
        }

        /// <summary>The thumb can slide from one arrow to the other without lifting.</summary>
        public void OnDrag(PointerEventData e)
        {
            if (partner == null) return;
            float mine = Mathf.Abs(e.position.x - transform.position.x), other = Mathf.Abs(e.position.x - partner.transform.position.x);
            bool onPartner = other < mine;
            if (onPartner == partner.held && onPartner != held) return;
            Press(!onPartner);
            partner.Press(onPartner);
        }

        void Press(bool down)
        {
            if (held == down) return;
            held = down;
            Paint();
            Action act = down ? onDown : onUp;
            if (act != null) act();
        }

        void OnDisable() { Press(false); }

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
