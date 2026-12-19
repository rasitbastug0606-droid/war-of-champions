using System.Collections.Generic;
using UnityEngine;
using WarOfChampions.Core;

namespace WarOfChampions.Data
{
    /// <summary>
    /// Ein Ausrüstungsgegenstand (Waffe, Schild, Rüstung …) mit Seltenheit und Boni.
    /// Die Waffe bestimmt Reichweite und Schadensart und damit die Rolle der Einheit.
    /// </summary>
    [CreateAssetMenu(fileName = "Gegenstand", menuName = "War of Champions/Gegenstand", order = 2)]
    public class ItemDefinition : GameDefinition, IItemStats
    {
        [SerializeField] private EquipmentSlot slot;
        [SerializeField] private Rarity rarity;
        [Tooltip("Art des Gegenstands (Waffentyp), z. B. zum Sortieren im Inventar.")]
        [SerializeField] private ItemCategory category;
        [TextArea(2, 5)]
        [SerializeField] private string description;
        [Tooltip("Wird auf die Attribute der Einheit aufgeschlagen.")]
        [SerializeField] private Attributes bonusAttributes;
        [SerializeField] private List<ElementResistance> resistances = new List<ElementResistance>();
        [Tooltip("Gewicht: so viele Ticks braucht die Figur zusätzlich pro Feld (10 Ticks = 1 Sekunde). Schwere Rüstung und große Schilde machen langsamer. 0 = leicht.")]
        [SerializeField, Min(0)] private int extraMoveTicks;
        [Tooltip("Nur für Reittiere: so viele Ticks schneller pro Feld (Pferd 2). Reiter kosten 1 Führung mehr.")]
        [SerializeField, Min(0)] private int mountSpeed;

        /// <summary>CP-18 (Rasit 19.12.2026): Jeder darf alles reiten, aber nicht jedes Tier passt zu jeder Rasse.</summary>
        [System.Serializable]
        public class RaceFit
        {
            [Tooltip("ID der Rasse, z. B. orc, undead, angel.")]
            public string raceId;
            [Tooltip("Zusätzlich zum Bonus des Reittiers, darf negativ sein (= Malus).")]
            public Attributes change;
        }

        [Tooltip("Nur für Reittiere: Bonus oder Malus je nach Rasse des Reiters.")]
        [SerializeField] private List<RaceFit> raceFits = new List<RaceFit>();

        [Header("Grafik")]
        [Tooltip("Schicht, die über das Feld-Sprite der Figur gelegt wird (sichtbarer Wechsel). Gleiche Bildgröße und Fußlinie wie das Feld-Sprite der Variante. Bild muss „Read/Write“ erlauben.")]
        [SerializeField] private Sprite fieldLayer;

        [Tooltip("CP-23: Ausrüstungs-Set (nur ab Legendär erlaubt).")]
        [SerializeField] private ItemSetDefinition itemSet;

        [Header("Nur für Waffen")]
        [SerializeField] private WeaponStats weapon = new WeaponStats { range = 1 };

        [Header("Belagerungswaffe (nach dem MVP)")]
        [Tooltip("Gerät wie Katapult oder Ballista, das von einer Einheit bedient wird.")]
        [SerializeField] private bool isSiegeWeapon;
        [SerializeField] private Footprint siegeFootprint = new Footprint(2, 2);

        public EquipmentSlot Slot => slot;
        public Rarity Rarity => rarity;
        public ItemCategory Category => category;
        public string Description => description;
        public Sprite FieldLayer => fieldLayer;
        public ItemSetDefinition SetDefinition => itemSet;
        public Core.Combat.ItemSet Set => itemSet != null ? itemSet.ToCore() : null;
        public Attributes BonusAttributes => bonusAttributes;
        public IReadOnlyList<ElementResistance> Resistances => resistances;
        public int ExtraMoveTicks => extraMoveTicks;
        public int MountSpeed => slot == EquipmentSlot.Mount ? mountSpeed : 0;
        public bool IsMount => slot == EquipmentSlot.Mount;
        public IReadOnlyList<RaceFit> RaceFits => raceFits;

        /// <summary>CP-18: Bonus oder Malus für eine Rasse (0, wenn nichts eingetragen ist).</summary>
        public Attributes FitFor(RaceDefinition race)
        {
            var sum = default(Attributes);
            if (race == null) return sum;
            foreach (var f in raceFits)
                if (f != null && f.raceId == race.Id) sum = sum + f.change;
            return sum;
        }

        /// <summary>CP-18: &gt; 0 = passt gut, &lt; 0 = passt schlecht, 0 = neutral.</summary>
        public int FitScore(RaceDefinition race)
        {
            var a = FitFor(race);
            return a.strength + a.intelligence + a.resilience + a.dexterity;
        }

        /// <summary>CP-17: Wer ein Reittier trägt, ist ein Reiter (kostet mehr Führung).</summary>
        public static SizeClass SizeOf(IEnumerable<ItemDefinition> items)
        {
            if (items != null)
                foreach (var i in items)
                    if (i != null && i.IsMount) return SizeClass.Mounted;
            return SizeClass.Normal;
        }
        public bool IsWeapon => slot == EquipmentSlot.Weapon;
        public WeaponStats Weapon => weapon;
        public bool IsTwoHandedWeapon => IsWeapon && weapon.twoHanded;
        public bool IsSiegeWeapon => isSiegeWeapon;
        public Footprint SiegeFootprint => siegeFootprint;

        protected override void ValidateContent(List<string> errors)
        {
            bonusAttributes.Validate(name, errors);
            DataValidation.ValidateResistances(resistances, name, errors);
            if (IsWeapon) weapon.Validate(name, errors);
            if (extraMoveTicks < 0) errors.Add($"{name}: Gewicht darf nicht negativ sein ({extraMoveTicks}).");
            if (mountSpeed < 0) errors.Add($"{name}: Tempo des Reittiers darf nicht negativ sein ({mountSpeed}).");
            if (mountSpeed > 0 && slot != EquipmentSlot.Mount) errors.Add($"{name}: Nur Reittiere haben ein Tempo.");
            foreach (var f in raceFits)
                if (f == null || string.IsNullOrEmpty(f.raceId)) errors.Add($"{name}: Rassen-Passung ohne Rasse.");
            if (itemSet != null && rarity < Core.Combat.ItemSet.MinRarity) errors.Add($"{name}: Sets gibt es erst ab Legendär.");
            if (isSiegeWeapon)
            {
                if (!IsWeapon) errors.Add($"{name}: Eine Belagerungswaffe muss im Platz „Waffe“ liegen.");
                siegeFootprint.Validate(name, errors);
            }
        }

        internal void SetValues(EquipmentSlot newSlot, Rarity newRarity, Attributes bonus, WeaponStats weaponStats, int newExtraMoveTicks = 0)
        {
            extraMoveTicks = newExtraMoveTicks;
            slot = newSlot;
            rarity = newRarity;
            bonusAttributes = bonus;
            weapon = weaponStats;
        }
    }
}
