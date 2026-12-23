using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// Follows the player smoothly, looks a little ahead of her, and never shows past the level edges.
    /// It also keeps the sky sprite stretched over the whole screen.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public PlayerController target;
        public float lookAhead = 1.4f;
        public float heightAbovePlayer = 2.2f;
        public float smooth = 3.2f;

        Camera cam;
        Rect bounds;
        Transform sky, sun;

        void Awake() { cam = GetComponent<Camera>(); }

        public void Setup(PlayerController player, Rect levelBounds, WorldData world)
        {
            if (cam == null) cam = GetComponent<Camera>();
            target = player;
            bounds = levelBounds;
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;

            if (sky != null) Destroy(sky.gameObject);
            if (sun != null) Destroy(sun.gameObject);
            sky = null;
            sun = null;
            if (world != null && world.sky != null && world.sky.Length > 0)
            {
                cam.backgroundColor = world.sky[world.sky.Length - 1];
                var grad = Shapes.Gradient(world.sky, world.sky.Length == 4 ? new[] { 0f, 0.42f, 0.76f, 1f } : null);
                sky = Shapes.Make("Sky", transform, grad, Color.white, Vector2.zero, Vector2.one, -100).transform;
                sky.localPosition = new Vector3(0f, 0f, 20f);
                if (world.showSun)
                {
                    sun = Shapes.Make("Sun", transform, Shapes.Circle, world.sun, Vector2.zero, new Vector2(3.6f, 3.6f), -99).transform;
                    sun.localPosition = new Vector3(0f, 0f, 19f);
                }
            }
            Snap();
        }

        /// <summary>Jumps straight to the player, without smoothing.</summary>
        public void Snap()
        {
            if (target == null) return;
            Vector3 p = Wanted();
            transform.position = new Vector3(p.x, p.y, -10f);
            FitSky();
        }

        void LateUpdate()
        {
            if (target == null) return;
            Vector3 want = Wanted();
            Vector3 now = transform.position;
            float far = Mathf.Abs(want.x - now.x) > 15f ? 12f : smooth;
            float k = 1f - Mathf.Exp(-far * Time.deltaTime);
            transform.position = new Vector3(Mathf.Lerp(now.x, want.x, k), Mathf.Lerp(now.y, want.y, k), -10f);
            FitSky();
        }

        Vector3 Wanted()
        {
            float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
            Vector2 feet = target.transform.position;
            float x = feet.x + target.Facing * lookAhead;
            float y = feet.y + heightAbovePlayer;
            x = bounds.width > halfW * 2f ? Mathf.Clamp(x, bounds.xMin + halfW, bounds.xMax - halfW) : bounds.center.x;
            y = bounds.height > halfH * 2f ? Mathf.Clamp(y, bounds.yMin + halfH, bounds.yMax - halfH) : bounds.yMin + halfH;
            return new Vector3(x, y, 0f);
        }

        void FitSky()
        {
            float h = cam.orthographicSize * 2f, w = h * cam.aspect;
            if (sky != null) sky.localScale = new Vector3(w + 0.2f, h + 0.2f, 1f);
            if (sun != null) sun.localPosition = new Vector3(w * 0.16f, -h * 0.02f, 19f);
        }
    }
}
