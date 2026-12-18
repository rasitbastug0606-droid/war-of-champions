using System.Collections.Generic;

namespace WarOfChampions.Core
{
    /// <summary>Was die Werte eines Gegenstands zur Einheit beitragen.</summary>
    public interface IItemStats : IEquipment
    {
        Attributes BonusAttributes { get; }
        WeaponStats Weapon { get; }
        IReadOnlyList<ElementResistance> Resistances { get; }
        /// <summary>CP-14: Gewicht. So viele Ticks braucht die Einheit zusätzlich pro Feld (schwere Rüstung = langsamer).</summary>
        int ExtraMoveTicks { get; }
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
        /// <summary>CP-14: Summe des Gewichts der Ausrüstung (zusätzliche Ticks pro Feld).</summary>
        public int ExtraMoveTicks { get; }
        public IReadOnlyDictionary<Element, int> Resistances { get; }

        public AttackKind AttackKind => Weapon.attackKind;
        public bool IsMelee => Weapon.attackKind == AttackKind.Melee;
        public bool IsRanged => Weapon.attackKind == AttackKind.Ranged;
        public int Range => Weapon.range;

        /// <summary>CP-14: Ticks zwischen zwei Angriffen. Die Waffe bestimmt es, sonst die Kampfregeln.</summary>
        public int AttackTicks(Combat.BattleRules rules) =>
            Weapon.attackTicks > 0 ? Weapon.attackTicks : IsRanged ? rules.RangedAttackTicks : rules.MeleeAttackTicks;

        /// <summary>CP-14: Ticks pro Feld beim Laufen (Grundtempo + Gewicht der Ausrüstung).</summary>
        public int MoveTicks(Combat.BattleRules rules) => rules.TicksPerCell + ExtraMoveTicks;

        private CombatProfile(Attributes attributes, WeaponStats weapon, bool hasShield, int extraMoveTicks, Dictionary<Element, int> resistances)
        {
            Attributes = attributes;
            Weapon = weapon;
            HasShield = hasShield;
            ExtraMoveTicks = extraMoveTicks;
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
            var extraMove = 0;
            if (loadout != null)
            {
                foreach (var item in loadout.All)
                {
                    attributes += item.BonusAttributes;
                    AddResistances(resistances, item.Resistances);
                    if (item.Slot == EquipmentSlot.Weapon) weapon = item.Weapon;
                    if (item.Slot == EquipmentSlot.Shield) hasShield = true;
                    if (item.ExtraMoveTicks > 0) extraMove += item.ExtraMoveTicks;
                }
            }

            return new CombatProfile(attributes, weapon, hasShield, extraMove, resistances);
        }

        private static void AddResistances(Dictionary<Element, int> target, IReadOnlyList<ElementResistance> source)
        {
            if (source == null) return;
            foreach (var r in source)
                target[r.element] = (target.TryGetValue(r.element, out var v) ? v : 0) + r.value;
        }
    }
}
