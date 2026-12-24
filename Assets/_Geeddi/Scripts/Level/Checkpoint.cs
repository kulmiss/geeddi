using UnityEngine;

namespace Geeddi
{
    /// <summary>A campfire with a milk vessel, or a dabqaad (incense burner) in the town. Walking past lights it, and the player returns here after being hurt.</summary>
    public class Checkpoint : MonoBehaviour
    {
        public Vector2 SpawnPoint { get { return transform.position; } }
        GameObject flame;
        bool lit;

        public static Checkpoint Create(Transform parent, Vector2 bottomCentre, WorldStyle style)
        {
            var go = new GameObject("Checkpoint");
            go.transform.SetParent(parent, false);
            go.transform.position = bottomCentre;
            Color wood = Shapes.Hex("#2a1026");
            bool town = style == WorldStyle.Town;
            if (town)
            {
                Shapes.Make("Dabqaad", go.transform, Art.Get("dabqaad"), Shapes.Hex("#ffeccb"), Vector2.zero, Vector2.one, 4);
                Shapes.Make("Cuts", go.transform, Art.Get("dabqaadCuts"), Shapes.Hex("#a8403a"), Vector2.zero, Vector2.one, 5);
            }
            else
            {
                Shapes.Make("Haan", go.transform, Art.Get("haan"), Shapes.Hex("#6b2a26"), new Vector2(-0.95f, 0f), new Vector2(0.8f, 0.8f), 4);
                Shapes.Make("HaanBands", go.transform, Art.Get("haanBands"), Shapes.Hex("#ffb04f"), new Vector2(-0.95f, 0f), new Vector2(0.8f, 0.8f), 5);
            }
            if (!town) Shapes.Make("LogA", go.transform, Shapes.Square, wood, new Vector2(0f, 0.12f), new Vector2(0.9f, 0.14f), 4).transform.localRotation = Quaternion.Euler(0, 0, 14f);
            if (!town) Shapes.Make("LogB", go.transform, Shapes.Square, wood, new Vector2(0f, 0.12f), new Vector2(0.9f, 0.14f), 4).transform.localRotation = Quaternion.Euler(0, 0, -14f);
            var cp = go.AddComponent<Checkpoint>();
            cp.flame = new GameObject("Flame");
            cp.flame.transform.SetParent(go.transform, false);
            Shapes.Make("Glow", cp.flame.transform, Shapes.Glow, new Color(1f, 0.67f, 0.31f, 0.6f), new Vector2(0f, 0.7f), new Vector2(5f, 4.4f), 3);
            Flipbook.Add(Shapes.Make("Outer", cp.flame.transform, Art.Get("flame1"), Shapes.Hex("#ff7a2f"), new Vector2(0f, 0.12f), new Vector2(0.8f, 0.8f), 5), "flame", 7f);
            Flipbook.Add(Shapes.Make("Inner", cp.flame.transform, Art.Get("flame1"), Shapes.Hex("#ffd66b"), new Vector2(0f, 0.12f), new Vector2(0.45f, 0.5f), 6), "flame", 9f);
            if (town)
            {
                // Small coals in the cup, and scented smoke.
                cp.flame.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                for (int i = 0; i < 4; i++)
                    Shapes.Make("Smoke", cp.flame.transform, Shapes.Glow, new Color(1f, 0.94f, 0.86f, 0.42f - i * 0.08f), new Vector2(Mathf.Sin(i * 1.9f) * 0.2f, 1.1f + i * 0.55f), new Vector2(0.6f + i * 0.25f, 0.9f), 5);
            }
            cp.flame.SetActive(false);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1f, 12f);
            box.offset = new Vector2(0f, 6f);
            return cp;
        }

        void Update()
        {
            if (lit) flame.transform.localScale = new Vector3(1f, 1f + Mathf.Sin(Time.time * 9f) * 0.08f, 1f);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (lit || other.GetComponent<PlayerController>() == null || GameManager.I == null || GameManager.I.Down != DownKind.None) return;
            lit = true;
            flame.SetActive(true);
            GameManager.I.ReachCheckpoint(this);
        }
    }
}
