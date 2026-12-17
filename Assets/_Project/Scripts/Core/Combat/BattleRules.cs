namespace WarOfChampions.Core.Combat
{
    /// <summary>
    /// Zahlen der Kampfsimulation. Alles Platzhalter, Balancing später (Phase 7).
    /// 1 Tick = 0,1 Sekunden.
    /// </summary>
    public sealed class BattleRules
    {
        public int TicksPerSecond = 10;
        /// <summary>Kampf endet spätestens nach so vielen Ticks (3 Minuten).</summary>
        public int MaxTicks = 1800;
        /// <summary>So viele Ticks braucht eine Einheit für ein Feld.</summary>
        public int TicksPerCell = 5;
        public int MeleeAttackTicks = 10;
        public int RangedAttackTicks = 15;
        /// <summary>Lebenspunkte = BaseHealth + HealthPerResilience × RES.</summary>
        public int BaseHealth = 40;
        public int HealthPerResilience = 2;
        /// <summary>Schaden = Waffe + STR (Nahkampf) bzw. DEX (Fernkampf) geteilt durch diesen Wert.</summary>
        public int AttributeDamageDivisor = 2;
        /// <summary>Weniger Schaden: RES des Ziels geteilt durch diesen Wert.</summary>
        public int ResilienceArmorDivisor = 4;
        /// <summary>Ein Schild hält so viel Schaden pro Treffer ab.</summary>
        public int ShieldBlock = 2;
        public int MinimumDamage = 1;

        public static BattleRules Default => new BattleRules();
    }
}
