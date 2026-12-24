using UnityEngine;

namespace Geeddi
{
    /// <summary>An amber bead with silver, as in Somali necklaces. It bobs gently.</summary>
    public class Bead : MonoBehaviour
    {
        Vector3 home;
        float phase;

        public static Bead Create(Transform parent, Vector2 centre)
        {
            var go = new GameObject("Bead");
            go.transform.SetParent(parent, false);
            go.transform.position = centre;
            Shapes.Make("Rim", go.transform, Shapes.Circle, Shapes.Hex("#e9e6ee"), Vector2.zero, new Vector2(0.44f, 0.44f), 6);
            Shapes.Make("Gold", go.transform, Shapes.Circle, Shapes.Hex("#ff9d1e"), Vector2.zero, new Vector2(0.36f, 0.36f), 7);
            Shapes.Make("Hole", go.transform, Shapes.Circle, Shapes.Hex("#8a2a16"), Vector2.zero, new Vector2(0.13f, 0.13f), 8);
            Shapes.Make("Gleam", go.transform, Art.Get("gleam"), Shapes.Hex("#fff6df"), Vector2.zero, Vector2.one, 9);
            Shapes.Make("Glow", go.transform, Shapes.Glow, new Color(1f, 0.8f, 0.4f, 0.35f), Vector2.zero, new Vector2(1.3f, 1.3f), 5);
            var c = go.AddComponent<CircleCollider2D>();
            c.isTrigger = true;
            c.radius = 0.4f;
            var bead = go.AddComponent<Bead>();
            bead.home = go.transform.position;
            bead.phase = centre.x * 0.7f;
            return bead;
        }

        void Update()
        {
            transform.position = home + new Vector3(0f, Mathf.Sin(Time.time * 3f + phase) * 0.06f, 0f);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<PlayerController>() == null || GameManager.I == null || GameManager.I.Down != DownKind.None) return;
            GameManager.I.CollectBead();
            Destroy(gameObject);
        }
    }
}
