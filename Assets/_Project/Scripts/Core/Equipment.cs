using System.Collections.Generic;

namespace WarOfChampions.Core
{
    /// <summary>Ausrüstungsplätze einer Einheit. Neue Plätze hinten anhängen.</summary>
    public enum EquipmentSlot
    {
        Weapon = 0,    // Waffe
        Shield = 1,    // Schild
        Armor = 2,     // Rüstung
        Helmet = 3,    // Helm
        Mount = 4,     // Reittier
        Accessory = 5, // Accessoire
    }

    /// <summary>Nahkampf (nur angrenzende Gegner) oder Fernkampf (über Distanz).</summary>
    public enum AttackKind
    {
        Melee = 0,
        Ranged = 1,
    }

    /// <summary>Kampfwerte einer Waffe. Die Waffe bestimmt die Rolle der Einheit.</summary>
    [System.Serializable]
    public struct WeaponStats
    {
        public AttackKind attackKind;
        /// <summary>Reichweite in Feldern (Nahkampf typischerweise 1).</summary>
        public int range;
        public int baseDamage;
        public Element damageElement;
        /// <summary>Zweihändig: dann ist kein Schild möglich (z. B. Bogen).</summary>
        public bool twoHanded;

        public void Validate(string context, List<string> errors)
        {
            if (range < 1) errors.Add($"{context}: Reichweite muss mindestens 1 sein ({range}).");
            if (baseDamage < 0) errors.Add($"{context}: Grundschaden darf nicht negativ sein ({baseDamage}).");
            if (attackKind == AttackKind.Melee && range > 1)
                errors.Add($"{context}: Nahkampfwaffe mit Reichweite {range}, erwartet 1.");
        }
    }

    /// <summary>Was die Ausrüstungs-Logik von einem Gegenstand wissen muss.</summary>
    public interface IEquipment
    {
        EquipmentSlot Slot { get; }
        bool IsTwoHandedWeapon { get; }
    }

    public enum EquipResult
    {
        Ok,
        WrongSlot,
        BlockedByTwoHandedWeapon,
        BlocksShield,
        NotInInventory,   // kein freies Exemplar mehr im Inventar
        AlreadyEquipped,  // trägt die Einheit schon
        UnknownUnit,      // Einheit gibt es nicht
    }

    /// <summary>
    /// Ausrüstung einer Einheit: pro Platz höchstens ein Gegenstand.
    /// Eine zweihändige Waffe und ein Schild schließen sich aus.
    /// </summary>
    public class Loadout<T> where T : class, IEquipment
    {
        private readonly Dictionary<EquipmentSlot, T> items = new Dictionary<EquipmentSlot, T>();

        public T Get(EquipmentSlot slot) => items.TryGetValue(slot, out var item) ? item : null;

        public IEnumerable<T> All => items.Values;

        public EquipResult CanEquip(EquipmentSlot slot, T item)
        {
            if (item == null || item.Slot != slot) return EquipResult.WrongSlot;
            if (slot == EquipmentSlot.Shield && Get(EquipmentSlot.Weapon) is T weapon && weapon.IsTwoHandedWeapon)
                return EquipResult.BlockedByTwoHandedWeapon;
            if (slot == EquipmentSlot.Weapon && item.IsTwoHandedWeapon && Get(EquipmentSlot.Shield) != null)
                return EquipResult.BlocksShield;
            return EquipResult.Ok;
        }

        /// <summary>Legt den Gegenstand an und ersetzt einen vorhandenen auf demselben Platz.</summary>
        public EquipResult Equip(T item)
        {
            if (item == null) return EquipResult.WrongSlot;
            var result = CanEquip(item.Slot, item);
            if (result == EquipResult.Ok) items[item.Slot] = item;
            return result;
        }

        public T Unequip(EquipmentSlot slot)
        {
            var item = Get(slot);
            items.Remove(slot);
            return item;
        }
    }
}
