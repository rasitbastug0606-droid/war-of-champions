using System.Linq;
using NUnit.Framework;
using UnityEditor;
using WarOfChampions.Core;
using WarOfChampions.Data;
using WarOfChampions.Game;

namespace WarOfChampions.Tests
{
    /// <summary>CP-11: Startarmee aus den Spieldaten und die Texte des Armee-Bildschirms.</summary>
    public class StartingArmyTests
    {
        private static StartingArmyDefinition Start
        {
            get
            {
                var asset = AssetDatabase.LoadAssetAtPath<StartingArmyDefinition>("Assets/_Project/Data/Rules/StartingArmy.asset");
                Assert.IsNotNull(asset, "Startarmee fehlt. Menü: War of Champions > Menschen-Inhalte anlegen.");
                return asset;
            }
        }

        private static ItemDefinition Item(string file) =>
            AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Project/Data/Humans/" + file);

        [Test]
        public void StartingArmy_IsValid()
        {
            CollectionAssert.IsEmpty(Start.Validate());
        }

        [Test]
        public void StartingArmy_BuildsUnitsAndInventory()
        {
            var army = Start.Build();
            Assert.AreEqual(26, army.Units.Count);
            Assert.AreEqual(3, army.Groups().Count, "Schwert + Schild, Bogen, ohne Ausrüstung");
            Assert.AreEqual(8, army.Inventory.Count(Item("Item_LeatherArmor_Common.asset")));
            Assert.AreEqual(3, army.Inventory.Count(Item("Item_Chainmail_Uncommon.asset")));
            Assert.IsTrue(army.Units.All(u => u.Loadout.Get(EquipmentSlot.Armor) == null), "Start ohne Rüstung");
        }

        [Test]
        public void StartingArmy_BuildIsFreshEachTime()
        {
            var a = Start.Build();
            var b = Start.Build();
            var leather = Item("Item_LeatherArmor_Common.asset");
            Assert.IsTrue(a.Equip(a.Units[0].Id, leather).Ok);
            Assert.AreEqual(8, b.Inventory.Count(leather), "zweite Armee unberührt");
        }

        [Test]
        public void EquipFromArmy_ChangesProfileAndText()
        {
            var army = Start.Build();
            var unit = army.Units[0];
            var chain = Item("Item_Chainmail_Uncommon.asset");
            var before = ArmyText.Profile(unit.Variant, unit.Rarity, unit.Loadout);
            Assert.IsTrue(army.Equip(unit.Id, chain).Ok);
            var after = ArmyText.Profile(unit.Variant, unit.Rarity, unit.Loadout);
            StringAssert.Contains($"RES {before.Attributes.resilience} → {after.Attributes.resilience}", ArmyText.Change(before, after));
            Assert.AreEqual("", ArmyText.Change(after, after));
        }

        [Test]
        public void Texts_AreGermanAndClear()
        {
            Assert.AreEqual("Rüstung", ArmyText.SlotName(EquipmentSlot.Armor));
            Assert.AreEqual("ohne Ausrüstung", ArmyText.Gear(null));
            StringAssert.Contains("beide Hände", ArmyText.Reason(EquipResult.BlockedByTwoHandedWeapon, null));
            Assert.AreEqual("", ArmyText.Reason(EquipResult.Ok, null));
            Assert.AreNotEqual(ArmyText.RarityColor(Rarity.Common), ArmyText.RarityColor(Rarity.Uncommon));
        }

        [Test]
        public void SwitchToBow_ChangesRoleInText()
        {
            var army = Start.Build();
            var unit = army.Units[0]; // Schwert + Schild
            var before = ArmyText.Profile(unit.Variant, unit.Rarity, unit.Loadout);
            Assert.IsTrue(army.Equip(unit.Id, Item("Item_Longbow_Uncommon.asset")).Ok);
            Assert.IsNull(unit.Loadout.Get(EquipmentSlot.Shield), "Schild abgelegt");
            var after = ArmyText.Profile(unit.Variant, unit.Rarity, unit.Loadout);
            StringAssert.Contains("Nahkampf → Fernkampf", ArmyText.Change(before, after));
        }
    }
}
