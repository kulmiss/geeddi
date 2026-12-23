using UnityEngine;

namespace Geeddi
{
    /// <summary>Moves a person or an animal in the pictures behind the menus and the story.</summary>
    public class Actor : MonoBehaviour
    {
        public Figure figure;
        /// <summary>Walking speed, in units per second.</summary>
        public float walk;
        /// <summary>More than 0 makes the person wave.</summary>
        public float wave;
        /// <summary>Stays in the same place on the screen while the camera drifts.</summary>
        public bool keepWithCamera;
        /// <summary>Walks to this place and stops there. Not used when it is NaN.</summary>
        public float stopAt = float.NaN;

        float offset;
        Transform cam;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (keepWithCamera)
            {
                if (cam == null)
                {
                    if (Camera.main == null) return;
                    cam = Camera.main.transform;
                    offset = transform.position.x - 40f; // the pictures are arranged around x = 40
                }
                transform.position = new Vector3(cam.position.x + offset, transform.position.y, 0f);
            }
            else if (!float.IsNaN(stopAt))
            {
                float x = Mathf.MoveTowards(transform.position.x, stopAt, walk * dt);
                transform.position = new Vector3(x, transform.position.y, 0f);
                if (x >= stopAt) walk = 0f;
            }
            if (figure != null) figure.Pose(walk, false, dt, false, false, walk > 0f ? 0f : wave);
        }
    }
}
