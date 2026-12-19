using System;
using System.Collections.Generic;
using WarOfChampions.Core.Combat;

namespace WarOfChampions.Core.Economy
{
    /// <summary>CP-24: Rolle eines Turm-Trupps. Daraus sucht das Spiel Waffe, Rüstung, Schild und Reittier aus.</summary>
    public enum TowerRole
    {
        Front = 0,  // Schwert + Schild + Rüstung
        Spear = 1,  // Stangenwaffe (Reichweite 2)
        Archer = 2, // Bogen oder Armbrust
        Heavy = 3,  // Zweihand-Axt oder Hammer + schwere Rüstung
        Rider = 4,  // Schwert + Schild + Reittier
    }

    public readonly struct TowerSquad
    {
        public readonly TowerRole Role;
        /// <summary>Welche Rasse (Index in der Liste der Rassen des Spiels).</summary>
        public readonly int Race;
        public readonly Rarity Rarity;
        public readonly int Count;
        public readonly int Block;

        public TowerSquad(TowerRole role, int race, Rarity rarity, int count, int block)
        {
            Role = role;
            Race = race;
            Rarity = rarity;
            Count = count;
            Block = block;
        }
    }

    public sealed class TowerFloor
    {
        public int Number;
        /// <summary>Führungspunkte, die der Gegner auf diesem Stockwerk ausgeben darf.</summary>
        public int Budget;
        /// <summary>Ab Stockwerk 21: Leben und Schaden der Gegner steigen weiter, damit der Turm endlos schwerer wird.</summary>
        public BattleBonus Bonus;
        public readonly List<TowerSquad> Squads = new List<TowerSquad>();
        public int UnitCount
        {
            get
            {
                var n = 0;
                foreach (var s in Squads) n += s.Count;
                return n;
            }
        }
    }

    /// <summary>Belohnung beim ersten Schaffen eines Stockwerks.</summary>
    public readonly struct TowerReward
    {
        public readonly int Gold;
        public readonly int Crystals;
        /// <summary>Id der Kiste (wood, iron, gold) oder null.</summary>
        public readonly string ChestId;

        public TowerReward(int gold, int crystals, string chestId)
        {
            Gold = gold;
            Crystals = crystals;
            ChestId = chestId;
        }
    }

    /// <summary>
    /// CP-24 (Rasit 19.12.2026): Turm mit endlosen Stockwerken. Jedes Stockwerk wird aus seiner Nummer berechnet
    /// (immer gleich, auch nach Neuladen): mehr Führungspunkte, höhere Seltenheit, ab Stockwerk 21 zusätzlich mehr Leben und Schaden.
    /// Zahlen sind Platzhalter fürs Balancing.
    /// </summary>
    public static class Tower
    {
        public const int BudgetStart = 14;
        public const int BudgetPerFloor = 3;
        public const int BudgetMax = 90;
        public const int BonusFromFloor = 21;
        public const int BonusPerFloor = 3;
        public const int MaxPerBlock = 18;
        public const int MythicFromFloor = 30;

        public static int BudgetFor(int floor) => Math.Min(BudgetMax, BudgetStart + BudgetPerFloor * (Math.Max(1, floor) - 1));

        /// <summary>Haupt-Seltenheit: alle 4 Stockwerke eine Stufe höher, höchstens Legendär.</summary>
        public static Rarity RarityFor(int floor) => (Rarity)Math.Min((int)Rarity.Legendary, (Math.Max(1, floor) - 1) / 4);

