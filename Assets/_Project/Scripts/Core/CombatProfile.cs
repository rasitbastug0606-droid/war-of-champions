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
        /// <summary>CP-17: Reittier. So viele Ticks schneller pro Feld (Pferd 2 = statt 5 nur 3 Ticks).</summary>
        int MountSpeed => 0;
        /// <summary>CP-23: Seltenheit (Sets wirken erst ab Legendär).</summary>
        Rarity Rarity => Rarity.Common;
        /// <summary>CP-23: Ausrüstungs-Set, zu dem der Gegenstand gehört (oder null).</summary>
        Combat.ItemSet Set => null;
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

        /// <summary>CP-17: Sitzt auf einem Reittier (zählt als Reiter: schneller, Ansturm, Speere treffen härter).</summary>
        public bool IsMounted { get; }
        /// <summary>CP-17: So viele Ticks pro Feld spart das Reittier.</summary>
        public int MountSpeed { get; }

        /// <summary>CP-14: Ticks pro Feld beim Laufen (Grundtempo + Gewicht − Reittier, mindestens MinTicksPerCell).</summary>
        public int MoveTicks(Combat.BattleRules rules)
        {
            var t = rules.TicksPerCell + ExtraMoveTicks - MountSpeed;
            return t < rules.MinTicksPerCell ? rules.MinTicksPerCell : t;
        }

        /// <summary>CP-16: Krit-Chance in Prozent: Waffe + DEX / Teiler, höchstens MaxCritChance.</summary>
        public int CritChance(Combat.BattleRules rules)
        {
            if (!rules.CritsAndMisses) return 0;
            var c = Weapon.critChance + Attributes.dexterity / System.Math.Max(1, rules.CritChancePerDexterityDivisor);
            return c < 0 ? 0 : c > rules.MaxCritChance ? rules.MaxCritChance : c;
        }

        /// <summary>CP-16: Lebenspunkte = Grundwert + RES × Faktor.</summary>
        public int Health(Combat.BattleRules rules)
        {
            var hp = rules.BaseHealth + rules.HealthPerResilience * Attributes.resilience;
            return Bonus.health == 0 ? hp : System.Math.Max(1, hp * (100 + Bonus.health) / 100); // CP-19
        }

        /// <summary>
        /// CP-19: Rassen-Synergie (Bonus oder Malus) in Prozent. Leben wirkt in Health, Schaden, Tempo und
        /// Schutz rechnet die Simulation pro Schlag genau mit (mit Übertrag, damit auch +8 % bei kleinen Zahlen wirken).
        /// </summary>
        public Combat.BattleBonus Bonus { get; private set; }

        /// <summary>CP-23: Getragene Sets (ihr Bonus steckt schon in Bonus).</summary>
        public IReadOnlyList<Combat.WornSet> Sets { get; private set; } = System.Array.Empty<Combat.WornSet>();

        /// <summary>CP-19: Dieselbe Figur mit einem Synergie-Bonus (das Original bleibt unverändert).</summary>
        public CombatProfile WithBonus(Combat.BattleBonus bonus)
        {
            if (bonus.IsZero && Bonus.IsZero) return this;
            var copy = new CombatProfile(Attributes, Weapon, HasShield, ExtraMoveTicks, new Dictionary<Element, int>(Resistances), IsMounted, MountSpeed);
            copy.Bonus = bonus;
            copy.Sets = Sets;
            return copy;
        }

        /// <summary>CP-16: Schaden pro Schlag vor der Rüstung des Ziels: Waffe + STR (Nahkampf) bzw. DEX (Fernkampf) / Teiler.</summary>
        public int HitDamage(Combat.BattleRules rules) =>
            Weapon.baseDamage + (IsRanged ? Attributes.dexterity : Attributes.strength) / System.Math.Max(1, rules.AttributeDamageDivisor);

        /// <summary>CP-16: Krit-Schaden in Prozent (Waffe oder Standard).</summary>
        public int CritDamage(Combat.BattleRules rules) => Weapon.critDamage >= 100 ? Weapon.critDamage : rules.DefaultCritDamage;

        private CombatProfile(Attributes attributes, WeaponStats weapon, bool hasShield, int extraMoveTicks, Dictionary<Element, int> resistances,
            bool isMounted = false, int mountSpeed = 0)
        {
            IsMounted = isMounted;
            MountSpeed = mountSpeed < 0 ? 0 : mountSpeed;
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
            var mounted = false;
            var mountSpeed = 0;
            if (loadout != null)
            {
                foreach (var item in loadout.All)
                {
                    attributes += item.BonusAttributes;
                    AddResistances(resistances, item.Resistances);
                    if (item.Slot == EquipmentSlot.Weapon) weapon = item.Weapon;
                    if (item.Slot == EquipmentSlot.Shield) hasShield = true;
                    if (item.ExtraMoveTicks > 0) extraMove += item.ExtraMoveTicks;
                    if (item.Slot == EquipmentSlot.Mount)
                    {
                        mounted = true;
                        mountSpeed += item.MountSpeed;
                    }
                }
            }

            var profile = new CombatProfile(attributes, weapon, hasShield, extraMove, resistances, mounted, mountSpeed);
            if (loadout != null)
            {
                // CP-23: Set-Bonus der Ausrüstung (ab Legendär). Synergien kommen im Kampf noch dazu.
                var worn = Combat.ItemSets.Worn(loadout.All);
                profile.Sets = worn;
                profile.Bonus = Combat.ItemSets.BonusOf(worn);
            }
            return profile;
        }

        private static void AddResistances(Dictionary<Element, int> target, IReadOnlyList<ElementResistance> source)
        {
            if (source == null) return;
            foreach (var r in source)
                target[r.element] = (target.TryGetValue(r.element, out var v) ? v : 0) + r.value;
        }
    }
}
