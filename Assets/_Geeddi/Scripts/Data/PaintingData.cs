using UnityEngine;

namespace Geeddi
{
    /// <summary>One kind of cave painting and what it does when woken.</summary>
    [CreateAssetMenu(menuName = "Geeddi/Painting", fileName = "Painting")]
    public class PaintingData : ScriptableObject
    {
        public string displayName = "Cow";
        public PaintingPower power = PaintingPower.CowBridge;
        [Tooltip("Seconds the painting stays awake.")]
        public float awakeSeconds = 8f;
        [Tooltip("Seconds of blinking before it goes back to the wall.")]
        public float warningSeconds = 1.6f;
        [Tooltip("How close the player must stand to wake it, in units.")]
        public float wakeRadius = 2.5f;
        [Tooltip("Key of the hint shown when the player is close. See Loc.cs.")]
        public string hintKey = "hint.cow";
        public Color rock = Color.gray;
        public Color paint = Color.red;
        public Color awake = Color.yellow;
    }
}
