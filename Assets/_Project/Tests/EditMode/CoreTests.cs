using System.Collections.Generic;
using NUnit.Framework;
using WarOfChampions.Core;

namespace WarOfChampions.Tests
{
    public class RarityTests
    {
        [Test]
        public void Rarity_HasSevenTiersInAscendingOrder()
        {
            var expected = new[]
            {
                Rarity.Common, Rarity.Uncommon, Rarity.Rare, Rarity.VeryRare,
                Rarity.Epic, Rarity.Legendary, Rarity.Mythic,
            };
            Assert.AreEqual(7, RarityUtil.Count);
            Assert.AreEqual(7, System.Enum.GetValues(typeof(Rarity)).Length);
            CollectionAssert.AreEqual(expected, RarityUtil.All);
            for (var i = 1; i < RarityUtil.All.Count; i++)
                Assert.Less((int)RarityUtil.All[i - 1], (int)RarityUtil.All[i]);
        }

        [Test]
        public void Rarity_EveryTierHasGermanName()
        {
            foreach (var rarity in RarityUtil.All)
                Assert.IsNotEmpty(RarityUtil.GermanName(rarity));
            Assert.AreEqual("Mythisch", RarityUtil.GermanName(Rarity.Mythic));
        }

        [Test]
        public void Rarity_IsValidRejectsUnknownValues()
        {
            Assert.IsTrue(RarityUtil.IsValid(Rarity.Epic));
            Assert.IsFalse(RarityUtil.IsValid((Rarity)7));
            Assert.IsFalse(RarityUtil.IsValid((Rarity)(-1)));
        }
    }

    public class AttributeAndValidationTests
    {
        [Test]
        public void Attributes_AddUp()
        {
            var sum = new Attributes(1, 2, 3, 4) + new Attributes(10, 20, 30, 40);
            Assert.AreEqual(new Attributes(11, 22, 33, 44), sum);
        }

        [Test]
        public void Attributes_NegativeValuesAreRejected()
        {
            var errors = new List<string>();
            new Attributes(-1, 0, -5, 3).Validate("Test", errors);
            Assert.AreEqual(2, errors.Count);

            errors.Clear();
            new Attributes(0, 0, 0, 0).Validate("Test", errors);
            Assert.IsEmpty(errors);
        }

        [Test]
        public void Resistances_NegativeAndDuplicateAreRejected()
        {
            var errors = new List<string>();
            DataValidation.ValidateResistances(new[]
            {
                new ElementResistance(Element.Fire, 10),
                new ElementResistance(Element.Fire, 5),
                new ElementResistance(Element.Ice, -1),
            }, "Test", errors);
            Assert.AreEqual(2, errors.Count);
        }

        [Test]
        public void Footprint_OnlyOneToThreeAllowed()
        {
            var errors = new List<string>();
            Footprint.Single.Validate("Test", errors);
            new Footprint(2, 3).Validate("Test", errors);
            Assert.IsEmpty(errors);

            new Footprint(0, 1).Validate("Test", errors);
            new Footprint(4, 1).Validate("Test", errors);
            Assert.AreEqual(2, errors.Count);
        }

        [TestCase("human", true)]
        [TestCase("north_human-2", true)]
        [TestCase("", false)]
        [TestCase("Mensch", false)]
        [TestCase("mit leerzeichen", false)]
        public void Id_OnlySimpleCharactersAllowed(string id, bool valid)
        {
            var errors = new List<string>();
            DataValidation.ValidateId(id, "Test", errors);
            Assert.AreEqual(valid, errors.Count == 0);
        }

        [Test]
        public void Weapon_MeleeNeedsRangeOne()
        {
            var errors = new List<string>();
            new WeaponStats { attackKind = AttackKind.Melee, range = 1, baseDamage = 5 }.Validate("Schwert", errors);
            new WeaponStats { attackKind = AttackKind.Ranged, range = 6, baseDamage = 4 }.Validate("Bogen", errors);
            Assert.IsEmpty(errors);

            new WeaponStats { attackKind = AttackKind.Melee, range = 3, baseDamage = 5, twoHanded = true }.Validate("Falsch", errors);
            new WeaponStats { attackKind = AttackKind.Ranged, range = 0, baseDamage = -1 }.Validate("Falsch", errors);
            Assert.AreEqual(3, errors.Count);
        }
    }

