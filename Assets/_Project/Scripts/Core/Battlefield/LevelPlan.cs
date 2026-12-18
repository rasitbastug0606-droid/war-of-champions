using System;
using System.Collections.Generic;

namespace WarOfChampions.Core.Battlefield
{
    /// <summary>Ein Trupp einer festen Gegner-Armee: so viele Figuren in diesen Block.</summary>
    public readonly struct SquadPlan
    {
        public readonly int Block;
        public readonly int Count;

        public SquadPlan(int block, int count)
        {
            Block = block;
            Count = count;
        }
    }

    /// <summary>
    /// CP-14: Verteilt die Trupps eines Levels auf die Felder einer Seite, immer gleich (deterministisch).
    /// Pro Block wird vorne angefangen, jede Reihe von der Mitte nach außen. Trupps im selben Block
    /// stehen hintereinander: der erste Trupp vorne, der nächste dahinter (z. B. Schwerter vorne, Speere dahinter).
    /// Was nicht mehr in den Block passt, wird weggelassen.
    /// </summary>
    public static class LevelPlan
    {
        public static List<(CellCoord cell, int squad)> Place(FormationLayout layout, Side side, IReadOnlyList<SquadPlan> squads)
        {
            if (layout == null) throw new ArgumentNullException(nameof(layout));
            var result = new List<(CellCoord, int)>();
            if (squads == null) return result;

            var nextFree = new int[layout.BlocksPerSide];
            var order = new List<CellCoord>[layout.BlocksPerSide];
            for (var s = 0; s < squads.Count; s++)
            {
                var squad = squads[s];
                if (squad.Block < 0 || squad.Block >= layout.BlocksPerSide || squad.Count <= 0) continue;
                var cells = order[squad.Block] ??= FrontFirst(layout, side, squad.Block);
                for (var i = 0; i < squad.Count && nextFree[squad.Block] < cells.Count; i++)
                    result.Add((cells[nextFree[squad.Block]++], s));
            }
            return result;
        }

        /// <summary>Felder eines Blocks: vorderste Reihe zuerst, in jeder Reihe die Mitte zuerst.</summary>
        public static List<CellCoord> FrontFirst(FormationLayout layout, Side side, int block)
        {
            var columns = CenterOut(layout.Columns);
            var rows = new List<int>();
            foreach (var cell in layout.CellsOfBlock(side, block))
                if (!rows.Contains(cell.Row)) rows.Add(cell.Row); // CellsOfBlock liefert die vorderste Reihe zuerst
            var list = new List<CellCoord>();
            foreach (var row in rows)
                foreach (var col in columns)
                    list.Add(new CellCoord(row, col));
            return list;
        }

        /// <summary>Spalten von der Mitte nach außen, z. B. bei 6: 2, 3, 1, 4, 0, 5.</summary>
        public static List<int> CenterOut(int columns)
        {
            var list = new List<int>();
            var left = (columns - 1) / 2;
            var right = left + 1;
            while (left >= 0 || right < columns)
            {
                if (left >= 0) list.Add(left--);
                if (right < columns) list.Add(right++);
            }
            return list;
        }
    }
}
