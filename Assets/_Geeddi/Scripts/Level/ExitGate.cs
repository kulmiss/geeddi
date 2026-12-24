using UnityEngine;

namespace Geeddi
{
    /// <summary>The glowing doorway at the end of a level: an aqal on the plain, a cave mouth, or a carved door by the sea.</summary>
    public class ExitGate : MonoBehaviour
    {
        public static ExitGate Create(Transform parent, Vector2 bottomCentre, WorldData world)
        {
            var go = new GameObject("Exit");
            go.transform.SetParent(parent, false);
            go.transform.position = bottomCentre;
            Shapes.Make("Glow", go.transform, Shapes.Glow, new Color(1f, 0.84f, 0.51f, 0.7f), new Vector2(0f, 1.4f), new Vector2(7.5f, 7f), 1);
            if (world.style == WorldStyle.Plain || world.style == WorldStyle.Night)
            {
                Vector2 size = new Vector2(1.5f, 1.5f);
                Shapes.Make("Aqal", go.transform, Art.Get("aqal"), Shapes.Hex("#6b2f3a"), Vector2.zero, size, 2);
                Shapes.Make("Mats", go.transform, Art.Get("aqalMats"), Shapes.Hex("#ffb04f"), Vector2.zero, size, 3);
                Shapes.Make("Door", go.transform, Art.Get("aqalDoor"), Shapes.Hex("#ffb04f"), Vector2.zero, new Vector2(1.9f, 1.9f), 4);
                Shapes.Make("Light", go.transform, Art.Get("aqalDoor"), Shapes.Hex("#ffeccb"), Vector2.zero, new Vector2(1.3f, 1.55f), 5);
            }
            else if (world.style == WorldStyle.Cave)
            {
                // Daylight at the end of the cave. It is drawn above the darkness, so it can be seen from far away.
                int over = world.dark ? 41 : 2;
                Shapes.Make("Daylight", go.transform, Shapes.Glow, new Color(1f, 0.8f, 0.45f, 0.75f), new Vector2(0f, 1.5f), new Vector2(8f, 7f), over);
                Arch(go.transform, Shapes.Hex("#7a3a2c"), 3.2f, 3.9f, over + 1);
                Arch(go.transform, Shapes.Hex("#ffb04f"), 2.1f, 3.1f, over + 2);
                Arch(go.transform, Shapes.Hex("#ffeccb"), 1.5f, 2.6f, over + 3);
                for (int i = -1; i <= 1; i += 2)
                    Shapes.Make("Painting", go.transform, Art.Get("wallHerder"), Shapes.Hex("#ffd9a0"), new Vector2(i * 1.32f, 0.9f), new Vector2(0.6f, 0.75f), over + 4);
            }
            else
            {
                // White coral stone around a carved frame, with the door open.
                Shapes.Make("Wall", go.transform, Shapes.Square, Shapes.Hex("#ffe3c0"), new Vector2(0f, 1.8f), new Vector2(3.6f, 3.6f), 2);
                for (int i = 0; i < 4; i++) Shapes.Make("Top", go.transform, Shapes.Square, Shapes.Hex("#ffe3c0"), new Vector2(-1.5f + i, 3.75f), new Vector2(0.5f, 0.35f), 2);
                Shapes.Make("Frame", go.transform, Art.Get("carvedDoor"), Shapes.Hex("#5a2430"), Vector2.zero, new Vector2(1.25f, 1.25f), 3);
                Shapes.Make("Carving", go.transform, Art.Get("carving"), Shapes.Hex("#ffb04f"), Vector2.zero, new Vector2(1.25f, 1.25f), 4);
                Shapes.Make("Light", go.transform, Art.Get("aqalDoor"), Shapes.Hex("#ffeccb"), Vector2.zero, new Vector2(1.5f, 1.95f), 5);
            }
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
