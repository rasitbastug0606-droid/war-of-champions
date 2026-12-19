using System.Collections.Generic;
using WarOfChampions.Core;
using WarOfChampions.Core.Economy;
using WarOfChampions.Data;

namespace WarOfChampions.Game
{
    /// <summary>
    /// CP-24: Baut aus einem berechneten Turm-Stockwerk ein Level mit echten Einheiten und Gegenständen.
    /// Je Trupp wird die beste passende Ausrüstung bis zur Seltenheit des Trupps genommen (Mythisches nur für mythische Trupps).
    /// </summary>
    public static class TowerLevels
    {
        public static string RoleName(TowerRole role)
        {
            switch (role)
            {
                case TowerRole.Front: return "Schildwache";
                case TowerRole.Spear: return "Speerträger";
                case TowerRole.Archer: return "Schützen";
                case TowerRole.Heavy: return "Schwere Kämpfer";
                case TowerRole.Rider: return "Reiter";
                default: return "Trupp";
            }
        }

        /// <summary>Varianten in fester Reihenfolge (nach ID), damit ein Stockwerk immer gleich aussieht.</summary>
        public static List<UnitVariantDefinition> SortedVariants(IEnumerable<UnitVariantDefinition> variants)
        {
            var list = new List<UnitVariantDefinition>();
            foreach (var v in variants) if (v != null) list.Add(v);
            list.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return list;
        }

        public static LevelDefinition Build(int floorNumber, IReadOnlyList<UnitVariantDefinition> variants, IReadOnlyList<ItemDefinition> catalog, LeadershipRules costs = null)
        {
            var sorted = SortedVariants(variants);
            if (sorted.Count == 0) return null;
            var floor = Tower.Generate(floorNumber, sorted.Count, costs);
            var squads = new List<LevelDefinition.Squad>();
            var races = new List<string>();
            foreach (var t in floor.Squads)
            {
                var variant = sorted[t.Race % sorted.Count];
                var rarity = t.Rarity;
                while (rarity > Rarity.Common && !variant.HasRarity(rarity)) rarity--;
                squads.Add(new LevelDefinition.Squad
                {
                    label = $"{variant.DisplayName}: {RoleName(t.Role)}",
                    variant = variant,
                    rarity = rarity,
                    items = Gear(t.Role, rarity, catalog),
                    block = t.Block,
                    count = t.Count,
                });
                if (!races.Contains(variant.DisplayName)) races.Add(variant.DisplayName);
            }
            var description = $"{floor.UnitCount} Gegner ({string.Join(" und ", races)}), Seltenheit bis {RarityUtil.GermanName(Tower.RarityFor(floorNumber))}" +
                              (floor.Bonus.IsZero ? "." : $". Turm-Bonus: {floor.Bonus}.");
            return LevelDefinition.CreateRuntime($"tower_{floorNumber}", $"Turm, Stockwerk {floorNumber}", description, squads, floorNumber, floor.Bonus);
        }

        /// <summary>Ausrüstung für eine Rolle: je Platz das Beste bis zur Seltenheit (gleich gut: nach ID).</summary>
        public static List<ItemDefinition> Gear(TowerRole role, Rarity cap, IReadOnlyList<ItemDefinition> catalog)
        {
            var result = new List<ItemDefinition>();
            void Take(System.Func<ItemDefinition, bool> fits)
            {
                ItemDefinition best = null;
                foreach (var item in catalog)
                {
                    if (item == null || item.Rarity > cap || !fits(item)) continue;
                    if (item.Rarity == Rarity.Mythic && cap != Rarity.Mythic) continue;
                    if (best == null || item.Rarity > best.Rarity || item.Rarity == best.Rarity && string.CompareOrdinal(item.Id, best.Id) < 0) best = item;
                }
                if (best != null) result.Add(best);
            }
            bool OneHandSword(ItemDefinition i) => i.IsWeapon && i.Category == ItemCategory.Sword && !i.IsTwoHandedWeapon;
            bool Shield(ItemDefinition i) => i.Slot == EquipmentSlot.Shield;
            bool Armor(ItemDefinition i, params ItemCategory[] kinds) => i.Slot == EquipmentSlot.Armor && System.Array.IndexOf(kinds, i.Category) >= 0;

            switch (role)
            {
                case TowerRole.Front:
                    Take(OneHandSword);
                    Take(Shield);
                    Take(i => Armor(i, ItemCategory.MediumArmor, ItemCategory.LightArmor));
                    break;
                case TowerRole.Spear:
                    Take(i => i.IsWeapon && i.Category == ItemCategory.Polearm && i.Weapon.chargeBonus == 0);
                    Take(i => Armor(i, ItemCategory.MediumArmor, ItemCategory.LightArmor));
                    break;
                case TowerRole.Archer:
                    Take(i => i.IsWeapon && (i.Category == ItemCategory.Bow || i.Category == ItemCategory.Crossbow));
                    Take(i => Armor(i, ItemCategory.LightArmor));
                    break;
                case TowerRole.Heavy:
                    Take(i => i.IsWeapon && (i.Category == ItemCategory.Axe || i.Category == ItemCategory.Mace) && i.IsTwoHandedWeapon);
                    Take(i => Armor(i, ItemCategory.HeavyArmor, ItemCategory.MediumArmor));
                    break;
                case TowerRole.Rider:
                    Take(OneHandSword);
                    Take(Shield);
                    Take(i => Armor(i, ItemCategory.MediumArmor, ItemCategory.LightArmor));
                    Take(i => i.IsMount);
                    break;
            }
            return result;
        }
    }
}
