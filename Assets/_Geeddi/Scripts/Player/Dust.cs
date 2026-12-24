using UnityEngine;

namespace Geeddi
{
    /// <summary>A puff of dust or a drop of water. They are reused, never destroyed.</summary>
    public class Dust : MonoBehaviour
    {
        const float Life = 0.45f;
        static readonly Dust[] pool = new Dust[28];
        static int next;

        SpriteRenderer look;
        Vector2 speed;
        float age, size, weight;
        Color color;

        public static void Puff(Vector2 feet, float push)
        {
            Throw(feet, new Vector2(push * Random.Range(0.6f, 1.8f) + Random.Range(-1.2f, 1.2f), Random.Range(0.3f, 1.1f)),
                Random.Range(0.35f, 0.7f), 0f, new Color(1f, 0.85f, 0.66f, 0.4f));
        }

        /// <summary>One drop of water that flies up and falls back.</summary>
        public static void Splash(Vector2 at)
        {
            Throw(at, new Vector2(Random.Range(-2.6f, 2.6f), Random.Range(2.5f, 6.5f)), Random.Range(0.2f, 0.45f), 16f, new Color(1f, 0.95f, 0.86f, 0.9f));
        }

        static void Throw(Vector2 at, Vector2 speed, float size, float weight, Color color)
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
            d.size = size;
            d.speed = speed;
            d.weight = weight;
            d.color = color;
            d.transform.position = new Vector3(at.x + Random.Range(-0.2f, 0.2f), at.y + 0.08f, 0f);
            d.gameObject.SetActive(true);
            d.Update();
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = age / (weight > 0f ? Life * 1.6f : Life);
            speed.y -= weight * Time.deltaTime;
            if (t >= 1f) { gameObject.SetActive(false); return; }
            transform.position += (Vector3)(speed * (weight > 0f ? 1f : 1f - t) * Time.deltaTime);
            transform.localScale = Vector3.one * size * (0.6f + t);
            look.color = new Color(color.r, color.g, color.b, color.a * (1f - t));
        }
    }
}
