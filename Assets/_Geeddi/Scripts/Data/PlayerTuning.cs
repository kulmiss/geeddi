using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// Every number that decides how the girl moves. Change them in the Inspector while the game
    /// is playing to tune the feel. The defaults match the approved browser preview:
    /// she builds speed, skids to a stop, and has one heavy jump arc.
    /// Distances are in world units. One ground tile is 1 unit and she is about 1.5 units tall.
    /// </summary>
    [CreateAssetMenu(menuName = "Geeddi/Player Tuning", fileName = "PlayerTuning")]
    public class PlayerTuning : ScriptableObject
    {
        [Header("Running")]
        [Tooltip("Top running speed, in units per second.")]
        public float maxSpeed = 5.2f;
        [Tooltip("How fast she gains speed on the ground.")]
        public float acceleration = 22f;
        [Tooltip("How fast she slows when the stick points against her movement. This is the skid.")]
        public float turnDeceleration = 44f;
        [Tooltip("How fast she slows when nothing is pressed.")]
        public float stopDeceleration = 26f;
        [Tooltip("How fast she can change speed in the air.")]
        public float airAcceleration = 15f;

        [Header("Jumping")]
        [Tooltip("Upward speed at the start of a jump. 15.3 gives a jump about 3 tiles high.")]
        public float jumpSpeed = 15.3f;
        [Tooltip("Gravity while rising.")]
        public float gravityUp = 38f;
        [Tooltip("Gravity while falling. Higher than gravityUp, so the jump feels heavy.")]
        public float gravityDown = 62f;
        public float maxFallSpeed = 24f;
        [Tooltip("Seconds after walking off a ledge when a jump still works.")]
        public float coyoteTime = 0.10f;
        [Tooltip("Seconds a jump press is remembered before landing.")]
        public float jumpBuffer = 0.13f;

        [Header("Landing")]
        [Tooltip("Falling faster than this makes a heavy landing.")]
        public float hardLandingSpeed = 11f;
        [Tooltip("Speed kept after a heavy landing. 0.6 keeps 60%.")]
        [Range(0f, 1f)] public float hardLandingSlow = 0.6f;

        [Header("Lives")]
        public int lives = 3;
        [Tooltip("Seconds of safety after being hurt.")]
        public float invulnerableTime = 1.6f;
    }
}
