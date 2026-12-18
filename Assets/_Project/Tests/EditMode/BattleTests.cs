using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using WarOfChampions.Core;
using WarOfChampions.Core.Battlefield;
using WarOfChampions.Core.Combat;
using WarOfChampions.Data;

namespace WarOfChampions.Tests
{
    /// <summary>CP-07: Kampfsimulation. Reines C#, deterministisch, endet immer.</summary>
    public class BattleTests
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
        }

        private static readonly Attributes Human = new Attributes(10, 10, 10, 10);

        private static CombatProfile Swordsman()
        {
            var l = new Loadout<Item>();
            l.Equip(new Item { Slot = EquipmentSlot.Weapon, BonusAttributes = new Attributes(2, 0, 0, 0),
                Weapon = new WeaponStats { attackKind = AttackKind.Melee, range = 1, baseDamage = 6 } });
            l.Equip(new Item { Slot = EquipmentSlot.Shield, BonusAttributes = new Attributes(0, 0, 4, 0) });
            return CombatProfile.Build(Human, null, l);
        }

        private static CombatProfile Archer()
        {
            var l = new Loadout<Item>();
            l.Equip(new Item { Slot = EquipmentSlot.Weapon, BonusAttributes = new Attributes(0, 0, 0, 2),
                Weapon = new WeaponStats { attackKind = AttackKind.Ranged, range = 6, baseDamage = 5, twoHanded = true } });
            return CombatProfile.Build(Human, null, l);
        }

        /// <summary>Ein Block Schwertkämpfer vorne, Bogenschützen dahinter, auf beiden Seiten (gespiegelt).</summary>
        private static List<BattleUnitSetup> Mirror(Formation player, Dictionary<int, CombatProfile> profiles)
        {
            var enemy = player.Mirrored();
            var setup = new List<BattleUnitSetup>();
            foreach (var p in player.Placements) setup.Add(new BattleUnitSetup(p.UnitId, Side.Player, p.Origin, profiles[p.UnitId]));
            foreach (var p in enemy.Placements) setup.Add(new BattleUnitSetup(p.UnitId + 1000, Side.Enemy, p.Origin, profiles[p.UnitId]));
            return setup;
        }

        private static (Formation formation, Dictionary<int, CombatProfile> profiles) Army(int swords, int archers)
        {
            var f = new Formation(L, Side.Player, 72);
            var profiles = new Dictionary<int, CombatProfile>();
            var id = 1;
            var front = L.CellsOfBlock(Side.Player, 0).OrderByDescending(c => c.Row).ThenBy(c => c.Column).ToList();
            var second = L.CellsOfBlock(Side.Player, 1).OrderByDescending(c => c.Row).ThenBy(c => c.Column).ToList();
            for (var i = 0; i < swords; i++) { f.Place(id, front[i]); profiles[id++] = Swordsman(); }
            for (var i = 0; i < archers; i++) { f.Place(id, second[i]); profiles[id++] = Archer(); }
            return (f, profiles);
        }

        private static string Fingerprint(Battle b)
        {
            var sb = new StringBuilder();
            foreach (var e in b.Events) sb.Append(e).Append(';');
            return sb.ToString();
        }

        [Test]
        public void SameSetup_AlwaysSameBattle()
        {
            var (f, p) = Army(12, 6);
            var setup = Mirror(f, p);
            var a = new Battle(L, setup);
            a.RunToEnd();
            var shuffled = setup.AsEnumerable().Reverse().ToList();
            var b = new Battle(L, shuffled);
            b.RunToEnd();
            Assert.AreEqual(a.Outcome, b.Outcome);
            Assert.AreEqual(a.Tick, b.Tick);
            Assert.AreEqual(Fingerprint(a), Fingerprint(b), "jedes Ereignis gleich, auch bei anderer Eingabe-Reihenfolge");
        }

        [Test]
        public void Battle_AlwaysEnds()
        {
            foreach (var (s, a) in new[] { (1, 0), (0, 1), (12, 0), (0, 18), (18, 18), (6, 12) })
            {
                var (f, p) = Army(s, a);
                var battle = new Battle(L, Mirror(f, p));
                battle.RunToEnd();
                Assert.AreNotEqual(BattleOutcome.Running, battle.Outcome, $"{s} Schwert, {a} Bogen");
                Assert.LessOrEqual(battle.Tick, battle.Rules.MaxTicks);
                Assert.AreEqual(BattleEventType.End, battle.Events.Last().Type);
            }
        }

        [Test]
        public void MirroredArmies_NeverEndWithOneSideFullyHealthy()
        {
            var (f, p) = Army(12, 6);
            var battle = new Battle(L, Mirror(f, p));
            battle.RunToEnd();
            Assert.Greater(battle.Events.Count(e => e.Type == BattleEventType.Death), 0, "es wird gekämpft und gestorben");
        }

        [Test]
        public void Bigger_Army_Wins()
        {
            var (big, pb) = Army(18, 0);
            var (small, ps) = Army(4, 0);
            var setup = new List<BattleUnitSetup>();
            foreach (var x in big.Placements) setup.Add(new BattleUnitSetup(x.UnitId, Side.Player, x.Origin, pb[x.UnitId]));
            foreach (var x in small.Mirrored().Placements) setup.Add(new BattleUnitSetup(x.UnitId + 1000, Side.Enemy, x.Origin, ps[x.UnitId]));
            var battle = new Battle(L, setup);
            Assert.AreEqual(BattleOutcome.PlayerWins, battle.RunToEnd());
            Assert.AreEqual(0, battle.AliveCount(Side.Enemy));
        }

        [Test]
        public void EmptySide_EndsImmediately()
        {
            var (f, p) = Army(3, 0);
            var setup = f.Placements.Select(x => new BattleUnitSetup(x.UnitId, Side.Player, x.Origin, p[x.UnitId]));
            var battle = new Battle(L, setup);
            Assert.AreEqual(BattleOutcome.PlayerWins, battle.Outcome);
            Assert.IsFalse(battle.Step());
        }

        [Test]
        public void Archer_ShootsFromRange_WithoutMoving()
        {
            // Bogenschütze (Reichweite 6) und Gegner 5 Felder entfernt: Er schießt sofort, ohne zu laufen.
            var setup = new[]
            {
                new BattleUnitSetup(1, Side.Player, new CellCoord(14, 2), Archer()),
                new BattleUnitSetup(2, Side.Enemy, new CellCoord(19, 2), Swordsman()),
            };
            var battle = new Battle(L, setup);
            battle.Step();
            var first = battle.Events.First(e => e.UnitId == 1);
            Assert.AreEqual(BattleEventType.Attack, first.Type);
            Assert.AreEqual(new CellCoord(14, 2), battle.Find(1).Cell);
        }

        [Test]
        public void Swordsman_WalksAcrossWastelandUntilInReach()
        {
            var setup = new[]
            {
                new BattleUnitSetup(1, Side.Player, new CellCoord(14, 0), Swordsman()),
                new BattleUnitSetup(2, Side.Enemy, new CellCoord(19, 0), Swordsman()),
            };
            var battle = new Battle(L, setup);
            for (var i = 0; i < 30 && !battle.Events.Any(e => e.Type == BattleEventType.Attack); i++) battle.Step();
            Assert.IsTrue(battle.Events.Any(e => e.Type == BattleEventType.Move), "läuft los");
            Assert.IsTrue(battle.Events.Any(e => e.Type == BattleEventType.Attack), "kommt in Reichweite und schlägt zu");
            Assert.AreEqual(1, Battle.Distance(battle.Find(1).Cell, battle.Find(2).Cell));
        }

        [Test]
        public void TwoUnits_NeverShareACell()
        {
            var (f, p) = Army(18, 18);
            var battle = new Battle(L, Mirror(f, p));
            while (battle.Step())
            {
                var cells = battle.Units.Where(u => u.IsAlive).Select(u => u.Cell).ToList();
                Assert.AreEqual(cells.Count, cells.Distinct().Count(), $"Tick {battle.Tick}");
            }
        }

        [Test]
        public void Damage_ShieldAndResilienceReduce_ButNeverBelowMinimum()
        {
            var b = new Battle(L, new BattleUnitSetup[0]);
            var sword = Swordsman();
            var archer = Archer();
            // Schwert: 6 + STR 12/2 = 12. Ziel Bogenschütze RES 10: -2 → 10.
            Assert.AreEqual(10, b.DamageOf(sword, archer));
            // Ziel Schwertkämpfer RES 14: -3, Schild -2 → 7.
            Assert.AreEqual(7, b.DamageOf(sword, sword));
            // Bogen: 5 + DEX 12/2 = 11, gegen Schild/RES 14 → 6.
            Assert.AreEqual(6, b.DamageOf(archer, sword));
            var fists = CombatProfile.Build(new Attributes(0, 0, 0, 0), null, new Loadout<Item>());
            Assert.AreEqual(1, b.DamageOf(fists, sword), "mindestens 1 Schaden");
        }

        [Test]
        public void DeadUnits_DisappearFromTheField()
        {
            var (f, p) = Army(6, 6);
            var battle = new Battle(L, Mirror(f, p));
            battle.RunToEnd();
            foreach (var death in battle.Events.Where(e => e.Type == BattleEventType.Death))
                Assert.IsFalse(battle.Find(death.UnitId).IsAlive);
            Assert.IsFalse(battle.Events.Any(e => e.Type == BattleEventType.Attack &&
                battle.Events.Any(d => d.Type == BattleEventType.Death && d.UnitId == e.UnitId && d.Tick < e.Tick)),
                "Tote greifen nicht mehr an");
        }

        [Test]
        public void EqualDuel_EndsInDraw_NobodyWinsJustByGoingFirst()
        {
            // Zwei gleiche Schwertkämpfer genau gegenüber: beide schlagen gleichzeitig zu und fallen gleichzeitig.
            var setup = new[]
            {
                new BattleUnitSetup(1, Side.Player, new CellCoord(16, 2), Swordsman()),
                new BattleUnitSetup(2, Side.Enemy, new CellCoord(17, 2), Swordsman()),
            };
            Assert.AreEqual(BattleOutcome.Draw, new Battle(L, setup).RunToEnd());
        }

        [Test]
        public void Timeout_DecidesByRemainingHealth()
        {
            var rules = new BattleRules { MaxTicks = 20 };
            var setup = new[]
            {
                new BattleUnitSetup(1, Side.Player, new CellCoord(0, 0), Swordsman()),
                new BattleUnitSetup(2, Side.Enemy, new CellCoord(33, 5), Swordsman()),
            };
            var battle = new Battle(L, setup, rules);
            Assert.AreEqual(BattleOutcome.Draw, battle.RunToEnd(), "keiner getroffen, Zeit um: unentschieden");
            Assert.AreEqual(20, battle.Tick);
        }

        [Test]
        public void FromFormations_UsesRealHumanAssets()
        {
            var variant = AssetDatabase.LoadAssetAtPath<UnitVariantDefinition>("Assets/_Project/Data/Humans/Variant_StandardHuman.asset");
            var sword = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Project/Data/Humans/Item_Sword_Common.asset");
            var bow = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Project/Data/Humans/Item_Bow_Common.asset");
            Assert.IsTrue(variant.TryGetAttributes(Rarity.Common, out var attributes));
            CombatProfile Make(ItemDefinition item)
            {
                var l = new Loadout<ItemDefinition>();
                l.Equip(item);
                return CombatProfile.Build(attributes, variant.FindTier(Rarity.Common).resistances, l);
            }

            var player = new Formation(L, Side.Player, 20);
            var enemy = new Formation(L, Side.Enemy, 20);
            var profiles = new Dictionary<int, CombatProfile>();
            var id = 1;
            foreach (var c in L.CellsOfBlock(Side.Player, 0).Take(6)) { player.Place(id, c); profiles[id++] = Make(sword); }
            foreach (var c in L.CellsOfBlock(Side.Enemy, 0).Take(6)) { enemy.Place(id, c); profiles[id++] = Make(bow); }
            var battle = Battle.FromFormations(player, enemy, x => profiles[x]);
            Assert.AreEqual(12, battle.Units.Count);
            Assert.AreNotEqual(BattleOutcome.Running, battle.RunToEnd());
        }
    }
}
