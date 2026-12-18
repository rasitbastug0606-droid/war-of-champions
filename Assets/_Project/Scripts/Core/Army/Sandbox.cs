using System;
using System.Collections.Generic;

namespace WarOfChampions.Core.Army
{
    /// <summary>
    /// CP-15: Sandbox zum Testen und Balancing (Rasit 18.12.2026: „von allem 30“).
    /// Füllt die Armee auf: jeder Gegenstand mindestens so oft frei im Inventar, jede Einheit
    /// (Variante + Seltenheit) mindestens so oft in der Armee. Nimmt nie etwas weg.
    /// </summary>
    public static class Sandbox
    {
        public const int DefaultTarget = 30;

        /// <summary>Füllt freie Gegenstände bis target auf. Liefert, wie viele dazukamen.</summary>
        public static int TopUpItems<TVariant, TItem>(Army<TVariant, TItem> army, IEnumerable<TItem> items, int target = DefaultTarget)
            where TVariant : class
            where TItem : class, IEquipment
        {
            if (army == null) throw new ArgumentNullException(nameof(army));
            var added = 0;
            if (items == null || target <= 0) return 0;
            var seen = new HashSet<TItem>();
            foreach (var item in items)
            {
                if (item == null || !seen.Add(item)) continue;
                var missing = target - army.Inventory.Count(item);
                if (missing <= 0) continue;
                army.Inventory.Add(item, missing);
                added += missing;
            }
            return added;
        }

        /// <summary>
        /// Füllt jede Art (Variante + Seltenheit) bis target auf, egal welche Ausrüstung die vorhandenen tragen.
        /// Neue Einheiten kommen ohne Ausrüstung. Höchstens maxUnits Einheiten insgesamt.
        /// </summary>
        public static int TopUpUnits<TVariant, TItem>(Army<TVariant, TItem> army, IEnumerable<(TVariant variant, Rarity rarity)> kinds,
            int target = DefaultTarget, int maxUnits = ArmySave.MaxUnits)
            where TVariant : class
            where TItem : class, IEquipment
        {
            if (army == null) throw new ArgumentNullException(nameof(army));
            if (kinds == null || target <= 0) return 0;
            var have = new Dictionary<(TVariant, Rarity), int>();
            foreach (var u in army.Units)
            {
                var key = (u.Variant, u.Rarity);
                have[key] = have.TryGetValue(key, out var n) ? n + 1 : 1;
            }
            var added = 0;
            var done = new HashSet<(TVariant, Rarity)>();
            foreach (var (variant, rarity) in kinds)
            {
                if (variant == null || !RarityUtil.IsValid(rarity) || !done.Add((variant, rarity))) continue;
                var count = have.TryGetValue((variant, rarity), out var c) ? c : 0;
                for (; count < target && army.Units.Count < maxUnits; count++)
                {
                    if (army.AddUnit(variant, rarity) == null) break;
                    added++;
                }
            }
            return added;
        }
    }
}
