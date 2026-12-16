using System.Collections.Generic;

namespace WarOfChampions.Core
{
    /// <summary>Was die Werte eines Gegenstands zur Einheit beitragen.</summary>
    public interface IItemStats : IEquipment
    {
        Attributes BonusAttributes { get; }
        WeaponStats Weapon { get; }
        IReadOnlyList<ElementResistance> Resistances { get; }
    }

    /// <summary>
    /// Die fertigen Kampfwerte einer aufgestellten Einheit: Grundwerte + Ausrüstung.
    /// Die Rolle (Nah- oder Fernkampf) ergibt sich allein aus der Waffe.
    /// </summary>
    public sealed class CombatProfile
    {
        /// <summary>Ohne Waffe kämpft eine Einheit mit den Fäusten.</summary>
        public static readonly WeaponStats Unarmed = new WeaponStats
        {
            attackKind = AttackKind.Melee,
            range = 1,
            baseDamage = 1,
            damageElement = Element.Physical,
        };

        public Attributes Attributes { get; }
        public WeaponStats Weapon { get; }
        public bool HasShield { get; }
        public IReadOnlyDictionary<Element, int> Resistances { get; }

        public AttackKind AttackKind => Weapon.attackKind;
        public bool IsMelee => Weapon.attackKind == AttackKind.Melee;
        public bool IsRanged => Weapon.attackKind == AttackKind.Ranged;
        public int Range => Weapon.range;

        private CombatProfile(Attributes attributes, WeaponStats weapon, bool hasShield, Dictionary<Element, int> resistances)
        {
            Attributes = attributes;
            Weapon = weapon;
            HasShield = hasShield;
            Resistances = resistances;
        }

        public int ResistanceAgainst(Element element) =>
            Resistances.TryGetValue(element, out var value) ? value : 0;

        /// <summary>Baut das Profil aus den Werten der Einheit (Rasse + Variante + Seltenheit) und ihrer Ausrüstung.</summary>
        public static CombatProfile Build<T>(Attributes unitAttributes, IReadOnlyList<ElementResistance> unitResistances, Loadout<T> loadout)
            where T : class, IItemStats
        {
            var attributes = unitAttributes;
            var resistances = new Dictionary<Element, int>();
            AddResistances(resistances, unitResistances);

            var weapon = Unarmed;
            var hasShield = false;
            if (loadout != null)
            {
                foreach (var item in loadout.All)
                {
                    attributes += item.BonusAttributes;
                    AddResistances(resistances, item.Resistances);
                    if (item.Slot == EquipmentSlot.Weapon) weapon = item.Weapon;
                    if (item.Slot == EquipmentSlot.Shield) hasShield = true;
                }
            }

            return new CombatProfile(attributes, weapon, hasShield, resistances);
        }

        private static void AddResistances(Dictionary<Element, int> target, IReadOnlyList<ElementResistance> source)
        {
            if (source == null) return;
            foreach (var r in source)
                target[r.element] = (target.TryGetValue(r.element, out var v) ? v : 0) + r.value;
        }
    }
}
