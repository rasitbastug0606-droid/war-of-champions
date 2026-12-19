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
    /// <summary>CP-18: Reittier passt zur Rasse (Bonus/Malus), Unterkategorien im Inventar, Lernlevel und Level leicht → schwer.</summary>
    public class ContentCp18Tests
    {
        private static FormationLayout L => FormationLayout.Default;

        private static List<T> All<T>(string folder) where T : UnityEngine.Object =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder })
                .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g))).ToList();

        private static List<ItemDefinition> Items => All<ItemDefinition>("Assets/_Project/Data");
        private static ItemDefinition I(string id) => Items.Single(i => i.Id == id);
        private static UnitVariantDefinition V(string id) => All<UnitVariantDefinition>("Assets/_Project/Data").Single(v => v.Id == id);
        private static List<RaceDefinition> Races => All<RaceDefinition>("Assets/_Project/Data");
        private static List<LevelDefinition> Levels => All<LevelDefinition>("Assets/_Project/Data/Levels").OrderBy(l => AssetDatabase.GetAssetPath(l)).ToList();

        private static Attributes Net(ItemDefinition mount, RaceDefinition race) => mount.BonusAttributes + mount.FitFor(race);

        // ---------- Reittiere ----------

        [Test]
        public void BadMount_GivesMalusInsteadOfBonus()
        {
            // Rasit: „wenn ein Ork ein normales Pferd reitet, ein Debuff … Engel auf untotem oder dämonischem Pferd … Debuffs statt Buffs“.
            var races = Races;
            var checkedBad = 0;
            foreach (var mount in Items.Where(i => i.IsMount))
                foreach (var race in races)
                {
                    var score = mount.FitScore(race);
                    if (score >= 0) continue;
                    var n = Net(mount, race);
                    Assert.LessOrEqual(n.strength, 0, $"{mount.name} / {race.Id}");
                    Assert.LessOrEqual(n.intelligence, 0, $"{mount.name} / {race.Id}");
                    Assert.LessOrEqual(n.resilience, 0, $"{mount.name} / {race.Id}");
                    Assert.LessOrEqual(n.dexterity, 0, $"{mount.name} / {race.Id}");
                    Assert.Less(n.strength + n.intelligence + n.resilience + n.dexterity, 0, $"{mount.name} / {race.Id}: echter Malus");
                    checkedBad++;
                }
            Assert.GreaterOrEqual(checkedBad, 15);
        }

        [Test]
        public void Examples_OrcOnHorse_AngelOnHellHorse_UndeadOnSkeletonHorse()
        {
            var race = Races.ToDictionary(r => r.Id);
            Assert.Less(I("mount_horse_common").FitScore(race["orc"]), 0, "Ork auf Pferd");
            Assert.Greater(I("mount_warg_uncommon").FitScore(race["orc"]), 0, "Ork auf Warg");
            Assert.Less(I("mount_hell_horse_legendary").FitScore(race["angel"]), 0, "Engel auf Höllenross");
            Assert.Less(I("mount_skeleton_horse_rare").FitScore(race["angel"]), 0, "Engel auf Skelettpferd");
            Assert.Greater(I("mount_skeleton_horse_rare").FitScore(race["undead"]), 0, "Untoter auf Skelettpferd");
            Assert.Greater(I("mount_pegasus_legendary").FitScore(race["angel"]), 0, "Engel auf Pegasus");
            Assert.Greater(I("mount_hell_horse_legendary").FitScore(race["demon"]), 0, "Dämon auf Höllenross");
            // Jede Rasse hat mindestens ein Reittier, das gut passt.
            foreach (var r in Races)
                Assert.IsTrue(Items.Where(i => i.IsMount).Any(m => m.FitScore(r) > 0), $"{r.Id}: kein passendes Reittier");
        }

        [Test]
        public void Fit_ChangesCombatValues_AndNeverGoesNegative()
        {
            var orc = V("orc");
            var human = V("standard_human");
            var horse = I("mount_horse_common");
            var orcFoot = ArmyText.Profile(orc, Rarity.Uncommon, new ItemDefinition[0]);
            var orcRider = ArmyText.Profile(orc, Rarity.Uncommon, new[] { horse });
            var humanFoot = ArmyText.Profile(human, Rarity.Uncommon, new ItemDefinition[0]);
            var humanRider = ArmyText.Profile(human, Rarity.Uncommon, new[] { horse });
            Assert.Less(orcRider.Attributes.dexterity, orcFoot.Attributes.dexterity, "Ork auf Pferd: weniger Geschick");
            Assert.Greater(humanRider.Attributes.resilience, humanFoot.Attributes.resilience, "Mensch auf Pferd: mehr Widerstand");
            Assert.Less(orcRider.MoveTicks(BattleRules.Default), orcFoot.MoveTicks(BattleRules.Default), "schneller bleibt er trotzdem");

            foreach (var v in All<UnitVariantDefinition>("Assets/_Project/Data"))
                foreach (var m in Items.Where(i => i.IsMount))
                {
                    var a = ArmyText.Profile(v, v.BaseRarity, new[] { m }).Attributes;
                    Assert.IsTrue(a.strength >= 0 && a.intelligence >= 0 && a.resilience >= 0 && a.dexterity >= 0, $"{v.name} auf {m.name}");
                }
        }

        [Test]
        public void FitText_ShowsWhatReallyApplies()
        {
            var orc = Races.Single(r => r.Id == "orc");
            var text = ArmyText.FitText(I("mount_horse_common"), orc);
            StringAssert.Contains("passt schlecht", text);
            StringAssert.Contains("−", text);
            StringAssert.Contains("passt gut", ArmyText.FitText(I("mount_warg_uncommon"), orc));
            Assert.AreEqual("", ArmyText.FitText(I("sword_common"), orc), "Waffen passen immer");
        }

        // ---------- Inventar-Unterkategorien ----------

        [Test]
        public void SubTabs_SplitWeaponsAndArmor()
        {
            Assert.AreEqual(new[] { "Alle", "Nah", "Fern", "2 Hände", "1 Hand" }, ArmyScreen.SubTabs(EquipmentSlot.Weapon));
            Assert.IsNull(ArmyScreen.SubTabs(null));
            var weapons = Items.Where(i => i.IsWeapon).ToList();
            var melee = weapons.Where(i => ArmyScreen.SubMatch(i, EquipmentSlot.Weapon, 1, null)).ToList();
            var ranged = weapons.Where(i => ArmyScreen.SubMatch(i, EquipmentSlot.Weapon, 2, null)).ToList();
            Assert.AreEqual(weapons.Count, melee.Count + ranged.Count, "jede Waffe ist Nah- oder Fernkampf");
            CollectionAssert.Contains(ranged, I("javelin_common"));
            CollectionAssert.Contains(melee, I("pike_very_rare"));
            Assert.IsTrue(ArmyScreen.SubMatch(I("pike_very_rare"), EquipmentSlot.Weapon, 3, null), "Pike = Zweihand");
            Assert.IsTrue(ArmyScreen.SubMatch(I("short_sword_common"), EquipmentSlot.Weapon, 4, null), "Kurzschwert = Einhand");
            var armor = Items.Where(i => i.Slot == EquipmentSlot.Armor).ToList();
            Assert.AreEqual(armor.Count, Enumerable.Range(1, 3).Sum(s => armor.Count(a => ArmyScreen.SubMatch(a, EquipmentSlot.Armor, s, null))),
                "jede Rüstung ist leicht, mittel oder schwer");
            var orc = Races.Single(r => r.Id == "orc");
            Assert.IsTrue(ArmyScreen.SubMatch(I("mount_warg_uncommon"), EquipmentSlot.Mount, 1, orc));
            Assert.IsFalse(ArmyScreen.SubMatch(I("mount_horse_common"), EquipmentSlot.Mount, 1, orc));
        }

        [Test]
        public void StatIcons_AllDrawn()
        {
            foreach (StatIcons.Kind k in System.Enum.GetValues(typeof(StatIcons.Kind)))
            {
                var s = StatIcons.Get(k);
                Assert.IsNotNull(s, k.ToString());
                Assert.AreEqual(9, s.texture.width, k.ToString());
            }
        }

        [Test]
        public void AutoPlace_ShieldsFront_RangedBack()
        {
            var human = V("standard_human");
            var shield = ArmyText.Profile(human, Rarity.Common, new[] { I("sword_common"), I("shield_common") });
            var sword = ArmyText.Profile(human, Rarity.Common, new[] { I("great_axe_rare") });
            var spear = ArmyText.Profile(human, Rarity.Common, new[] { I("long_spear_common") });
            var bow = ArmyText.Profile(human, Rarity.Common, new[] { I("bow_common") });
            var longbow = ArmyText.Profile(human, Rarity.Common, new[] { I("longbow_uncommon") });
            var ranks = new[] { shield, sword, spear, bow, longbow }.Select(FormationScreen.RoleRank).ToList();
            CollectionAssert.IsOrdered(ranks, "vorne Schild, dann Nahkampf, Langspeer, Bogen, Langbogen");
            Assert.Greater(FormationScreen.Value(sword, 1), FormationScreen.Value(sword, 2), "teure Figuren lohnen sich weniger pro Führung");
        }

        [Test]
        public void NoCritsAndNoMisses_ForNow()
        {
            // Rasit 19.12.2026: „keine Krits erstmal, zu schwer zu balancen für den Anfang“.
            var rules = BattleRules.Default;
            Assert.IsFalse(rules.CritsAndMisses);
            var dagger = ArmyText.Profile(V("standard_human"), Rarity.Mythic, new[] { I("dagger_common") });
            Assert.AreEqual(0, dagger.CritChance(rules));
            Assert.AreEqual(100, new Battle(L, new BattleUnitSetup[0]).HitChance(dagger, dagger));
            StringAssert.DoesNotContain("Krit", ArmyText.Stats(dagger));
            StringAssert.DoesNotContain("Krit", ArmyText.ItemFacts(I("dagger_common")));
        }

        // ---------- Level ----------

        [Test]
        public void FirstLevel_IsTutorial_WithTips()
        {
            var levels = Levels;
            Assert.GreaterOrEqual(levels.Count, 11, "Lernlevel + 10 Level");
            Assert.IsTrue(levels[0].IsTutorial);
            Assert.AreEqual(1, levels.Count(l => l.IsTutorial));
            foreach (var l in levels) Assert.IsFalse(string.IsNullOrEmpty(l.Tip), $"{l.name}: Tipp fehlt");
            Assert.AreEqual("Lernlevel", MenuScreen.LevelTitle(levels, 0));
            Assert.AreEqual("Level 1", MenuScreen.LevelTitle(levels, 1));
            Assert.AreEqual("Level 10", MenuScreen.LevelTitle(levels, 10));
            Assert.LessOrEqual(levels[0].UnitCount, 8, "Lernlevel ist klein");
        }

        /// <summary>Rasit: Level werden immer schwerer. Geprüft im echten Kampf: Level N+1 als Armee schlägt Level N.</summary>
        [Test]
        public void EachLevel_BeatsThePreviousOne()
        {
            var levels = Levels;
            var failures = new List<string>();
            for (var i = 0; i + 1 < levels.Count; i++)
            {
                var outcome = Fight(levels[i + 1], levels[i]);
                if (outcome != BattleOutcome.PlayerWins) failures.Add($"{levels[i + 1].name} gegen {levels[i].name}: {outcome}");
            }
            CollectionAssert.IsEmpty(failures);
        }

        private static BattleOutcome Fight(LevelDefinition harder, LevelDefinition easier)
        {
            var setup = new List<BattleUnitSetup>();
            var id = 1;
            var raceOf = new Dictionary<int, string>(); // CP-19: Synergien gelten auch für Level
            void Add(LevelDefinition level, Side side)
            {
                foreach (var (cell, squad) in level.Placements(L, side))
                {
                    var s = level.Squads[squad];
                    raceOf[id] = s.variant.Race != null ? s.variant.Race.Id : null;
                    setup.Add(new BattleUnitSetup(id++, side, cell, ArmyText.Profile(s.variant, s.rarity, s.items)));
                }
            }
            Add(harder, Side.Player);
            Add(easier, Side.Enemy);
            var boosted = SynergyRules.Default.Apply(setup, i => raceOf[i]);
            return new Battle(L, boosted).RunToEnd();
        }
    }
}
