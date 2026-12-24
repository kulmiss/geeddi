using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// A drawn person with moving legs and arms: the girl, and her family in the story.
    /// Pose is called every frame with what the person is doing.
    /// </summary>
    public class Figure : MonoBehaviour
    {
        const float Px = 1f / Ink.PixelsPerUnit;
        Transform backThigh, backShin, frontThigh, frontShin, backArm, backHand, frontArm, frontHand, upper;
        SpriteRenderer wrap, fold;
        SpriteRenderer[] all;
        float phase;

        public static Figure Create(Transform parent, Color cloth, bool man, int order)
        {
            var go = new GameObject("Figure");
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<Figure>();
            Color skin = Shapes.Hex("#2a1026"), dress = Shapes.Hex(man ? "#180720" : "#3b0d2a"), face = Shapes.Hex("#5a2a22");
            f.backThigh = Limb(go.transform, "limb", skin, order, 0f, 16f);
            f.backShin = Limb(f.backThigh, "limb", skin, order, 0f, -8.5f);
            f.frontThigh = Limb(go.transform, "limb", skin, order + 1, 0f, 16f);
            f.frontShin = Limb(f.frontThigh, "limb", skin, order + 1, 0f, -8.5f);

            var body = new GameObject("Upper");
            body.transform.SetParent(go.transform, false);
            f.upper = body.transform;
            f.backArm = Limb(f.upper, "arm", man ? face : cloth, order, -1f, 30f);
            f.backHand = Limb(f.backArm, "arm", man ? face : cloth, order, 0f, -6.5f);
            Shapes.Make("Dress", f.upper, Art.Get(man ? "robe" : "dress"), dress, Vector2.zero, Vector2.one, order + 2);
            // Women wear a striped guntiino, men a checked cloth around the waist.
            Shapes.Make("Bands", f.upper, Art.Get(man ? "wrapCloth" : "dressBands"), Shapes.Hex(man ? "#c98a4a" : "#ffb52e"), Vector2.zero, Vector2.one, order + 3);
            if (man)
            {
                Shapes.Make("Cap", f.upper, Art.Get("cap"), Shapes.Hex("#ffeccb"), Vector2.zero, Vector2.one, order + 4);
                Shapes.Make("Head", f.upper, Art.Get("head"), face, Vector2.zero, Vector2.one, order + 3);
                Shapes.Make("Shawl", f.upper, Art.Get("shawl"), cloth, Vector2.zero, Vector2.one, order + 3);
            }
            else
            {
                f.wrap = Shapes.Make("Wrap", f.upper, Art.Get("wrapIdle"), cloth, Vector2.zero, Vector2.one, order + 3);
                f.fold = Shapes.Make("Fold", f.upper, Art.Get("foldIdle"), Shapes.Hex("#ffd28a"), Vector2.zero, Vector2.one, order + 4);
                Shapes.Make("Head", f.upper, Art.Get("head"), face, Vector2.zero, Vector2.one, order + 4);
                Shapes.Make("Necklace", f.upper, Art.Get("necklace"), Shapes.Hex("#ff9d1e"), Vector2.zero, Vector2.one, order + 5);
            }
            f.frontArm = Limb(f.upper, "arm", man ? face : cloth, order + 5, 3f, 30f);
            f.frontHand = Limb(f.frontArm, "arm", man ? face : cloth, order + 5, 0f, -6.5f);
            f.all = go.GetComponentsInChildren<SpriteRenderer>();
            f.Pose(0f, false, 0f, false, false, 0f);
            return f;
        }

        static Transform Limb(Transform parent, string art, Color c, int order, float x, float y)
        {
            return Shapes.Make(art, parent, Art.Get(art), c, new Vector2(x, y) * Px, Vector2.one, order).transform;
        }

        /// <param name="speed">Speed over the ground, in units per second.</param>
        /// <param name="rising">Only used in the air: true while going up.</param>
        public void Pose(float speed, bool air, float dt, bool rising, bool skid, float wave)
        {
            speed = Mathf.Abs(speed);
            bool idle = speed < 0.4f && !air;
            phase += speed * dt * 2.4f;
            float bob = idle || air || skid ? 0f : Mathf.Abs(Mathf.Sin(phase)) * 1.8f;

            Leg(backThigh, backShin, phase + Mathf.PI, false, idle, air, rising, skid, bob);
            Leg(frontThigh, frontShin, phase, true, idle, air, rising, skid, bob);
            upper.localPosition = new Vector3(0f, bob * Px, 0f);

            float swing = skid ? 1.5f : air ? (rising ? 2.2f : 1.1f) : idle ? 0.2f : -Mathf.Sin(phase) * 0.95f;
            Turn(frontArm, wave > 0f ? 2.4f + Mathf.Sin(Time.time * 7f) * 0.25f : swing);
            Turn(frontHand, 0.7f);
            Turn(backArm, wave > 0f ? 0.2f : -swing);
            Turn(backHand, 0.7f);

            if (wrap == null) return;
            wrap.sprite = Art.Get(skid ? "wrapSkid" : air || speed > 1.5f ? "wrapRun" : "wrapIdle");
            fold.sprite = Art.Get(skid ? "foldSkid" : air || speed > 1.5f ? "foldRun" : "foldIdle");
        }

        static void Leg(Transform thigh, Transform shin, float p, bool front, bool idle, bool air, bool rising, bool skid, float bob)
        {
            float a, b;
            if (skid) { a = front ? 1.05f : -0.3f; b = front ? 1.05f : -1.2f; }
            else if (air && rising) { a = front ? 0.85f : -0.6f; b = front ? -0.3f : -1.4f; }
            else if (air) { a = front ? 0.4f : -0.15f; b = front ? 0.25f : -0.6f; }
            else if (idle) { a = front ? 0.17f : -0.17f; b = front ? 0.05f : -0.22f; }
            else { a = Mathf.Sin(p) * 0.85f; b = a - Mathf.Max(0f, Mathf.Cos(p)) * 1.15f - 0.1f; }
            thigh.localPosition = new Vector3(0f, (16f + bob) * Px, 0f);
            Turn(thigh, a);
            Turn(shin, b - a);
        }

        static void Turn(Transform t, float radians) { t.localRotation = Quaternion.Euler(0f, 0f, radians * Mathf.Rad2Deg); }

        /// <summary>1 is solid, 0 is gone.</summary>
        public void Fade(float alpha)
        {
            for (int i = 0; i < all.Length; i++)
            {
                Color c = all[i].color;
                c.a = alpha;
                all[i].color = c;
            }
        }

        public void Show(bool visible)
        {
            for (int i = 0; i < all.Length; i++) all[i].enabled = visible;
        }
    }
}
