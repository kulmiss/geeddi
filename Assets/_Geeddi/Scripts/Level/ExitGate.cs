using UnityEngine;

namespace Geeddi
{
    /// <summary>The glowing doorway at the end of a level.</summary>
    public class ExitGate : MonoBehaviour
    {
        public static ExitGate Create(Transform parent, Vector2 bottomCentre)
        {
            var go = new GameObject("Exit");
            go.transform.SetParent(parent, false);
            go.transform.position = bottomCentre;
            Shapes.Make("Glow", go.transform, Shapes.Circle, new Color(1f, 0.84f, 0.51f, 0.16f), new Vector2(0f, 1.4f), new Vector2(4.4f, 4.4f), 1);
            Arch(go.transform, Shapes.Hex("#3b1c49"), 2.0f, 3.1f, 2);
            Arch(go.transform, Shapes.Hex("#ffb04f"), 1.4f, 2.6f, 3);
            Arch(go.transform, Shapes.Hex("#ffeccb"), 0.8f, 2.1f, 4);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(0.8f, 12f);
            box.offset = new Vector2(0f, 6f);
            return go.AddComponent<ExitGate>();
        }

        static void Arch(Transform parent, Color c, float w, float h, int order)
        {
            Shapes.Make("ArchBody", parent, Shapes.Square, c, new Vector2(0f, (h - w * 0.5f) * 0.5f), new Vector2(w, h - w * 0.5f), order);
            Shapes.Make("ArchTop", parent, Shapes.Circle, c, new Vector2(0f, h - w * 0.5f), new Vector2(w, w), order);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<PlayerController>() != null && GameManager.I != null) GameManager.I.CompleteLevel();
        }
    }
}
