using System;
using System.Collections.Generic;

namespace WarOfChampions.Core.Army
{
    /// <summary>Eine Einheit der Armee des Spielers mit fester ID und eigener Ausrüstung.</summary>
    public sealed class ArmyUnit<TVariant, TItem>
        where TVariant : class
        where TItem : class, IEquipment
    {
        public int Id { get; }
        public TVariant Variant { get; }
        public Rarity Rarity { get; }
        public Loadout<TItem> Loadout { get; } = new Loadout<TItem>();

        internal ArmyUnit(int id, TVariant variant, Rarity rarity)
        {
            Id = id;
            Variant = variant;
            Rarity = rarity;
        }
    }

    /// <summary>Ergebnis eines Ausrüstungs-Versuchs, inklusive was dabei abgelegt wurde (oder würde).</summary>
    public readonly struct EquipOutcome<TItem> where TItem : class
    {
        public EquipResult Result { get; }
        /// <summary>Gegenstände, die dafür zurück ins Inventar gehen (z. B. der alte Schild beim Bogen).</summary>
        public IReadOnlyList<TItem> Removed { get; }
        public bool Ok => Result == EquipResult.Ok;

        public EquipOutcome(EquipResult result, IReadOnlyList<TItem> removed)
        {
            Result = result;
            Removed = removed ?? Array.Empty<TItem>();
        }
    }

    /// <summary>Gleiche Einheiten (gleiche Variante, Seltenheit und Ausrüstung) als ein Stapel.</summary>
    public sealed class UnitGroup<TVariant, TItem>
        where TVariant : class
        where TItem : class, IEquipment
    {
        public TVariant Variant { get; }
        public Rarity Rarity { get; }
        /// <summary>Ausrüstung nach Platz sortiert (Waffe, Schild, Rüstung …).</summary>
        public IReadOnlyList<TItem> Items { get; }
        public List<int> UnitIds { get; } = new List<int>();
        public int Count => UnitIds.Count;

        internal UnitGroup(TVariant variant, Rarity rarity, IReadOnlyList<TItem> items)
        {
            Variant = variant;
            Rarity = rarity;
            Items = items;
        }
    }

