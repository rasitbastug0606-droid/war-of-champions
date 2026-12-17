using System.Collections.Generic;

namespace WarOfChampions.Core
{
    /// <summary>Größenklasse für den Führungs-Aufschlag.</summary>
    public enum SizeClass
    {
        Normal = 0,
        /// <summary>Reiter (Pferd + Reiter).</summary>
        Mounted = 1,
        /// <summary>Katapult, Kanone, Ballista.</summary>
        Siege = 2,
        LargeMonster = 3,
    }

    public enum LeadershipResult
    {
        Ok,
        /// <summary>Nicht genug Führung übrig.</summary>
        NotEnoughLeadership,
        TooManyMythic,
        TooManyLegendary,
    }

    /// <summary>
    /// Regeln der Aufstellungs-Währung „Führung“: Kosten je Seltenheit, Aufschlag je Größe,
    /// Limit je Spielerlevel, Höchstzahl mythischer/legendärer Einheiten.
    /// Die Zahlen kommen aus den Spieldaten (LeadershipRulesDefinition), Balancing später.
    /// Gegner nutzen dieselben Regeln.
    /// </summary>
    public sealed class LeadershipRules
    {
        private readonly int[] costByRarity;
        private readonly int[] surchargeBySize;

        public int StartLimit { get; }
        public int LimitPerLevel { get; }
        /// <summary>Höchstes Führungs-Limit, egal wie hoch das Level ist.</summary>
        public int MaxLimit { get; }
        public int MaxMythic { get; }
        public int MaxLegendary { get; }

        public LeadershipRules(int[] costByRarity, int[] surchargeBySize, int startLimit, int limitPerLevel,
            int maxMythic, int maxLegendary, int maxLimit = int.MaxValue)
        {
            this.costByRarity = Copy(costByRarity, RarityUtil.Count, 1);
            this.surchargeBySize = Copy(surchargeBySize, 4, 0);
            StartLimit = startLimit < 0 ? 0 : startLimit;
            LimitPerLevel = limitPerLevel < 0 ? 0 : limitPerLevel;
            MaxLimit = maxLimit < StartLimit ? StartLimit : maxLimit;
            MaxMythic = maxMythic < 0 ? 0 : maxMythic;
            MaxLegendary = maxLegendary < 0 ? 0 : maxLegendary;
        }

        /// <summary>Platzhalter-Startwerte (Rasit, 17.12.2026).</summary>
        public static LeadershipRules Default => new LeadershipRules(
            new[] { 1, 1, 2, 2, 3, 4, 5 }, new[] { 0, 1, 2, 2 }, startLimit: 20, limitPerLevel: 2,
            maxMythic: 1, maxLegendary: 3, maxLimit: 60);

        public int CostOf(Rarity rarity) => RarityUtil.IsValid(rarity) ? costByRarity[(int)rarity] : 0;
        public int SurchargeOf(SizeClass size) => (int)size >= 0 && (int)size < surchargeBySize.Length ? surchargeBySize[(int)size] : 0;

        /// <summary>Gesamtkosten einer Einheit. extra = eigener Aufschlag der Variante (z. B. Engel).</summary>
        public int CostOf(Rarity rarity, SizeClass size, int extra = 0)
        {
            var cost = CostOf(rarity) + SurchargeOf(size) + extra;
            return cost < 1 ? 1 : cost;
        }

        /// <summary>Führungs-Limit für ein Spielerlevel (ab Level 1).</summary>
        public int LimitForLevel(int level)
        {
            var limit = (long)StartLimit + (long)LimitPerLevel * (level < 1 ? 0 : level - 1);
            return limit > MaxLimit ? MaxLimit : (int)limit;
        }

        private static int[] Copy(int[] source, int length, int fallback)
        {
            var result = new int[length];
            for (var i = 0; i < length; i++)
            {
                var v = source != null && i < source.Length ? source[i] : fallback;
                result[i] = v < 0 ? 0 : v;
            }
            return result;
        }
    }

    /// <summary>Was eine Einheit an Führung kostet und welche Seltenheit sie hat.</summary>
    public readonly struct LeadershipEntry
    {
        public readonly int Cost;
        public readonly Rarity Rarity;

        public LeadershipEntry(int cost, Rarity rarity)
        {
            Cost = cost;
            Rarity = rarity;
        }
    }

    /// <summary>Führungs-Konto einer Armee: was ausgegeben ist, was noch geht.</summary>
    public sealed class LeadershipBudget
    {
        private readonly Dictionary<int, LeadershipEntry> entries = new Dictionary<int, LeadershipEntry>();

        public LeadershipRules Rules { get; }
        public int Limit { get; }
        public int Spent { get; private set; }
        public int Remaining => Limit - Spent;
        public int MythicCount { get; private set; }
        public int LegendaryCount { get; private set; }

        public LeadershipBudget(LeadershipRules rules, int limit)
        {
            Rules = rules ?? throw new System.ArgumentNullException(nameof(rules));
            Limit = limit < 0 ? 0 : limit;
        }

        public LeadershipResult CanAdd(LeadershipEntry entry)
        {
            if (entry.Rarity == Rarity.Mythic && MythicCount >= Rules.MaxMythic) return LeadershipResult.TooManyMythic;
            if (entry.Rarity == Rarity.Legendary && LegendaryCount >= Rules.MaxLegendary) return LeadershipResult.TooManyLegendary;
            if (entry.Cost > Remaining) return LeadershipResult.NotEnoughLeadership;
            return LeadershipResult.Ok;
        }

        public LeadershipResult Add(int unitId, LeadershipEntry entry)
        {
            if (entries.ContainsKey(unitId)) return LeadershipResult.Ok;
            var result = CanAdd(entry);
            if (result != LeadershipResult.Ok) return result;
            entries[unitId] = entry;
            Spent += entry.Cost;
            if (entry.Rarity == Rarity.Mythic) MythicCount++;
            if (entry.Rarity == Rarity.Legendary) LegendaryCount++;
            return result;
        }

        public bool Remove(int unitId)
        {
            if (!entries.TryGetValue(unitId, out var e)) return false;
            entries.Remove(unitId);
            Spent -= e.Cost;
            if (e.Rarity == Rarity.Mythic) MythicCount--;
            if (e.Rarity == Rarity.Legendary) LegendaryCount--;
            return true;
        }

        public void Clear()
        {
            entries.Clear();
            Spent = MythicCount = LegendaryCount = 0;
        }
    }
}
