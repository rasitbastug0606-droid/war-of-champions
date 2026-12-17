using System.Linq;
using NUnit.Framework;
using WarOfChampions.Core;
using WarOfChampions.Core.Battlefield;

namespace WarOfChampions.Tests
{
    public class FormationLayoutTests
    {
        private static FormationLayout L => FormationLayout.Default;

        [Test]
        public void Default_Has72PlaceableCellsPerSide()
        {
            Assert.AreEqual(72, L.PlaceableCellsPerSide);
            var player = L.AllCells().Count(c => L.IsPlaceable(c) && L.SideOf(c) == Side.Player);
            var enemy = L.AllCells().Count(c => L.IsPlaceable(c) && L.SideOf(c) == Side.Enemy);
            Assert.AreEqual(72, player);
            Assert.AreEqual(72, enemy);
            Assert.AreEqual(18, L.CellsPerBlock);
        }

        [Test]
        public void Default_RowStructure()
        {
            // 4 Blöcke × 3 Reihen + 3 Trennreihen = 15 pro Seite, Mitte 4 → 34 Reihen, 6 Spalten.
            Assert.AreEqual(15, L.RowsPerSide);
            Assert.AreEqual(34, L.TotalRows);
            Assert.AreEqual(6, L.Columns);

            var expectedPlayer = "BBBSBBBSBBBSBBB"; // von hinten (Reihe 0) nach vorne
            for (var row = 0; row < 15; row++)
            {
                var type = L.TypeOf(new CellCoord(row, 0));
                Assert.AreEqual(expectedPlayer[row] == 'B' ? CellType.Block : CellType.Separator, type, $"Reihe {row}");
            }
            for (var row = 15; row < 19; row++)
                Assert.AreEqual(CellType.MiddleWasteland, L.TypeOf(new CellCoord(row, 3)), $"Reihe {row}");
        }

        [Test]
        public void Block0_IsFrontmostOnBothSides()
        {
            Assert.AreEqual(0, L.BlockIndexOf(new CellCoord(14, 0)), "vorderste Spielerreihe");
            Assert.AreEqual(3, L.BlockIndexOf(new CellCoord(0, 0)), "hinterste Spielerreihe");
            Assert.AreEqual(0, L.BlockIndexOf(new CellCoord(19, 0)), "vorderste Gegnerreihe");
            Assert.AreEqual(3, L.BlockIndexOf(new CellCoord(33, 0)), "hinterste Gegnerreihe");
            Assert.AreEqual(-1, L.BlockIndexOf(new CellCoord(11, 0)), "Trennreihe");
            Assert.AreEqual(-1, L.BlockIndexOf(new CellCoord(16, 0)), "Mitte");
        }

        [Test]
        public void EnemySide_IsExactMirror()
        {
            foreach (var cell in L.AllCells())
            {
                var mirror = L.Mirror(cell);
                Assert.AreEqual(L.TypeOf(cell), L.TypeOf(mirror), cell.ToString());
                Assert.AreEqual(L.BlockIndexOf(cell), L.BlockIndexOf(mirror), cell.ToString());
                Assert.AreEqual(cell, L.Mirror(mirror));
                if (L.SideOf(cell) == Side.Player) Assert.AreEqual(Side.Enemy, L.SideOf(mirror));
            }
        }

        [Test]
        public void CellsOfBlock_Gives18PlaceableCellsOfThatBlock()
        {
            foreach (var side in new[] { Side.Player, Side.Enemy })
            for (var b = 0; b < 4; b++)
            {
                var cells = L.CellsOfBlock(side, b).ToList();
                Assert.AreEqual(18, cells.Count);
                Assert.IsTrue(cells.All(c => L.IsPlaceable(c) && L.BlockIndexOf(c) == b && L.SideOf(c) == side));
            }
        }

        [Test]
        public void MiddleWidth_IsConfigurable()
        {
            var wide = new FormationLayout(middleRows: 6);
            Assert.AreEqual(36, wide.TotalRows);
            Assert.AreEqual(72, wide.PlaceableCellsPerSide);
            Assert.AreEqual(Side.Enemy, wide.SideOf(new CellCoord(21, 0)));
            Assert.IsNull(wide.SideOf(new CellCoord(20, 0)));
        }

        [Test]
        public void InvalidLayout_Throws()
        {
            Assert.Throws<System.ArgumentException>(() => new FormationLayout(blocksPerSide: 0));
            Assert.Throws<System.ArgumentException>(() => new FormationLayout(middleRows: -1));
        }
    }

    public class FormationPlacementTests
    {
        private static FormationLayout L => FormationLayout.Default;

