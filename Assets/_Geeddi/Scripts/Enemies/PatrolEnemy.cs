using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// An enemy that walks or flies back and forth around its start point.
    /// Touching it costs a life. EnemyData decides its speed, size, range and colours,
    /// so the scorpion, bat, crab and crow can all share this one script.
    /// </summary>
    public class PatrolEnemy : MonoBehaviour
    {
        public EnemyData data;
        Rigidbody2D rb;
        Transform visual;
        Vector2 home;
        float offset;
        int dir = 1;

        public static PatrolEnemy Create(Transform parent, Vector2 bottomCentre, EnemyData data)
        {
            var go = new GameObject(data.displayName);
            go.transform.SetParent(parent, false);
            go.transform.position = bottomCentre;

            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;

            var v = new GameObject("Visual");
            v.transform.SetParent(go.transform, false);
            float w = data.size.x, h = data.size.y;
            Shapes.Make("Body", v.transform, Shapes.Circle, data.body, new Vector2(0f, h * 0.5f), new Vector2(w, h), 8);
            Shapes.Make("Tail", v.transform, Shapes.Square, data.body, new Vector2(-w * 0.45f, h * 0.9f), new Vector2(w * 0.14f, h * 0.9f), 8);
            Shapes.Make("Sting", v.transform, Shapes.Triangle, data.accent, new Vector2(-w * 0.38f, h * 1.45f), new Vector2(w * 0.22f, h * 0.35f), 9);
            Shapes.Make("Eye", v.transform, Shapes.Circle, data.accent, new Vector2(w * 0.3f, h * 0.6f), new Vector2(0.09f, 0.09f), 9);

            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(w * 0.8f, h * 0.8f);
            box.offset = new Vector2(0f, h * 0.5f);

            var enemy = go.AddComponent<PatrolEnemy>();
            enemy.data = data;
            enemy.visual = v.transform;
            enemy.home = bottomCentre;
            enemy.rb = body;
            return enemy;
        }

        void FixedUpdate()
        {
            if (data == null) return;
            offset += dir * data.speed * Time.fixedDeltaTime;
            if (offset > data.patrolTiles) { offset = data.patrolTiles; dir = -1; }
            if (offset < -data.patrolTiles) { offset = -data.patrolTiles; dir = 1; }
            float y = home.y;
            if (data.flies) y += data.flyHeight + Mathf.Sin(Time.time * 2.2f + home.x) * data.bobHeight;
            rb.MovePosition(new Vector2(home.x + offset, y));
            visual.localScale = new Vector3(dir, 1f, 1f);
        }

        void OnTriggerEnter2D(Collider2D other) { Touch(other); }
        void OnTriggerStay2D(Collider2D other) { Touch(other); }

        static void Touch(Collider2D other)
        {
            if (other.GetComponent<PlayerController>() != null && GameManager.I != null) GameManager.I.Hurt(false);
        }
    }
}
