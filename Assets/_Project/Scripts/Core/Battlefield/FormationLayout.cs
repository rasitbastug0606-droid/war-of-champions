using System;
using System.Collections.Generic;

namespace WarOfChampions.Core.Battlefield
{
    public enum Side
    {
        Player = 0,
        Enemy = 1,
    }

    public enum CellType
    {
        /// <summary>Feld in einem Block: hier darf man Einheiten aufstellen.</summary>
        Block = 0,
        /// <summary>Ödland-Reihe zwischen zwei Blöcken: nicht platzierbar.</summary>
        Separator = 1,
        /// <summary>Großes Ödland in der Mitte zwischen den Armeen: nicht platzierbar.</summary>
        MiddleWasteland = 2,
    }

    /// <summary>
    /// Ein Feld auf dem Schlachtfeld. Row läuft von der hintersten Reihe des Spielers (0)
    /// bis zur hintersten Reihe des Gegners. Column ist die Position quer dazu (0 bis Columns-1).
    /// </summary>
    public readonly struct CellCoord : IEquatable<CellCoord>
    {
        public readonly int Row;
        public readonly int Column;

        public CellCoord(int row, int column)
        {
            Row = row;
            Column = column;
        }

        public bool Equals(CellCoord other) => Row == other.Row && Column == other.Column;
        public override bool Equals(object obj) => obj is CellCoord other && Equals(other);
        public override int GetHashCode() => (Row * 397) ^ Column;
        public static bool operator ==(CellCoord a, CellCoord b) => a.Equals(b);
        public static bool operator !=(CellCoord a, CellCoord b) => !a.Equals(b);
        public override string ToString() => $"({Row}|{Column})";
    }

    /// <summary>
    /// Aufbau des Schlachtfelds (Grabenformation). Standard laut PRD:
    /// pro Seite 4 Blöcke à 3 Reihen × 6 Spalten, je 1 Ödland-Reihe zwischen den Blöcken,
    /// 4 Reihen Ödland in der Mitte. Die Gegnerseite ist gespiegelt.
    /// Reihen von hinten (Spieler) nach vorne:
    /// Block 3 | Ödland | Block 2 | Ödland | Block 1 | Ödland | Block 0 | MITTE | Block 0 | … (Gegner)
    /// Block 0 ist auf jeder Seite der vorderste, am nächsten zum Gegner.
    /// </summary>
    public sealed class FormationLayout
    {
        public int BlocksPerSide { get; }
        public int RowsPerBlock { get; }
        public int Columns { get; }
        public int SeparatorRows { get; }
        public int MiddleRows { get; }

        public FormationLayout(int blocksPerSide = 4, int rowsPerBlock = 3, int columns = 6, int separatorRows = 1, int middleRows = 4)
        {
            var errors = new List<string>();
            if (blocksPerSide < 1) errors.Add("Mindestens 1 Block pro Seite.");
            if (rowsPerBlock < 1) errors.Add("Mindestens 1 Reihe pro Block.");
            if (columns < 1) errors.Add("Mindestens 1 Spalte.");
            if (separatorRows < 0) errors.Add("Trennreihen dürfen nicht negativ sein.");
            if (middleRows < 0) errors.Add("Mitte darf nicht negativ sein.");
            if (errors.Count > 0) throw new ArgumentException(string.Join(" ", errors));

            BlocksPerSide = blocksPerSide;
            RowsPerBlock = rowsPerBlock;
            Columns = columns;
            SeparatorRows = separatorRows;
            MiddleRows = middleRows;
        }

        public static FormationLayout Default { get; } = new FormationLayout();

        /// <summary>Reihen einer Seite (Blöcke + Trennreihen).</summary>
        public int RowsPerSide => BlocksPerSide * RowsPerBlock + (BlocksPerSide - 1) * SeparatorRows;

        public int TotalRows => 2 * RowsPerSide + MiddleRows;

        /// <summary>Platzierbare Felder pro Seite (Standard: 4 × 3 × 6 = 72).</summary>
        public int PlaceableCellsPerSide => BlocksPerSide * RowsPerBlock * Columns;

        public int CellsPerBlock => RowsPerBlock * Columns;

        public bool InBounds(CellCoord c) => c.Row >= 0 && c.Row < TotalRows && c.Column >= 0 && c.Column < Columns;

        /// <summary>Zu welcher Seite gehört die Reihe? null = Mitte.</summary>
        public Side? SideOf(CellCoord c)
        {
            if (!InBounds(c)) return null;
            if (c.Row < RowsPerSide) return Side.Player;
            if (c.Row >= RowsPerSide + MiddleRows) return Side.Enemy;
            return null;
        }

        /// <summary>Reihe aus Sicht der eigenen Seite: 0 = ganz hinten, RowsPerSide-1 = ganz vorne.</summary>
        private int LocalRow(CellCoord c, Side side) => side == Side.Player ? c.Row : TotalRows - 1 - c.Row;

        public CellType TypeOf(CellCoord c)
        {
            if (!InBounds(c)) throw new ArgumentOutOfRangeException(nameof(c), c, "Feld liegt außerhalb.");
            var side = SideOf(c);
            if (side == null) return CellType.MiddleWasteland;
            return BlockIndexOf(c) >= 0 ? CellType.Block : CellType.Separator;
        }

        public bool IsPlaceable(CellCoord c) => InBounds(c) && TypeOf(c) == CellType.Block;

        /// <summary>Blocknummer (0 = vorderster Block) oder -1 für Ödland und außerhalb.</summary>
        public int BlockIndexOf(CellCoord c)
        {
            var side = SideOf(c);
            if (side == null) return -1;
            // Von vorne gezählt: 0 = direkt an der Mitte.
            var fromFront = RowsPerSide - 1 - LocalRow(c, side.Value);
            var period = RowsPerBlock + SeparatorRows;
            var block = fromFront / period;
            var inPeriod = fromFront % period;
            if (block >= BlocksPerSide || inPeriod >= RowsPerBlock) return -1;
            return block;
        }

        /// <summary>Das gegenüberliegende Feld auf der anderen Seite (Spiegelung an der Mitte).</summary>
        public CellCoord Mirror(CellCoord c) => new CellCoord(TotalRows - 1 - c.Row, c.Column);

        /// <summary>Alle Felder eines Blocks einer Seite.</summary>
        public IEnumerable<CellCoord> CellsOfBlock(Side side, int blockIndex)
        {
            if (blockIndex < 0 || blockIndex >= BlocksPerSide) throw new ArgumentOutOfRangeException(nameof(blockIndex));
            var period = RowsPerBlock + SeparatorRows;
            for (var r = 0; r < RowsPerBlock; r++)
            {
                var fromFront = blockIndex * period + r;
                var playerRow = RowsPerSide - 1 - fromFront;
                var row = side == Side.Player ? playerRow : TotalRows - 1 - playerRow;
                for (var col = 0; col < Columns; col++)
                    yield return new CellCoord(row, col);
            }
        }

        public IEnumerable<CellCoord> AllCells()
        {
            for (var row = 0; row < TotalRows; row++)
                for (var col = 0; col < Columns; col++)
                    yield return new CellCoord(row, col);
        }
    }
}
