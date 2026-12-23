using UnityEngine;

namespace Geeddi
{
    /// <summary>The look of one world. Levels in the same world share it.</summary>
    [CreateAssetMenu(menuName = "Geeddi/World", fileName = "World")]
    public class WorldData : ScriptableObject
    {
        public string displayName = "Dry Plain";
        [Tooltip("Sky colours from top to bottom.")]
        public Color[] sky = new Color[0];
        public Color sun = Color.white;
        public bool showSun = true;
        public Color ground = Color.black;
        public Color hazard = Color.black;
        public Color hazardTip = Color.red;
    }
}
