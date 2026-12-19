using System;
using System.Collections.Generic;

namespace WarOfChampions.Core.Economy
{
    /// <summary>
    /// CP-22: Eine Kiste im Shop. Jeder Gegenstand darin wird einzeln gezogen, mit sichtbaren Chancen je Seltenheit.
    /// Garantie: Spätestens die GuaranteeAfter-te Kiste ohne GuaranteeRarity (oder besser) enthält sicher eine.
    /// </summary>
    public sealed class ChestType
    {
        public string Id;
        public string Name;
        public Currency Currency;
        public int Price;
        public int ItemCount = 3;
        /// <summary>Chance je Seltenheit in Promille (Summe 1000), Index = Seltenheit.</summary>
        public int[] OddsPermille = new int[RarityUtil.Count];
        public Rarity GuaranteeRarity;
        public int GuaranteeAfter;

        public void Validate(List<string> errors)
        {
            var sum = 0;
            if (OddsPermille == null || OddsPermille.Length != RarityUtil.Count) { errors.Add($"Kiste {Name}: Es braucht {RarityUtil.Count} Chancen."); return; }
            foreach (var o in OddsPermille)
            {
                if (o < 0) errors.Add($"Kiste {Name}: Chancen dürfen nicht negativ sein.");
                sum += o;
            }
            if (sum != 1000) errors.Add($"Kiste {Name}: Chancen ergeben {sum} statt 1000 Promille.");
            if (Price <= 0) errors.Add($"Kiste {Name}: Preis fehlt.");
            if (ItemCount < 1) errors.Add($"Kiste {Name}: mindestens 1 Gegenstand.");
            if (GuaranteeAfter < 0) errors.Add($"Kiste {Name}: Garantie darf nicht negativ sein.");
            if (GuaranteeAfter > 0 && OddsPermille[(int)GuaranteeRarity] == 0) errors.Add($"Kiste {Name}: Garantie auf eine Stufe, die nie vorkommt.");
        }
    }

    public readonly struct ChestResult<TItem>
    {
        public readonly List<(TItem item, Rarity rarity)> Items;
        public readonly bool GuaranteeUsed;
        public readonly int PityAfter;

        public ChestResult(List<(TItem, Rarity)> items, bool guaranteeUsed, int pityAfter)
        {
            Items = items;
            GuaranteeUsed = guaranteeUsed;
            PityAfter = pityAfter;
        }
    }

    public static class Chests
    {
        /// <summary>Die drei Kisten aus dem Konzept (19.12.2026). Zahlen sind Platzhalter fürs Balancing.</summary>
        public static List<ChestType> Default => new List<ChestType>
        {
            new ChestType { Id = "wood", Name = "Holzkiste", Currency = Currency.Gold, Price = 150, ItemCount = 3,
                OddsPermille = new[] { 600, 300, 85, 15, 0, 0, 0 }, GuaranteeRarity = Rarity.Rare, GuaranteeAfter = 5 },
            new ChestType { Id = "iron", Name = "Eisenkiste", Currency = Currency.Gold, Price = 400, ItemCount = 3,
                OddsPermille = new[] { 0, 450, 350, 150, 50, 0, 0 }, GuaranteeRarity = Rarity.Epic, GuaranteeAfter = 10 },
            new ChestType { Id = "gold", Name = "Goldkiste", Currency = Currency.Crystals, Price = 40, ItemCount = 3,
                OddsPermille = new[] { 0, 0, 400, 350, 180, 65, 5 }, GuaranteeRarity = Rarity.Legendary, GuaranteeAfter = 15 },
        };

        /// <summary>Zieht eine Seltenheit nach den Chancen.</summary>
        public static Rarity RollRarity(int[] odds, GameRandom rng)
        {
            var roll = rng.Next(1000);
            for (var i = 0; i < odds.Length; i++)
            {
                if (roll < odds[i]) return (Rarity)i;
                roll -= odds[i];
            }
            for (var i = odds.Length - 1; i >= 0; i--) if (odds[i] > 0) return (Rarity)i;
            return Rarity.Common;
        }

        /// <summary>
        /// Öffnet eine Kiste. pity = Kisten dieser Art seit der letzten Garantie-Stufe. pool(r) = mögliche Gegenstände einer Stufe.
        /// Fehlt eine Stufe im Katalog, wird die nächst niedrigere genommen (nie leer, solange es überhaupt Gegenstände gibt).
        /// </summary>
        public static ChestResult<TItem> Open<TItem>(ChestType chest, int pity, GameRandom rng, Func<Rarity, IReadOnlyList<TItem>> pool) where TItem : class
        {
            if (chest == null) throw new ArgumentNullException(nameof(chest));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var rarities = new List<Rarity>();
            for (var i = 0; i < chest.ItemCount; i++) rarities.Add(RollRarity(chest.OddsPermille, rng));

            var hit = rarities.Exists(r => r >= chest.GuaranteeRarity);
            var used = false;
            if (!hit && chest.GuaranteeAfter > 0 && pity + 1 >= chest.GuaranteeAfter)
            {
                // Der schlechteste Gegenstand wird auf die Garantie-Stufe gehoben.
                var worst = 0;
                for (var i = 1; i < rarities.Count; i++) if (rarities[i] < rarities[worst]) worst = i;
                rarities[worst] = chest.GuaranteeRarity;
                used = hit = true;
            }

            var items = new List<(TItem, Rarity)>();
            foreach (var r in rarities)
            {
                var actual = r;
                IReadOnlyList<TItem> list = null;
                for (var k = (int)r; k >= 0; k--)
                {
                    list = pool((Rarity)k);
                    if (list != null && list.Count > 0) { actual = (Rarity)k; break; }
                }
                if (list == null || list.Count == 0) continue;
                items.Add((list[rng.Next(list.Count)], actual));
            }
            return new ChestResult<TItem>(items, used, hit ? 0 : pity + 1);
        }

        /// <summary>So viele Kisten noch höchstens bis zur Garantie (inklusive der nächsten).</summary>
        public static int UntilGuarantee(ChestType chest, int pity) => chest.GuaranteeAfter <= 0 ? 0 : Math.Max(1, chest.GuaranteeAfter - pity);
    }

    /// <summary>CP-22: Belohnung für einen Sieg (Platzhalter fürs Balancing).</summary>
    public static class Rewards
    {
        /// <summary>Gold für einen Sieg in Level n (0 = Lernlevel). Wiederholen lohnt, aber weniger als neue Level.</summary>
        public static int GoldForWin(int levelIndex) => 40 + 20 * Math.Max(0, levelIndex);

        /// <summary>Beim ersten Sieg: zusätzlich Gold und Kristalle.</summary>
        public static int FirstWinGold(int levelIndex) => 100 + 25 * Math.Max(0, levelIndex);
        public static int FirstWinCrystals(int levelIndex) => 10 + 2 * Math.Max(0, levelIndex);
    }
}