    public class CombatProfileTests
    {
        private class FakeStatsItem : IItemStats
        {
            public EquipmentSlot Slot { get; set; }
            public bool IsTwoHandedWeapon => Weapon.twoHanded;
            public Attributes BonusAttributes { get; set; }
            public WeaponStats Weapon { get; set; }
            public IReadOnlyList<ElementResistance> Resistances { get; set; } = new ElementResistance[0];
            public int ExtraMoveTicks { get; set; }
        }

        [Test]
        public void Profile_AddsAttributesAndResistancesFromUnitAndItems()
        {
            var loadout = new Loadout<FakeStatsItem>();
            loadout.Equip(new FakeStatsItem
            {
                Slot = EquipmentSlot.Armor,
                BonusAttributes = new Attributes(0, 0, 5, 0),
                Resistances = new[] { new ElementResistance(Element.Fire, 10) },
            });
            var profile = CombatProfile.Build(new Attributes(10, 10, 10, 10),
                new[] { new ElementResistance(Element.Fire, 5), new ElementResistance(Element.Ice, 20) }, loadout);

            Assert.AreEqual(new Attributes(10, 10, 15, 10), profile.Attributes);
            Assert.AreEqual(15, profile.ResistanceAgainst(Element.Fire));
            Assert.AreEqual(20, profile.ResistanceAgainst(Element.Ice));
            Assert.AreEqual(0, profile.ResistanceAgainst(Element.Holy));
            Assert.IsTrue(profile.IsMelee, "ohne Waffe Nahkampf");
        }
    }

    public class LoadoutTests
    {
        private class FakeItem : IEquipment
        {
            public FakeItem(EquipmentSlot slot, bool twoHanded = false)
            {
                Slot = slot;
                IsTwoHandedWeapon = twoHanded;
            }

            public EquipmentSlot Slot { get; }
            public bool IsTwoHandedWeapon { get; }
        }

        [Test]
        public void Loadout_OneItemPerSlotAndReplaces()
        {
            var loadout = new Loadout<FakeItem>();
            var sword = new FakeItem(EquipmentSlot.Weapon);
            var axe = new FakeItem(EquipmentSlot.Weapon);
            Assert.AreEqual(EquipResult.Ok, loadout.Equip(sword));
            Assert.AreEqual(EquipResult.Ok, loadout.Equip(axe));
            Assert.AreSame(axe, loadout.Get(EquipmentSlot.Weapon));
        }

        [Test]
        public void Loadout_ItemMustFitSlot()
        {
            var loadout = new Loadout<FakeItem>();
            Assert.AreEqual(EquipResult.WrongSlot, loadout.CanEquip(EquipmentSlot.Shield, new FakeItem(EquipmentSlot.Helmet)));
        }

        [Test]
        public void Loadout_SwordAndShieldWork()
        {
            var loadout = new Loadout<FakeItem>();
            Assert.AreEqual(EquipResult.Ok, loadout.Equip(new FakeItem(EquipmentSlot.Weapon)));
            Assert.AreEqual(EquipResult.Ok, loadout.Equip(new FakeItem(EquipmentSlot.Shield)));
        }

        [Test]
        public void Loadout_TwoHandedWeaponAndShieldExcludeEachOther()
        {
            var loadout = new Loadout<FakeItem>();
            loadout.Equip(new FakeItem(EquipmentSlot.Weapon, twoHanded: true));
            Assert.AreEqual(EquipResult.BlockedByTwoHandedWeapon, loadout.Equip(new FakeItem(EquipmentSlot.Shield)));

            var withShield = new Loadout<FakeItem>();
            withShield.Equip(new FakeItem(EquipmentSlot.Shield));
            Assert.AreEqual(EquipResult.BlocksShield, withShield.Equip(new FakeItem(EquipmentSlot.Weapon, twoHanded: true)));
            Assert.IsNull(withShield.Get(EquipmentSlot.Weapon));
        }

        [Test]
        public void Loadout_UnequipFreesSlot()
        {
            var loadout = new Loadout<FakeItem>();
            var shield = new FakeItem(EquipmentSlot.Shield);
            loadout.Equip(shield);
            Assert.AreSame(shield, loadout.Unequip(EquipmentSlot.Shield));
            Assert.IsNull(loadout.Get(EquipmentSlot.Shield));
        }
    }
}
