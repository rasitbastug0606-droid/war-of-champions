using WarOfChampions.Core.Battlefield;

namespace WarOfChampions.Core.Combat
{
    public enum BattleEventType
    {
        Move,
        Attack,
        Death,
        End,
    }

    /// <summary>CP-16: Wie ein Angriff ausging.</summary>
    public enum HitKind
    {
        Normal,
        Critical,
        Miss,
        /// <summary>CP-17: Ansturm eines Reiters (ohne Krit).</summary>
        Charge,
    }

    /// <summary>
    /// Was in einem Tick passiert ist. Die Grafik (CP-08) spielt nur diese Ereignisse ab.
    /// </summary>
    public readonly struct BattleEvent
    {
        public readonly int Tick;
        public readonly BattleEventType Type;
        public readonly int UnitId;
        public readonly int TargetId;
        public readonly CellCoord From;
        public readonly CellCoord To;
        /// <summary>Schaden bei Attack (0 bei einem Fehlschlag).</summary>
        public readonly int Amount;
        /// <summary>CP-16: Normal, kritisch oder verfehlt (nur bei Attack).</summary>
        public readonly HitKind Hit;

        public BattleEvent(int tick, BattleEventType type, int unitId, int targetId, CellCoord from, CellCoord to, int amount,
            HitKind hit = HitKind.Normal)
        {
            Tick = tick;
            Type = type;
            UnitId = unitId;
            TargetId = targetId;
            From = from;
            To = to;
            Amount = amount;
            Hit = hit;
        }

        public override string ToString() =>
            $"{Tick}:{Type}:{UnitId}->{TargetId}:{From}->{To}:{Amount}" + (Hit == HitKind.Normal ? "" : ":" + Hit);
    }
}
