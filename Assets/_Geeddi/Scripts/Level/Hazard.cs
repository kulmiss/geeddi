using UnityEngine;

namespace Geeddi
{
    /// <summary>Thorns, spikes or a rising wave. Touching one costs a life.</summary>
    public class Hazard : MonoBehaviour
    {
        bool isWave;
        BoxCollider2D box;
        Transform picture;

        /// <summary>Thorns on the plain, spikes in the cave.</summary>
        public static Hazard Create(Transform parent, Vector2 bottomCentre, WorldData world)
        {
            string art = world.style == WorldStyle.Cave ? "spike" : "thorn";
            var h = Make(parent, bottomCentre, new Vector2(0.8f, 0.45f), new Vector2(0f, 0.25f));
            Shapes.Make("Dark", h.transform, Art.Get(art), world.hazard, Vector2.zero, Vector2.one, 4);
            // In a dark cave the tips shine through the darkness, so nobody runs into spikes they cannot see.
            Shapes.Make("Tip", h.transform, Art.Get(art + "Hot"), world.hazardTip, Vector2.zero, Vector2.one, world.dark ? 41 : 5);
            return h;
        }

        /// <summary>A wave that washes up over the ground and sinks again.</summary>
        public static Hazard CreateWave(Transform parent, Vector2 bottomCentre, WorldData world)
        {
            var h = Make(parent, bottomCentre, new Vector2(0.8f, 1f), new Vector2(0f, 0.5f));
            h.isWave = true;
            h.box.enabled = false;
            h.picture = Shapes.Make("Wave", h.transform, Art.Get("wave"), world.hazardTip, Vector2.zero, Vector2.one, 4).transform;
            Shapes.Make("Foam", h.transform, Shapes.Circle, new Color(1f, 0.95f, 0.85f, 0.55f), new Vector2(0f, 0.04f), new Vector2(1.3f, 0.16f), 5);
            return h;
        }

        static Hazard Make(Transform parent, Vector2 at, Vector2 size, Vector2 offset)
        {
            var go = new GameObject("Hazard");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var h = go.AddComponent<Hazard>();
            h.box = go.AddComponent<BoxCollider2D>();
            h.box.isTrigger = true;
            h.box.size = size; // a little smaller than it looks, to be fair
            h.box.offset = offset;
            return h;
        }

        void FixedUpdate()
        {
            if (!isWave || GameManager.I == null) return;
            float high = Motion.Wave(GameManager.I.LevelTime, transform.position.x);
            picture.localScale = new Vector3(1f, Mathf.Max(0.05f, high / 1.9f), 1f);
            box.enabled = high > 0.4f; // a low wave is safe to step through
            if (box.enabled)
            {
                box.size = new Vector2(0.7f, high * 0.8f);
                box.offset = new Vector2(0f, high * 0.4f);
            }
        }

        void OnTriggerEnter2D(Collider2D other) { Touch(other); }
        void OnTriggerStay2D(Collider2D other) { Touch(other); }

        static void Touch(Collider2D other)
        {
            if (other.GetComponent<PlayerController>() != null && GameManager.I != null) GameManager.I.Hurt(false);
        }
    }
}
