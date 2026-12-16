using System;
using System.Collections.Generic;

namespace WarOfChampions.Core
{
    /// <summary>Die 7 Seltenheitsstufen für Einheiten und Ausrüstung, von niedrig nach hoch.</summary>
    public enum Rarity
    {
        Common = 0,      // Gewöhnlich
        Uncommon = 1,    // Ungewöhnlich
        Rare = 2,        // Selten
        VeryRare = 3,    // Sehr selten
        Epic = 4,        // Episch
        Legendary = 5,   // Legendär
        Mythic = 6,      // Mythisch
    }

    public static class RarityUtil
    {
        public const int Count = 7;

        private static readonly Rarity[] AllValues =
        {
            Rarity.Common, Rarity.Uncommon, Rarity.Rare, Rarity.VeryRare,
            Rarity.Epic, Rarity.Legendary, Rarity.Mythic,
        };

        /// <summary>Alle Stufen in aufsteigender Reihenfolge.</summary>
        public static IReadOnlyList<Rarity> All => AllValues;

        public static bool IsValid(Rarity rarity) => rarity >= Rarity.Common && rarity <= Rarity.Mythic;

        public static string GermanName(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Common: return "Gewöhnlich";
                case Rarity.Uncommon: return "Ungewöhnlich";
                case Rarity.Rare: return "Selten";
                case Rarity.VeryRare: return "Sehr selten";
                case Rarity.Epic: return "Episch";
                case Rarity.Legendary: return "Legendär";
                case Rarity.Mythic: return "Mythisch";
                default: throw new ArgumentOutOfRangeException(nameof(rarity), rarity, null);
            }
        }
    }
}
