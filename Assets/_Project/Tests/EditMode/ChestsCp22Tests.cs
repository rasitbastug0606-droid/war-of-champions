using System.Collections.Generic;
using NUnit.Framework;
using WarOfChampions.Core;
using WarOfChampions.Core.Economy;

namespace WarOfChampions.Tests
{
    /// <summary>CP-22: Kisten (Chancen, Garantie), Belohnungen und Währungen im Spielstand.</summary>
    public class ChestsCp22Tests
    {
        private sealed class Thing
        {
            public Rarity Rarity;
            public Thing(Rarity r) { Rarity = r; }
        }

        private static readonly Dictionary<Rarity, List<Thing>> Catalog = BuildCatalog();

        private static Dictionary<Rarity, List<Thing>> BuildCatalog()
        {
            var d = new Dictionary<Rarity, List<Thing>>();
            for (var r = 0; r < RarityUtil.Count; r++)
                d[(Rarity)r] = new List<Thing> { new Thing((Rarity)r), new Thing((Rarity)r) };
            return d;
        }

        private static IReadOnlyList<Thing> Pool(Rarity r) => Catalog[r];

        [Test]
        public void DefaultChests_AreValid()
        {
            var errors = new List<string>();
            foreach (var c in Chests.Default) c.Validate(errors);
            Assert.IsEmpty(errors, string.Join("\n", errors));
            Assert.AreEqual(3, Chests.Default.Count);
        }

        [Test]
        public void Validate_FindsBrokenOdds()
        {
            var errors = new List<string>();
            new ChestType { Name = "X", Price = 1, OddsPermille = new[] { 500, 0, 0, 0, 0, 0, 0 }, GuaranteeRarity = Rarity.Rare, GuaranteeAfter = 3 }.Validate(errors);
            Assert.AreEqual(2, errors.Count, string.Join("\n", errors)); // Summe falsch + Garantie auf Stufe ohne Chance
        }

        [Test]
        public void Odds_HoldOverManyRolls()
        {
            var rng = new GameRandom(42);
            var wood = Chests.Default[0];
            var counts = new int[RarityUtil.Count];
            const int n = 100000;
            for (var i = 0; i < n; i++) counts[(int)Chests.RollRarity(wood.OddsPermille, rng)]++;
            for (var r = 0; r < RarityUtil.Count; r++)
                Assert.AreEqual(wood.OddsPermille[r] / 1000.0, counts[r] / (double)n, 0.01, $"Stufe {r}");
        }

        [Test]
        public void Guarantee_ComesAtTheLatestOnTheNthChest()
        {
            foreach (var chest in Chests.Default)
            {
                for (uint seed = 1; seed <= 30; seed++)
                {
                    var rng = new GameRandom(seed);
                    var pity = 0;
                    var sinceHit = 0;
                    for (var k = 0; k < 60; k++)
                    {
                        var result = Chests.Open(chest, pity, rng, Pool);
                        Assert.AreEqual(chest.ItemCount, result.Items.Count);
                        sinceHit++;
                        var hit = result.Items.Exists(x => x.rarity >= chest.GuaranteeRarity);
                        if (hit) sinceHit = 0;
                        Assert.Less(sinceHit, chest.GuaranteeAfter, $"{chest.Name}: Garantie verpasst");
                        Assert.AreEqual(hit ? 0 : pity + 1, result.PityAfter);
                        pity = result.PityAfter;
                    }
                }
            }
        }

        [Test]
        public void Guarantee_LiftsOnlyTheWorstItem()
        {
            var wood = Chests.Default[0];
            // Pech-Zähler steht kurz vor der Garantie: die nächste Kiste muss mindestens ein Selten enthalten.
            for (uint seed = 1; seed <= 50; seed++)
            {
                var result = Chests.Open(wood, wood.GuaranteeAfter - 1, new GameRandom(seed), Pool);
                Assert.IsTrue(result.Items.Exists(x => x.rarity >= Rarity.Rare));
                Assert.AreEqual(0, result.PityAfter);
            }
            Assert.AreEqual(wood.GuaranteeAfter, Chests.UntilGuarantee(wood, 0));
            Assert.AreEqual(1, Chests.UntilGuarantee(wood, wood.GuaranteeAfter - 1));
        }

