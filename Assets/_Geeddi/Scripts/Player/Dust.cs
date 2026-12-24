using UnityEngine;

namespace Geeddi
{
    /// <summary>A small puff of dust that rises, grows and fades. Puffs are reused, never destroyed.</summary>
    public class Dust : MonoBehaviour
    {
        const float Life = 0.45f;
        static readonly Dust[] pool = new Dust[20];
        static int next;

        SpriteRenderer look;
        Vector2 speed;
        float age, size;

        public static void Puff(Vector2 feet, float push)
        {
            next = (next + 1) % pool.Length;
            var d = pool[next];
            if (d == null)
            {
                var sr = Shapes.Make("Dust", null, Shapes.Glow, Color.white, Vector2.zero, Vector2.one, 12);
                d = pool[next] = sr.gameObject.AddComponent<Dust>();
                d.look = sr;
            }
            d.age = 0f;
            d.size = Random.Range(0.35f, 0.7f);
            d.speed = new Vector2(push * Random.Range(0.6f, 1.8f) + Random.Range(-1.2f, 1.2f), Random.Range(0.3f, 1.1f));
            d.transform.position = new Vector3(feet.x + Random.Range(-0.2f, 0.2f), feet.y + 0.08f, 0f);
            d.gameObject.SetActive(true);
            d.Update();
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = age / Life;
            if (t >= 1f) { gameObject.SetActive(false); return; }
            transform.position += (Vector3)(speed * (1f - t) * Time.deltaTime);
            transform.localScale = Vector3.one * size * (0.6f + t);
            look.color = new Color(1f, 0.85f, 0.66f, 0.4f * (1f - t));
        }
    }
}
