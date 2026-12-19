using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using WarOfChampions.Core;
using WarOfChampions.Core.Battlefield;
using WarOfChampions.Core.Combat;
using WarOfChampions.Data;

namespace WarOfChampions.Tests
{
    /// <summary>CP-19: Rassen-Synergien (reine Armee, Bündnisse, Fehden) und ihr Balancing.</summary>
    public class SynergyCp19Tests
    {
        private static FormationLayout L => FormationLayout.Default;
        private static SynergyRules R => SynergyRules.Default;

        private static List<string> Army(params (string race, int count)[] parts)
        {
            var list = new List<string>();
            foreach (var (race, count) in parts) list.AddRange(Enumerable.Repeat(race, count));
            return list;
        }

        private static bool Active(List<string> army, string id) =>
            R.Evaluate(army).Any(s => s.Rule.Id == id && s.Active);

        // ---------- Regeln ----------

        [Test]
        public void PureArmy_NeedsAllOneRaceAndSixUnits()
        {
            Assert.IsTrue(Active(Army(("orc", 6)), "pure_orc"));
            Assert.IsFalse(Active(Army(("orc", 5)), "pure_orc"), "zu klein");
            Assert.IsFalse(Active(Army(("orc", 17), ("human", 1)), "pure_orc"), "eine fremde Figur bricht es");
        }

        [Test]
        public void Alliance_NeedsQuarterOfArmyFromBothRaces()
        {
            Assert.IsTrue(Active(Army(("elf", 6), ("orc", 6)), "nature"));
            Assert.IsTrue(Active(Army(("elf", 9), ("orc", 3)), "nature"), "3 von 12 = 25 %");
            Assert.IsFalse(Active(Army(("elf", 10), ("orc", 2)), "nature"), "2 von 12 ist zu wenig");
            Assert.IsFalse(Active(Army(("elf", 30), ("orc", 6)), "nature"), "6 von 36 sind nur 17 %");
            Assert.IsFalse(Active(Army(("elf", 2), ("orc", 2)), "nature"), "mindestens 3 Figuren je Rasse");
        }

        [Test]
        public void Feud_GivesMalusToBothRaces_NotToOthers()
        {
            var army = Army(("angel", 4), ("demon", 4), ("human", 4));
            var statuses = R.Evaluate(army);
            Assert.Less(SynergyRules.BonusFor("demon", statuses).damage, 0);
            Assert.Less(SynergyRules.BonusFor("angel", statuses).damage, 0);
            Assert.AreEqual(0, SynergyRules.BonusFor("human", statuses).damage, "Menschen sind nicht verfeindet");
            Assert.Greater(SynergyRules.BonusFor("human", statuses).protection, 0, "aber im Heiligen Bund mit den Engeln");
        }

        [Test]
        public void Bonuses_Add_UpForSeveralSynergies()
        {
            var army = Army(("human", 4), ("angel", 4), ("elf", 4));
            var b = SynergyRules.BonusFor("human", R.Evaluate(army));
            Assert.AreEqual(8, b.protection, "Heiliger Bund");
            Assert.AreEqual(8, b.speed, "Alte Allianz");
        }

        [Test]
        public void Missing_SaysHowManyUnitsAreNeeded()
        {
            var s = R.Evaluate(Army(("human", 8), ("angel", 1))).First(x => x.Rule.Id == "holy");
            Assert.IsFalse(s.Active);
            Assert.AreEqual(0, s.MissingA);
            Assert.AreEqual(2, s.MissingB, "bei 9 Figuren braucht es 3 Engel");
        }

        [Test]
        public void Default_And_Data_AreValid()
        {
            var errors = new List<string>();
            R.Validate(errors);
            CollectionAssert.IsEmpty(errors);
            var asset = AssetDatabase.LoadAssetAtPath<SynergyRulesDefinition>("Assets/_Project/Data/Rules/Rules_Synergies.asset");
            Assert.IsNotNull(asset, "Spieldaten angelegt");
            CollectionAssert.IsEmpty(asset.Validate());
            Assert.AreEqual(R.Rules.Count, asset.ToRules().Rules.Count, "alle Regeln haben ihre Rassen gefunden");
        }

