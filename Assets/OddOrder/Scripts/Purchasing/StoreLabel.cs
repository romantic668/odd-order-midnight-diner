namespace OddOrder
{
    /// <summary>
    /// The name of the store the player is buying from, for messages shown on screen: Google Play on Android,
    /// the App Store on iPhone. (The Editor and tests use the Google Play wording.)
    /// </summary>
    public static class StoreLabel
    {
#if UNITY_IOS
        public static string Name => "the App Store";
        public static string Cap => "The App Store";
        public static string Account => "Apple account";
#else
        public static string Name => "Google Play";
        public static string Cap => "Google Play";
        public static string Account => "Google Play account";
#endif
    }
}