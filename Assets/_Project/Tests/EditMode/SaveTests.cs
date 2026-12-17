using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using WarOfChampions.Core;
using WarOfChampions.Core.Army;
using WarOfChampions.Data;
using WarOfChampions.Game;

namespace WarOfChampions.Tests
{
    /// <summary>CP-12: Spielstand. Eine kaputte Datei darf das Spiel nie abstürzen lassen.</summary>
    public class SaveTests
    {
        private string dir;

        private static StartingArmyDefinition Start =>
            AssetDatabase.LoadAssetAtPath<StartingArmyDefinition>("Assets/_Project/Data/Rules/StartingArmy.asset");

        private static ItemDefinition Item(string file) =>
            AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Project/Data/Humans/" + file);

        private static UnitVariantDefinition Human =>
            AssetDatabase.LoadAssetAtPath<UnitVariantDefinition>("Assets/_Project/Data/Humans/Variant_StandardHuman.asset");

        private static readonly string[] ItemFiles =
        {
            "Item_Sword_Common.asset", "Item_Shield_Common.asset", "Item_Bow_Common.asset", "Item_Longsword_Uncommon.asset",
            "Item_Longbow_Uncommon.asset", "Item_LeatherArmor_Common.asset", "Item_Chainmail_Uncommon.asset",
        };

        private static Army<UnitVariantDefinition, ItemDefinition> Read(SaveData data)
        {
            var items = ItemFiles.Select(Item).ToDictionary(i => i.Id);
            return ArmySave.Read<UnitVariantDefinition, ItemDefinition>(data,
                id => id == Human.Id ? Human : null,
                id => items.TryGetValue(id, out var i) ? i : null,
                (v, r) => v.HasRarity(r));
        }

        private static SaveData Write(Army<UnitVariantDefinition, ItemDefinition> army, IEnumerable<SavedPlacement> formation = null) =>
            ArmySave.Write(army, v => v.Id, i => i.Id, formation);

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "woc-save-test-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        [Test]
        public void RoundTrip_KeepsUnitsGearInventoryAndIds()
        {
            var army = Start.Build();
            var chain = Item("Item_Chainmail_Uncommon.asset");
            var bow = Item("Item_Longbow_Uncommon.asset");
            army.Equip(army.Units[0].Id, chain);
            army.Equip(army.Units[1].Id, bow);

            var store = new SaveStore(dir);
            Assert.IsTrue(store.Save(Write(army)));
            var loaded = Read(store.Load(out var source));
            Assert.AreEqual(SaveStore.Source.Main, source);

            Assert.AreEqual(army.Units.Count, loaded.Units.Count);
            for (var i = 0; i < army.Units.Count; i++)
            {
                Assert.AreEqual(army.Units[i].Id, loaded.Units[i].Id);
                Assert.AreEqual(army.Units[i].Rarity, loaded.Units[i].Rarity);
                CollectionAssert.AreEqual(Army<UnitVariantDefinition, ItemDefinition>.SortedItems(army.Units[i].Loadout),
                    Army<UnitVariantDefinition, ItemDefinition>.SortedItems(loaded.Units[i].Loadout));
            }
            foreach (var f in ItemFiles)
                Assert.AreEqual(army.Inventory.Count(Item(f)), loaded.Inventory.Count(Item(f)), f);
            Assert.AreNotEqual(0, loaded.AddUnit(Human, Rarity.Common).Id);
            Assert.IsNull(loaded.Find(0));
            Assert.Greater(loaded.Units.Last().Id, army.Units.Max(u => u.Id), "neue IDs kollidieren nicht");
        }

        [Test]
        public void RoundTrip_KeepsFormation()
        {
            var army = Start.Build();
            var placements = new[]
            {
                new SavedPlacement { unit = army.Units[0].Id, row = 14, column = 2 },
                new SavedPlacement { unit = army.Units[0].Id, row = 13, column = 2 }, // doppelt → raus
                new SavedPlacement { unit = 99999, row = 1, column = 1 },             // gibt es nicht → raus
            };
            var data = Write(army, placements);
            var loaded = Read(data);
            var clean = ArmySave.CleanFormation(data, loaded);
            Assert.AreEqual(1, clean.Count);
            Assert.AreEqual(14, clean[0].row);
        }

