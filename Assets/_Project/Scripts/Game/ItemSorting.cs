using System.Collections.Generic;
using WarOfChampions.Core;
using WarOfChampions.Core.Combat;
using WarOfChampions.Data;

namespace WarOfChampions.Game
{
    /// <summary>CP-15: Wonach das Inventar sortiert wird (Rasit 18.12.2026).</summary>
    public enum ItemSortMode
    {
        Rarity = 0,   // Seltenheit, höchste zuerst
        Type = 1,     // Waffentyp (Dolch, Schwert, Axt …), darin höchste Seltenheit zuerst
        Damage = 2,   // Schaden pro Treffer, höchster zuerst
        Power = 3,    // Stärke: Schaden pro Sekunde bei Waffen, Schutz (RES) bei Schild und Rüstung
        Speed = 4,    // Tempo: schnellste Waffe zuerst
    }

    public static class ItemSorting
    {
        public const int ModeCount = 5;

        public static string Name(ItemSortMode mode)
        {
            switch (mode)
            {
                case ItemSortMode.Rarity: return "Seltenheit";
                case ItemSortMode.Type: return "Waffentyp";
                case ItemSortMode.Damage: return "Schaden";
                case ItemSortMode.Power: return "Stärke";
                case ItemSortMode.Speed: return "Tempo";
                default: return mode.ToString();
            }
        }

        public static ItemSortMode Next(ItemSortMode mode) => (ItemSortMode)(((int)mode + 1) % ModeCount);

        /// <summary>Ticks zwischen zwei Angriffen dieser Waffe (Waffe oder Standard aus den Kampfregeln).</summary>
        public static int AttackTicks(WeaponStats w, BattleRules rules = null)
        {
            rules ??= BattleRules.Default;
            return w.attackTicks > 0 ? w.attackTicks : w.attackKind == AttackKind.Ranged ? rules.RangedAttackTicks : rules.MeleeAttackTicks;
        }

        /// <summary>Stärke als eine Zahl: Waffen = Grundschaden pro 10 Sekunden, sonst Schutz (RES) × 10.</summary>
        public static int Power(ItemDefinition item)
        {
            if (item == null) return 0;
            if (item.IsWeapon) return item.Weapon.baseDamage * 100 / System.Math.Max(1, AttackTicks(item.Weapon));
            return item.BonusAttributes.resilience * 10;
        }

        /// <summary>Sortiert die Liste an Ort und Stelle. Gleichstand: höhere Seltenheit, dann Name.</summary>
        public static void Sort(List<ItemDefinition> items, ItemSortMode mode)
        {
            if (items == null) return;
            items.Sort((a, b) =>
            {
                var c = Primary(a, b, mode);
                if (c != 0) return c;
                c = b.Rarity.CompareTo(a.Rarity);
                if (c != 0) return c;
                return string.CompareOrdinal(a.DisplayName, b.DisplayName);
            });
        }

        private static int Primary(ItemDefinition a, ItemDefinition b, ItemSortMode mode)
        {
            switch (mode)
            {
                case ItemSortMode.Rarity: return b.Rarity.CompareTo(a.Rarity);
                case ItemSortMode.Type: return a.Category.CompareTo(b.Category);
                case ItemSortMode.Damage: return Damage(b).CompareTo(Damage(a));
                case ItemSortMode.Power: return Power(b).CompareTo(Power(a));
                case ItemSortMode.Speed: return Speed(a).CompareTo(Speed(b));
                default: return 0;
            }
        }

        // Nicht-Waffen kommen bei Schaden und Tempo ans Ende.
        private static int Damage(ItemDefinition i) => i.IsWeapon ? i.Weapon.baseDamage : -1;
        private static int Speed(ItemDefinition i) => i.IsWeapon ? AttackTicks(i.Weapon) : int.MaxValue;

        public static string CategoryName(ItemCategory c)
        {
            switch (c)
            {
                case ItemCategory.Dagger: return "Dolch";
                case ItemCategory.Sword: return "Schwert";
                case ItemCategory.Axe: return "Axt";
                case ItemCategory.Mace: return "Hammer";
                case ItemCategory.Polearm: return "Stangenwaffe";
                case ItemCategory.Bow: return "Bogen";
                case ItemCategory.Crossbow: return "Armbrust";
                case ItemCategory.Thrown: return "Wurfwaffe";
                case ItemCategory.Shield: return "Schild";
                case ItemCategory.LightArmor: return "Leicht";
                case ItemCategory.MediumArmor: return "Mittel";
                case ItemCategory.HeavyArmor: return "Schwer";
                case ItemCategory.Mount: return "Reittier";
                default: return "";
            }
        }
    }
}
