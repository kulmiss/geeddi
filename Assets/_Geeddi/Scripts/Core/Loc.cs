using System.Collections.Generic;

namespace Geeddi
{
    /// <summary>
    /// Every sentence the player can read, in one table. English is filled in.
    /// Somali is left empty on purpose: the game's author writes or checks every Somali line,
    /// and an empty Somali entry falls back to English.
    /// </summary>
    public static class Loc
    {
        public static bool Somali = false;

        // key, English, Somali
        static readonly string[,] Table =
        {
            { "hud.lives", "Lives", "" },
            { "hud.beads", "Beads", "" },
            { "btn.jump", "JUMP", "" },
            { "btn.wake", "WAKE", "" },
            { "btn.resume", "Resume", "" },
            { "btn.restart", "Restart level", "" },
            { "btn.retry", "Try again", "" },
            { "btn.replay", "Play again", "" },
            { "title.paused", "Paused", "" },
            { "title.over", "Out of lives", "" },
            { "title.done", "Level complete", "" },
            { "hint.walk", "Hold the arrows to walk", "" },
            { "hint.jump", "Tap Jump to clear it", "" },
            { "hint.cow", "Tap Wake to bring the cow to life", "" },
            { "hint.nothing", "Nothing to wake here", "" },
        };

        static Dictionary<string, int> index;

        public static string T(string key)
        {
            if (index == null)
            {
                index = new Dictionary<string, int>();
                for (int i = 0; i < Table.GetLength(0); i++) index[Table[i, 0]] = i;
            }
            int row;
            if (key == null || !index.TryGetValue(key, out row)) return key ?? "";
            string so = Table[row, 2];
            return Somali && !string.IsNullOrEmpty(so) ? so : Table[row, 1];
        }
    }
}