        [Test]
        public void Feud_MayNeverBeABonus()
        {
            var r = new SynergyRules();
            r.Rules.Add(new SynergyRule("x", "X", SynergyKind.Feud, "angel", "demon", new BattleBonus(5, 0, 0, 0)));
            var errors = new List<string>();
            r.Validate(errors);
            CollectionAssert.IsNotEmpty(errors);
        }

        // ---------- Wirkung im Kampf ----------

        private class Item : IItemStats
        {
            public EquipmentSlot Slot { get; set; }
            public bool IsTwoHandedWeapon => Weapon.twoHanded;
            public Attributes BonusAttributes { get; set; }
            public WeaponStats Weapon { get; set; }
            public IReadOnlyList<ElementResistance> Resistances { get; set; } = new ElementResistance[0];
            public int ExtraMoveTicks { get; set; }
        }

        private static CombatProfile Swordsman()
        {
            var l = new Loadout<Item>();
            l.Equip(new Item { Slot = EquipmentSlot.Weapon, Weapon = new WeaponStats { attackKind = AttackKind.Melee, range = 1, baseDamage = 6 } });
            return CombatProfile.Build(new Attributes(10, 10, 10, 10), null, l);
        }

        [Test]
        public void Profile_WithBonus_ChangesHealthButKeepsOriginal()
        {
            var p = Swordsman();
            var rules = BattleRules.Default;
            var boosted = p.WithBonus(new BattleBonus(15, 0, 0, 0));
            Assert.AreEqual(p.Health(rules) * 115 / 100, boosted.Health(rules));
            Assert.IsTrue(p.Bonus.IsZero, "Original bleibt");
        }

        /// <summary>Ein Gegner, der nur einsteckt: Summe des Schadens über viele Schläge.</summary>
        private static int TotalDamage(BattleBonus attacker, BattleBonus target, int ticks)
        {
            var dummy = Swordsman().WithBonus(target);
            var setup = new List<BattleUnitSetup>
            {
                new BattleUnitSetup(1, Side.Player, new CellCoord(L.RowsPerSide - 1, 0), Swordsman().WithBonus(attacker)),
                new BattleUnitSetup(2, Side.Enemy, new CellCoord(L.RowsPerSide + L.MiddleRows, 0), dummy),
            };
            var b = new Battle(L, setup, new BattleRules { BaseHealth = 100000 });
            for (var i = 0; i < ticks; i++) b.Step();
            return b.Events.Where(e => e.Type == BattleEventType.Attack && e.UnitId == 1).Sum(e => e.Amount);
        }

        [Test]
        public void Damage_Speed_Protection_WorkExactly_EvenOnSmallNumbers()
        {
            var plain = TotalDamage(default, default, 600);
            Assert.That(TotalDamage(new BattleBonus(0, 8, 0, 0), default, 600), Is.InRange(plain * 106 / 100, plain * 110 / 100), "Schaden +8 %");
            Assert.That(TotalDamage(new BattleBonus(0, 0, 15, 0), default, 600), Is.InRange(plain * 112 / 100, plain * 118 / 100), "Tempo +15 %");
            Assert.That(TotalDamage(default, new BattleBonus(0, 0, 0, 12), 600), Is.InRange(plain * 85 / 100, plain * 91 / 100), "Schutz 12 %");
            Assert.That(TotalDamage(new BattleBonus(0, -10, 0, 0), default, 600), Is.InRange(plain * 87 / 100, plain * 93 / 100), "Malus −10 %");
        }

        // ---------- Balancing ----------

