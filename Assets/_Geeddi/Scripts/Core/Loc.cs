using System.Collections.Generic;

namespace Geeddi
{
    /// <summary>
    /// Every sentence the player can read. The English text is also the key.
    /// The Somali side is empty on purpose: a Somali speaker writes every line, and nothing is
    /// invented here. An empty line shows the English text instead.
    /// </summary>
    public static class Loc
    {
        public static bool Somali = false;

        // English, Somali
        static readonly string[,] Table =
        {
            // Menus
            { "The journey home", "" },
            { "Tap to start", "" },
            { "Play", "" },
            { "Story", "" },
            { "Settings", "" },
            { "Back", "" },
            { "Next", "" },
            { "Skip", "" },
            { "Continue", "" },
            { "Main menu", "" },
            { "World map", "" },
            { "Locked", "" },
            { "done", "" },
            { "beads", "" },
            { "Not played", "" },
            { "Danger", "" },
            { "Enemy", "" },
            { "Painting", "" },
            { "Music", "" },
            { "Sound effects", "" },
            { "Language", "" },
            { "On", "" },
            { "Off", "" },
            { "Erase progress", "" },
            { "Tap again to erase", "" },
            { "Progress erased", "" },
            // Playing
            { "JUMP", "" },
            { "WAKE", "" },
            { "Paused", "" },
            { "Resume", "" },
            { "Restart level", "" },
            { "Game over", "" },
            { "No lives left. The level starts again.", "" },
            { "Try again", "" },
            { "Level complete", "" },
            { "Next level", "" },
            { "Play again", "" },
            { "Hold the arrows to walk", "" },
            { "Tap Jump to clear it", "" },
            { "Nothing to wake here", "" },
            { "Tap Wake to bring the cow to life", "" },
            { "Tap Wake, then jump high", "" },
            { "Tap Wake to send the dog out!", "" },
            { "Tap Wake, then ride the cattle", "" },
            { "Qori Ismaris is behind you. Run!", "" },
            // Unlock
            { "Continue the journey", "" },
            { "Open worlds 2 to 5 and the ending.", "" },
            { "One payment. No ads.", "" },
            { "Unlock all worlds", "" },
            { "Not now", "" },
            { "Restore purchase", "" },
            { "Test version: nothing is paid.", "" },
            // Worlds and levels
            { "Dry Plain", "" },
            { "Painted Cave", "" },
            { "Hyena Night", "" },
            { "The Coast", "" },
            { "Old Town", "" },
            { "First steps", "" },
            { "Thorn valley", "" },
            { "First painting", "" },
            { "Entrance", "" },
            { "Dark halls", "" },
            { "Deep gallery", "" },
            { "Footprints", "" },
            { "The chase", "" },
            { "Escape at dawn", "" },
            { "Beach", "" },
            { "Dhow decks", "" },
            { "High tide", "" },
            { "Market", "" },
            { "Rooftops", "" },
            { "The way home", "" },
            { "Thorns", "" },
            { "Spikes, darkness", "" },
            { "Moonlit chases", "" },
            { "Waves", "" },
            { "Rooftop gaps", "" },
            { "Scorpion", "" },
            { "Bats", "" },
            { "Qori Ismaris", "" },
            { "Crabs", "" },
            { "Crows, then Qori Ismaris", "" },
            { "Cow becomes a bridge", "" },
            { "Antelope gives a high jump", "" },
            { "Dog distracts him", "" },
            { "Cattle herd carries you", "" },
            { "All powers together", "" },
            // Story
            { "The girl and her family walk with their animals across the dry land.", "" },
            { "One evening the wind covers the path. When it clears, she is alone.", "" },
            { "On an old rock wall, painted animals seem to watch her. She begins the long walk home.", "" },
            { "Beyond the plain, a cave opens in the rock. Its walls are full of paintings.", "" },
            { "She leaves the cave at night. Something is following her.", "" },
            { "Dawn comes. She can smell the sea.", "" },
            { "Across the water she sees the roofs of the old town.", "" },
            { "Home", "" },
            { "Her family is waiting at the door. The journey is over.", "" },
        };

        static Dictionary<string, string> somali;

        static void Prepare()
        {
            if (somali != null) return;
            somali = new Dictionary<string, string>();
            for (int i = 0; i < Table.GetLength(0); i++) somali[Table[i, 0]] = Table[i, 1];
        }

        public static string T(string english)
        {
            if (string.IsNullOrEmpty(english)) return "";
            if (!Somali) return english;
            Prepare();
            string text;
            return somali.TryGetValue(english, out text) && text.Length > 0 ? text : english;
        }

        /// <summary>How many lines still have no Somali text.</summary>
        public static int MissingSomali
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Table.GetLength(0); i++)
                    if (Table[i, 1].Length == 0) n++;
                return n;
            }
        }

        public static bool Knows(string english)
        {
            Prepare();
            return somali.ContainsKey(english);
        }
    }
}
