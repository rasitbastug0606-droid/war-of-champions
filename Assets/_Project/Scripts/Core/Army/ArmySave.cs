using System;
using System.Collections.Generic;

namespace WarOfChampions.Core.Army
{
    /// <summary>
    /// CP-12: Spielstand als einfache Daten (nur Texte und Zahlen, keine Unity-Objekte).
    /// Felder sind öffentlich, damit ein JSON-Leser sie füllen kann. Neue Felder nur hinten anhängen.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public List<SavedUnit> units = new List<SavedUnit>();
        public List<SavedItem> inventory = new List<SavedItem>();
        public List<SavedPlacement> formation = new List<SavedPlacement>();
        /// <summary>CP-14: Höchste erhaltene Inhalts-Lieferung (siehe StartingArmyDefinition.Updates). Fehlt in alten Spielständen = 0.</summary>
        public int content;
        /// <summary>CP-21: Konverter-Pech-Schutz, Zufallszustand (später Währungen). Fehlt in alten Spielständen.</summary>
        public Economy.SavedProgress progress;
    }

    [Serializable]
    public class SavedUnit
    {
        public int id;
        public string variant;
        public int rarity;
        public List<string> items = new List<string>();
    }

    [Serializable]
    public class SavedItem
    {
        public string item;
        public int count;
    }

    [Serializable]
    public class SavedPlacement
    {
        public int unit;
        public int row;
        public int column;
    }

    /// <summary>
    /// Wandelt eine Armee in Spielstand-Daten und zurück. Beim Laden wird allem misstraut:
    /// unbekannte IDs, doppelte Einheiten, unsinnige Zahlen werden übersprungen statt abzustürzen.
    /// </summary>
    public static class ArmySave
    {
        /// <summary>Obergrenzen gegen kaputte oder manipulierte Dateien.</summary>
        public const int MaxUnits = 2000;
        public const int MaxItemCount = 99999;

        public static SaveData Write<TVariant, TItem>(Army<TVariant, TItem> army, Func<TVariant, string> variantId,
            Func<TItem, string> itemId, IEnumerable<SavedPlacement> formation = null)
            where TVariant : class
            where TItem : class, IEquipment
        {
            var data = new SaveData();
            foreach (var unit in army.Units)
            {
                var saved = new SavedUnit { id = unit.Id, variant = variantId(unit.Variant), rarity = (int)unit.Rarity };
                foreach (var item in Army<TVariant, TItem>.SortedItems(unit.Loadout)) saved.items.Add(itemId(item));
                data.units.Add(saved);
            }
            foreach (var item in army.Inventory.Items)
            {
                var count = army.Inventory.Count(item);
                if (count > 0) data.inventory.Add(new SavedItem { item = itemId(item), count = count });
            }
            if (formation != null) data.formation.AddRange(formation);
            return data;
        }

        /// <summary>
        /// Baut die Armee aus dem Spielstand. Null, wenn die Daten gar nicht passen (dann Sicherung oder Startarmee nehmen).
        /// </summary>
        public static Army<TVariant, TItem> Read<TVariant, TItem>(SaveData data, Func<string, TVariant> findVariant, Func<string, TItem> findItem,
            Func<TVariant, Rarity, bool> hasRarity = null)
            where TVariant : class
            where TItem : class, IEquipment
        {
            if (data == null || data.version < 1 || data.version > SaveData.CurrentVersion || data.units == null) return null;
            var army = new Army<TVariant, TItem>();
            foreach (var u in data.units)
            {
                if (army.Units.Count >= MaxUnits) break;
                if (u == null || string.IsNullOrEmpty(u.variant)) continue;
                var variant = findVariant(u.variant);
                if (variant == null || !RarityUtil.IsValid((Rarity)u.rarity)) continue;
                if (hasRarity != null && !hasRarity(variant, (Rarity)u.rarity)) continue;
                var items = new List<TItem>();
                if (u.items != null)
                    foreach (var id in u.items)
                    {
                        var item = string.IsNullOrEmpty(id) ? null : findItem(id);
                        if (item != null) items.Add(item);
                    }
                army.AddUnitWithId(u.id, variant, (Rarity)u.rarity, items);
            }
            if (data.inventory != null)
                foreach (var s in data.inventory)
                {
                    if (s == null || string.IsNullOrEmpty(s.item)) continue;
                    var item = findItem(s.item);
                    if (item != null) army.Inventory.Add(item, Math.Min(Math.Max(s.count, 0), MaxItemCount));
                }
            return army;
        }

        /// <summary>Nur Aufstellungs-Einträge, deren Einheit es gibt, jede Einheit höchstens einmal.</summary>
        public static List<SavedPlacement> CleanFormation<TVariant, TItem>(SaveData data, Army<TVariant, TItem> army)
            where TVariant : class
            where TItem : class, IEquipment
        {
            var result = new List<SavedPlacement>();
            if (data?.formation == null) return result;
            var seen = new HashSet<int>();
            foreach (var p in data.formation)
                if (p != null && army.Find(p.unit) != null && seen.Add(p.unit)) result.Add(p);
            return result;
        }
    }
}