        /// <summary>Gemischter Nahkämpfer: Schaden und Rüstung wechseln je Figur, wie in einer echten Armee.</summary>
        private static CombatProfile Fighter(int i)
        {
            var l = new Loadout<Item>();
            l.Equip(new Item { Slot = EquipmentSlot.Weapon, Weapon = new WeaponStats { attackKind = AttackKind.Melee, range = 1, baseDamage = 4 + i % 5, attackTicks = 8 + i % 4 } });
            return CombatProfile.Build(new Attributes(8 + i * 3 % 7, 10, 6 + i * 5 % 11, 10), null, l);
        }

        /// <summary>Zwei gleiche gemischte Armeen, nur die Boni unterscheiden sich.</summary>
        private static Battle Duel(BattleBonus player, BattleBonus enemy, int playerUnits = 18, int enemyUnits = 18)
        {
            var setup = new List<BattleUnitSetup>();
            var id = 1;
            void Add(Side side, BattleBonus bonus, int count)
            {
                var cells = L.CellsOfBlock(side, 0).Concat(L.CellsOfBlock(side, 1)).ToList();
                for (var i = 0; i < count; i++) setup.Add(new BattleUnitSetup(id++, side, cells[i], Fighter(i).WithBonus(bonus)));
            }
            Add(Side.Player, player, playerUnits);
            Add(Side.Enemy, enemy, enemyUnits);
            var b = new Battle(L, setup);
            b.RunToEnd();
            return b;
        }

        [Test]
        public void EveryBonus_WinsAnEvenFight_AndEveryMalus_LosesIt()
        {
            foreach (var rule in R.Rules)
            {
                var outcome = Duel(rule.Bonus, default).Outcome;
                var expected = rule.Kind == SynergyKind.Feud ? BattleOutcome.EnemyWins : BattleOutcome.PlayerWins;
                Assert.AreEqual(expected, outcome, rule.Name);
            }
        }

        /// <summary>Rasit: gut balancieren. Kein Bonus ist mehr wert als 4 zusätzliche Figuren (+22 %) bei 18 gegen 22.</summary>
        [Test]
        public void NoBonus_IsWorthMoreThanFourExtraUnits()
        {
            foreach (var rule in R.Rules.Where(r => r.Kind != SynergyKind.Feud))
                Assert.AreEqual(BattleOutcome.EnemyWins, Duel(rule.Bonus, default, 18, 22).Outcome, rule.Name);
        }

        /// <summary>
        /// Stärke eines Bonus: Vorsprung an übrigen Lebenspunkten (Promille) gegen eine gleiche Armee ohne Bonus,
        /// summiert über drei Armeegrößen. Glättet Zufälle durch ganze Zahlen (wann genau eine Figur fällt).
        /// </summary>
        private static int Strength(BattleBonus b)
        {
            var sum = 0;
            foreach (var n in new[] { 12, 18, 24 })
            {
                var battle = Duel(b, default, n, n);
                sum += battle.HealthShare(Side.Player) - battle.HealthShare(Side.Enemy);
            }
            return sum;
        }

        /// <summary>Eine reine Armee ist im Schnitt stärker als ein Bündnis (sie verzichtet ja auf Mischung). Fehden schaden.</summary>
        [Test]
        public void PureBonus_IsStrongerThanAlliance_OnAverage()
        {
            var strength = R.Rules.ToDictionary(r => r, r => Strength(r.Bonus));
            foreach (var kv in strength) TestContext.WriteLine($"{kv.Key.Name}: {kv.Value}");
            var pure = strength.Where(kv => kv.Key.Kind == SynergyKind.Pure).Select(kv => kv.Value).ToList();
            var ally = strength.Where(kv => kv.Key.Kind == SynergyKind.Alliance).Select(kv => kv.Value).ToList();
            Assert.Greater(pure.Average(), ally.Average());
            Assert.That(ally, Is.All.GreaterThan(0));
            Assert.That(strength.Where(kv => kv.Key.Kind == SynergyKind.Feud).Select(kv => kv.Value), Is.All.LessThan(0));
        }
    }
}
