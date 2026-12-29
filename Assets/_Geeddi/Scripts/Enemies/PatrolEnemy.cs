using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// An enemy that walks or flies back and forth around its start point.
    /// Touching it costs a life. EnemyData decides its drawing, speed, size and range,
    /// so the scorpion, bat, crab and crow all share this one script.
    /// </summary>
    public class PatrolEnemy : MonoBehaviour
    {
        public EnemyData data;
        Rigidbody2D rb;
        Transform visual;
        Vector2 home;

        public static PatrolEnemy Create(Transform parent, Vector2 bottomCentre, EnemyData data)
        {
            var go = new GameObject(data.displayName);
            go.transform.SetParent(parent, false);
            go.transform.position = bottomCentre;
            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            var v = new GameObject("Visual");
            v.transform.SetParent(go.transform, false);
            // Flying drawings are centred on their body, walking ones stand on their feet.
            float lift = data.flies ? data.size.y * 0.5f : 0f;
            var picture = Shapes.Make("Body", v.transform, Art.Get(data.art + "1"), data.body, new Vector2(0f, lift), Vector2.one, 8);
            Shapes.Make("Hot", v.transform, Art.Get(data.art + "Hot"), data.accent, new Vector2(0f, lift), Vector2.one,
                GameManager.I != null && GameManager.I.CurrentWorld.dark ? 41 : 9); // eyes shine in the dark
            Flipbook.Add(picture, data.art, data.flies ? 12f : 9f);

            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = data.size;
            box.offset = new Vector2(0f, data.size.y * 0.5f);

            var enemy = go.AddComponent<PatrolEnemy>();
            enemy.data = data;
            enemy.visual = v.transform;
            enemy.home = bottomCentre;
            enemy.rb = body;
            return enemy;
        }

        void FixedUpdate()
        {
            if (data == null || GameManager.I == null) return;
            int dir;
            float t = GameManager.I.LevelTime;
            float x = home.x + Motion.Patrol(data.patrolTiles, data.speed, t, out dir);
            float y = home.y + (data.flies ? Motion.Fly(data.flyHeight, data.bobHeight, t, home.x) : 0f);
            rb.MovePosition(new Vector2(x, y));
            visual.localScale = new Vector3(dir, 1f, 1f);
        }

        void OnTriggerEnter2D(Collider2D other) { Touch(other); }
        void OnTriggerStay2D(Collider2D other) { Touch(other); }

        static void Touch(Collider2D other)
        {
            if (other.GetComponent<PlayerController>() != null && GameManager.I != null) GameManager.I.Hurt();
        }
    }
}
