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

        // CP-16: Treffer und kritische Treffer. Ohne Zufall: Jede Einheit hat eine "Krit-Leiste" und eine
        // "Fehlschlag-Leiste". Jeder Angriff füllt sie um die Chance in Prozent; bei 100 passiert es und die
        // Leiste fängt von vorn an. 20 % Krit heißt also: genau jeder 5. Schlag. Fair, vorhersehbar, online-tauglich.
        /// <summary>Krit-Schaden in Prozent, wenn die Waffe nichts eigenes hat (150 = anderthalbfach).</summary>
        public int DefaultCritDamage = 150;
        /// <summary>DEX geteilt durch diesen Wert gibt zusätzliche Krit-Chance in Prozent.</summary>
        public int CritChancePerDexterityDivisor = 5;
        public int MaxCritChance = 60;
        /// <summary>Trefferchance bei gleicher DEX in Prozent.</summary>
        public int BaseHitChance = 95;
        /// <summary>Unterschied der DEX (Angreifer minus Ziel) geteilt durch diesen Wert verändert die Trefferchance.</summary>
        public int HitChancePerDexterityDivisor = 2;
        public int MinHitChance = 70;
        /// <summary>Startwert der Leisten (50 = in der Mitte, damit der erste Krit nicht zu spät kommt).</summary>
        public int MeterStart = 50;
        /// <summary>CP-18 (Rasit 19.12.2026): „keine Krits erstmal, zu schwer zu balancen für den Anfang“. Aus = kein Krit und
        /// kein Fehlschlag (jeder Schlag trifft normal). Der Code bleibt, damit man es später wieder einschalten kann.</summary>
        public bool CritsAndMisses = false;

        // CP-17: Reiter.
        /// <summary>Schneller als so viele Ticks pro Feld läuft niemand, auch nicht auf dem schnellsten Reittier.</summary>
        public int MinTicksPerCell = 2;
        /// <summary>Ansturm: Der erste Nahkampf-Schlag eines Reiters nach dem Laufen macht so viel Prozent Schaden.</summary>
        public int ChargeDamage = 150;

        public static BattleRules Default => new BattleRules();
    }
}
