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
    /// <summary>CP-16: Kampfwerte. Treffer und kritische Treffer über Leisten, ohne Zufall.</summary>
    public class CombatCp16Tests
    {
        /// <summary>CP-18: Krits und Fehlschläge sind im Spiel aus; diese Tests prüfen den Code mit eingeschalteten Regeln.</summary>
        private static BattleRules CritRules => new BattleRules { CritsAndMisses = true };

        private static FormationLayout L => FormationLayout.Default;

        private class Item : IItemStats
        {
            public EquipmentSlot Slot { get; set; }
            public bool IsTwoHandedWeapon => Weapon.twoHanded;
            public Attributes BonusAttributes { get; set; }
            public WeaponStats Weapon { get; set; }
            public IReadOnlyList<ElementResistance> Resistances { get; set; } = new ElementResistance[0];
            public int ExtraMoveTicks { get; set; }
        }

        private static CombatProfile Unit(Attributes a, WeaponStats? weapon = null)
        {
            var l = new Loadout<Item>();
            if (weapon is WeaponStats w) l.Equip(new Item { Slot = EquipmentSlot.Weapon, Weapon = w });
            return CombatProfile.Build(a, null, l);
        }

        private static WeaponStats Bow(int crit, int critDamage = 0) => new WeaponStats
        {
            attackKind = AttackKind.Ranged, range = 99, baseDamage = 10, attackTicks = 1, twoHanded = true,
            critChance = crit, critDamage = critDamage,
        };

        /// <summary>Ein Schütze mit riesiger Reichweite gegen ein Ziel, das nie stirbt. Liefert die Angriffe des Schützen.</summary>
        private static List<BattleEvent> Shots(CombatProfile shooter, CombatProfile target, int attacks)
        {
            var rules = new BattleRules { CritsAndMisses = true, BaseHealth = 1000000, MaxTicks = 100000 };
            var setup = new[]
            {
                new BattleUnitSetup(1, Side.Player, L.CellsOfBlock(Side.Player, 3).First(), shooter),
                new BattleUnitSetup(2, Side.Enemy, L.CellsOfBlock(Side.Enemy, 3).First(), target),
            };
            var battle = new Battle(L, setup, rules);
            var list = new List<BattleEvent>();
            while (list.Count < attacks && battle.Step())
                list = battle.Events.Where(e => e.Type == BattleEventType.Attack && e.UnitId == 1).ToList();
            return list.Take(attacks).ToList();
        }

        [Test]
        public void CritChance_IsWeaponPlusDexterity_Capped()
        {
            var rules = CritRules;
            Assert.AreEqual(22, Unit(new Attributes(0, 0, 0, 10), Bow(20)).CritChance(rules), "20 % Waffe + 10 DEX / 5");
            Assert.AreEqual(rules.MaxCritChance, Unit(new Attributes(0, 0, 0, 200), Bow(50)).CritChance(rules));
            Assert.AreEqual(0, Unit(default).CritChance(rules), "Faust ohne DEX: kein Krit");
            Assert.AreEqual(150, Unit(default, Bow(10)).CritDamage(rules), "Standard anderthalbfach");
            Assert.AreEqual(200, Unit(default, Bow(10, 200)).CritDamage(rules));
        }

        [Test]
        public void HitChance_DependsOnDexterityDifference()
        {
            var battle = new Battle(L, new BattleUnitSetup[0], CritRules);
            var even = Unit(new Attributes(10, 10, 10, 10));
            Assert.AreEqual(95, battle.HitChance(even, even));
            Assert.AreEqual(100, battle.HitChance(Unit(new Attributes(0, 0, 0, 30)), even), "höchstens 100 %");
            Assert.AreEqual(90, battle.HitChance(even, Unit(new Attributes(0, 0, 0, 20))), "10 DEX mehr beim Ziel = 5 % weniger");
            Assert.AreEqual(70, battle.HitChance(Unit(default), Unit(new Attributes(0, 0, 0, 500))), "mindestens 70 %");
        }

        [Test]
        public void CritChance20_MeansExactlyEveryFifthHit()
        {
            var shooter = Unit(new Attributes(0, 0, 0, 10), Bow(18)); // 18 + 10/5 = 20 %
            var target = Unit(default);                                 // DEX 0: Schütze trifft immer
            var shots = Shots(shooter, target, 100);
            Assert.AreEqual(100, shots.Count);
            Assert.AreEqual(0, shots.Count(s => s.Hit == HitKind.Miss));
            Assert.AreEqual(20, shots.Count(s => s.Hit == HitKind.Critical));
            // Gleichmäßig verteilt: zwischen zwei Krits liegen immer genau 5 Schüsse.
            var at = shots.Select((s, i) => (s, i)).Where(x => x.s.Hit == HitKind.Critical).Select(x => x.i).ToList();
            for (var i = 1; i < at.Count; i++) Assert.AreEqual(5, at[i] - at[i - 1]);
        }

        [Test]
        public void Critical_HitsHarder_BeforeArmor()
        {
            var battle = new Battle(L, new BattleUnitSetup[0], CritRules);
            var shooter = Unit(new Attributes(0, 0, 0, 10), Bow(10, 200)); // 10 + 10/2 = 15 Schaden
            var armored = Unit(new Attributes(0, 0, 20, 0));               // RES 20 / 4 = 5 weniger
            Assert.AreEqual(10, battle.DamageOf(shooter, armored));
            Assert.AreEqual(25, battle.DamageOf(shooter, armored, critical: true), "15 × 2 − 5");
            var shots = Shots(shooter, armored, 20);
            Assert.IsTrue(shots.Where(s => s.Hit == HitKind.Critical).All(s => s.Amount == 25));
            Assert.IsTrue(shots.Where(s => s.Hit == HitKind.Normal).All(s => s.Amount == 10));
        }

        [Test]
        public void Nimble_Target_DodgesSometimes()
        {
            var shooter = Unit(default, Bow(0));
            var nimble = Unit(new Attributes(0, 0, 0, 20)); // Trefferchance 95 − 10 = 85 %
            var shots = Shots(shooter, nimble, 100);
            Assert.AreEqual(15, shots.Count(s => s.Hit == HitKind.Miss));
            Assert.IsTrue(shots.Where(s => s.Hit == HitKind.Miss).All(s => s.Amount == 0), "verfehlt = kein Schaden");
            Assert.AreEqual(0, shots.Count(s => s.Hit == HitKind.Critical));
        }

        [Test]
        public void Miss_DealsNoDamage()
        {
            var rules = new BattleRules { CritsAndMisses = true, BaseHitChance = 0, MinHitChance = 0, MeterStart = 0 }; // trifft nie
            var setup = new[]
            {
                new BattleUnitSetup(1, Side.Player, L.CellsOfBlock(Side.Player, 3).First(), Unit(default, Bow(0))),
                new BattleUnitSetup(2, Side.Enemy, L.CellsOfBlock(Side.Enemy, 3).First(), Unit(default)),
            };
            var battle = new Battle(L, setup, rules);
            for (var i = 0; i < 50; i++) battle.Step();
            Assert.Greater(battle.Events.Count(e => e.Type == BattleEventType.Attack && e.UnitId == 1), 10);
            Assert.AreEqual(battle.Find(2).MaxHealth, battle.Find(2).Health);
        }

        [Test]
        public void WeaponValidation_ChecksCritValues()
        {
            var errors = new List<string>();
            new WeaponStats { range = 1, critChance = 101 }.Validate("x", errors);
            new WeaponStats { range = 1, critDamage = 50 }.Validate("x", errors);
            new WeaponStats { range = 1, critChance = -1 }.Validate("x", errors);
            Assert.AreEqual(3, errors.Count);
            errors.Clear();
            new WeaponStats { range = 1, critChance = 25, critDamage = 200 }.Validate("x", errors);
            CollectionAssert.IsEmpty(errors);
        }

        [Test]
        public void Factor_ReadsLikeAMultiplier()
        {
            Assert.AreEqual("1,5", ArmyText.Factor(150));
            Assert.AreEqual("2", ArmyText.Factor(200));
            Assert.AreEqual("1,7", ArmyText.Factor(175));
        }

        // ---------- Spieldaten ----------

        private static List<ItemDefinition> Weapons =>
            AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_Project/Data" })
                .Select(g => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(i => i.IsWeapon).ToList();

        private static ItemDefinition W(string id) => Weapons.Single(i => i.Id == id);

        [Test]
        public void EveryWeapon_HasCritValues()
        {
            foreach (var w in Weapons)
            {
                Assert.Greater(w.Weapon.critChance, 0, w.name);
                Assert.That(w.Weapon.critDamage, Is.GreaterThanOrEqualTo(150), w.name);
            }
        }

        [Test]
        public void LightWeaponsCritMoreOften_HeavyOnesHarder()
        {
            Assert.Greater(W("dagger_common").Weapon.critChance, W("sword_common").Weapon.critChance);
            Assert.Greater(W("sword_common").Weapon.critChance, W("mace_uncommon").Weapon.critChance);
            Assert.Greater(W("crossbow_uncommon").Weapon.critDamage, W("bow_common").Weapon.critDamage, "Armbrust: Krit doppelt");
        }
    }
}
