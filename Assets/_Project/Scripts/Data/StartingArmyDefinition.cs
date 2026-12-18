using System.Collections.Generic;
using UnityEngine;
using WarOfChampions.Core;
using WarOfChampions.Core.Army;

namespace WarOfChampions.Data
{
    /// <summary>
    /// CP-11: Womit ein neuer Spieler startet: Einheiten (mit Ausrüstung) und freie Gegenstände im Inventar.
    /// Reine Spieldaten, Balancing später.
    /// </summary>
    [CreateAssetMenu(fileName = "Startarmee", menuName = "War of Champions/Startarmee", order = 20)]
    public class StartingArmyDefinition : GameDefinition
    {
        [System.Serializable]
        public class UnitEntry
        {
            public UnitVariantDefinition variant;
            public Rarity rarity = Rarity.Common;
            [Min(1)] public int count = 1;
            [Tooltip("Ausrüstung, die jede dieser Einheiten am Start trägt.")]
            public List<ItemDefinition> items = new List<ItemDefinition>();
        }

        [System.Serializable]
        public class ItemEntry
        {
            public ItemDefinition item;
            [Min(1)] public int count = 1;
        }

        [SerializeField] private List<UnitEntry> units = new List<UnitEntry>();
        [Tooltip("Freie Gegenstände im Inventar.")]
        [SerializeField] private List<ItemEntry> inventory = new List<ItemEntry>();

        /// <summary>
        /// CP-14: Nachlieferung neuer Inhalte. Jeder Spielstand bekommt jedes Paket genau einmal
        /// (der Spielstand merkt sich die höchste erhaltene Nummer). Neue Pakete nur hinten mit höherer Nummer anhängen.
        /// </summary>
        [System.Serializable]
        public class ContentUpdate
        {
            [Min(1)] public int version = 1;
            public string note;
            public List<UnitEntry> units = new List<UnitEntry>();
            public List<ItemEntry> inventory = new List<ItemEntry>();
        }

        [Tooltip("Pakete, die auch bestehende Spielstände einmalig bekommen (z. B. neue Gegenstände zum Testen).")]
        [SerializeField] private List<ContentUpdate> updates = new List<ContentUpdate>();

        public IReadOnlyList<UnitEntry> Units => units;
        public IReadOnlyList<ItemEntry> Inventory => inventory;
        public IReadOnlyList<ContentUpdate> Updates => updates;

        /// <summary>Höchste Paket-Nummer (0 = keine Pakete).</summary>
        public int LatestContentVersion
        {
            get
            {
                var v = 0;
                foreach (var u in updates)
                    if (u != null && u.version > v) v = u.version;
                return v;
            }
        }

        /// <summary>Baut eine frische Armee. Ungültige Einträge werden übersprungen.</summary>
        public Army<UnitVariantDefinition, ItemDefinition> Build()
        {
            var army = new Army<UnitVariantDefinition, ItemDefinition>();
            Add(army, units, inventory);
            return army;
        }

        /// <summary>Gibt der Armee alle Pakete mit höherer Nummer als fromVersion. Liefert die neue Nummer.</summary>
        public int ApplyUpdates(Army<UnitVariantDefinition, ItemDefinition> army, int fromVersion)
        {
            var reached = fromVersion;
            if (army == null) return reached;
            foreach (var u in updates)
            {
                if (u == null || u.version <= fromVersion) continue;
                Add(army, u.units, u.inventory);
                if (u.version > reached) reached = u.version;
            }
            return reached;
        }

        private static void Add(Army<UnitVariantDefinition, ItemDefinition> army, List<UnitEntry> unitList, List<ItemEntry> itemList)
        {
            if (unitList != null)
                foreach (var e in unitList)
                {
                    if (e == null || e.variant == null || !e.variant.HasRarity(e.rarity)) continue;
                    for (var i = 0; i < e.count; i++) army.AddUnit(e.variant, e.rarity, e.items);
                }
            if (itemList != null)
                foreach (var e in itemList)
                    if (e != null && e.item != null) army.Inventory.Add(e.item, e.count);
        }

        protected override void ValidateContent(List<string> errors)
        {
            for (var i = 0; i < units.Count; i++)
            {
                var e = units[i];
                var context = $"{name} Einheit {i + 1}";
                if (e == null || e.variant == null) { errors.Add($"{context}: Variante fehlt."); continue; }
                if (!e.variant.HasRarity(e.rarity))
                    errors.Add($"{context}: {e.variant.DisplayName} gibt es nicht als {RarityUtil.GermanName(e.rarity)}.");
                if (e.count < 1) errors.Add($"{context}: Anzahl muss mindestens 1 sein.");
                var loadout = new Loadout<ItemDefinition>();
                foreach (var item in e.items)
                {
                    if (item == null) { errors.Add($"{context}: leerer Gegenstand."); continue; }
                    if (loadout.Get(item.Slot) != null || loadout.Equip(item) != EquipResult.Ok)
                        errors.Add($"{context}: {item.DisplayName} passt nicht zur übrigen Ausrüstung.");
                }
            }
            for (var i = 0; i < inventory.Count; i++)
            {
                var e = inventory[i];
                if (e == null || e.item == null) errors.Add($"{name} Inventar {i + 1}: Gegenstand fehlt.");
                else if (e.count < 1) errors.Add($"{name} Inventar {i + 1}: Anzahl muss mindestens 1 sein.");
            }
        }
    }
}
