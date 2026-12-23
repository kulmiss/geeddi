using UnityEngine;

namespace Geeddi
{
    /// <summary>One kind of enemy. Enemies are avoided, never fought.</summary>
    [CreateAssetMenu(menuName = "Geeddi/Enemy", fileName = "Enemy")]
    public class EnemyData : ScriptableObject
    {
        public string displayName = "Scorpion";
        [Tooltip("Which drawing to use: scorpion, bat, crab or crow.")]
        public string art = "scorpion";
        [Tooltip("Units per second.")]
        public float speed = 1.4f;
        [Tooltip("How many tiles it walks to each side of where it starts.")]
        public float patrolTiles = 3f;
        [Tooltip("Width and height of the part that hurts, in units.")]
        public Vector2 size = new Vector2(0.9f, 0.45f);
        [Tooltip("Flying enemies float above the ground and bob up and down.")]
        public bool flies = false;
        public float flyHeight = 2f;
        public float bobHeight = 0.9f;
        public Color body = Color.black;
        public Color accent = Color.red;
    }
}