        public static TowerFloor Generate(int floor, int raceCount, LeadershipRules costs = null)
        {
            if (raceCount < 1) throw new ArgumentOutOfRangeException(nameof(raceCount));
            floor = Math.Max(1, floor);
            costs ??= LeadershipRules.Default;
            var result = new TowerFloor { Number = floor, Budget = BudgetFor(floor) };
            if (floor >= BonusFromFloor)
            {
                var b = (floor - BonusFromFloor + 1) * BonusPerFloor;
                result.Bonus = new BattleBonus(b, b, 0, 0);
            }

            // Zwei Rassen je Stockwerk, damit sich die Stockwerke unterscheiden (und Synergien mal greifen, mal nicht).
            var main = (floor - 1) % raceCount;
            var second = (main + 1 + floor / raceCount) % raceCount;
            var rarity = RarityFor(floor);
            var elite = (Rarity)Math.Min((int)Rarity.Legendary, (int)rarity + 1);

            // Anteile am Budget in Prozent. Schwere und Reiter kommen später dazu.
            var plan = new List<(TowerRole role, int race, Rarity rarity, int share, int block)>
            {
                (TowerRole.Front, main, rarity, 35, 0),
                (TowerRole.Archer, second, rarity, 30, 2),
                (TowerRole.Spear, main, rarity, 15, 1),
            };
            if (floor >= 3) plan.Add((TowerRole.Heavy, second, elite, 10, 1));
            if (floor >= 6) plan.Add((TowerRole.Rider, main, elite, 10, 0));

            var spent = 0;
            var perBlock = new int[4];
            foreach (var (role, race, r, share, block) in plan)
            {
                var cost = costs.CostOf(r) + (role == TowerRole.Rider ? 1 : 0);
                var count = Math.Max(1, result.Budget * share / 100 / Math.Max(1, cost));
                AddSquad(result, perBlock, role, race, r, count, block);
                spent += cost * count;
            }

            // Rest des Budgets: mehr Frontkämpfer (die halten am längsten).
            var frontCost = Math.Max(1, costs.CostOf(rarity));
            var extra = (result.Budget - spent) / frontCost;
            if (extra > 0) AddSquad(result, perBlock, TowerRole.Front, second, rarity, extra, 0);

            // Ab Stockwerk 30: ein mythischer Anführer (sehr selten, aber stark).
            if (floor >= MythicFromFloor) AddSquad(result, perBlock, TowerRole.Heavy, main, Rarity.Mythic, 1, 1);
            return result;
        }

        /// <summary>Legt einen Trupp an. Ist der Block voll, kommt der Rest in den nächsten freien Block.</summary>
        private static void AddSquad(TowerFloor floor, int[] perBlock, TowerRole role, int race, Rarity rarity, int count, int block)
        {
            for (var tries = 0; tries < perBlock.Length && count > 0; tries++)
            {
                var b = (block + tries) % perBlock.Length;
                var n = Math.Min(count, MaxPerBlock - perBlock[b]);
                if (n <= 0) continue;
                floor.Squads.Add(new TowerSquad(role, race, rarity, n, b));
                perBlock[b] += n;
                count -= n;
            }
        }

        /// <summary>Belohnung beim ersten Schaffen: Gold immer, alle 5 Stockwerke eine Kiste, alle 10 Kristalle.</summary>
        public static TowerReward RewardFor(int floor)
        {
            floor = Math.Max(1, floor);
            var gold = 50 + 10 * floor;
            var crystals = floor % 10 == 0 ? 20 + floor : 0;
            string chest = null;
            if (floor % 25 == 0) chest = "gold";
            else if (floor % 10 == 0) chest = "iron";
            else if (floor % 5 == 0) chest = "wood";
            return new TowerReward(gold, crystals, chest);
        }

        /// <summary>Text für die Anzeige, z. B. „110 Gold + Holzkiste“.</summary>
        public static string Describe(TowerReward r, Func<string, string> chestName)
        {
            var parts = new List<string> { $"{r.Gold} Gold" };
            if (r.Crystals > 0) parts.Add($"{r.Crystals} Kristalle");
            if (r.ChestId != null) parts.Add(chestName != null ? chestName(r.ChestId) : r.ChestId);
            return string.Join(" + ", parts);
        }
    }
}
