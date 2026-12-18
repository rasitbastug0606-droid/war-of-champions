using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using WarOfChampions.Core;
using WarOfChampions.Core.Army;
using WarOfChampions.Data;
using WarOfChampions.Game;

namespace WarOfChampions.Tests
{
    /// <summary>CP-15: Sandbox (von allem 30), Sortierung im Inventar, neue Rassen, Führung 30.</summary>
    public class ContentCp15Tests
    {
        private class Item : IEquipment
        {
            public EquipmentSlot Slot { get; set; }
            public bool IsTwoHandedWeapon => false;
        }

        private class Variant { }

        private static List<T> All<T>(string folder = "Assets/_Project/Data") where T : UnityEngine.Object =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder })
                .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g))).ToList();

        // ---------- Sandbox ----------

        [Test]
        public void Sandbox_TopsUpItemsToTarget_NeverRemoves()
        {
            var army = new Army<Variant, Item>();
            var sword = new Item { Slot = EquipmentSlot.Weapon };
            var shield = new Item { Slot = EquipmentSlot.Shield };
            army.Inventory.Add(sword, 5);
            army.Inventory.Add(shield, 40);

            Assert.AreEqual(25, Sandbox.TopUpItems(army, new[] { sword, shield, sword }, 30));
            Assert.AreEqual(30, army.Inventory.Count(sword));
            Assert.AreEqual(40, army.Inventory.Count(shield), "Mehr als das Ziel bleibt liegen");
            Assert.AreEqual(0, Sandbox.TopUpItems(army, new[] { sword, shield }, 30), "Zweites Mal: nichts dazu");
        }

        [Test]
        public void Sandbox_TopsUpEveryKind_IgnoringGear()
        {
            var army = new Army<Variant, Item>();
            var human = new Variant();
            var elf = new Variant();
            var sword = new Item { Slot = EquipmentSlot.Weapon };
            for (var i = 0; i < 10; i++) army.AddUnit(human, Rarity.Common, new[] { sword });
            army.AddUnit(human, Rarity.Common);

            var kinds = new[] { (human, Rarity.Common), (human, Rarity.Mythic), (elf, Rarity.Rare) };
            Assert.AreEqual(19 + 30 + 30, Sandbox.TopUpUnits(army, kinds, 30));
            Assert.AreEqual(30, army.Units.Count(u => u.Variant == human && u.Rarity == Rarity.Common));
            Assert.AreEqual(10, army.Units.Count(u => u.Loadout.Get(EquipmentSlot.Weapon) != null), "Ausgerüstete bleiben ausgerüstet");
            Assert.AreEqual(0, Sandbox.TopUpUnits(army, kinds, 30));
        }

        [Test]
        public void Sandbox_RespectsUnitLimit()
        {
            var army = new Army<Variant, Item>();
            var added = Sandbox.TopUpUnits(army, new[] { (new Variant(), Rarity.Common) }, 100, maxUnits: 40);
            Assert.AreEqual(40, added);
        }

        [Test]
        public void Sandbox_AllContentFitsIntoSaveLimit()
        {
            var kinds = All<UnitVariantDefinition>().Sum(v => RarityUtil.All.Count(v.HasRarity));
            Assert.LessOrEqual(kinds * Sandbox.DefaultTarget + 100, ArmySave.MaxUnits, "Sandbox-Armee passt in den Spielstand");
        }

        // ---------- Sortierung ----------

        private static List<ItemDefinition> Items => All<ItemDefinition>();

        [Test]
        public void Sort_ByRarity_HighestFirst()
        {
            var list = Items;
            ItemSorting.Sort(list, ItemSortMode.Rarity);
            for (var i = 1; i < list.Count; i++) Assert.GreaterOrEqual(list[i - 1].Rarity, list[i].Rarity);
        }

        [Test]
        public void Sort_ByDamage_WeaponsFirst_StrongestFirst()
        {
            var list = Items;
            ItemSorting.Sort(list, ItemSortMode.Damage);
            var weapons = list.TakeWhile(i => i.IsWeapon).ToList();
            Assert.AreEqual(list.Count(i => i.IsWeapon), weapons.Count, "Alle Waffen vor Schild und Rüstung");
            for (var i = 1; i < weapons.Count; i++) Assert.GreaterOrEqual(weapons[i - 1].Weapon.baseDamage, weapons[i].Weapon.baseDamage);
        }

        [Test]
        public void Sort_BySpeed_FastestFirst()
        {
            var list = Items;
            ItemSorting.Sort(list, ItemSortMode.Speed);
            var weapons = list.Where(i => i.IsWeapon).ToList();
            for (var i = 1; i < weapons.Count; i++)
                Assert.LessOrEqual(ItemSorting.AttackTicks(weapons[i - 1].Weapon), ItemSorting.AttackTicks(weapons[i].Weapon));
            Assert.AreEqual("dagger_common", weapons[0].Id, "Der Dolch ist am schnellsten");
        }

        [Test]
        public void Sort_ByType_GroupsCategories_AndByPower()
        {
            var list = Items;
            ItemSorting.Sort(list, ItemSortMode.Type);
            for (var i = 1; i < list.Count; i++) Assert.LessOrEqual(list[i - 1].Category, list[i].Category);
            ItemSorting.Sort(list, ItemSortMode.Power);
            for (var i = 1; i < list.Count; i++) Assert.GreaterOrEqual(ItemSorting.Power(list[i - 1]), ItemSorting.Power(list[i]));
        }

        [Test]
        public void EveryItem_HasACategory_MatchingItsSlot()
        {
            foreach (var item in Items)
            {
                Assert.AreNotEqual(ItemCategory.Other, item.Category, item.name);
                if (item.Slot == EquipmentSlot.Shield) Assert.AreEqual(ItemCategory.Shield, item.Category, item.name);
                if (item.Slot == EquipmentSlot.Armor)
                    Assert.That(item.Category, Is.EqualTo(ItemCategory.LightArmor).Or.EqualTo(ItemCategory.MediumArmor).Or.EqualTo(ItemCategory.HeavyArmor), item.name);
            }
        }

        // ---------- Rassen ----------

        private static UnitVariantDefinition V(string id) => All<UnitVariantDefinition>().Single(v => v.Id == id);

        [Test]
        public void Races_SixRaces_AllValid()
        {
            var races = All<RaceDefinition>();
            CollectionAssert.IsSubsetOf(new[] { "human", "elf", "orc", "undead", "angel", "demon" }, races.Select(r => r.Id).ToList());
            foreach (var r in races) CollectionAssert.IsEmpty(r.Validate(), r.name);
            foreach (var v in All<UnitVariantDefinition>()) CollectionAssert.IsEmpty(v.Validate(), v.name);
        }

        [Test]
        public void Variants_ExistFromBaseRarityToMythic_AndGetStronger()
        {
            foreach (var v in All<UnitVariantDefinition>())
            {
                Assert.IsFalse(v.BaseRarity > Rarity.Common && v.HasRarity(v.BaseRarity - 1), $"{v.name}: nicht unter der Grund-Seltenheit");
                Attributes? previous = null;
                for (var r = v.BaseRarity; r <= Rarity.Mythic; r++)
                {
                    Assert.IsTrue(v.TryGetAttributes(r, out var a), $"{v.name} {r}");
                    if (previous is Attributes p)
                        Assert.Greater(a.strength + a.intelligence + a.resilience + a.dexterity,
                            p.strength + p.intelligence + p.resilience + p.dexterity, $"{v.name} {r}");
                    previous = a;
                }
                Assert.IsNotNull(v.FieldSprite, v.name);
                Assert.IsTrue(v.FieldSprite.texture.isReadable, $"{v.name}: Bild muss lesbar sein (Ausrüstung wird darübergelegt)");
                Assert.AreEqual(16, (int)v.FieldSprite.rect.width, v.name);
                Assert.AreEqual(24, (int)v.FieldSprite.rect.height, v.name);
            }
        }

        [Test]
        public void Races_HaveTheirOwnStrengths()
        {
            V("standard_human").TryGetAttributes(Rarity.Common, out var human);
            V("wood_elf").TryGetAttributes(Rarity.Common, out var elf);
            V("goblin").TryGetAttributes(Rarity.Common, out var goblin);
            V("skeleton").TryGetAttributes(Rarity.Common, out var skeleton);
            V("orc").TryGetAttributes(Rarity.Uncommon, out var orc);
            V("standard_human").TryGetAttributes(Rarity.Uncommon, out var human2);
            V("hell_warrior").TryGetAttributes(Rarity.Uncommon, out var demon);
            V("heaven_guard").TryGetAttributes(Rarity.Uncommon, out var angel);

            Assert.Greater(elf.dexterity, human.dexterity, "Elfen sind die besseren Schützen");
            Assert.Less(elf.resilience, human.resilience, "… aber zerbrechlicher");
            Assert.Greater(goblin.dexterity, human.dexterity, "Goblins sind flink");
            Assert.Less(goblin.strength, human.strength, "… aber schwach");
            Assert.Greater(skeleton.strength, human.strength);
            Assert.Less(skeleton.dexterity, human.dexterity);
            Assert.Greater(orc.strength, human2.strength, "Orks sind stärker als Menschen gleicher Seltenheit");
            Assert.Greater(demon.strength, angel.strength);
            Assert.Greater(angel.intelligence, demon.intelligence);
        }

        [Test]
        public void AngelsAndDemons_CostMoreLeadership()
        {
            var rules = AssetDatabase.LoadAssetAtPath<LeadershipRulesDefinition>("Assets/_Project/Data/Rules/Rules_Leadership.asset").ToRules();
            var human = V("standard_human");
            foreach (var id in new[] { "heaven_guard", "hell_warrior" })
            {
                var v = V(id);
                Assert.AreEqual(Rarity.Uncommon, v.BaseRarity, id);
                Assert.Greater(v.LeadershipCost(rules, Rarity.Uncommon), human.LeadershipCost(rules, Rarity.Uncommon), id);
            }
        }

        [Test]
        public void Levels_FiveLevels()
        {
            Assert.GreaterOrEqual(All<LevelDefinition>("Assets/_Project/Data/Levels").Count, 5);
        }
    }
}
