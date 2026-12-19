using System;
using System.Collections.Generic;

namespace WarOfChampions.Core.Combat
{
    /// <summary>
    /// CP-23 (Rasit 19.12.2026): Ausrüstungs-Set. Nur Gegenstände ab Legendär können zu einem Set gehören.
    /// Trägt eine Figur 2 Teile, gilt Bonus2. Trägt sie 3 Teile, gilt zusätzlich Bonus3.
    /// </summary>
    public sealed class ItemSet
    {
        public const Rarity MinRarity = Rarity.Legendary;

        public readonly string Id;
        public readonly string Name;
        /// <summary>So viele Teile hat das Set insgesamt (2 oder 3).</summary>
        public readonly int Pieces;
        public readonly BattleBonus Bonus2;
        public readonly BattleBonus Bonus3;

        public ItemSet(string id, string name, int pieces, BattleBonus bonus2, BattleBonus bonus3)
        {
            Id = id;
            Name = name;
            Pieces = pieces;
            Bonus2 = bonus2;
            Bonus3 = bonus3;
        }

        /// <summary>Bonus bei so vielen getragenen Teilen.</summary>
        public BattleBonus BonusFor(int worn)
        {
            var b = default(BattleBonus);
            if (worn >= 2) b += Bonus2;
            if (worn >= 3 && Pieces >= 3) b += Bonus3;
            return b;
        }

        /// <summary>Kurztext für die Anzeige, z. B. „2 Teile: Schaden +8 % · 3 Teile: Leben +8 %“.</summary>
        public string Describe() => Pieces >= 3 ? $"2 Teile: {Bonus2} · 3 Teile: zusätzlich {Bonus3}" : $"2 Teile: {Bonus2}";

        public void Validate(List<string> errors)
        {
            if (string.IsNullOrEmpty(Id)) errors.Add("Set ohne ID.");
            if (Pieces < 2 || Pieces > 3) errors.Add($"Set {Name}: 2 oder 3 Teile, nicht {Pieces}.");
            if (Bonus2.IsZero) errors.Add($"Set {Name}: Bonus für 2 Teile fehlt.");
            if (Pieces >= 3 && Bonus3.IsZero) errors.Add($"Set {Name}: Bonus für 3 Teile fehlt.");
            foreach (var v in new[] { Bonus2.health, Bonus2.damage, Bonus2.speed, Bonus2.protection, Bonus3.health, Bonus3.damage, Bonus3.speed, Bonus3.protection })
                if (v < 0 || v > 25) errors.Add($"Set {Name}: Bonus zwischen 0 und 25 %, nicht {v}.");
        }
    }

    /// <summary>Ein Set, das eine Figur gerade trägt (für die Anzeige).</summary>
    public readonly struct WornSet
    {
        public readonly ItemSet Set;
        public readonly int Worn;
        public WornSet(ItemSet set, int worn) { Set = set; Worn = worn; }
        public BattleBonus Bonus => Set.BonusFor(Worn);
        public override string ToString() => Bonus.IsZero ? $"Set {Set.Name} {Worn}/{Set.Pieces}" : $"Set {Set.Name} {Worn}/{Set.Pieces}: {Bonus}";
    }

    public static class ItemSets
    {
        /// <summary>Die Sets aus dem Konzept (19.12.2026) mit den IDs ihrer Teile. Daraus schreibt der Editor die Spieldaten.</summary>
        public static readonly (ItemSet set, string[] itemIds)[] Default =
        {
            (new ItemSet("set_dragonblood", "Drachenblut", 3, new BattleBonus(0, 8, 0, 0), new BattleBonus(8, 0, 0, 0)),
                new[] { "rune_axe_legendary", "dragon_scale_legendary", "mount_hell_horse_legendary" }),
            (new ItemSet("set_stormrider", "Sturmreiter", 2, new BattleBonus(0, 6, 8, 0), default),
                new[] { "storm_bow_legendary", "mount_pegasus_legendary" }),
            (new ItemSet("set_heroes_age", "Heldenzeit", 3, new BattleBonus(0, 10, 0, 0), new BattleBonus(10, 0, 0, 6)),
                new[] { "hero_spear_mythic", "star_plate_mythic", "mount_griffin_mythic" }),
        };

        /// <summary>Zählt die Set-Teile (nur ab Legendär) und gibt die getragenen Sets zurück.</summary>
        public static List<WornSet> Worn<T>(IEnumerable<T> items) where T : class, IItemStats
        {
            var count = new Dictionary<string, (ItemSet set, int n)>();
            var order = new List<string>();
            if (items != null)
                foreach (var item in items)
                {
                    var set = item?.Set;
                    if (set == null || item.Rarity < ItemSet.MinRarity || string.IsNullOrEmpty(set.Id)) continue;
                    if (!count.TryGetValue(set.Id, out var c)) { c = (set, 0); order.Add(set.Id); }
                    count[set.Id] = (c.set, c.n + 1);
                }
            var result = new List<WornSet>();
            foreach (var id in order) result.Add(new WornSet(count[id].set, Math.Min(count[id].n, count[id].set.Pieces)));
            return result;
        }

        public static BattleBonus BonusOf(IReadOnlyList<WornSet> worn)
        {
            var b = default(BattleBonus);
            if (worn != null) foreach (var w in worn) b += w.Bonus;
            return b;
        }
    }
}
