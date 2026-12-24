using UnityEditor;
using UnityEngine;

namespace Geeddi.EditorTools
{
    /// <summary>
    /// Checks every level in a few seconds, without playing: is the map drawn correctly, and can
    /// the robot player reach the exit? Use it after every change to a level.
    /// </summary>
    public static class GeeddiLevelCheck
    {
        [MenuItem("Geeddi/Check All Levels", priority = 61)]
        public static void Run()
        {
            int bad = 0, all = 0;
            foreach (string id in AssetDatabase.FindAssets("t:LevelData"))
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelData>(AssetDatabase.GUIDToAssetPath(id));
                if (level == null) continue;
                all++;
                string problem = Check(level);
                if (problem == null) Debug.Log("Geeddi level check: " + level.name + " is fine.");
                else
                {
                    bad++;
                    Debug.LogError("Geeddi level check: " + level.name + ": " + problem, level);
                }
            }
            Debug.Log("Geeddi level check: " + (all - bad) + " of " + all + " levels are fine.");
        }

        static string Check(LevelData level)
        {
            var rows = level.Rows();
            if (rows.Length == 0) return "the map is empty.";
            foreach (var row in rows)
            {
                if (row.Length != rows[0].Length) return "the lines do not all have the same length.";
                foreach (char c in row)
                    if ("#-^vPCEoSQ1234~m.".IndexOf(c) < 0) return "unknown character '" + c + "'.";
            }
            string map = string.Join("", rows);
            if (map.IndexOf('P') < 0) return "there is no start (P).";
            if (map.IndexOf('E') < 0) return "there is no exit (E).";

            LevelSim.Foe foe = null;
            if (level.enemy != null)
                foe = new LevelSim.Foe { speed = level.enemy.speed, range = level.enemy.patrolTiles, w = level.enemy.size.x, h = level.enemy.size.y,
                    flies = level.enemy.flies, fly = level.enemy.flyHeight, bob = level.enemy.bobHeight };
            var sim = new LevelSim(rows, foe);
            float furthest = 0f;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                var brain = new RobotBrain(new LevelSim(rows, foe).Careful());
                var s = sim.Begin(sim.startX, sim.startY, attempt * 0.9f);
                while (s.time < 120f && !s.hurt && !s.done)
                {
                    float dir; bool jump;
                    brain.Think(s, out dir, out jump);
                    sim.Step(ref s, dir, jump, brain.WakeWanted(s));
                }
                if (s.done) return null;
                furthest = Mathf.Max(furthest, s.x);
            }
            return "the robot player could not finish it. It got to column " + Mathf.FloorToInt(furthest) + ".";
        }
    }
}
