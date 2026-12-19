using System;
using System.Collections.Generic;

namespace WarOfChampions.Core.Economy
{
    /// <summary>
    /// CP-21: Fortschritt außerhalb der Armee (Konverter-Pech-Schutz, Zufallszustand, später Währungen und Turm).
    /// Beim Laden wird jeder Wert in sinnvolle Grenzen gebracht, damit eine kaputte Datei nichts kaputt macht.
    /// </summary>
    public sealed class PlayerProgress
    {
        public const int MaxCurrency = 9999999;

        /// <summary>Pech-Schutz des Konverters je Quell-Seltenheit, in Promille (0 bis 1000).</summary>
        public readonly int[] ConverterPity = new int[RarityUtil.Count];
        public GameRandom Random { get; private set; }

        public PlayerProgress(uint seed) { Random = new GameRandom(seed); }

        public int Pity(Rarity r) => ConverterPity[(int)r];
        public void SetPity(Rarity r, int value) => ConverterPity[(int)r] = Clamp(value, 0, 1000);

        public static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;

        public SavedProgress Write()
        {
            var s = new SavedProgress { seed = Random.State };
            s.pity.AddRange(ConverterPity);
            return s;
        }

        /// <summary>Liest den Fortschritt. Fehlt er (alter Spielstand), gibt es einen frischen mit fallbackSeed.</summary>
        public static PlayerProgress Read(SavedProgress s, uint fallbackSeed)
        {
            var p = new PlayerProgress(s != null && s.seed != 0 ? s.seed : fallbackSeed);
            if (s?.pity != null)
                for (var i = 0; i < s.pity.Count && i < RarityUtil.Count; i++) p.SetPity((Rarity)i, s.pity[i]);
            return p;
        }
    }

    /// <summary>CP-21: Fortschritt im Spielstand (nur Zahlen). Neue Felder nur hinten anhängen.</summary>
    [Serializable]
    public class SavedProgress
    {
        public uint seed;
        public List<int> pity = new List<int>();
    }
}