    /// <summary>
    /// Die Armee des Spielers: alle Einheiten und das Inventar der freien Gegenstände.
    /// Jedes Exemplar eines Gegenstands steckt entweder im Inventar oder an genau einer Einheit.
    /// Reines C#, damit Tests, Spielstand und später der Server dieselbe Logik nutzen.
    /// </summary>
    public sealed class Army<TVariant, TItem>
        where TVariant : class
        where TItem : class, IEquipment
    {
        private readonly List<ArmyUnit<TVariant, TItem>> units = new List<ArmyUnit<TVariant, TItem>>();
        private readonly Dictionary<int, ArmyUnit<TVariant, TItem>> byId = new Dictionary<int, ArmyUnit<TVariant, TItem>>();
        private int nextId = 1;

        public Inventory<TItem> Inventory { get; } = new Inventory<TItem>();
        public IReadOnlyList<ArmyUnit<TVariant, TItem>> Units => units;

        public ArmyUnit<TVariant, TItem> Find(int unitId) => byId.TryGetValue(unitId, out var u) ? u : null;

        /// <summary>
        /// Neue Einheit mit bereits angelegter Ausrüstung (z. B. Startarmee). Gegenstände, die nicht
        /// zusammenpassen, gehen ins Inventar, damit nichts verloren geht.
        /// </summary>
        public ArmyUnit<TVariant, TItem> AddUnit(TVariant variant, Rarity rarity, IEnumerable<TItem> equipped = null) =>
            AddUnitWithId(nextId, variant, rarity, equipped);

        /// <summary>
        /// Wie AddUnit, aber mit fester ID (z. B. aus dem Spielstand). Null, wenn die ID ungültig oder schon vergeben ist.
        /// </summary>
        public ArmyUnit<TVariant, TItem> AddUnitWithId(int id, TVariant variant, Rarity rarity, IEnumerable<TItem> equipped = null)
        {
            if (variant == null) throw new ArgumentNullException(nameof(variant));
            if (id <= 0 || byId.ContainsKey(id) || !RarityUtil.IsValid(rarity)) return null;
            if (id >= nextId) nextId = id + 1;
            var unit = new ArmyUnit<TVariant, TItem>(id, variant, rarity);
            units.Add(unit);
            byId[unit.Id] = unit;
            if (equipped != null)
                foreach (var item in equipped)
                {
                    if (item == null) continue;
                    if (unit.Loadout.Get(item.Slot) != null || unit.Loadout.Equip(item) != EquipResult.Ok)
                        Inventory.Add(item);
                }
            return unit;
        }

        /// <summary>Prüft, ohne etwas zu ändern: Geht das, und was würde abgelegt?</summary>
        public EquipOutcome<TItem> CheckEquip(int unitId, TItem item) => TryEquip(unitId, item, apply: false);

        /// <summary>
        /// Legt einen Gegenstand aus dem Inventar an. Der alte Gegenstand auf dem Platz geht zurück ins
        /// Inventar. Eine zweihändige Waffe legt einen Schild automatisch ab. Ein Schild bei zweihändiger
        /// Waffe wird abgelehnt (sonst stünde die Einheit ohne Waffe da).
        /// </summary>
        public EquipOutcome<TItem> Equip(int unitId, TItem item) => TryEquip(unitId, item, apply: true);

        /// <summary>
        /// Rüstet mehrere Einheiten gleich aus, solange das Inventar reicht.
        /// Gibt zurück, wie viele Einheiten den Gegenstand danach neu tragen.
        /// </summary>
        public int EquipMany(IEnumerable<int> unitIds, TItem item)
        {
            var changed = 0;
            foreach (var id in unitIds)
            {
                if (Inventory.Count(item) <= 0) break;
                if (Equip(id, item).Ok) changed++;
            }
            return changed;
        }

        /// <summary>Legt den Gegenstand auf diesem Platz ab und zurück ins Inventar.</summary>
        public bool Unequip(int unitId, EquipmentSlot slot)
        {
            var unit = Find(unitId);
            var item = unit?.Loadout.Unequip(slot);
            if (item == null) return false;
            Inventory.Add(item);
            return true;
        }

        /// <summary>Stapel gleicher Einheiten, in der Reihenfolge, in der sie zuerst vorkommen.</summary>
        public List<UnitGroup<TVariant, TItem>> Groups()
        {
            var groups = new List<UnitGroup<TVariant, TItem>>();
            foreach (var unit in units)
            {
                var items = SortedItems(unit.Loadout);
                UnitGroup<TVariant, TItem> match = null;
                foreach (var g in groups)
                    if (g.Variant == unit.Variant && g.Rarity == unit.Rarity && SameItems(g.Items, items)) { match = g; break; }
                if (match == null)
                {
                    match = new UnitGroup<TVariant, TItem>(unit.Variant, unit.Rarity, items);
                    groups.Add(match);
                }
                match.UnitIds.Add(unit.Id);
            }
            return groups;
        }

        /// <summary>Ausrüstung nach Platz sortiert, z. B. für Anzeige und Bild-Schichten.</summary>
        public static List<TItem> SortedItems(Loadout<TItem> loadout)
        {
            var list = new List<TItem>();
            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
            {
                var item = loadout.Get(slot);
                if (item != null) list.Add(item);
            }
            return list;
        }

        private static bool SameItems(IReadOnlyList<TItem> a, IReadOnlyList<TItem> b)
        {
            if (a.Count != b.Count) return false;
            for (var i = 0; i < a.Count; i++)
                if (!ReferenceEquals(a[i], b[i])) return false;
            return true;
        }

        private EquipOutcome<TItem> TryEquip(int unitId, TItem item, bool apply)
        {
            var unit = Find(unitId);
            if (unit == null) return new EquipOutcome<TItem>(EquipResult.UnknownUnit, null);
            if (item == null) return new EquipOutcome<TItem>(EquipResult.WrongSlot, null);
            var loadout = unit.Loadout;
            if (ReferenceEquals(loadout.Get(item.Slot), item)) return new EquipOutcome<TItem>(EquipResult.AlreadyEquipped, null);
            if (Inventory.Count(item) <= 0) return new EquipOutcome<TItem>(EquipResult.NotInInventory, null);

            if (item.Slot == EquipmentSlot.Shield && loadout.Get(EquipmentSlot.Weapon) is TItem weapon && weapon.IsTwoHandedWeapon)
                return new EquipOutcome<TItem>(EquipResult.BlockedByTwoHandedWeapon, null);

            var removed = new List<TItem>();
            var shield = loadout.Get(EquipmentSlot.Shield);
            if (item.Slot == EquipmentSlot.Weapon && item.IsTwoHandedWeapon && shield != null) removed.Add(shield);
            var old = loadout.Get(item.Slot);
            if (old != null) removed.Add(old);

            if (!apply) return new EquipOutcome<TItem>(EquipResult.Ok, removed);

            if (shield != null && removed.Contains(shield)) loadout.Unequip(EquipmentSlot.Shield);
            if (old != null) loadout.Unequip(item.Slot);
            foreach (var r in removed) Inventory.Add(r);
            Inventory.TryTake(item);
            var result = loadout.Equip(item);
            if (result != EquipResult.Ok)
            {
                // Sollte nie passieren: alles zurückdrehen, damit kein Gegenstand verloren geht.
                Inventory.Add(item);
                foreach (var r in removed)
                {
                    Inventory.TryTake(r);
                    loadout.Equip(r);
                }
                return new EquipOutcome<TItem>(result, null);
            }
            return new EquipOutcome<TItem>(EquipResult.Ok, removed);
        }
    }
}
