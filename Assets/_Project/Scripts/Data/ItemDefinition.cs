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
        [TextArea(2, 5)]
        [SerializeField] private string description;
        [Tooltip("Wird auf die Attribute der Einheit aufgeschlagen.")]
        [SerializeField] private Attributes bonusAttributes;
        [SerializeField] private List<ElementResistance> resistances = new List<ElementResistance>();

        [Header("Grafik")]
        [Tooltip("Schicht, die über das Feld-Sprite der Figur gelegt wird (sichtbarer Wechsel). Gleiche Bildgröße und Fußlinie wie das Feld-Sprite der Variante. Bild muss „Read/Write“ erlauben.")]
        [SerializeField] private Sprite fieldLayer;

        [Header("Nur für Waffen")]
        [SerializeField] private WeaponStats weapon = new WeaponStats { range = 1 };

        [Header("Belagerungswaffe (nach dem MVP)")]
        [Tooltip("Gerät wie Katapult oder Ballista, das von einer Einheit bedient wird.")]
        [SerializeField] private bool isSiegeWeapon;
        [SerializeField] private Footprint siegeFootprint = new Footprint(2, 2);

        public EquipmentSlot Slot => slot;
        public Rarity Rarity => rarity;
        public string Description => description;
        public Sprite FieldLayer => fieldLayer;
        public Attributes BonusAttributes => bonusAttributes;
        public IReadOnlyList<ElementResistance> Resistances => resistances;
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
            if (isSiegeWeapon)
            {
                if (!IsWeapon) errors.Add($"{name}: Eine Belagerungswaffe muss im Platz „Waffe“ liegen.");
                siegeFootprint.Validate(name, errors);
            }
        }

        internal void SetValues(EquipmentSlot newSlot, Rarity newRarity, Attributes bonus, WeaponStats weaponStats)
        {
            slot = newSlot;
            rarity = newRarity;
            bonusAttributes = bonus;
            weapon = weaponStats;
        }
    }
}
