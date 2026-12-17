using UnityEngine;
using WarOfChampions.Core.Battlefield;

namespace WarOfChampions.Game
{
    /// <summary>
    /// Übersetzt Raster-Felder in Bildschirm-Positionen (Querformat, nur die eigene Seite).
    /// Die Blöcke liegen nebeneinander: links ganz hinten, rechts ganz vorne (Richtung Gegner).
    /// Jeder Block ist 3 Felder breit und 6 Felder hoch, dazwischen je eine leere Ödland-Spalte.
    /// </summary>
    public sealed class BoardMapping
    {
        public FormationLayout Layout { get; }
        public float CellSize { get; }
        /// <summary>Linke untere Ecke des Spielfelds in Welt-Einheiten.</summary>
        public Vector2 Origin { get; }

        public BoardMapping(FormationLayout layout, float cellSize, Vector2 origin)
        {
            Layout = layout;
            CellSize = cellSize;
            Origin = origin;
        }

        public int ScreenColumns => Layout.RowsPerSide;
        public int ScreenRows => Layout.Columns;
        public float Width => ScreenColumns * CellSize;
        public float Height => ScreenRows * CellSize;

        /// <summary>Mitte eines Feldes in Welt-Einheiten.</summary>
        public Vector2 CellCenter(CellCoord c)
        {
            var x = c.Row;
            var y = Layout.Columns - 1 - c.Column;
            return Origin + new Vector2((x + 0.5f) * CellSize, (y + 0.5f) * CellSize);
        }

        /// <summary>Welches eigene Feld liegt unter dieser Welt-Position? false = außerhalb.</summary>
        public bool TryGetCell(Vector2 world, out CellCoord cell)
        {
            var local = (world - Origin) / CellSize;
            var x = Mathf.FloorToInt(local.x);
            var y = Mathf.FloorToInt(local.y);
            cell = new CellCoord(x, Layout.Columns - 1 - y);
            return x >= 0 && x < ScreenColumns && y >= 0 && y < ScreenRows;
        }

        /// <summary>Mitte über einem Block, für die Blocknummer.</summary>
        public Vector2 BlockLabelPosition(int blockIndex)
        {
            float minX = float.MaxValue, maxX = float.MinValue;
            foreach (var c in Layout.CellsOfBlock(Side.Player, blockIndex))
            {
                var p = CellCenter(c);
                minX = Mathf.Min(minX, p.x);
                maxX = Mathf.Max(maxX, p.x);
            }
            return new Vector2((minX + maxX) / 2f, Origin.y + Height + CellSize * 0.45f);
        }
    }
}
