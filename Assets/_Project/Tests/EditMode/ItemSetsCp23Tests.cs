using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using WarOfChampions.Core;
using WarOfChampions.Core.Battlefield;
using WarOfChampions.Core.Combat;
using WarOfChampions.Data;
using WarOfChampions.Game;

namespace WarOfChampions.Tests
{
    /// <summary>CP-23: Ausrüstungs-Sets ab Legendär (Regeln, Daten, Wirkung im Profil und mit Synergien).</summary>
    public class ItemSetsCp23Tests
    {
        private class Item : IItemStats
        {
            public EquipmentSlot Slot { get; set; }
            public bool IsTwoHandedWeapon => Weapon.twoHanded;
            public Attributes BonusAttributes { get; set; }
            public WeaponStats Weapon { get; set; } = new WeaponStats { range = 1, baseDamage = 5 };
            public IReadOnlyList<ElementResistance> Resistances { get; set; } = new ElementResistance[0];
            public int ExtraMoveTicks { get; set; }
            public Rarity Rarity { get; set; } = Rarity.Legendary;
            public ItemSet Set { get; set; }
        }

        private static readonly ItemSet Dragon = ItemSets.Default[0].set;

        private static CombatProfile With(params Item[] items)
        {
            var l = new Loadout<Item>();
            foreach (var i in items) Assert.AreEqual(EquipResult.Ok, l.Equip(i));
            return CombatProfile.Build(new Attributes(10, 10, 10, 10), null, l);
        }

        [Test]
        public void DefaultSets_AreValid()
        {
            var errors = new List<string>();
            foreach (var (set, ids) in ItemSets.Default)
            {
                set.Validate(errors);
                Assert.AreEqual(set.Pieces, ids.Length, set.Name);
            }
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void Bonus_GrowsWithPieces()
        {
            var weapon = new Item { Slot = EquipmentSlot.Weapon, Set = Dragon };
            var armor = new Item { Slot = EquipmentSlot.Armor, Set = Dragon };
            var mount = new Item { Slot = EquipmentSlot.Mount, Set = Dragon };
            Assert.IsTrue(With(weapon).Bonus.IsZero, "1 Teil = kein Bonus");
            Assert.AreEqual(Dragon.Bonus2, With(weapon, armor).Bonus);
            Assert.AreEqual(Dragon.Bonus2 + Dragon.Bonus3, With(weapon, armor, mount).Bonus);
            Assert.AreEqual(3, With(weapon, armor, mount).Sets[0].Worn);
            Assert.Greater(With(weapon, armor, mount).Health(BattleRules.Default), With(weapon).Health(BattleRules.Default));
        }

        [Test]
        public void BelowLegendary_DoesNotCount()
        {
            var weapon = new Item { Slot = EquipmentSlot.Weapon, Set = Dragon, Rarity = Rarity.Epic };
            var armor = new Item { Slot = EquipmentSlot.Armor, Set = Dragon };
            var p = With(weapon, armor);
            Assert.IsTrue(p.Bonus.IsZero);
            Assert.AreEqual(1, p.Sets[0].Worn);
        }

        [Test]
        public void Synergy_AddsOnTopOfSetBonus()
        {
            var p = With(new Item { Slot = EquipmentSlot.Weapon, Set = Dragon }, new Item { Slot = EquipmentSlot.Armor, Set = Dragon });
            var setups = new List<BattleUnitSetup>();
            for (var i = 0; i < 6; i++) setups.Add(new BattleUnitSetup(i, Side.Player, new CellCoord(i, 0), p));
            var boosted = SynergyRules.Default.Apply(setups, _ => "orc");
            var pure = SynergyRules.Default.Rules.First(r => r.Id == "pure_orc").Bonus;
            Assert.AreEqual(Dragon.Bonus2 + pure, boosted[0].Profile.Bonus);
            Assert.AreEqual(1, boosted[0].Profile.Sets.Count, "Sets bleiben beim Kopieren erhalten");
        }

        [Test]
        public void Content_SetPiecesAreLegendaryOrBetter_AndLinked()
        {
            var items = AssetDatabase.FindAssets("t:ItemDefinition")
                .Select(g => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToList();
            foreach (var (set, ids) in ItemSets.Default)
                foreach (var id in ids)
                {
                    var item = items.FirstOrDefault(i => i != null && i.Id == id);
                    Assert.IsNotNull(item, $"{set.Name}: {id} fehlt");
                    Assert.IsNotNull(item.Set, $"{item.DisplayName} gehört nicht zu {set.Name}");
                    Assert.AreEqual(set.Id, item.Set.Id);
                    Assert.GreaterOrEqual((int)item.Rarity, (int)ItemSet.MinRarity);
                    Assert.IsEmpty(item.Validate());
                }
            foreach (var item in items.Where(i => i != null && i.Set != null))
                Assert.GreaterOrEqual((int)item.Rarity, (int)ItemSet.MinRarity, $"{item.DisplayName}: Set unter Legendär");
        }

        [Test]
        public void Texts_ShowSetProgress()
        {
            var weapon = new Item { Slot = EquipmentSlot.Weapon, Set = Dragon };
            var armor = new Item { Slot = EquipmentSlot.Armor, Set = Dragon };
            var one = With(weapon);
            var two = With(weapon, armor);
            StringAssert.Contains("Drachenblut 2/3 aktiv", ArmyText.SetChange(one, two));
            StringAssert.Contains("Bonus weg", ArmyText.SetChange(two, one));
            StringAssert.Contains("Drachenblut 2/3", ArmyText.SetsLine(two));
            Assert.AreEqual("", ArmyText.SetsLine(With()));
        }
    }
}
