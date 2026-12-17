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
        /// <summary>Schaden bei Attack.</summary>
        public readonly int Amount;

        public BattleEvent(int tick, BattleEventType type, int unitId, int targetId, CellCoord from, CellCoord to, int amount)
        {
            Tick = tick;
            Type = type;
            UnitId = unitId;
            TargetId = targetId;
            From = from;
            To = to;
            Amount = amount;
        }

        public override string ToString() => $"{Tick}:{Type}:{UnitId}->{TargetId}:{From}->{To}:{Amount}";
    }
}