        [Test]
        public void Place_OnBlockCellWorks_AnyBlock()
        {
            var f = new Formation(L, Side.Player, capacity: 10);
            Assert.AreEqual(PlacementResult.Ok, f.Place(1, new CellCoord(14, 0)), "vorne");
            Assert.AreEqual(PlacementResult.Ok, f.Place(2, new CellCoord(0, 5)), "Nahkämpfer ganz hinten ist erlaubt");
            Assert.AreEqual(2, f.Count);
            Assert.AreEqual(1, f.OccupantAt(new CellCoord(14, 0)));
        }

        [Test]
        public void Place_OnWastelandIsRejected()
        {
            var f = new Formation(L, Side.Player, 10);
            Assert.AreEqual(PlacementResult.NotPlaceable, f.Place(1, new CellCoord(3, 0)), "Trennreihe");
            Assert.AreEqual(PlacementResult.NotPlaceable, f.Place(2, new CellCoord(16, 0)), "Mitte");
            Assert.AreEqual(0, f.Count);
        }

        [Test]
        public void Place_OnOtherSideOrOutsideIsRejected()
        {
            var f = new Formation(L, Side.Player, 10);
            Assert.AreEqual(PlacementResult.WrongSide, f.Place(1, new CellCoord(20, 0)));
            Assert.AreEqual(PlacementResult.OutOfBounds, f.Place(2, new CellCoord(0, 6)));
            Assert.AreEqual(PlacementResult.OutOfBounds, f.Place(3, new CellCoord(-1, 0)));
        }

        [Test]
        public void Place_OccupiedCellIsRejected()
        {
            var f = new Formation(L, Side.Player, 10);
            f.Place(1, new CellCoord(0, 0));
            Assert.AreEqual(PlacementResult.Occupied, f.Place(2, new CellCoord(0, 0)));
            Assert.AreEqual(PlacementResult.AlreadyPlaced, f.Place(1, new CellCoord(1, 1)));
        }

        [Test]
        public void Capacity_IsNumberOfOwnedUnits()
        {
            var f = new Formation(L, Side.Player, capacity: 2);
            Assert.AreEqual(PlacementResult.Ok, f.Place(1, new CellCoord(0, 0)));
            Assert.AreEqual(PlacementResult.Ok, f.Place(2, new CellCoord(0, 1)));
            Assert.IsTrue(f.IsFull);
            Assert.AreEqual(PlacementResult.CapacityReached, f.Place(3, new CellCoord(0, 2)));

            f.Remove(1);
            Assert.AreEqual(PlacementResult.Ok, f.Place(3, new CellCoord(0, 2)));
        }

        [Test]
        public void Capacity_AllowsFullSide()
        {
            var f = new Formation(L, Side.Player, capacity: 100);
            var id = 0;
            foreach (var cell in L.AllCells().Where(c => L.IsPlaceable(c) && L.SideOf(c) == Side.Player))
                Assert.AreEqual(PlacementResult.Ok, f.Place(id++, cell));
            Assert.AreEqual(72, f.Count);
        }

        [Test]
        public void Remove_FreesCells()
        {
            var f = new Formation(L, Side.Player, 10);
            f.Place(1, new CellCoord(0, 0));
            Assert.IsTrue(f.Remove(1));
            Assert.IsNull(f.OccupantAt(new CellCoord(0, 0)));
            Assert.IsFalse(f.Remove(1));
        }

        [Test]
        public void Move_KeepsUnitIfTargetInvalid()
        {
            var f = new Formation(L, Side.Player, 1);
            f.Place(1, new CellCoord(0, 0));
            Assert.AreEqual(PlacementResult.NotPlaceable, f.Move(1, new CellCoord(3, 0)));
            Assert.AreEqual(1, f.OccupantAt(new CellCoord(0, 0)));

            // Umsetzen geht auch bei voller Kapazität.
            Assert.AreEqual(PlacementResult.Ok, f.Move(1, new CellCoord(14, 5)));
            Assert.IsNull(f.OccupantAt(new CellCoord(0, 0)));
            Assert.AreEqual(1, f.OccupantAt(new CellCoord(14, 5)));
        }

