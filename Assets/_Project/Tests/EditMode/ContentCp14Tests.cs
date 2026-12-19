using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using WarOfChampions.Core;
using WarOfChampions.Core.Army;
using WarOfChampions.Core.Battlefield;
using WarOfChampions.Core.Combat;
using WarOfChampions.Data;
using WarOfChampions.Game;

namespace WarOfChampions.Tests
{
    /// <summary>
    /// CP-14: Mehr Inhalt. Menschen in 7 Seltenheiten, neue Waffen mit logischen Unterschieden
    /// (Speer reicht 2 Felder, Langbogen weiter als Kurzbogen, Tempo je Waffe, schwere Rüstung langsamer), zwei Level.
    /// </summary>
    public class ContentCp14Tests
    {
        private static FormationLayout L => FormationLayout.Default;
        private const string Humans = "Assets/_Project/Data/Humans/";

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, $"{path} fehlt. Menü: War of Champions > Menschen-Inhalte anlegen.");
            return asset;
        }

        private static ItemDefinition Item(string file) => Load<ItemDefinition>(Humans + file);
        private static UnitVariantDefinition Human => Load<UnitVariantDefinition>(Humans + "Variant_StandardHuman.asset");

        private static List<T> All<T>(string folder) where T : UnityEngine.Object =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder })
                .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g))).ToList();

        // ---------- Testfiguren ohne Assets ----------

        private class Gear : IItemStats
        {
            public EquipmentSlot Slot { get; set; }
            public bool IsTwoHandedWeapon => Weapon.twoHanded;
            public Attributes BonusAttributes { get; set; }
            public WeaponStats Weapon { get; set; }
            public IReadOnlyList<ElementResistance> Resistances { get; set; } = new ElementResistance[0];
            public int ExtraMoveTicks { get; set; }
        }

        private static readonly Attributes Base = new Attributes(10, 10, 10, 10);

        private static CombatProfile With(params Gear[] gear)
        {
            var l = new Loadout<Gear>();
            foreach (var g in gear) Assert.AreEqual(EquipResult.Ok, l.Equip(g));
            return CombatProfile.Build(Base, null, l);
        }

        private static Gear Weapon(WeaponStats w) => new Gear { Slot = EquipmentSlot.Weapon, Weapon = w };

        private static CombatProfile Sword => With(Weapon(new WeaponStats { attackKind = AttackKind.Melee, range = 1, baseDamage = 6 }));
        private static CombatProfile Spear => With(Weapon(new WeaponStats { attackKind = AttackKind.Melee, range = 2, baseDamage = 5 }));

        /// <summary>Ein Gegner, der lange steht (sehr viel RES = viele Lebenspunkte, kaum Schaden).</summary>
        private static CombatProfile Wall => CombatProfile.Build(new Attributes(1, 0, 400, 0), null, new Loadout<Gear>());

        private static int Front => L.RowsPerSide - 1; // vorderste Reihe des Spielers

        // ---------- Speer ----------

        [Test]
        public void Spear_HitsFromSecondRow_BehindOwnSwordsman()
        {
            var battle = new Battle(L, new[]
            {
                new BattleUnitSetup(1, Side.Player, new CellCoord(Front, 2), Sword),
                new BattleUnitSetup(2, Side.Player, new CellCoord(Front - 1, 2), Spear),
                new BattleUnitSetup(3, Side.Enemy, new CellCoord(Front + 1, 2), Wall),
            });
            for (var i = 0; i < 3; i++) battle.Step();

            Assert.IsTrue(battle.Events.Any(e => e.Type == BattleEventType.Attack && e.UnitId == 2 && e.TargetId == 3),
                "Der Speer schlägt über den eigenen Schwertkämpfer hinweg zu.");
            Assert.AreEqual(new CellCoord(Front - 1, 2), battle.Find(2).Cell, "Der Speerträger bleibt in der zweiten Reihe.");
        }

        [Test]
        public void Sword_CannotHitFromSecondRow()
        {
            var battle = new Battle(L, new[]
            {
                new BattleUnitSetup(1, Side.Player, new CellCoord(Front, 2), Sword),
                new BattleUnitSetup(2, Side.Player, new CellCoord(Front - 1, 2), Sword),
                new BattleUnitSetup(3, Side.Enemy, new CellCoord(Front + 1, 2), Wall),
            });
            battle.Step();
            Assert.IsFalse(battle.Events.Any(e => e.Type == BattleEventType.Attack && e.UnitId == 2),
                "Ein Schwert reicht nur 1 Feld.");
        }

        [Test]
        public void Weapon_MeleeReachTwoIsAllowed_ThreeIsNot()
        {
            var errors = new List<string>();
            new WeaponStats { attackKind = AttackKind.Melee, range = 2, baseDamage = 5, twoHanded = true }.Validate("Speer", errors);
            Assert.IsEmpty(errors);
            new WeaponStats { attackKind = AttackKind.Melee, range = 3, baseDamage = 5, twoHanded = true }.Validate("Zu lang", errors);
            new WeaponStats { attackKind = AttackKind.Melee, range = 1, baseDamage = 5, attackTicks = -1 }.Validate("Tempo", errors);
            Assert.AreEqual(2, errors.Count);
        }

        // ---------- Tempo ----------

        [Test]
        public void FastWeapon_AttacksMoreOftenThanSlowWeapon()
        {
            var dagger = With(Weapon(new WeaponStats { attackKind = AttackKind.Melee, range = 1, baseDamage = 3, attackTicks = 6 }));
            var axe = With(Weapon(new WeaponStats { attackKind = AttackKind.Melee, range = 1, baseDamage = 16, attackTicks = 16, twoHanded = true }));
            var battle = new Battle(L, new[]
            {
                new BattleUnitSetup(1, Side.Player, new CellCoord(Front, 1), dagger),
                new BattleUnitSetup(2, Side.Player, new CellCoord(Front, 4), axe),
                new BattleUnitSetup(3, Side.Enemy, new CellCoord(Front + 1, 1), Wall),
                new BattleUnitSetup(4, Side.Enemy, new CellCoord(Front + 1, 4), Wall),
            });
            for (var i = 0; i < 48; i++) battle.Step();
            int Count(int id) => battle.Events.Count(e => e.Type == BattleEventType.Attack && e.UnitId == id);
            Assert.AreEqual(8, Count(1), "Dolch: alle 6 Ticks");
            Assert.AreEqual(3, Count(2), "Streitaxt: alle 16 Ticks");
        }

        [Test]
        public void HeavyArmor_WalksSlower()
        {
            var light = Sword;
            var heavy = With(Weapon(new WeaponStats { attackKind = AttackKind.Melee, range = 1, baseDamage = 6 }),
                new Gear { Slot = EquipmentSlot.Armor, BonusAttributes = new Attributes(0, 0, 13, 0), ExtraMoveTicks = 3 });
            Assert.AreEqual(3, heavy.ExtraMoveTicks);
            Assert.AreEqual(BattleRules.Default.TicksPerCell + 3, heavy.MoveTicks(BattleRules.Default));

            var battle = new Battle(L, new[]
            {
                new BattleUnitSetup(1, Side.Player, new CellCoord(0, 0), light),
                new BattleUnitSetup(2, Side.Player, new CellCoord(0, 5), heavy),
                new BattleUnitSetup(3, Side.Enemy, new CellCoord(L.TotalRows - 1, 2), Wall),
            });
            for (var i = 0; i < 40; i++) battle.Step();
            int Moves(int id) => battle.Events.Count(e => e.Type == BattleEventType.Move && e.UnitId == id);
            Assert.Greater(Moves(1), Moves(2), "Mit Plattenrüstung kommt man in derselben Zeit weniger weit.");
        }

        // ---------- Echte Gegenstände ----------

        [Test]
        public void AllItems_AreValid_AndIdsUnique()
        {
            var items = All<ItemDefinition>("Assets/_Project/Data");
            Assert.GreaterOrEqual(items.Count, 37);
            foreach (var item in items) CollectionAssert.IsEmpty(item.Validate(), item.name);
            Assert.AreEqual(items.Count, items.Select(i => i.Id).Distinct().Count(), "Jede ID nur einmal");
        }

        [Test]
        public void Items_CoverEveryRarity()
        {
            var rarities = All<ItemDefinition>("Assets/_Project/Data").Select(i => i.Rarity).Distinct().ToList();
            foreach (var r in RarityUtil.All) CollectionAssert.Contains(rarities, r, RarityUtil.GermanName(r));
        }

        [Test]
        public void Bows_LongbowReachesFarther_ShortbowShootsFaster()
        {
            var shortBow = Item("Item_Bow_Common.asset").Weapon;
            var longBow = Item("Item_Longbow_Uncommon.asset").Weapon;
            var composite = Item("Item_CompositeBow_Rare.asset").Weapon;
            Assert.Greater(longBow.range, shortBow.range);
            Assert.Less(shortBow.attackTicks, longBow.attackTicks);
            Assert.That(composite.range, Is.GreaterThan(shortBow.range).And.LessThan(longBow.range + 1));
        }

        [Test]
        public void ShortSpearWithShield_ReachesOne_LongPolearmsNeedBothHands()
        {
            // CP-17 (Rasit 19.12.2026): Schildspeere reichen nur 1 Feld, Langwaffen mit Reichweite 2 sind zweihändig.
            var spear = Item("Item_Spear_Common.asset");
            var longSpear = Item("Item_LongSpear_Common.asset");
            var halberd = Item("Item_Halberd_Rare.asset");
            var sword = Item("Item_Sword_Common.asset");
            Assert.AreEqual(1, spear.Weapon.range);
            Assert.IsFalse(spear.IsTwoHandedWeapon);
            Assert.AreEqual(2, longSpear.Weapon.range);
            Assert.IsTrue(longSpear.IsTwoHandedWeapon);
            Assert.AreEqual(2, halberd.Weapon.range);
            Assert.AreEqual(1, sword.Weapon.range);
            Assert.IsTrue(halberd.IsTwoHandedWeapon);
        }

        [Test]
        public void Crossbow_HitsHardButSlow_DaggerWeakButFast()
        {
            var crossbow = Item("Item_Crossbow_Uncommon.asset").Weapon;
            var bow = Item("Item_Bow_Common.asset").Weapon;
            var dagger = Item("Item_Dagger_Common.asset").Weapon;
            var sword = Item("Item_Sword_Common.asset").Weapon;
            Assert.Greater(crossbow.baseDamage, bow.baseDamage);
            Assert.Greater(crossbow.attackTicks, bow.attackTicks);
            Assert.Less(dagger.baseDamage, sword.baseDamage);
            Assert.Less(dagger.attackTicks, sword.attackTicks);
        }

        [Test]
        public void Armor_HeavierProtectsMore_ButIsSlower()
        {
            var leather = Item("Item_LeatherArmor_Common.asset");
            var chain = Item("Item_Chainmail_Uncommon.asset");
            var plate = Item("Item_PlateArmor_VeryRare.asset");
            Assert.Less(leather.BonusAttributes.resilience, chain.BonusAttributes.resilience);
            Assert.Less(chain.BonusAttributes.resilience, plate.BonusAttributes.resilience);
            Assert.AreEqual(0, leather.ExtraMoveTicks);
            Assert.Less(chain.ExtraMoveTicks, plate.ExtraMoveTicks);
        }

        // ---------- Menschen in 7 Seltenheiten ----------

        [Test]
        public void Human_EveryRarityIsStrongerThanTheOneBelow()
        {
            var rules = BattleRules.Default;
            Attributes? previous = null;
            foreach (var r in RarityUtil.All)
            {
                Assert.IsTrue(Human.TryGetAttributes(r, out var a), RarityUtil.GermanName(r));
                if (previous is Attributes p)
                {
                    Assert.Greater(a.strength, p.strength, r.ToString());
                    Assert.Greater(a.resilience, p.resilience, r.ToString());
                    Assert.Greater(a.dexterity, p.dexterity, r.ToString());
                    Assert.Greater(a.intelligence, p.intelligence, r.ToString());
                }
                previous = a;
            }
            // Gleiche Ausrüstung: der mythische Mensch hat mehr Leben und macht mehr Schaden.
            var sword = Item("Item_Sword_Common.asset");
            var common = ArmyText.Profile(Human, Rarity.Common, new[] { sword });
            var mythic = ArmyText.Profile(Human, Rarity.Mythic, new[] { sword });
            var battle = new Battle(L, new BattleUnitSetup[0]);
            Assert.Greater(battle.DamageOf(mythic, common), battle.DamageOf(common, common));
            Assert.Greater(mythic.Attributes.resilience * rules.HealthPerResilience, common.Attributes.resilience * rules.HealthPerResilience);
        }

        // ---------- Level ----------

        [Test]
        public void LevelPlan_FillsFrontRowFirst_FromTheMiddle()
        {
            Assert.AreEqual(new[] { 2, 3, 1, 4, 0, 5 }, LevelPlan.CenterOut(6).ToArray());
            var placed = LevelPlan.Place(L, Side.Enemy, new[] { new SquadPlan(0, 3), new SquadPlan(0, 6), new SquadPlan(1, 2) });
            Assert.AreEqual(11, placed.Count);
            var frontRow = L.CellsOfBlock(Side.Enemy, 0).First().Row;
            Assert.IsTrue(placed.Take(3).All(p => p.cell.Row == frontRow && p.squad == 0), "Erster Trupp ganz vorne");
            CollectionAssert.AreEquivalent(new[] { 2, 3, 1 }, placed.Take(3).Select(p => p.cell.Column).ToArray());
            Assert.IsTrue(placed.Skip(3).Take(6).All(p => p.squad == 1), "Zweiter Trupp dahinter");
            Assert.IsTrue(placed.All(p => L.IsPlaceable(p.cell) && L.SideOf(p.cell) == Side.Enemy));
            Assert.AreEqual(placed.Count, placed.Select(p => p.cell).Distinct().Count(), "Kein Feld doppelt");
        }

        [Test]
        public void LevelPlan_DropsWhatDoesNotFit()
        {
            var placed = LevelPlan.Place(L, Side.Enemy, new[] { new SquadPlan(0, 15), new SquadPlan(0, 10), new SquadPlan(9, 3) });
            Assert.AreEqual(L.CellsPerBlock, placed.Count);
        }

        private static List<LevelDefinition> Levels => All<LevelDefinition>("Assets/_Project/Data/Levels").OrderBy(l => l.name).ToList();

        [Test]
        public void Levels_TwoValidLevels_WithinStartingLeadership()
        {
            var levels = Levels;
            Assert.GreaterOrEqual(levels.Count, 2);
            var rules = Load<LeadershipRulesDefinition>("Assets/_Project/Data/Rules/Rules_Leadership.asset").ToRules();
            foreach (var level in levels)
            {
                CollectionAssert.IsEmpty(level.Validate(), level.name);
                var cost = level.Squads.Sum(s => s.count * s.variant.LeadershipCost(rules, s.rarity, ItemDefinition.SizeOf(s.items)));
                Assert.LessOrEqual(cost, rules.LimitForLevel(1), $"{level.name}: Gegner halten sich an das Führungs-Limit.");
                Assert.AreEqual(level.UnitCount, level.Placements(L).Count, $"{level.name}: alle Figuren haben ein Feld");
            }
        }

        [Test]
        public void Level2_SpearsStandDirectlyBehindTheShieldWall()
        {
            var level = Levels.Single(l => l.Id == "level_02_spear_wall"); // CP-18: Reihenfolge geändert, Lernlevel vorne
            var placed = level.Placements(L);
            var wallRows = placed.Where(p => level.Squads[p.squad].items.Any(i => i.Slot == EquipmentSlot.Shield) &&
                                             level.Squads[p.squad].items.Any(i => i.Weapon.range == 1 && i.IsWeapon)).Select(p => p.cell.Row).Distinct().ToList();
            var spearRows = placed.Where(p => level.Squads[p.squad].items.Any(i => i.IsWeapon && i.Id == "long_spear_common"))
                .Select(p => p.cell.Row).Distinct().ToList();
            Assert.AreEqual(1, wallRows.Count);
            Assert.AreEqual(1, spearRows.Count);
            Assert.AreEqual(1, System.Math.Abs(wallRows[0] - spearRows[0]), "Speere direkt hinter der Schildreihe");
        }

        [Test]
        public void Levels_BattleAgainstStartingArmy_AlwaysEnds()
        {
            var start = Load<StartingArmyDefinition>("Assets/_Project/Data/Rules/StartingArmy.asset").Build();
            foreach (var level in Levels)
            {
                var setup = new List<BattleUnitSetup>();
                var id = 1;
                // Spieler: die Startarmee, Nahkämpfer vorne, Fernkämpfer im zweiten Block.
                var units = start.Units.OrderBy(u => ArmyText.Profile(u.Variant, u.Rarity, u.Loadout).IsRanged).Take(20).ToList();
                var cells = LevelPlan.FrontFirst(L, Side.Player, 0).Concat(LevelPlan.FrontFirst(L, Side.Player, 1)).ToList();
                for (var i = 0; i < units.Count; i++)
                    setup.Add(new BattleUnitSetup(id++, Side.Player, cells[i], ArmyText.Profile(units[i].Variant, units[i].Rarity, units[i].Loadout)));
                foreach (var (cell, squad) in level.Placements(L))
                {
                    var s = level.Squads[squad];
                    setup.Add(new BattleUnitSetup(id++, Side.Enemy, cell, ArmyText.Profile(s.variant, s.rarity, s.items)));
                }
                var battle = new Battle(L, setup);
                Assert.AreNotEqual(BattleOutcome.Running, battle.RunToEnd(), level.name);
            }
        }

        // ---------- Inhalts-Pakete für bestehende Spielstände ----------

        [Test]
        public void ContentUpdate_IsGivenExactlyOnce()
        {
            var def = Load<StartingArmyDefinition>("Assets/_Project/Data/Rules/StartingArmy.asset");
            Assert.GreaterOrEqual(def.LatestContentVersion, 1);
            var army = def.Build();
            var before = army.Units.Count;
            var inventoryBefore = army.Inventory.Total;

            var reached = def.ApplyUpdates(army, 0);
            Assert.AreEqual(def.LatestContentVersion, reached);
            Assert.Greater(army.Units.Count, before);
            Assert.Greater(army.Inventory.Total, inventoryBefore);
            Assert.IsTrue(army.Units.Any(u => u.Rarity == Rarity.Mythic), "Paket enthält einen mythischen Menschen zum Testen");

            var units = army.Units.Count;
            var total = army.Inventory.Total;
            Assert.AreEqual(reached, def.ApplyUpdates(army, reached));
            Assert.AreEqual(units, army.Units.Count, "Zweites Mal: nichts dazu");
            Assert.AreEqual(total, army.Inventory.Total);
        }

        [Test]
        public void SaveData_KeepsContentVersion_OldSavesStartAtZero()
        {
            var data = new SaveData { content = 1 };
            var json = UnityEngine.JsonUtility.ToJson(data);
            Assert.AreEqual(1, UnityEngine.JsonUtility.FromJson<SaveData>(json).content);
            var old = UnityEngine.JsonUtility.FromJson<SaveData>("{\"version\":1,\"units\":[],\"inventory\":[],\"formation\":[]}");
            Assert.AreEqual(0, old.content);
        }
    }
}
