using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// Follows the player smoothly, looks a little ahead of her, and never shows past the level edges.
    /// The view stays at the height of the floor, also when she jumps or stands on something high,
    /// so the floor and its dangers can always be seen. It rises and widens when she would leave the picture.
    /// In the menus there is no player, and the camera drifts slowly instead.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public PlayerController target;
        public float lookAhead = 1.4f;
        [Tooltip("How far the middle of the picture is above the floor.")]
        public float heightAboveFloor = 1.6f;
        [Tooltip("Room kept above her feet, up to the top of the picture.")]
        public float roomAbove = 1.9f;
        [Tooltip("Half the height of the picture, normally and when she is so high that the floor would be lost.")]
        public float closeView = 5f, wideView = 6.8f;
        public float smooth = 3.2f;
        /// <summary>At least this much is seen to each side of the middle, also in a narrow window beside another app.</summary>
        public const float LeastHalfWidth = 6.6f;

        Camera cam;
        Backdrop backdrop;
        Rect bounds;
        float shake, drift, floor, wantedSize = 5f;
        Vector3 center;
        SpriteRenderer tint;

        float Fit(float size) { return Mathf.Max(size, LeastHalfWidth / Mathf.Max(0.1f, cam.aspect)); }

        void Prepare()
        {
            if (cam == null) cam = GetComponent<Camera>();
            backdrop = GetComponent<Backdrop>();
            if (backdrop == null) backdrop = gameObject.AddComponent<Backdrop>();
            cam.orthographic = true;
            cam.orthographicSize = Fit(closeView);
            cam.clearFlags = CameraClearFlags.SolidColor;
        }

        public void Setup(PlayerController player, Rect levelBounds, WorldData world)
        {
            Prepare();
            target = player;
            bounds = levelBounds;
            backdrop.Show(world);
            Snap();
        }

        /// <summary>Shows a still or slowly drifting picture, for menus and story scenes.</summary>
        public void ShowPicture(WorldData world, Vector2 middle, float driftSpeed)
        {
            Prepare();
            target = null;
            drift = driftSpeed;
            shake = 0f;
            center = new Vector3(middle.x, middle.y, -10f);
            transform.position = center;
            backdrop.Show(world);
        }

        /// <summary>Jumps straight to the player, without smoothing.</summary>
        public void Snap()
        {
            if (target == null) return;
            floor = target.transform.position.y;
            JumpThere();
        }

        void JumpThere()
        {
            cam.orthographicSize = Fit(closeView);
            Wanted();
            cam.orthographicSize = wantedSize; // the second look uses the right size
            transform.position = center = Wanted();
        }

#if UNITY_EDITOR
        /// <summary>Fits the view to a new picture shape. The automatic test uses it.</summary>
        public void Refit()
        {
            if (target != null) JumpThere();
            if (backdrop != null) backdrop.Place();
        }
#endif

        /// <summary>Covers the picture with a colour, under the buttons. Used when she is hurt.</summary>
        public void Tint(Color color)
        {
            if (tint == null)
            {
                if (color.a <= 0f) return;
                tint = Shapes.Make("Tint", transform, Shapes.Square, color, Vector2.zero, new Vector2(60f, 30f), 90);
                tint.transform.localPosition = new Vector3(0f, 0f, 10f);
            }
            tint.color = color;
            tint.enabled = color.a > 0.003f;
        }

        public void Shake() { shake = 0.3f; }

        void LateUpdate()
        {
            if (target == null)
            {
                cam.orthographicSize = Fit(closeView);
                center.x += drift * Time.unscaledDeltaTime;
                transform.position = center;
                return;
            }
            bool fell = GameManager.I != null && GameManager.I.Down == DownKind.Fell;
            Vector3 want = fell ? center : Wanted(); // the view stays while she sinks away
            float rate = Mathf.Abs(want.x - center.x) > 15f ? 12f : smooth;
            center = Vector3.Lerp(center, want, 1f - Mathf.Exp(-rate * Time.deltaTime));
            // Never lose her at the top, for example in a high jump beside the antelope.
            if (!fell)
            {
                cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, wantedSize, 1f - Mathf.Exp(-5f * Time.deltaTime));
                center.y = Mathf.Max(center.y, target.transform.position.y + 1.7f - cam.orthographicSize);
            }
            shake -= Time.deltaTime;
            float push = shake > 0f ? Mathf.Sin(shake * 90f) * 0.14f : 0f;
            Vector3 at = center + new Vector3(push, 0f, 0f);
            float halfW = cam.orthographicSize * cam.aspect;
            if (bounds.width > halfW * 2f) at.x = Mathf.Clamp(at.x, bounds.xMin + halfW, bounds.xMax - halfW); // never past the ends of the level
            transform.position = at;
        }

        Vector3 Wanted()
        {
            float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
            Vector2 feet = target.transform.position;
            float x = feet.x + target.Facing * lookAhead + Mathf.Clamp(target.Velocity.x * 0.18f, -1.4f, 1.4f); // sees further ahead when she is fast
            // The lowest ground in the picture. Over a wide gap the last floor still counts.
            float low = float.MaxValue;
            for (float dx = -6f; dx <= 9f; dx += 1f)
            {
                float ground = GameManager.I != null ? GameManager.I.GroundTop(feet.x + target.Facing * dx) : float.NaN;
                if (!float.IsNaN(ground)) low = Mathf.Min(low, ground);
            }
            if (low < 1000f) floor = low;
            // Show both her and the floor. When she is very high the picture gets wider for that.
            wantedSize = Fit(Mathf.Clamp((feet.y + roomAbove - floor + 1.2f) * 0.5f, closeView, wideView));
            float y = Mathf.Max(floor + heightAboveFloor, feet.y + roomAbove - halfH);
            x = bounds.width > halfW * 2f ? Mathf.Clamp(x, bounds.xMin + halfW, bounds.xMax - halfW) : bounds.center.x;
            y = bounds.height > halfH * 2f ? Mathf.Clamp(y, bounds.yMin + halfH, bounds.yMax - halfH) : bounds.yMin + halfH;
            return new Vector3(x, y, -10f);
        }
    }
}
