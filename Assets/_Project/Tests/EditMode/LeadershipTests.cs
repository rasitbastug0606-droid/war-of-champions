using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WarOfChampions.Core;
using WarOfChampions.Core.Battlefield;
using WarOfChampions.Data;

namespace WarOfChampions.Tests
{
    /// <summary>CP-05b: Aufstellungs-Währung „Führung“. Zahlen sind Platzhalter (Rasit, 17.12.2026).</summary>
    public class LeadershipTests
    {
        private static LeadershipRules R => LeadershipRules.Default;
        private static FormationLayout L => FormationLayout.Default;

        [Test]
        public void CostByRarity_MatchesStartValues()
        {
            var expected = new[] { 1, 1, 2, 2, 3, 4, 5 };
            for (var i = 0; i < RarityUtil.Count; i++)
                Assert.AreEqual(expected[i], R.CostOf((Rarity)i), ((Rarity)i).ToString());
        }

        [Test]
        public void SizeSurcharge_AddsToRarityCost()
        {
            Assert.AreEqual(1, R.CostOf(Rarity.Common, SizeClass.Normal));
            Assert.AreEqual(2, R.CostOf(Rarity.Common, SizeClass.Mounted));
            Assert.AreEqual(3, R.CostOf(Rarity.Common, SizeClass.Siege));
            Assert.AreEqual(7, R.CostOf(Rarity.Mythic, SizeClass.LargeMonster));
            Assert.AreEqual(4, R.CostOf(Rarity.Rare, SizeClass.Normal, extra: 2), "eigener Aufschlag der Variante");
        }

        [Test]
        public void Limit_Starts20_Plus2PerLevel_Max60()
        {
            Assert.AreEqual(20, R.LimitForLevel(1));
            Assert.AreEqual(22, R.LimitForLevel(2));
            Assert.AreEqual(38, R.LimitForLevel(10));
            Assert.AreEqual(60, R.LimitForLevel(21), "Obergrenze 60 erreicht");
            Assert.AreEqual(60, R.LimitForLevel(999), "nie über 60");
            Assert.AreEqual(20, R.LimitForLevel(0), "ungültiges Level zählt wie Level 1");
        }

        [Test]
        public void Budget_StopsWhenLeadershipIsUsedUp()
        {
            var b = new LeadershipBudget(R, 5);
            Assert.AreEqual(LeadershipResult.Ok, b.Add(1, new LeadershipEntry(3, Rarity.Epic)));
            Assert.AreEqual(LeadershipResult.Ok, b.Add(2, new LeadershipEntry(2, Rarity.Rare)));
            Assert.AreEqual(0, b.Remaining);
            Assert.AreEqual(LeadershipResult.NotEnoughLeadership, b.Add(3, new LeadershipEntry(1, Rarity.Common)));
            Assert.IsTrue(b.Remove(1));
            Assert.AreEqual(3, b.Remaining, "Entfernen gibt die Führung zurück");
        }

        [Test]
        public void Budget_AllowsOneMythicAndThreeLegendary()
        {
            var b = new LeadershipBudget(R, 100);
            Assert.AreEqual(LeadershipResult.Ok, b.Add(1, new LeadershipEntry(5, Rarity.Mythic)));
            Assert.AreEqual(LeadershipResult.TooManyMythic, b.Add(2, new LeadershipEntry(5, Rarity.Mythic)));
            for (var i = 0; i < 3; i++)
                Assert.AreEqual(LeadershipResult.Ok, b.Add(10 + i, new LeadershipEntry(4, Rarity.Legendary)));
            Assert.AreEqual(LeadershipResult.TooManyLegendary, b.Add(20, new LeadershipEntry(4, Rarity.Legendary)));
            b.Remove(1);
            Assert.AreEqual(LeadershipResult.Ok, b.Add(2, new LeadershipEntry(5, Rarity.Mythic)), "nach Entfernen wieder frei");
        }

