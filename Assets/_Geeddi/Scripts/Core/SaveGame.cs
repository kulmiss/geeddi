using System;
using System.Collections.Generic;
using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// Everything the game remembers, kept on the phone only. Nothing is sent anywhere.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public bool music = true, sound = true, somali = false, introSeen = false, unlocked = false;
        /// <summary>For testers: every level can be chosen. Ignored in the release.</summary>
        public bool openAll = false;
        /// <summary>Best bead count per level, or -1 when it has not been finished.</summary>
        public List<int> best = new List<int>();
    }

    public static class SaveGame
    {
        const string Key = "geeddi.save";
        static SaveData data;

        /// <summary>While true nothing is written to the phone or the PC. Used by the automatic test.</summary>
        public static bool Frozen;

        /// <summary>Forgets what is in memory and reads the save again.</summary>
        public static void Reload() { data = null; }

        public static SaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        static void Load()
        {
            data = null;
            string json = PlayerPrefs.GetString(Key, "");
            if (json.Length > 0)
            {
                try { data = JsonUtility.FromJson<SaveData>(json); }
                catch (Exception e) { Debug.LogWarning("Geeddi: the save could not be read, starting fresh. " + e.Message); }
            }
            if (data == null) data = new SaveData();
            if (data.best == null) data.best = new List<int>();
            Loc.Somali = data.somali;
        }

        public static void Save()
        {
            if (Frozen) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        static int Slot(int world, int level) { return world * 3 + level; }

        /// <summary>Most beads found in one run, or -1 if the level has not been finished.</summary>
        public static int Best(int world, int level)
        {
            int i = Slot(world, level);
            return i < Data.best.Count ? Data.best[i] : -1;
        }

        public static void Finish(int world, int level, int beads)
        {
            int i = Slot(world, level);
            while (Data.best.Count <= i) Data.best.Add(-1);
            if (beads > Data.best[i]) Data.best[i] = beads;
            Save();
        }

        /// <summary>The first level is always open. Each other level opens when the one before it is finished.</summary>
        public static bool LevelOpen(int world, int level)
        {
            if (Store.TestMode && Data.openAll) return true;
            if (world > 0 && !Store.Unlocked) return false;
            if (world == 0 && level == 0) return true;
            return level > 0 ? Best(world, level - 1) >= 0 : Best(world - 1, 2) >= 0;
        }

        public static void SetSomali(bool on)
        {
            Data.somali = on;
            Loc.Somali = on;
            Save();
        }

        public static void EraseProgress()
        {
            Data.best.Clear();
            Data.introSeen = false;
            Save();
        }
    }
}
