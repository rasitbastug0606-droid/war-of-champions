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
    /// <summary>CP-17: Lang- und Kurzwaffen, Zweihänder ohne Schild, Reiter (Tempo, Ansturm, Speere gegen Reiter).</summary>
    public class ContentCp17Tests
    {
        private static FormationLayout L => FormationLayout.Default;

        private class Item : IItemStats
        {
            public EquipmentSlot Slot { get; set; }
            public bool IsTwoHandedWeapon => Weapon.twoHanded;
            public Attributes BonusAttributes { get; set; }
            public WeaponStats Weapon { get; set; }
            public IReadOnlyList<ElementResistance> Resistances { get; set; } = new ElementResistance[0];
            public int ExtraMoveTicks { get; set; }
            public int MountSpeed { get; set; }
        }

        private static CombatProfile Unit(WeaponStats weapon, int mountSpeed = -1, int extraMove = 0)
        {
            var l = new Loadout<Item>();
            l.Equip(new Item { Slot = EquipmentSlot.Weapon, Weapon = weapon });
            if (mountSpeed >= 0) l.Equip(new Item { Slot = EquipmentSlot.Mount, MountSpeed = mountSpeed, ExtraMoveTicks = extraMove });
            return CombatProfile.Build(new Attributes(10, 10, 10, 10), null, l);
        }

        private static WeaponStats Sword => new WeaponStats { attackKind = AttackKind.Melee, range = 1, baseDamage = 10 };
        private static WeaponStats Spear => new WeaponStats { attackKind = AttackKind.Melee, range = 1, baseDamage = 10, bonusVsMounted = 50 };
        private static WeaponStats Lance => new WeaponStats { attackKind = AttackKind.Melee, range = 1, baseDamage = 10, chargeBonus = 50 };

        // ---------- Regeln ----------

        [Test]
        public void ReachTwo_MustBeTwoHanded()
        {
            var errors = new List<string>();
            new WeaponStats { attackKind = AttackKind.Melee, range = 2, baseDamage = 5 }.Validate("x", errors);
            Assert.AreEqual(1, errors.Count, "Speer mit Reichweite 2 und Schild ist nicht erlaubt");
            errors.Clear();
            new WeaponStats { attackKind = AttackKind.Melee, range = 2, baseDamage = 5, twoHanded = true }.Validate("x", errors);
            new WeaponStats { attackKind = AttackKind.Ranged, range = 4, baseDamage = 5 }.Validate("x", errors);
            CollectionAssert.IsEmpty(errors, "Wurfwaffen dürfen einhändig weit treffen");
        }

        [Test]
        public void Mount_MakesRider_AndFaster()
        {
            var rules = BattleRules.Default;
            var foot = Unit(Sword);
            var rider = Unit(Sword, mountSpeed: 2);
            Assert.IsFalse(foot.IsMounted);
            Assert.IsTrue(rider.IsMounted);
            Assert.AreEqual(rules.TicksPerCell, foot.MoveTicks(rules));
            Assert.AreEqual(rules.TicksPerCell - 2, rider.MoveTicks(rules));
            Assert.AreEqual(rules.MinTicksPerCell, Unit(Sword, mountSpeed: 50).MoveTicks(rules), "nie schneller als das Minimum");
        }

        [Test]
        public void Spear_HitsRidersHarder_NotFootSoldiers()
        {
            var battle = new Battle(L, new BattleUnitSetup[0]);
            var foot = Unit(Sword);
            var rider = Unit(Sword, mountSpeed: 2);
            var spear = Unit(Spear);
            Assert.AreEqual(battle.DamageOf(spear, foot), battle.DamageOf(Unit(Sword), foot), "gegen Fußsoldaten wie ein Schwert");
            Assert.Greater(battle.DamageOf(spear, rider), battle.DamageOf(Unit(Sword), rider));
            // 10 + 10/2 = 15, × 1,5 = 22, − 10/4 = 20
            Assert.AreEqual(20, battle.DamageOf(spear, rider));
        }

        [Test]
        public void Charge_OnlyForRiders_AfterMoving_LanceHitsHarder()
        {
            var battle = new Battle(L, new BattleUnitSetup[0]);
            var target = Unit(Sword);
            var rider = Unit(Sword, mountSpeed: 2);
            var lancer = Unit(Lance, mountSpeed: 2);
            Assert.AreEqual(battle.DamageOf(rider, target) , 15 - 2);
            Assert.AreEqual(22 - 2, battle.DamageOf(rider, target, charge: true), "Ansturm ×1,5");
            Assert.AreEqual(30 - 2, battle.DamageOf(lancer, target, charge: true), "Lanze: Ansturm ×2");
        }

        [Test]
        public void Rider_ChargesOnce_ThenFightsNormally()
        {
            var rules = new BattleRules { BaseHealth = 100000, MaxTicks = 3000 };
            var setup = new[]
            {
                new BattleUnitSetup(1, Side.Player, L.CellsOfBlock(Side.Player, 0).First(), Unit(Sword, mountSpeed: 2)),
                new BattleUnitSetup(2, Side.Enemy, L.CellsOfBlock(Side.Enemy, 0).First(), Unit(new WeaponStats { attackKind = AttackKind.Melee, range = 1, baseDamage = 0 })),
            };
            var battle = new Battle(L, setup, rules);
            for (var i = 0; i < 400; i++) battle.Step();
            var attacks = battle.Events.Where(e => e.Type == BattleEventType.Attack && e.UnitId == 1).ToList();
            Assert.Greater(attacks.Count, 5);
            Assert.AreEqual(HitKind.Charge, attacks.First(a => a.Hit != HitKind.Miss && a.Hit != HitKind.Critical).Hit, "erster Schlag nach dem Laufen = Ansturm");
            Assert.AreEqual(1, attacks.Count(a => a.Hit == HitKind.Charge), "danach kein Ansturm, solange er nicht läuft");
        }

        [Test]
        public void FootSoldier_NeverCharges()
        {
            var rules = new BattleRules { BaseHealth = 100000, MaxTicks = 3000 };
            var setup = new[]
            {
                new BattleUnitSetup(1, Side.Player, L.CellsOfBlock(Side.Player, 0).First(), Unit(Sword)),
                new BattleUnitSetup(2, Side.Enemy, L.CellsOfBlock(Side.Enemy, 0).First(), Unit(Sword)),
            };
            var battle = new Battle(L, setup, rules);
            for (var i = 0; i < 400; i++) battle.Step();
            Assert.AreEqual(0, battle.Events.Count(e => e.Hit == HitKind.Charge));
        }

        // ---------- Spieldaten ----------

        private static List<ItemDefinition> AllItems =>
            AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_Project/Data" })
                .Select(g => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToList();

        private static ItemDefinition I(string id) => AllItems.Single(i => i.Id == id);

        [Test]
        public void LongWeapons_AreTwoHanded_ShortOnesAllowShield()
        {
            foreach (var w in AllItems.Where(i => i.IsWeapon && i.Weapon.attackKind == AttackKind.Melee && i.Weapon.range > 1))
                Assert.IsTrue(w.IsTwoHandedWeapon, $"{w.name}: Langwaffe muss zweihändig sein");
            Assert.IsTrue(I("longsword_uncommon").IsTwoHandedWeapon, "Langschwert ohne Schild (Rasit)");
            Assert.IsTrue(I("great_axe_rare").IsTwoHandedWeapon);
            Assert.IsFalse(I("short_sword_common").IsTwoHandedWeapon);
            Assert.IsFalse(I("spear_common").IsTwoHandedWeapon, "Kurzspeer mit Schild");
            Assert.AreEqual(1, I("spear_common").Weapon.range);
            Assert.AreEqual(2, I("long_spear_common").Weapon.range);
            Assert.AreEqual(AttackKind.Ranged, I("javelin_common").Weapon.attackKind, "Wurfspeer ist eine Fernwaffe");
            Assert.Greater(I("longsword_uncommon").Weapon.baseDamage, I("sword_common").Weapon.baseDamage, "Zweihänder treffen härter");
        }

        [Test]
        public void SpearsAndLances_AreGoodAgainstRiders()
        {
            foreach (var w in AllItems.Where(i => i.IsWeapon && i.Category == ItemCategory.Polearm))
                Assert.Greater(w.Weapon.bonusVsMounted, 0, w.name);
            Assert.Greater(I("pike_very_rare").Weapon.bonusVsMounted, I("spear_common").Weapon.bonusVsMounted);
            Assert.Greater(I("lance_rare").Weapon.chargeBonus, 0);
            Assert.AreEqual(0, I("sword_common").Weapon.bonusVsMounted);
        }

        [Test]
        public void Mounts_FromHorseToGriffin()
        {
            var mounts = AllItems.Where(i => i.IsMount).ToList();
            CollectionAssert.IsSubsetOf(new[] { "mount_horse_common", "mount_skeleton_horse_rare", "mount_unicorn_epic", "mount_pegasus_legendary", "mount_hell_horse_legendary", "mount_griffin_mythic" },
                mounts.Select(m => m.Id).ToList());
            foreach (var m in mounts)
            {
                Assert.Greater(m.MountSpeed, 0, m.name);
                Assert.AreEqual(ItemCategory.Mount, m.Category, m.name);
                CollectionAssert.IsEmpty(m.Validate(), m.name);
                Assert.IsNotNull(m.FieldLayer, m.name);
                Assert.IsTrue(m.FieldLayer.texture.isReadable, m.name);
            }
            Assert.AreEqual(0, I("sword_common").MountSpeed, "nur Reittiere machen schneller");
        }

        [Test]
        public void Riders_CostOneMoreLeadership()
        {
            var rules = AssetDatabase.LoadAssetAtPath<LeadershipRulesDefinition>("Assets/_Project/Data/Rules/Rules_Leadership.asset").ToRules();
            var human = AssetDatabase.LoadAssetAtPath<UnitVariantDefinition>("Assets/_Project/Data/Humans/Variant_StandardHuman.asset");
            var foot = human.LeadershipCost(rules, Rarity.Common, ItemDefinition.SizeOf(new[] { I("sword_common") }));
            var rider = human.LeadershipCost(rules, Rarity.Common, ItemDefinition.SizeOf(new[] { I("sword_common"), I("mount_horse_common") }));
            Assert.AreEqual(foot + 1, rider);
        }

        [Test]
        public void RiderSprite_IsTaller_RiderSitsOnTop()
        {
            var human = AssetDatabase.LoadAssetAtPath<UnitVariantDefinition>("Assets/_Project/Data/Humans/Variant_StandardHuman.asset");
            var pixels = UnitSpriteComposer.ComposePixels(human.FieldSprite, new[] { I("mount_horse_common") }, out var w, out var h);
            Assert.IsNotNull(pixels);
            Assert.AreEqual(16, w);
            Assert.AreEqual(24 + UnitSpriteComposer.MountLift, h);
            Assert.IsTrue(pixels.Skip((h - 3) * w).Any(p => p.a > 0), "Kopf des Reiters ganz oben");
            Assert.IsTrue(pixels.Take(w).Any(p => p.a > 0), "Hufe auf der Fußlinie");
        }

        [Test]
        public void CavalryLevels_ExistAndUseRiders()
        {
            var levels = AssetDatabase.FindAssets("t:LevelDefinition", new[] { "Assets/_Project/Data/Levels" })
                .Select(g => AssetDatabase.LoadAssetAtPath<LevelDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToList();
            Assert.GreaterOrEqual(levels.Count, 7);
            var cavalry = levels.Where(l => l.Squads.Any(s => s.items.Any(i => i != null && i.IsMount))).ToList();
            Assert.GreaterOrEqual(cavalry.Count, 2);
        }

        [Test]
        public void Factor_And_Facts_ShowRiderInfo()
        {
            StringAssert.Contains("Reiter", ArmyText.ItemFacts(I("mount_horse_common")));
            StringAssert.Contains("gegen Reiter", ArmyText.ItemFacts(I("pike_very_rare")));
        }
    }
}
