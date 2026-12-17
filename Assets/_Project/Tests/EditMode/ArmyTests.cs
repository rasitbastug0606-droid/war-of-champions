using System.Linq;
using NUnit.Framework;
using WarOfChampions.Core;
using WarOfChampions.Core.Army;

namespace WarOfChampions.Tests
{
    /// <summary>CP-10: Armee und Inventar. Jedes Exemplar steckt im Inventar oder an genau einer Einheit.</summary>
    public class ArmyTests
    {
        private class Item : IEquipment
        {
            public Item(string name, EquipmentSlot slot, bool twoHanded = false)
            {
                Name = name;
                Slot = slot;
                IsTwoHandedWeapon = twoHanded;
            }

            public string Name { get; }
            public EquipmentSlot Slot { get; }
            public bool IsTwoHandedWeapon { get; }
            public override string ToString() => Name;
        }

        private class Variant { }

        private readonly Variant human = new Variant();
        private readonly Item sword = new Item("Schwert", EquipmentSlot.Weapon);
        private readonly Item longsword = new Item("Langschwert", EquipmentSlot.Weapon);
        private readonly Item bow = new Item("Bogen", EquipmentSlot.Weapon, twoHanded: true);
        private readonly Item shield = new Item("Schild", EquipmentSlot.Shield);
        private readonly Item leather = new Item("Lederrüstung", EquipmentSlot.Armor);
        private readonly Item chain = new Item("Kettenhemd", EquipmentSlot.Armor);

        private Army<Variant, Item> NewArmy() => new Army<Variant, Item>();

        /// <summary>Gesamtzahl eines Gegenstands: frei im Inventar + an Einheiten angelegt.</summary>
        private static int Owned(Army<Variant, Item> army, Item item) =>
            army.Inventory.Count(item) + army.Units.Count(u => u.Loadout.All.Contains(item));

        [Test]
        public void Inventory_CountsAndTakes()
        {
            var inv = new Inventory<Item>();
            inv.Add(sword, 2);
            Assert.AreEqual(2, inv.Count(sword));
            Assert.IsTrue(inv.TryTake(sword));
            Assert.IsTrue(inv.TryTake(sword));
            Assert.IsFalse(inv.TryTake(sword), "leer");
            Assert.AreEqual(0, inv.Count(sword));
            CollectionAssert.AreEqual(new[] { sword }, inv.Items, "bleibt in der Liste, auch bei 0");
            inv.Add(null);
            inv.Add(bow, 0);
            Assert.AreEqual(1, inv.Items.Count);
        }

        [Test]
        public void AddUnit_GivesUniqueIdsAndEquips()
        {
            var army = NewArmy();
            var a = army.AddUnit(human, Rarity.Common, new[] { sword, shield });
            var b = army.AddUnit(human, Rarity.Rare);
            Assert.AreNotEqual(a.Id, b.Id);
            Assert.AreSame(sword, a.Loadout.Get(EquipmentSlot.Weapon));
            Assert.AreSame(shield, a.Loadout.Get(EquipmentSlot.Shield));
            Assert.AreSame(b, army.Find(b.Id));
            Assert.IsNull(army.Find(999));
        }

        [Test]
        public void AddUnit_ConflictingItemsGoToInventory()
        {
            var army = NewArmy();
            var unit = army.AddUnit(human, Rarity.Common, new[] { bow, shield, sword });
            Assert.AreSame(bow, unit.Loadout.Get(EquipmentSlot.Weapon));
            Assert.IsNull(unit.Loadout.Get(EquipmentSlot.Shield));
            Assert.AreEqual(1, army.Inventory.Count(shield));
            Assert.AreEqual(1, army.Inventory.Count(sword));
        }

        [Test]
        public void Equip_TakesFromInventoryAndReturnsOldItem()
        {
            var army = NewArmy();
            var unit = army.AddUnit(human, Rarity.Common, new[] { sword });
            army.Inventory.Add(longsword);

            var outcome = army.Equip(unit.Id, longsword);
            Assert.IsTrue(outcome.Ok);
            CollectionAssert.AreEqual(new[] { sword }, outcome.Removed);
            Assert.AreSame(longsword, unit.Loadout.Get(EquipmentSlot.Weapon));
            Assert.AreEqual(0, army.Inventory.Count(longsword));
            Assert.AreEqual(1, army.Inventory.Count(sword));
        }

        [Test]
        public void Equip_NeedsFreeCopy()
        {
            var army = NewArmy();
            var a = army.AddUnit(human, Rarity.Common);
            var b = army.AddUnit(human, Rarity.Common);
            army.Inventory.Add(leather);
            Assert.IsTrue(army.Equip(a.Id, leather).Ok);
            Assert.AreEqual(EquipResult.NotInInventory, army.Equip(b.Id, leather).Result);
            Assert.AreEqual(EquipResult.AlreadyEquipped, army.Equip(a.Id, leather).Result);
            Assert.AreEqual(EquipResult.UnknownUnit, army.Equip(999, leather).Result);
            Assert.AreEqual(EquipResult.WrongSlot, army.Equip(a.Id, null).Result);
        }

