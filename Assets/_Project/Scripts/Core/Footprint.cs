using System.Collections.Generic;

namespace WarOfChampions.Core
{
    /// <summary>
    /// Wie viele Felder eine Einheit oder ein Gerät belegt (Breite × Tiefe).
    /// Fußtruppen 1×1, Reiter 1 breit × 2 tief, Belagerungswaffen 2 breit × 3 tief, Monster bis 3×3.
    /// </summary>
    [System.Serializable]
    public struct Footprint
    {
        public const int MaxSize = 3;

        public int width;
        public int depth;

        public Footprint(int width, int depth)
        {
            this.width = width;
            this.depth = depth;
        }

        public static Footprint Single => new Footprint(1, 1);

        public int CellCount => width * depth;

        public void Validate(string context, List<string> errors)
        {
            if (width < 1 || width > MaxSize || depth < 1 || depth > MaxSize)
                errors.Add($"{context}: Größe {width}×{depth} ist ungültig (erlaubt 1 bis {MaxSize}).");
        }

        public override string ToString() => $"{width}×{depth}";
    }
}
