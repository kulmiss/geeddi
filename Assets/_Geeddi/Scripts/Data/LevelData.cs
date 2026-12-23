using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// One level, drawn as text. Each character is one tile, and the top line is the top of the level.
    ///   #  ground             ^  thorns or spikes     o  bead
    ///   P  player start       C  checkpoint           E  exit
    ///   S  enemy              W  painting             ~  bridge made by the painting on its left
    ///   .  empty
    /// Keep every line the same length. The girl jumps about 3 tiles high and 3 tiles far.
    /// </summary>
    [CreateAssetMenu(menuName = "Geeddi/Level", fileName = "Level")]
    public class LevelData : ScriptableObject
    {
        public string displayName = "First steps";
        public WorldData world;
        public EnemyData enemy;
        public PaintingData painting;
        [TextArea(12, 24)] public string map = "";

        public string[] Rows()
        {
            var rows = map.Replace("\r", "").Split('\n');
            int last = rows.Length;
            while (last > 0 && rows[last - 1].Trim().Length == 0) last--;
            int first = 0;
            while (first < last && rows[first].Trim().Length == 0) first++;
            var result = new string[last - first];
            System.Array.Copy(rows, first, result, 0, result.Length);
            return result;
        }
    }
}
