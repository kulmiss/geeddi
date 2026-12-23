namespace Geeddi
{
    /// <summary>
    /// World 1 is free and one purchase opens Worlds 2 to 5.
    /// Real payments are NOT connected yet. They need a Google Play developer account and a
    /// product made there first (see docs/RELEASE.md). Until then TestMode is true: the unlock
    /// button works without paying, so testers can play everything.
    /// The release build refuses to run while TestMode is true.
    /// </summary>
    public static class Store
    {
        public static readonly bool TestMode = true;

        public static bool Unlocked { get { return SaveGame.Data.unlocked; } }

        /// <summary>Starts the purchase. done is called with true when the worlds are open.</summary>
        public static void Buy(System.Action<bool> done)
        {
            if (TestMode)
            {
                SaveGame.Data.unlocked = true;
                SaveGame.Save();
            }
            // Connect Google Play Billing here for the release.
            if (done != null) done(Unlocked);
        }

        /// <summary>Gives back an earlier purchase, for example on a new phone.</summary>
        public static void Restore(System.Action<bool> done) { Buy(done); }
    }
}
