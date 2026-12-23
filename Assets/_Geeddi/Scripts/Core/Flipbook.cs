using UnityEngine;

namespace Geeddi
{
    /// <summary>Plays the three frames of a drawing, for example bat0, bat1, bat2, bat1.</summary>
    public class Flipbook : MonoBehaviour
    {
        static readonly int[] Order = { 0, 1, 2, 1 };
        SpriteRenderer target;
        Sprite[] frames;
        float speed;

        public static void Add(SpriteRenderer target, string art, float framesPerSecond)
        {
            var f = target.gameObject.AddComponent<Flipbook>();
            f.target = target;
            f.speed = framesPerSecond;
            f.frames = new[] { Art.Get(art + "0"), Art.Get(art + "1"), Art.Get(art + "2") };
        }

        void Update()
        {
            target.sprite = frames[Order[(int)(Time.time * speed) % 4]];
        }
    }
}
