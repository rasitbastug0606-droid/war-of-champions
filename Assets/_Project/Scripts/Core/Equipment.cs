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
        /// <summary>
        /// CP-14: Größte Reichweite einer Nahkampfwaffe. 2 = Stangenwaffe (Speer, Hellebarde):
        /// trifft auch aus der zweiten Reihe, z. B. hinter einem eigenen Schwertkämpfer.
        /// </summary>
        public const int MaxMeleeReach = 2;

        public AttackKind attackKind;
        /// <summary>Reichweite in Feldern (Nahkampf 1, Stangenwaffen 2).</summary>
        public int range;
        public int baseDamage;
        public Element damageElement;
        /// <summary>Zweihändig: dann ist kein Schild möglich (z. B. Bogen).</summary>
        public bool twoHanded;
        /// <summary>
        /// CP-14: Ticks zwischen zwei Angriffen (10 Ticks = 1 Sekunde). 0 = Standard aus den Kampfregeln.
        /// Leichte Waffen (Dolch) schlagen schneller, schwere (Streitaxt, Armbrust) langsamer.
        /// </summary>
        public int attackTicks;
        /// <summary>CP-16: Grund-Chance auf einen kritischen Treffer in Prozent (Dolch hoch, Keule niedrig).</summary>
        public int critChance;
        /// <summary>CP-16: Schaden eines kritischen Treffers in Prozent (150 = anderthalbfach). 0 = Standard aus den Kampfregeln.</summary>
        public int critDamage;
        /// <summary>CP-17: Mehr Schaden gegen Reiter in Prozent (Speer 50 = anderthalbfach). Speere, Lanzen, Hellebarden.</summary>
        public int bonusVsMounted;
        /// <summary>CP-17: Zusätzlicher Ansturm-Schaden in Prozent, wenn ein Reiter nach dem Laufen zuschlägt (Lanze).</summary>
        public int chargeBonus;

        public void Validate(string context, List<string> errors)
        {
            if (range < 1) errors.Add($"{context}: Reichweite muss mindestens 1 sein ({range}).");
            if (baseDamage < 0) errors.Add($"{context}: Grundschaden darf nicht negativ sein ({baseDamage}).");
            if (attackKind == AttackKind.Melee && range > MaxMeleeReach)
                errors.Add($"{context}: Nahkampfwaffe mit Reichweite {range}, höchstens {MaxMeleeReach} erlaubt.");
            if (attackTicks < 0) errors.Add($"{context}: Angriffstempo darf nicht negativ sein ({attackTicks}).");
            if (critChance < 0 || critChance > 100) errors.Add($"{context}: Krit-Chance muss zwischen 0 und 100 liegen ({critChance}).");
            if (critDamage != 0 && critDamage < 100) errors.Add($"{context}: Krit-Schaden muss 0 (Standard) oder mindestens 100 sein ({critDamage}).");
            if (bonusVsMounted < 0) errors.Add($"{context}: Bonus gegen Reiter darf nicht negativ sein ({bonusVsMounted}).");
            if (chargeBonus < 0) errors.Add($"{context}: Ansturm-Bonus darf nicht negativ sein ({chargeBonus}).");
            // CP-17 (Rasit 19.12.2026): Wer 2 Reihen weit schlägt, braucht beide Hände. Speere mit Schild reichen nur 1 Feld.
            if (attackKind == AttackKind.Melee && range > 1 && !twoHanded)
                errors.Add($"{context}: Langwaffen mit Reichweite {range} müssen zweihändig sein (kein Schild).");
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

namespace WarOfChampions.Core
{
    /// <summary>
    /// CP-15: Art eines Gegenstands, z. B. zum Sortieren im Inventar („Waffentyp“). Neue Arten hinten anhängen.
    /// </summary>
    public enum ItemCategory
    {
        Other = 0,
        Dagger = 1,      // Dolch
        Sword = 2,       // Schwert
        Axe = 3,         // Axt
        Mace = 4,        // Streitkolben, Hammer
        Polearm = 5,     // Speer, Hellebarde
        Bow = 6,         // Bogen
        Crossbow = 7,    // Armbrust
        Thrown = 8,      // Wurfwaffe, Schleuder
        Shield = 9,
        LightArmor = 10,
        MediumArmor = 11,
        HeavyArmor = 12,
        Mount = 13,      // Reittier (CP-17)
    }
}
