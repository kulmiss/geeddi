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

        const int Nobody = int.MinValue;
        /// <summary>The finger that holds this button now.</summary>
        int finger = Nobody;

        public void OnPointerDown(PointerEventData e)
        {
            bool again = held;
            Take(e.pointerId);
            if (again && onDown != null) onDown(); // a second finger taps while the first still rests here
        }

        public void OnPointerUp(PointerEventData e)
        {
            Release(e.pointerId);
            if (partner != null) partner.Release(e.pointerId);
        }

        /// <summary>The thumb can slide from one arrow to the other without lifting.</summary>
        public void OnDrag(PointerEventData e)
        {
            if (partner == null) return;
            float mine = Mathf.Abs(e.position.x - transform.position.x), other = Mathf.Abs(e.position.x - partner.transform.position.x);
            HoldButton to = other < mine ? partner : this, from = other < mine ? this : partner;
            from.Release(e.pointerId);
            if (to.finger == Nobody) to.Take(e.pointerId);
        }

        void Take(int id)
        {
            finger = id;
            Press(true);
        }

        /// <summary>Lets go, but only for the finger that holds it. Another finger lifting changes nothing.</summary>
        void Release(int id)
        {
            if (finger != id) return;
            finger = Nobody;
            Press(false);
        }

        void Press(bool down)
        {
            if (held == down) return;
            held = down;
            Paint();
            Action act = down ? onDown : onUp;
            if (act != null) act();
        }

        void OnDisable()
        {
            finger = Nobody;
            Press(false);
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