        [Test]
        public void Load_NoFile_ReturnsNull()
        {
            Assert.IsNull(new SaveStore(dir).Load(out var source));
            Assert.AreEqual(SaveStore.Source.None, source);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("kaputt")]
        [TestCase("{\"version\":")]
        [TestCase("{\"version\":99,\"units\":[]}")]
        [TestCase("[1,2,3]")]
        [TestCase("{\"units\":\"nein\"}")]
        public void Load_CorruptFile_NeverThrows(string content)
        {
            var store = new SaveStore(dir);
            File.WriteAllText(store.MainPath, content);
            LogAssert.ignoreFailingMessages = true;
            SaveData data = null;
            Assert.DoesNotThrow(() => data = store.Load(out _));
            if (data != null) Assert.DoesNotThrow(() => Read(data));
        }

        [Test]
        public void Load_CorruptMain_UsesBackup()
        {
            var store = new SaveStore(dir);
            var army = Start.Build();
            Assert.IsTrue(store.Save(Write(army)));
            army.Equip(army.Units[0].Id, Item("Item_Chainmail_Uncommon.asset"));
            Assert.IsTrue(store.Save(Write(army)), "zweites Speichern legt Sicherung an");
            Assert.IsTrue(File.Exists(store.BackupPath));

            File.WriteAllText(store.MainPath, "{ kaputt");
            var data = store.Load(out var source);
            Assert.AreEqual(SaveStore.Source.Backup, source);
            Assert.AreEqual(26, Read(data).Units.Count);
        }

        [Test]
        public void Load_HugeFile_IsIgnored()
        {
            var store = new SaveStore(dir);
            File.WriteAllText(store.MainPath, "{\"version\":1,\"units\":[]," + new string(' ', (int)SaveStore.MaxFileBytes) + "}");
            Assert.IsNull(store.Load(out _));
        }

        [Test]
        public void Read_SkipsUnknownAndInvalidEntries()
        {
            var data = new SaveData();
            data.units.Add(new SavedUnit { id = 1, variant = Human.Id, rarity = 0, items = new List<string> { "sword_common", "gibts_nicht", null } });
            data.units.Add(new SavedUnit { id = 1, variant = Human.Id, rarity = 0 });            // doppelte ID
            data.units.Add(new SavedUnit { id = 2, variant = "drache", rarity = 0 });            // unbekannt
            data.units.Add(new SavedUnit { id = 3, variant = Human.Id, rarity = 42 });           // Seltenheit gibt es nicht
            data.units.Add(new SavedUnit { id = -5, variant = Human.Id, rarity = 0 });           // ungültige ID
            data.units.Add(null);
            data.inventory.Add(new SavedItem { item = "chainmail_uncommon", count = -3 });
            data.inventory.Add(new SavedItem { item = "leather_armor_common", count = int.MaxValue });
            data.inventory.Add(new SavedItem { item = "gibts_nicht", count = 5 });

            var army = Read(data);
            Assert.AreEqual(1, army.Units.Count);
            Assert.AreEqual("sword_common", army.Units[0].Loadout.Get(EquipmentSlot.Weapon).Id);
            Assert.AreEqual(0, army.Inventory.Count(Item("Item_Chainmail_Uncommon.asset")));
            Assert.AreEqual(ArmySave.MaxItemCount, army.Inventory.Count(Item("Item_LeatherArmor_Common.asset")));
        }

        [Test]
        public void Read_WrongVersionOrNull_ReturnsNull()
        {
            Assert.IsNull(Read(null));
            Assert.IsNull(Read(new SaveData { version = 0 }));
            Assert.IsNull(Read(new SaveData { version = SaveData.CurrentVersion + 1 }));
            Assert.IsNull(Read(new SaveData { units = null }));
        }

        [Test]
        public void Json_RoundTrip()
        {
            var data = Write(Start.Build());
            var back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            Assert.AreEqual(data.units.Count, back.units.Count);
            Assert.AreEqual(data.inventory.Count, back.inventory.Count);
        }
    }
}
