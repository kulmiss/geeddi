using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// Follows the player smoothly, looks a little ahead of her, and never shows past the level edges.
    /// It keeps the height of the ground she stands on, so the view stays calm while she jumps.
    /// In the menus there is no player, and the camera drifts slowly instead.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public PlayerController target;
        public float lookAhead = 1.4f;
        public float heightAbovePlayer = 1.6f;
        [Tooltip("The view only rises with a jump when she goes higher than this.")]
        public float calmHeight = 3.4f;
        public float smooth = 3.2f;

        Camera cam;
        Backdrop backdrop;
        Rect bounds;
        float shake, drift, standing;
        Vector3 center;

        void Prepare()
        {
            if (cam == null) cam = GetComponent<Camera>();
            backdrop = GetComponent<Backdrop>();
            if (backdrop == null) backdrop = gameObject.AddComponent<Backdrop>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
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
            standing = target.transform.position.y;
            transform.position = center = Wanted();
        }

#if UNITY_EDITOR
        /// <summary>Fits the view to a new picture shape. The automatic test uses it.</summary>
        public void Refit()
        {
            if (target != null) transform.position = center = Wanted();
            if (backdrop != null) backdrop.Place();
        }
#endif

        public void Shake() { shake = 0.3f; }

        void LateUpdate()
        {
            if (target == null)
            {
                center.x += drift * Time.unscaledDeltaTime;
                transform.position = center;
                return;
            }
            Vector3 want = Wanted();
            float rate = Mathf.Abs(want.x - center.x) > 15f ? 12f : smooth;
            center = Vector3.Lerp(center, want, 1f - Mathf.Exp(-rate * Time.deltaTime));
            shake -= Time.deltaTime;
            float push = shake > 0f ? Mathf.Sin(shake * 90f) * 0.14f : 0f;
            transform.position = center + new Vector3(push, 0f, 0f);
        }

        Vector3 Wanted()
        {
            float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
            Vector2 feet = target.transform.position;
            float x = feet.x + target.Facing * lookAhead;
            if (target.Grounded || feet.y < standing) standing = feet.y;
            // On a high place the view goes down a little, so the ground ahead stays above the touch buttons.
            float low = standing;
            for (float ahead = -3f; ahead < halfW; ahead += 1f)
            {
                float ground = GameManager.I != null ? GameManager.I.GroundTop(feet.x + target.Facing * ahead) : float.NaN;
                if (!float.IsNaN(ground)) low = Mathf.Min(low, ground);
            }
            float floor = Mathf.Max(Mathf.Lerp(standing, low, 0.6f), standing - 2.2f);
            float y = Mathf.Max(floor, feet.y - calmHeight) + heightAbovePlayer;
            x = bounds.width > halfW * 2f ? Mathf.Clamp(x, bounds.xMin + halfW, bounds.xMax - halfW) : bounds.center.x;
            y = bounds.height > halfH * 2f ? Mathf.Clamp(y, bounds.yMin + halfH, bounds.yMax - halfH) : bounds.yMin + halfH;
            return new Vector3(x, y, -10f);
        }
    }
}
