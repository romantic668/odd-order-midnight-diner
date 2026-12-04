namespace OddOrder
{
    /// <summary>
    /// The two one-time purchases. These IDs must match, character for character, the in-app products
    /// created in Google Play Console (Monetize > Products > In-app products). Never rename them after release.
    /// Google rule: lowercase letters, digits, underscores and periods, starting with a letter or digit.
    /// </summary>
    public static class ProductIds
    {
        /// <summary>Unlocks the shift "Midnight Rush" forever. Non-consumable.</summary>
        public const string MidnightRush = "shift_midnight_rush";

        /// <summary>Unlocks the shift "Full Moon Frenzy" forever. Non-consumable.</summary>
        public const string FullMoonFrenzy = "shift_full_moon_frenzy";
    }
}
