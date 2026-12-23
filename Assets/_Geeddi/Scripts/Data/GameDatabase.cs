using UnityEngine;

namespace Geeddi
{
    /// <summary>The list of everything in the game. The Game scene points at this one asset.</summary>
    [CreateAssetMenu(menuName = "Geeddi/Game Database", fileName = "GameDatabase")]
    public class GameDatabase : ScriptableObject
    {
        public PlayerTuning tuning;
        public WorldData[] worlds = new WorldData[0];
        [Tooltip("Paintings for the map characters 1 to 4: cow, antelope, dog, herd.")]
        public PaintingData[] paintings = new PaintingData[0];
    }
}
