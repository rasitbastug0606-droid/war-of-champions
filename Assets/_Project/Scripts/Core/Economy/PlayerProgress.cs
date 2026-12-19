using System;
using System.Collections.Generic;

namespace WarOfChampions.Core.Economy
{
    /// <summary>
    /// CP-21: Fortschritt außerhalb der Armee (Konverter-Pech-Schutz, Zufallszustand).
    /// CP-22: Währungen (Gold, Kristalle), gewonnene Level, Garantie-Zähler der Kisten.
    /// Beim Laden wird jeder Wert in sinnvolle Grenzen gebracht, damit eine kaputte Datei nichts kaputt macht.
    /// </summary>
    public sealed class PlayerProgress
    {
        public const int MaxCurrency = 9999999;
        public const int MaxListEntries = 500;

        /// <summary>Pech-Schutz des Konverters je Quell-Seltenheit, in Promille (0 bis 1000).</summary>
        public readonly int[] ConverterPity = new int[RarityUtil.Count];
        public GameRandom Random { get; private set; }

        public int Gold { get; private set; }
        public int Crystals { get; private set; }
        /// <summary>CP-24: Höchstes geschafftes Turm-Stockwerk (0 = noch keins).</summary>
        public int TowerFloor { get; private set; }
        public const int MaxTowerFloor = 100000;

        /// <summary>CP-24: Stockwerk geschafft. True = zum ersten Mal (dann gibt es die Belohnung).</summary>
        public bool ClearTowerFloor(int floor)
        {
            if (floor != TowerFloor + 1 || floor > MaxTowerFloor) return false;
            TowerFloor = floor;
            return true;
        }
        private readonly HashSet<string> wonLevels = new HashSet<string>();
        private readonly Dictionary<string, int> chestPity = new Dictionary<string, int>();

        public PlayerProgress(uint seed) { Random = new GameRandom(seed); }

        public int Pity(Rarity r) => ConverterPity[(int)r];
        public void SetPity(Rarity r, int value) => ConverterPity[(int)r] = Clamp(value, 0, 1000);

        public static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;

        // ---------- CP-22: Währungen ----------

        public int Balance(Currency c) => c == Currency.Gold ? Gold : Crystals;

        public void Add(Currency c, int amount)
        {
            if (amount <= 0) return;
            if (c == Currency.Gold) Gold = (int)Math.Min(MaxCurrency, (long)Gold + amount);
            else Crystals = (int)Math.Min(MaxCurrency, (long)Crystals + amount);
        }

        /// <summary>Bezahlt, wenn genug da ist. False = zu wenig (nichts wird abgezogen).</summary>
        public bool TrySpend(Currency c, int amount)
        {
            if (amount < 0 || Balance(c) < amount) return false;
            if (c == Currency.Gold) Gold -= amount;
            else Crystals -= amount;
            return true;
        }

        /// <summary>Zum Testen (Sandbox): mindestens so viel von jeder Währung.</summary>
        public void TopUp(int gold, int crystals)
        {
            if (Gold < gold) Gold = Clamp(gold, 0, MaxCurrency);
            if (Crystals < crystals) Crystals = Clamp(crystals, 0, MaxCurrency);
        }

        public bool HasWon(string levelId) => levelId != null && wonLevels.Contains(levelId);

        /// <summary>Merkt einen Sieg. True = zum ersten Mal gewonnen.</summary>
        public bool MarkWon(string levelId) => !string.IsNullOrEmpty(levelId) && wonLevels.Count < MaxListEntries && wonLevels.Add(levelId);

        public int ChestPity(string chestId) => chestId != null && chestPity.TryGetValue(chestId, out var n) ? n : 0;
        public void SetChestPity(string chestId, int value)
        {
            if (string.IsNullOrEmpty(chestId)) return;
            chestPity[chestId] = Clamp(value, 0, 10000);
        }

        // ---------- Spielstand ----------

        public SavedProgress Write()
        {
            var s = new SavedProgress { seed = Random.State, gold = Gold, crystals = Crystals, towerFloor = TowerFloor };
            s.pity.AddRange(ConverterPity);
            s.wonLevels.AddRange(wonLevels);
            s.wonLevels.Sort(StringComparer.Ordinal);
            foreach (var kv in chestPity) s.chestPity.Add(new SavedCounter { id = kv.Key, value = kv.Value });
            s.chestPity.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            return s;
        }

        /// <summary>Liest den Fortschritt. Fehlt er (alter Spielstand), gibt es einen frischen mit fallbackSeed.</summary>
        public static PlayerProgress Read(SavedProgress s, uint fallbackSeed)
        {
            var p = new PlayerProgress(s != null && s.seed != 0 ? s.seed : fallbackSeed);
            if (s == null) return p;
            if (s.pity != null)
                for (var i = 0; i < s.pity.Count && i < RarityUtil.Count; i++) p.SetPity((Rarity)i, s.pity[i]);
            p.Gold = Clamp(s.gold, 0, MaxCurrency);
            p.Crystals = Clamp(s.crystals, 0, MaxCurrency);
            p.TowerFloor = Clamp(s.towerFloor, 0, MaxTowerFloor);
            if (s.wonLevels != null)
                foreach (var id in s.wonLevels)
                    if (!string.IsNullOrEmpty(id) && id.Length <= 64) p.MarkWon(id);
            if (s.chestPity != null)
                foreach (var c in s.chestPity)
                    if (c != null && !string.IsNullOrEmpty(c.id) && c.id.Length <= 64 && p.chestPity.Count < MaxListEntries) p.SetChestPity(c.id, c.value);
            return p;
        }
    }

    public enum Currency
    {
        Gold = 0,
        Crystals = 1,
    }

    /// <summary>CP-21: Fortschritt im Spielstand (nur Zahlen und Texte). Neue Felder nur hinten anhängen.</summary>
    [Serializable]
    public class SavedProgress
    {
        public uint seed;
        public List<int> pity = new List<int>();
        // CP-22
        public int gold;
        public int crystals;
        public int towerFloor;
        public List<string> wonLevels = new List<string>();
        public List<SavedCounter> chestPity = new List<SavedCounter>();
    }

    [Serializable]
    public class SavedCounter
    {
        public string id;
        public int value;
    }
}
