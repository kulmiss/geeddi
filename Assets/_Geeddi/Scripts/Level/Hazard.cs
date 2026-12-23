using UnityEngine;

namespace Geeddi
{
    /// <summary>Thorns or spikes. Touching them costs a life.</summary>
    public class Hazard : MonoBehaviour
    {
        public static Hazard Create(Transform parent, Vector2 bottomCentre, WorldData world)
        {
            var go = new GameObject("Hazard");
            go.transform.SetParent(parent, false);
            go.transform.position = bottomCentre;
            Color dark = world != null ? world.hazard : Color.black;
            Color tip = world != null ? world.hazardTip : Color.red;
            Shapes.Make("SpikeA", go.transform, Shapes.Triangle, dark, new Vector2(-0.25f, 0.35f), new Vector2(0.5f, 0.7f), 4);
            Shapes.Make("SpikeB", go.transform, Shapes.Triangle, dark, new Vector2(0.25f, 0.3f), new Vector2(0.5f, 0.6f), 4);
            Shapes.Make("Tip", go.transform, Shapes.Triangle, tip, new Vector2(-0.25f, 0.6f), new Vector2(0.16f, 0.2f), 5);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(0.8f, 0.45f); // a little smaller than it looks, to be fair
            box.offset = new Vector2(0f, 0.25f);
            return go.AddComponent<Hazard>();
        }

        void OnTriggerEnter2D(Collider2D other) { Touch(other); }
        void OnTriggerStay2D(Collider2D other) { Touch(other); }

        static void Touch(Collider2D other)
        {
            if (other.GetComponent<PlayerController>() != null && GameManager.I != null) GameManager.I.Hurt(false);
        }
    }
}