        [Test]
        public void Equip_TwoHandedWeaponTakesOffShield()
        {
            var army = NewArmy();
            var unit = army.AddUnit(human, Rarity.Common, new[] { sword, shield });
            army.Inventory.Add(bow);

            var check = army.CheckEquip(unit.Id, bow);
            Assert.IsTrue(check.Ok);
            CollectionAssert.AreEquivalent(new[] { shield, sword }, check.Removed);
            Assert.AreSame(shield, unit.Loadout.Get(EquipmentSlot.Shield), "Prüfen ändert nichts");

            Assert.IsTrue(army.Equip(unit.Id, bow).Ok);
            Assert.AreSame(bow, unit.Loadout.Get(EquipmentSlot.Weapon));
            Assert.IsNull(unit.Loadout.Get(EquipmentSlot.Shield));
            Assert.AreEqual(1, army.Inventory.Count(shield));
            Assert.AreEqual(1, army.Inventory.Count(sword));
        }

        [Test]
        public void Equip_ShieldRejectedWhileHoldingBow()
        {
            var army = NewArmy();
            var unit = army.AddUnit(human, Rarity.Common, new[] { bow });
            army.Inventory.Add(shield);
            Assert.AreEqual(EquipResult.BlockedByTwoHandedWeapon, army.Equip(unit.Id, shield).Result);
            Assert.AreEqual(1, army.Inventory.Count(shield), "bleibt im Inventar");
        }

        [Test]
        public void Unequip_ReturnsToInventory()
        {
            var army = NewArmy();
            var unit = army.AddUnit(human, Rarity.Common, new[] { sword, chain });
            Assert.IsTrue(army.Unequip(unit.Id, EquipmentSlot.Armor));
            Assert.IsFalse(army.Unequip(unit.Id, EquipmentSlot.Armor), "schon leer");
            Assert.IsFalse(army.Unequip(999, EquipmentSlot.Weapon));
            Assert.IsNull(unit.Loadout.Get(EquipmentSlot.Armor));
            Assert.AreEqual(1, army.Inventory.Count(chain));
        }

        [Test]
        public void EquipMany_StopsWhenInventoryIsEmpty()
        {
            var army = NewArmy();
            var ids = Enumerable.Range(0, 5).Select(_ => army.AddUnit(human, Rarity.Common, new[] { sword }).Id).ToList();
            army.Inventory.Add(chain, 3);
            Assert.AreEqual(3, army.EquipMany(ids, chain));
            Assert.AreEqual(0, army.Inventory.Count(chain));
            Assert.AreEqual(3, army.Units.Count(u => u.Loadout.Get(EquipmentSlot.Armor) == chain));
        }

        [Test]
        public void Groups_StackIdenticalUnits()
        {
            var army = NewArmy();
            for (var i = 0; i < 3; i++) army.AddUnit(human, Rarity.Common, new[] { shield, sword }); // Reihenfolge egal
            for (var i = 0; i < 2; i++) army.AddUnit(human, Rarity.Common, new[] { bow });
            var rare = army.AddUnit(human, Rarity.Rare, new[] { sword, shield });

            var groups = army.Groups();
            Assert.AreEqual(3, groups.Count);
            Assert.AreEqual(3, groups[0].Count);
            CollectionAssert.AreEqual(new[] { sword, shield }, groups[0].Items, "nach Platz sortiert");
            Assert.AreEqual(2, groups[1].Count);
            CollectionAssert.AreEqual(new[] { rare.Id }, groups[2].UnitIds);

            army.Inventory.Add(chain);
            army.Equip(groups[0].UnitIds[0], chain);
            Assert.AreEqual(4, army.Groups().Count, "umgerüstete Einheit bildet eigenen Stapel");
        }

        [Test]
        public void NoItemIsEverLostOrDuplicated()
        {
            var army = NewArmy();
            var all = new[] { sword, longsword, bow, shield, leather, chain };
            var units = Enumerable.Range(0, 4).Select(_ => army.AddUnit(human, Rarity.Common, new[] { sword, shield })).ToList();
            foreach (var item in all) army.Inventory.Add(item, 2);
            var before = all.ToDictionary(i => i, i => Owned(army, i));

            // Feste, wiederholbare Folge von Aktionen (deterministisch).
            var rng = new System.Random(1234);
            for (var step = 0; step < 500; step++)
            {
                var unit = units[rng.Next(units.Count)];
                if (rng.Next(4) == 0) army.Unequip(unit.Id, (EquipmentSlot)rng.Next(3));
                else army.Equip(unit.Id, all[rng.Next(all.Length)]);
            }

            foreach (var item in all) Assert.AreEqual(before[item], Owned(army, item), item.Name);
            foreach (var unit in units)
                Assert.IsFalse(unit.Loadout.Get(EquipmentSlot.Weapon)?.IsTwoHandedWeapon == true && unit.Loadout.Get(EquipmentSlot.Shield) != null,
                    "nie Bogen und Schild zugleich");
        }
    }
}