        [Test]
        public void Formation_RespectsLeadershipLimit()
        {
            // Startlimit 20: 20 Fußtruppen (je 1) passen, die 21. nicht, obwohl Platz und Einheiten da sind.
            var f = new Formation(L, Side.Player, capacity: 72, new LeadershipBudget(R, R.LimitForLevel(1)));
            var foot = new LeadershipEntry(R.CostOf(Rarity.Common, SizeClass.Normal), Rarity.Common);
            var cells = L.CellsOfBlock(Side.Player, 0).Concat(L.CellsOfBlock(Side.Player, 1)).ToList();
            for (var i = 0; i < 20; i++)
                Assert.AreEqual(PlacementResult.Ok, f.Place(i, cells[i], Footprint.Single, foot), $"Einheit {i}");
            Assert.AreEqual(PlacementResult.NotEnoughLeadership, f.Place(20, cells[20], Footprint.Single, foot));

            // Umstellen kostet nichts extra.
            Assert.AreEqual(PlacementResult.Ok, f.Move(0, cells[25]));
            Assert.AreEqual(20, f.Leadership.Spent);

            f.Remove(1);
            Assert.AreEqual(PlacementResult.Ok, f.Place(20, cells[20], Footprint.Single, foot));
            f.Clear();
            Assert.AreEqual(0, f.Leadership.Spent);
        }

        [Test]
        public void Formation_SecondMythicIsRejected()
        {
            var f = new Formation(L, Side.Player, 10, new LeadershipBudget(R, 40));
            var mythic = new LeadershipEntry(R.CostOf(Rarity.Mythic), Rarity.Mythic);
            Assert.AreEqual(PlacementResult.Ok, f.Place(1, new CellCoord(14, 0), Footprint.Single, mythic));
            Assert.AreEqual(PlacementResult.RarityLimitReached, f.Place(2, new CellCoord(14, 1), Footprint.Single, mythic));
            Assert.IsNull(f.OccupantAt(new CellCoord(14, 1)), "abgelehnte Einheit steht nicht auf dem Feld");
        }

        [Test]
        public void Formation_WithoutBudget_HasNoLeadershipLimit()
        {
            var f = new Formation(L, Side.Player, 30);
            var cells = L.CellsOfBlock(Side.Player, 0).Concat(L.CellsOfBlock(Side.Player, 1)).ToList();
            for (var i = 0; i < 30; i++) Assert.AreEqual(PlacementResult.Ok, f.Place(i, cells[i]));
            Assert.IsNull(f.Leadership);
        }

        [Test]
        public void VariantExtraCost_IsAddedAndValidated()
        {
            var v = ScriptableObject.CreateInstance<UnitVariantDefinition>();
            try
            {
                v.SetExtraLeadershipCost(2);
                Assert.AreEqual(1 + 2 + 2, v.LeadershipCost(R, Rarity.Common, SizeClass.LargeMonster));
                v.SetExtraLeadershipCost(-1);
                Assert.IsTrue(v.Validate().Any(e => e.Contains("Führungs-Aufschlag")));
            }
            finally { Object.DestroyImmediate(v); }
        }

        [Test]
        public void RulesAsset_InProject_IsValidAndMatchesStartValues()
        {
            var asset = AssetDatabase.LoadAssetAtPath<LeadershipRulesDefinition>("Assets/_Project/Data/Rules/Rules_Leadership.asset");
            Assert.IsNotNull(asset, "Rules_Leadership.asset fehlt. Menü: War of Champions > Menschen-Inhalte anlegen.");
            CollectionAssert.IsEmpty(asset.Validate());
            var rules = asset.ToRules();
            for (var i = 0; i < RarityUtil.Count; i++) Assert.AreEqual(R.CostOf((Rarity)i), rules.CostOf((Rarity)i));
            Assert.AreEqual(30, rules.StartLimit, "Rasit 18.12.2026: Start-Führung 30");
            Assert.AreEqual(60, rules.MaxLimit);
            Assert.AreEqual(48, rules.LimitForLevel(10));
            Assert.AreEqual(1, rules.MaxMythic);
            Assert.AreEqual(3, rules.MaxLegendary);
        }

        [Test]
        public void RulesAsset_RejectsBrokenValues()
        {
            var a = ScriptableObject.CreateInstance<LeadershipRulesDefinition>();
            try
            {
                a.SetIdentity("x", "x");
                a.SetValues(new[] { 1, 1 }, new[] { 0, -1, 0, 0 }, 0, -1, -1, 3);
                var errors = a.Validate();
                Assert.GreaterOrEqual(errors.Count, 4);
            }
            finally { Object.DestroyImmediate(a); }
        }
    }
}
