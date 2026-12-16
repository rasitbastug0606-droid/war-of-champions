using NUnit.Framework;
using UnityEngine;
using WarOfChampions.Core.Battlefield;
using WarOfChampions.Game;

namespace WarOfChampions.Tests
{
    /// <summary>CP-06: Feld ↔ Bildschirm-Position im Querformat.</summary>
    public class BoardMappingTests
    {
        private static BoardMapping M => new BoardMapping(FormationLayout.Default, 2f, new Vector2(-15f, -3.5f));

        [Test]
        public void Board_Is15WideAnd6High()
        {
            Assert.AreEqual(15, M.ScreenColumns);
            Assert.AreEqual(6, M.ScreenRows);
            Assert.AreEqual(30f, M.Width);
            Assert.AreEqual(12f, M.Height);
        }

        [Test]
        public void EveryCell_RoundTripsThroughScreenPosition()
        {
            var m = M;
            for (var row = 0; row < 15; row++)
            for (var col = 0; col < 6; col++)
            {
                var cell = new CellCoord(row, col);
                Assert.IsTrue(m.TryGetCell(m.CellCenter(cell), out var back));
                Assert.AreEqual(cell, back);
            }
        }

        [Test]
        public void RearIsLeft_FrontIsRight_Column0IsTop()
        {
            var m = M;
            Assert.Less(m.CellCenter(new CellCoord(0, 0)).x, m.CellCenter(new CellCoord(14, 0)).x);
            Assert.Greater(m.CellCenter(new CellCoord(0, 0)).y, m.CellCenter(new CellCoord(0, 5)).y);
        }

        [Test]
        public void OutsideBoard_IsNoCell()
        {
            Assert.IsFalse(M.TryGetCell(new Vector2(-16f, 0f), out _));
            Assert.IsFalse(M.TryGetCell(new Vector2(0f, -8f), out _));
            Assert.IsFalse(M.TryGetCell(new Vector2(15.5f, 0f), out _));
        }

        [Test]
        public void BlockLabels_AreAboveTheirBlocks_Block1IsFrontmost()
        {
            var m = M;
            var front = m.BlockLabelPosition(0);
            var rear = m.BlockLabelPosition(3);
            Assert.Greater(front.x, rear.x, "Block „1“ liegt rechts, Richtung Gegner");
            Assert.Greater(front.y, m.Origin.y + m.Height);
        }
    }
}
