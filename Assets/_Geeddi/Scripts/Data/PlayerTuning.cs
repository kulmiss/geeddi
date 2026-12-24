using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// Every number that decides how the girl moves. Change them in the Inspector while the game
    /// is playing to tune the feel. She builds speed, runs faster the longer the arrow is held,
    /// skids to a stop, and flies in a natural arc with one steady gravity.
    /// The robot test has a copy of these numbers in LevelSim.Rules. Change both together.
    /// Distances are in world units. One ground tile is 1 unit and she is about 1.5 units tall.
    /// </summary>
    [CreateAssetMenu(menuName = "Geeddi/Player Tuning", fileName = "PlayerTuning")]
    public class PlayerTuning : ScriptableObject
    {
        [Header("Running")]
        [Tooltip("The speed she reaches quickly, in units per second.")]
        public float maxSpeed = 5.2f;
        [Tooltip("How fast she gains that speed.")]
        public float acceleration = 17f;
        [Tooltip("Top speed after holding the arrow for a while.")]
        public float sprintSpeed = 7.6f;
        [Tooltip("How fast she goes from the normal speed to the top speed.")]
        public float sprintAcceleration = 2.6f;
        [Tooltip("How fast she slows when the stick points against her movement. This is the skid.")]
        public float turnDeceleration = 36f;
        [Tooltip("How fast she slows when nothing is pressed.")]
        public float stopDeceleration = 22f;
        [Tooltip("How fast she can change speed in the air.")]
        public float airAcceleration = 13f;
        [Tooltip("How fast she slows in the air when nothing is pressed.")]
        public float airDrag = 8f;

        [Header("Jumping")]
        [Tooltip("Upward speed at the start of a jump. 16.1 gives a jump about 3 tiles high.")]
        public float jumpSpeed = 16.1f;
        [Tooltip("Gravity while rising.")]
        public float gravityUp = 42f;
        [Tooltip("Gravity while falling. The same as gravityUp gives a natural arc.")]
        public float gravityDown = 42f;
        public float maxFallSpeed = 24f;
        [Tooltip("Seconds after walking off a ledge when a jump still works.")]
        public float coyoteTime = 0.10f;
        [Tooltip("Seconds a jump press is remembered before landing.")]
        public float jumpBuffer = 0.13f;

        [Header("Landing")]
        [Tooltip("Falling faster than this makes a heavy landing.")]
        public float hardLandingSpeed = 11f;
        [Tooltip("Speed kept after the hardest landing. 0.7 keeps 70%. Softer landings keep more.")]
        [Range(0f, 1f)] public float hardLandingSlow = 0.7f;

        [Header("Lives")]
        public int lives = 3;
        [Tooltip("Seconds of safety after being hurt.")]
        public float invulnerableTime = 1.6f;
    }
}
