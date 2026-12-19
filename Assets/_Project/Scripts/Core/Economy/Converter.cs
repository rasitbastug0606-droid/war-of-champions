using System;
using System.Collections.Generic;

namespace WarOfChampions.Core.Economy
{
    /// <summary>
    /// CP-21: Kleiner Zufallsgenerator mit speicherbarem Zustand (eine Zahl). Der Zustand steht im Spielstand,
    /// daher bringt Neuladen kein anderes Ergebnis. Reines C#, auf jedem Gerät gleich.
    /// </summary>
    public sealed class GameRandom
    {
        public uint State { get; private set; }

        public GameRandom(uint state) { State = state == 0 ? 0x9E3779B9u : state; }

        public uint NextUInt()
        {
            // xorshift32
            var x = State;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            State = x;
            return x;
        }

        /// <summary>Zahl von 0 bis max − 1.</summary>
        public int Next(int max) => max <= 1 ? 0 : (int)(NextUInt() % (uint)max);
    }

    /// <summary>CP-21: Zahlen des Konverters (Platzhalter fürs Balancing). Chancen in Promille (125 = 12,5 %).</summary>
    public sealed class ConverterRules
    {
        /// <summary>Chance pro eingelegtem Gegenstand auf die nächste Stufe, je Quell-Seltenheit (Mythisch kann nicht höher).</summary>
        public int[] ChancePerItemPermille = { 125, 100, 100, 80, 60, 40, 0 };
        /// <summary>Mindestens so viele Gegenstände pro Umwandlung.</summary>
        public int MinItems = 3;

        public static ConverterRules Default => new ConverterRules();

        public bool CanUpgrade(Rarity from) => from < Rarity.Mythic && PerItem(from) > 0;

        public int PerItem(Rarity from)
        {
            var i = (int)from;
            return ChancePerItemPermille != null && i >= 0 && i < ChancePerItemPermille.Length ? Math.Max(0, ChancePerItemPermille[i]) : 0;
        }

        /// <summary>So viele Gegenstände geben 100 % (ohne Pech-Schutz). Mehr einlegen lohnt nicht.</summary>
        public int MaxItems(Rarity from)
        {
            var per = PerItem(from);
            return per <= 0 ? 0 : (1000 + per - 1) / per;
        }

        /// <summary>Chance in Promille für so viele Gegenstände, ohne Pech-Schutz.</summary>
        public int Chance(Rarity from, int count) => Math.Min(1000, PerItem(from) * Math.Max(0, count));

        /// <summary>Chance mit Pech-Schutz (höchstens 100 %).</summary>
        public int ChanceWithPity(Rarity from, int count, int pity) => Math.Min(1000, Chance(from, count) + Math.Max(0, pity));
    }

    public readonly struct ConvertResult<TItem>
    {
        public readonly bool Upgraded;
        public readonly TItem Item;
        public readonly Rarity Rarity;
        /// <summary>Chance, die für diesen Versuch galt (Promille).</summary>
        public readonly int Chance;
        /// <summary>Pech-Schutz nach dem Versuch (0 nach einem Treffer).</summary>
        public readonly int PityAfter;

        public ConvertResult(bool upgraded, TItem item, Rarity rarity, int chance, int pityAfter)
        {
            Upgraded = upgraded;
            Item = item;
            Rarity = rarity;
            Chance = chance;
            PityAfter = pityAfter;
        }
    }

    /// <summary>
    /// CP-21: Konverter. Man legt N Gegenstände derselben Seltenheit hinein und bekommt einen zurück:
    /// mit der Chance (N × Chance pro Stück + Pech-Schutz) einen der nächsten Stufe, sonst einen derselben Stufe.
    /// Pech-Schutz: Ein Fehlversuch speichert seine Chance und rechnet sie beim nächsten Mal dazu.
    /// </summary>
    public static class Converter
    {
        /// <summary>
        /// Welche übrigen Gegenstände genommen werden: zuerst die mit den meisten freien Kopien, von jedem bleibt 1 übrig.
        /// spare liefert die freien Kopien je Gegenstand. Gibt eine leere Liste zurück, wenn nicht genug da sind.
        /// </summary>
        public static List<(TItem item, int count)> PickInputs<TItem>(IEnumerable<TItem> candidates, Func<TItem, int> spare, int wanted, int keepEach = 1)
        {
            var pool = new List<(TItem item, int extra)>();
            foreach (var c in candidates)
            {
                var extra = spare(c) - keepEach;
                if (extra > 0) pool.Add((c, extra));
            }
            var result = new List<(TItem, int)>();
            var remaining = wanted;
            // Gleichmäßig verteilen: immer vom Gegenstand mit den meisten übrigen nehmen (stabil nach Reihenfolge).
            var taken = new int[pool.Count];
            while (remaining > 0)
            {
                var best = -1;
                for (var i = 0; i < pool.Count; i++)
                    if (pool[i].extra - taken[i] > 0 && (best < 0 || pool[i].extra - taken[i] > pool[best].extra - taken[best])) best = i;
                if (best < 0) return new List<(TItem, int)>();
                taken[best]++;
                remaining--;
            }
            for (var i = 0; i < pool.Count; i++)
                if (taken[i] > 0) result.Add((pool[i].item, taken[i]));
            return result;
        }

        /// <summary>
        /// Würfelt das Ergebnis. pool(rarity) liefert die möglichen Gegenstände einer Stufe (schon nach Kategorie gefiltert).
        /// Gibt es auf der höheren Stufe nichts, bleibt es bei der gleichen Stufe (die Chance wird dann nicht verbraucht).
        /// </summary>
        public static ConvertResult<TItem> Roll<TItem>(ConverterRules rules, Rarity from, int count, int pity, GameRandom rng,
            Func<Rarity, IReadOnlyList<TItem>> pool) where TItem : class
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (count < rules.MinItems) throw new ArgumentException($"Mindestens {rules.MinItems} Gegenstände.");
            var chance = rules.CanUpgrade(from) ? rules.ChanceWithPity(from, count, pity) : 0;
            var higher = rules.CanUpgrade(from) ? pool((Rarity)((int)from + 1)) : null;
            if (higher == null || higher.Count == 0) chance = 0;

            var upgraded = chance > 0 && rng.Next(1000) < chance;
            var rarity = upgraded ? (Rarity)((int)from + 1) : from;
            var list = upgraded ? higher : pool(from);
            var item = list != null && list.Count > 0 ? list[rng.Next(list.Count)] : null;
            var pityAfter = upgraded ? 0 : chance == 0 ? Math.Max(0, pity) : Math.Min(1000, Math.Max(0, pity) + rules.Chance(from, count));
            return new ConvertResult<TItem>(upgraded, item, rarity, chance, pityAfter);
        }
    }
}