        [Test]
        public void Footprint_MountedUnitUsesTwoCellsInsideOneBlock()
        {
            var f = new Formation(L, Side.Player, 10);
            var mounted = new Footprint(1, 2);
            Assert.AreEqual(PlacementResult.Ok, f.Place(1, new CellCoord(0, 0), mounted));
            Assert.AreEqual(1, f.OccupantAt(new CellCoord(1, 0)));
            Assert.AreEqual(PlacementResult.Occupied, f.Place(2, new CellCoord(1, 0)));

            // Über eine Trennreihe hinweg geht es nicht (Reihe 2 = Block, Reihe 3 = Ödland).
            Assert.AreEqual(PlacementResult.NotPlaceable, f.Place(3, new CellCoord(2, 3), mounted));
            // Ein 2×2-Gerät am rechten Rand ragt hinaus.
            Assert.AreEqual(PlacementResult.OutOfBounds, f.Place(4, new CellCoord(4, 5), new Footprint(2, 2)));
            Assert.AreEqual(PlacementResult.InvalidFootprint, f.Place(5, new CellCoord(4, 0), new Footprint(0, 1)));
        }

        [Test]
        public void Block_SixRidersAndSixFootSoldiersFillIt()
        {
            // Reiter: 1 breit, 2 tief (Richtung Gegner). Ein Block ist 6 breit und 3 tief.
            var f = new Formation(L, Side.Player, capacity: 12);
            var rider = new Footprint(width: 1, depth: 2);
            var block = L.CellsOfBlock(Side.Player, 0).ToList();
            var rearRow = block.Min(c => c.Row);
            var id = 0;
            for (var col = 0; col < 6; col++)
                Assert.AreEqual(PlacementResult.Ok, f.Place(id++, new CellCoord(rearRow, col), rider), $"Reiter {col}");
            for (var col = 0; col < 6; col++)
                Assert.AreEqual(PlacementResult.Ok, f.Place(id++, new CellCoord(rearRow + 2, col)), $"Fußtruppe {col}");

            Assert.AreEqual(12, f.Count);
            Assert.IsTrue(block.All(c => f.OccupantAt(c) != null), "alle 18 Felder belegt");
            Assert.AreEqual(PlacementResult.CapacityReached, f.Place(99, new CellCoord(0, 0)));
        }

        [Test]
        public void Catapult_FullBlockDepthTwoWide_ThreeFillABlock()
        {
            // Belagerungswaffe: ganze Blocktiefe (3 Richtung Gegner) × 2 breit = 6 Felder.
            var f = new Formation(L, Side.Player, 10);
            var catapult = new Footprint(width: 2, depth: 3);
            Assert.AreEqual(6, catapult.CellCount);
            var block = L.CellsOfBlock(Side.Player, 0).ToList();
            var rearRow = block.Min(c => c.Row);
            for (var i = 0; i < 3; i++)
                Assert.AreEqual(PlacementResult.Ok, f.Place(i, new CellCoord(rearRow, i * 2), catapult), $"Katapult {i}");
            Assert.IsTrue(block.All(c => f.OccupantAt(c) != null), "3 Katapulte füllen alle 18 Felder");
            // Eine Reihe weiter vorne würde es in die Ödland-/Mittelreihe ragen.
            var g = new Formation(L, Side.Player, 10);
            Assert.AreEqual(PlacementResult.NotPlaceable, g.Place(9, new CellCoord(rearRow + 1, 0), catapult));
        }

        [Test]
        public void Mirrored_PutsSameFormationOnEnemySide()
        {
            var f = new Formation(L, Side.Player, 10);
            f.Place(1, new CellCoord(14, 2));
            f.Place(2, new CellCoord(0, 0), new Footprint(1, 2));

            var enemy = f.Mirrored();
            Assert.AreEqual(Side.Enemy, enemy.Side);
            Assert.AreEqual(2, enemy.Count);
            Assert.AreEqual(1, enemy.OccupantAt(new CellCoord(19, 2)), "vorne bleibt vorne");
            Assert.AreEqual(2, enemy.OccupantAt(new CellCoord(33, 0)));
            Assert.AreEqual(2, enemy.OccupantAt(new CellCoord(32, 0)));
            foreach (var p in enemy.Placements)
                foreach (var cell in p.Cells())
                    Assert.IsTrue(L.IsPlaceable(cell) && L.SideOf(cell) == Side.Enemy);
        }

        [Test]
        public void SameInputs_GiveSameOrder()
        {
            Formation Build()
            {
                var f = new Formation(L, Side.Player, 10);
                f.Place(5, new CellCoord(0, 0));
                f.Place(2, new CellCoord(4, 0));
                f.Place(9, new CellCoord(8, 0));
                return f;
            }
            CollectionAssert.AreEqual(Build().Placements.Select(p => p.UnitId), Build().Placements.Select(p => p.UnitId));
            CollectionAssert.AreEqual(new[] { 5, 2, 9 }, Build().Placements.Select(p => p.UnitId));
        }
    }
}