        [Test]
        public void MissingRarity_FallsBackToLowerOne()
        {
            var gold = Chests.Default[2];
            var onlyRare = new List<Thing> { new Thing(Rarity.Rare) };
            IReadOnlyList<Thing> Small(Rarity r) => r == Rarity.Rare ? onlyRare : new List<Thing>();
            var result = Chests.Open(gold, 0, new GameRandom(9), Small);
            Assert.AreEqual(gold.ItemCount, result.Items.Count, "Nie leere Kiste, solange es Gegenstände gibt");
            foreach (var (item, rarity) in result.Items) Assert.AreEqual(Rarity.Rare, rarity);
        }

        [Test]
        public void Rewards_GrowWithLevel_AndFirstWinIsWorthMore()
        {
            Assert.AreEqual(40, Rewards.GoldForWin(0));
            Assert.Greater(Rewards.GoldForWin(5), Rewards.GoldForWin(1));
            Assert.Greater(Rewards.FirstWinGold(3), Rewards.GoldForWin(3));
            Assert.Greater(Rewards.FirstWinCrystals(0), 0);
            Assert.AreEqual(40, Rewards.GoldForWin(-3), "kaputter Index gibt keinen Unsinn");
        }

        [Test]
        public void Wallet_SpendsOnlyWhatIsThere()
        {
            var p = new PlayerProgress(3);
            p.Add(Currency.Gold, 300);
            Assert.IsTrue(p.TrySpend(Currency.Gold, 150));
            Assert.IsFalse(p.TrySpend(Currency.Gold, 151), "nicht ins Minus");
            Assert.AreEqual(150, p.Gold);
            Assert.IsFalse(p.TrySpend(Currency.Crystals, 1));
            Assert.IsFalse(p.TrySpend(Currency.Gold, -50), "negativer Preis schenkt kein Gold");
            Assert.AreEqual(150, p.Gold);
            p.Add(Currency.Gold, -999);
            Assert.AreEqual(150, p.Gold, "negatives Hinzufügen wird ignoriert");
            p.TopUp(5000, 500);
            Assert.AreEqual(5000, p.Gold);
            Assert.AreEqual(500, p.Crystals);
        }

        [Test]
        public void Progress_SavesCurrencies_WinsAndChestPity_AndClampsBadValues()
        {
            var p = new PlayerProgress(11);
            p.Add(Currency.Gold, 1234);
            p.Add(Currency.Crystals, 56);
            Assert.IsTrue(p.MarkWon("level_02"));
            Assert.IsFalse(p.MarkWon("level_02"), "erster Sieg zählt nur einmal");
            p.SetChestPity("iron", 7);
            var back = PlayerProgress.Read(p.Write(), 1);
            Assert.AreEqual(1234, back.Gold);
            Assert.AreEqual(56, back.Crystals);
            Assert.IsTrue(back.HasWon("level_02"));
            Assert.AreEqual(7, back.ChestPity("iron"));

            var broken = new SavedProgress
            {
                gold = -100, crystals = int.MaxValue, wonLevels = null,
                chestPity = new List<SavedCounter> { new SavedCounter { id = "wood", value = -4 }, null, new SavedCounter { id = null, value = 3 } },
            };
            var fixedUp = PlayerProgress.Read(broken, 2);
            Assert.AreEqual(0, fixedUp.Gold);
            Assert.AreEqual(PlayerProgress.MaxCurrency, fixedUp.Crystals);
            Assert.IsFalse(fixedUp.HasWon("level_02"));
            Assert.AreEqual(0, fixedUp.ChestPity("wood"));
        }
    }
}
