using UnityEngine;

namespace Geeddi
{
    public enum WorldStyle { Plain, Cave, Night, Coast, Town }

    /// <summary>The look, the words and the three levels of one world.</summary>
    [CreateAssetMenu(menuName = "Geeddi/World", fileName = "World")]
    public class WorldData : ScriptableObject
    {
        public string displayName = "Dry Plain";
        [Header("Shown on the level select screen")]
        public string danger = "";
        public string enemy = "";
        public string power = "";

        [Header("Look")]
        public WorldStyle style = WorldStyle.Plain;
        [Tooltip("Sky colours from top to bottom.")]
        public Color[] sky = new Color[0];
        public Color sun = Color.white;
        public bool showSun = true;
        [Tooltip("Background layers, from far away to close.")]
        public Color far = Color.gray, mid = Color.gray, near = Color.gray;
        public Color ground = Color.black;
        [Tooltip("The lit edge on top of the ground.")]
        public Color rim = Color.yellow;
        public Color hazard = Color.black;
        public Color hazardTip = Color.red;
        [Tooltip("Only a circle around the player is lit.")]
        public bool dark = false;
        [Tooltip("The gaps are filled with sea water.")]
        public bool sea = false;

        [Header("Levels, in play order")]
        public LevelData[] levels = new LevelData[0];
    }
}
