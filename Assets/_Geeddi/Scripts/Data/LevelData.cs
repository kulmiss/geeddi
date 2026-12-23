using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// One level, drawn as text. Each character is one tile, and the top line is the top of the level.
    ///   #  ground                 -  thin platform you can jump up through
    ///   ^  thorns or spikes       v  wave that rises and falls
    ///   P  player start           C  checkpoint          E  exit
    ///   o  bead                   S  enemy               Q  Qori Ismaris starts to chase here
    ///   1  cow painting           2  antelope painting   3  dog painting   4  herd painting
    ///   ~  where the cow bridge or the herd appears (belongs to the painting on its left)
    ///   m  the path of a moving platform (3 tiles wide)
    ///   .  empty
    /// Keep every line the same length. The girl jumps about 3 tiles high and 3 tiles far,
    /// and about 6 tiles high after waking the antelope.
    /// After a change, run the menu Geeddi > Check All Levels.
    /// </summary>
    [CreateAssetMenu(menuName = "Geeddi/Level", fileName = "Level")]
    public class LevelData : ScriptableObject
    {
        public string displayName = "First steps";
        public EnemyData enemy;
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
