using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using WarOfChampions.Core;
using WarOfChampions.Core.Army;
using WarOfChampions.Core.Economy;
using WarOfChampions.Data;

namespace WarOfChampions.Tests
{
    /// <summary>CP-21: Konverter (Chancen, Pech-Schutz, Auswahl der Gegenstände, Spielstand).</summary>
    public class ConverterCp21Tests
    {
        private static readonly ConverterRules R = ConverterRules.Default;

        [Test]
        public void Chances_MatchTheConcept()
        {
            Assert.AreEqual(8, R.MaxItems(Rarity.Common), "8 Gewöhnliche = sicher");
            Assert.AreEqual(10, R.MaxItems(Rarity.Uncommon));
            Assert.AreEqual(10, R.MaxItems(Rarity.Rare));
            Assert.AreEqual(13, R.MaxItems(Rarity.VeryRare));
            Assert.AreEqual(17, R.MaxItems(Rarity.Epic));
            Assert.AreEqual(25, R.MaxItems(Rarity.Legendary), "Mythisch bleibt sehr selten");
            Assert.IsFalse(R.CanUpgrade(Rarity.Mythic));
            Assert.AreEqual(500, R.Chance(Rarity.Common, 4));
            Assert.AreEqual(1000, R.ChanceWithPity(Rarity.Common, 7, 400), "höchstens 100 %");
        }

        private static IReadOnlyList<string> Pool(Rarity r) => new[] { $"{r}-a", $"{r}-b" };

        [Test]
        public void FullChance_AlwaysUpgrades_AndResetsPity()
        {
            var rng = new GameRandom(42);
            for (var i = 0; i < 50; i++)
            {
                var r = Converter.Roll(R, Rarity.Common, 8, 300, rng, Pool);
                Assert.IsTrue(r.Upgraded);
                Assert.AreEqual(Rarity.Uncommon, r.Rarity);
                Assert.AreEqual(0, r.PityAfter);
                StringAssert.StartsWith("Uncommon", r.Item);
            }
        }

        [Test]
        public void Failure_GivesSameRarity_AndStoresChanceAsPity()
        {
            var rng = new GameRandom(7);
            var pity = 0;
            var fails = 0;
            for (var i = 0; i < 200 && fails < 3; i++)
            {
                var r = Converter.Roll(R, Rarity.Uncommon, 3, pity, rng, Pool);
                if (r.Upgraded) { pity = 0; continue; }
                Assert.AreEqual(Rarity.Uncommon, r.Rarity);
                Assert.AreEqual(pity + 300, r.PityAfter, "der Fehlversuch zählt beim nächsten Mal dazu");
                pity = r.PityAfter;
                fails++;
            }
            Assert.Greater(fails, 0);
        }

        /// <summary>Pech-Schutz: Spätestens nach so vielen Versuchen klappt es, wie viele man für 100 % braucht.</summary>
        [Test]
        public void Pity_GuaranteesUpgrade_WithinFewTries()
        {
            var rng = new GameRandom(123);
            var pity = 0;
            for (var attempt = 1; attempt <= 4; attempt++)
            {
                var r = Converter.Roll(R, Rarity.Rare, 3, pity, rng, Pool); // 30 % pro Versuch
                if (r.Upgraded) return;
                pity = r.PityAfter;
            }
            Assert.Fail("Nach 4 Versuchen à 30 % muss der Pech-Schutz 100 % erreicht haben.");
        }

        [Test]
        public void LongRun_MatchesShownChance()
        {
            var rng = new GameRandom(2026);
            var ups = 0;
            const int tries = 4000;
            for (var i = 0; i < tries; i++)
                if (Converter.Roll(R, Rarity.Common, 4, 0, rng, Pool).Upgraded) ups++; // 50 %, ohne Pech-Schutz
            Assert.That(ups, Is.InRange(tries * 45 / 100, tries * 55 / 100));
        }

        [Test]
        public void TooFewItems_IsRejected()
        {
            Assert.Throws<System.ArgumentException>(() => Converter.Roll(R, Rarity.Common, 2, 0, new GameRandom(1), Pool));
        }

        [Test]
        public void PickInputs_KeepsLastCopy_AndTakesFromLargestStack()
        {
            var spare = new Dictionary<string, int> { ["a"] = 5, ["b"] = 2, ["c"] = 1 };
            var picked = Converter.PickInputs(spare.Keys, k => spare[k], 5);
            Assert.AreEqual(5, picked.Sum(p => p.count));
            Assert.IsFalse(picked.Any(p => p.item == "c"), "die einzige Kopie bleibt");
            Assert.LessOrEqual(picked.First(p => p.item == "a").count, 4, "von a bleibt mindestens 1");
            CollectionAssert.IsEmpty(Converter.PickInputs(spare.Keys, k => spare[k], 6), "nur 5 übrig");
        }

        [Test]
        public void Random_IsReproducible()
        {
            var a = new GameRandom(99);
            var b = new GameRandom(99);
            for (var i = 0; i < 20; i++) Assert.AreEqual(a.Next(1000), b.Next(1000));
            Assert.AreNotEqual(0u, new GameRandom(0).State, "0 wäre ein kaputter Zustand");
        }

        [Test]
        public void Progress_SurvivesSave_AndBadValuesAreClamped()
        {
            var p = new PlayerProgress(77);
            p.SetPity(Rarity.Rare, 450);
            p.Random.Next(10);
            var saved = p.Write();
            var back = PlayerProgress.Read(saved, 1);
            Assert.AreEqual(450, back.Pity(Rarity.Rare));
            Assert.AreEqual(p.Random.State, back.Random.State);

            var broken = new SavedProgress { seed = 0, pity = new List<int> { -5, 99999, 3, 4, 5, 6, 7, 8, 9, 10 } };
            var fixedUp = PlayerProgress.Read(broken, 5);
            Assert.AreEqual(0, fixedUp.Pity(Rarity.Common));
            Assert.AreEqual(1000, fixedUp.Pity(Rarity.Uncommon));
            Assert.AreNotEqual(0u, fixedUp.Random.State);
            Assert.AreEqual(0, PlayerProgress.Read(null, 3).Pity(Rarity.Epic), "alter Spielstand ohne Fortschritt");
        }

        /// <summary>Für jede Stufe, die man umwandeln kann, gibt es Gegenstände als Ergebnis.</summary>
        [Test]
        public void EveryRarity_HasItemsToReceive()
        {
            var items = AssetDatabase.FindAssets("t:ItemDefinition").Select(g => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToList();
            foreach (var r in RarityUtil.All)
                Assert.IsTrue(items.Any(i => i.Rarity == r), $"keine Gegenstände der Stufe {RarityUtil.GermanName(r)}");
        }
    }
}
