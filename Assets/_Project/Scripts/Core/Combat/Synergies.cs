using System;
using System.Collections.Generic;

namespace WarOfChampions.Core.Combat
{
    /// <summary>
    /// CP-19: Kampf-Bonus in Prozent. Positiv = besser, negativ = Malus.
    /// Leben und Schaden vervielfachen die Werte, Tempo macht Angriffe schneller,
    /// Schutz senkt den Schaden, den die Figur nimmt.
    /// </summary>
    [Serializable]
    public struct BattleBonus
    {
        public int health;
        public int damage;
        public int speed;
        public int protection;

        public BattleBonus(int health, int damage, int speed, int protection)
        {
            this.health = health;
            this.damage = damage;
            this.speed = speed;
            this.protection = protection;
        }

        public bool IsZero => health == 0 && damage == 0 && speed == 0 && protection == 0;

        public static BattleBonus operator +(BattleBonus a, BattleBonus b) =>
            new BattleBonus(a.health + b.health, a.damage + b.damage, a.speed + b.speed, a.protection + b.protection);

        /// <summary>Kurztext, z. B. „Leben +8 %, Schaden +8 %“.</summary>
        public override string ToString()
        {
            var parts = new List<string>();
            void Add(string name, int v)
            {
                if (v != 0) parts.Add($"{name} {(v > 0 ? "+" : "−")}{Math.Abs(v)} %");
            }
            Add("Leben", health);
            Add("Schaden", damage);
            Add("Tempo", speed);
            Add("Schutz", protection);
            return parts.Count == 0 ? "kein Effekt" : string.Join(", ", parts);
        }
    }

    public enum SynergyKind
    {
        /// <summary>Die ganze Armee ist eine Rasse.</summary>
        Pure,
        /// <summary>Zwei Rassen passen zusammen (Bonus).</summary>
        Alliance,
        /// <summary>Zwei Rassen sind verfeindet (Malus).</summary>
        Feud,
    }

    /// <summary>CP-19: Eine Synergie-Regel. Bei Pure ist nur RaceA gesetzt.</summary>
    public sealed class SynergyRule
    {
        public string Id { get; }
        public string Name { get; }
        public SynergyKind Kind { get; }
        public string RaceA { get; }
        public string RaceB { get; }
        public BattleBonus Bonus { get; }

        public SynergyRule(string id, string name, SynergyKind kind, string raceA, string raceB, BattleBonus bonus)
        {
            Id = id;
            Name = name;
            Kind = kind;
            RaceA = raceA;
            RaceB = kind == SynergyKind.Pure ? null : raceB;
            Bonus = bonus;
        }

        public bool Affects(string race) => race != null && (race == RaceA || race == RaceB);
    }

    /// <summary>CP-19: Eine Regel und wie weit die Armee davon entfernt ist (0 fehlende = aktiv).</summary>
    public readonly struct SynergyStatus
    {
        public readonly SynergyRule Rule;
        public readonly bool Active;
        /// <summary>Wenn nicht aktiv: so viele Figuren fehlen (je Rasse, A und B). Für Hinweise wie „noch 2 Engel“.</summary>
        public readonly int MissingA;
        public readonly int MissingB;

        public SynergyStatus(SynergyRule rule, bool active, int missingA, int missingB)
        {
            Rule = rule;
            Active = active;
            MissingA = missingA;
            MissingB = missingB;
        }
    }

    /// <summary>
    /// CP-19: Rassen-Synergien. Reines C#, deterministisch, gilt für beide Seiten gleich.
    /// Eine Rasse „zählt“, wenn sie mindestens SharePercent der aufgestellten Figuren stellt
    /// (und mindestens MinUnits Figuren). Reine Armee: 100 % eine Rasse und mindestens PureMinUnits Figuren.
    /// </summary>
    public sealed class SynergyRules
    {
        public int SharePercent = 25;
        public int MinUnits = 3;
        public int PureMinUnits = 6;
        public readonly List<SynergyRule> Rules = new List<SynergyRule>();

        /// <summary>Die Werte aus Rasits Konzept (19.12.2026). Die Spieldaten (Rules_Synergies.asset) haben Vorrang.</summary>
        public static SynergyRules Default
        {
            get
            {
                var r = new SynergyRules();
                r.Rules.Add(new SynergyRule("pure_human", "Disziplin", SynergyKind.Pure, "human", null, new BattleBonus(10, 8, 0, 0)));
                r.Rules.Add(new SynergyRule("pure_elf", "Waldläufer", SynergyKind.Pure, "elf", null, new BattleBonus(5, 0, 10, 0)));
                r.Rules.Add(new SynergyRule("pure_orc", "Blutrausch", SynergyKind.Pure, "orc", null, new BattleBonus(0, 18, 0, 0)));
                r.Rules.Add(new SynergyRule("pure_undead", "Unsterblich", SynergyKind.Pure, "undead", null, new BattleBonus(15, 0, 0, 0)));
                r.Rules.Add(new SynergyRule("pure_angel", "Himmelsschild", SynergyKind.Pure, "angel", null, new BattleBonus(0, 0, 0, 12)));
                r.Rules.Add(new SynergyRule("pure_demon", "Höllenglut", SynergyKind.Pure, "demon", null, new BattleBonus(0, 10, 5, 0)));
                r.Rules.Add(new SynergyRule("nature", "Naturbund", SynergyKind.Alliance, "elf", "orc", new BattleBonus(4, 0, 4, 0)));
                r.Rules.Add(new SynergyRule("holy", "Heiliger Bund", SynergyKind.Alliance, "human", "angel", new BattleBonus(0, 0, 0, 8)));
                r.Rules.Add(new SynergyRule("shadow", "Schattenpakt", SynergyKind.Alliance, "undead", "demon", new BattleBonus(0, 10, 0, 0)));
                r.Rules.Add(new SynergyRule("old_alliance", "Alte Allianz", SynergyKind.Alliance, "human", "elf", new BattleBonus(0, 0, 8, 0)));
                r.Rules.Add(new SynergyRule("archenemies", "Erbfeinde", SynergyKind.Feud, "angel", "demon", new BattleBonus(0, -10, 0, 0)));
                r.Rules.Add(new SynergyRule("light_vs_death", "Licht gegen Tod", SynergyKind.Feud, "angel", "undead", new BattleBonus(0, 0, -10, 0)));
                return r;
            }
        }

        /// <summary>Figuren je Rasse zählen (null-Rassen werden mitgezählt, gehören aber zu keiner Rasse).</summary>
        public static Dictionary<string, int> Count(IEnumerable<string> raceOfEachUnit, out int total)
        {
            var counts = new Dictionary<string, int>();
            total = 0;
            if (raceOfEachUnit == null) return counts;
            foreach (var race in raceOfEachUnit)
            {
                total++;
                if (race == null) continue;
                counts[race] = (counts.TryGetValue(race, out var n) ? n : 0) + 1;
            }
            return counts;
        }

        /// <summary>So viele Figuren braucht eine Rasse bei dieser Armeegröße, damit sie zählt.</summary>
        public int Needed(int total)
        {
            var byShare = (total * SharePercent + 99) / 100; // aufrunden
            return Math.Max(MinUnits, byShare);
        }

        /// <summary>Alle Regeln mit Status (aktiv oder wie viele fehlen).</summary>
        public List<SynergyStatus> Evaluate(IEnumerable<string> raceOfEachUnit)
        {
            var counts = Count(raceOfEachUnit, out var total);
            var result = new List<SynergyStatus>();
            var needed = Needed(total);
            foreach (var rule in Rules)
            {
                var a = counts.TryGetValue(rule.RaceA ?? "", out var na) ? na : 0;
                if (rule.Kind == SynergyKind.Pure)
                {
                    var pure = total > 0 && a == total && total >= PureMinUnits;
                    // Fehlend: Figuren anderer Rassen, die raus müssten, bzw. Figuren bis zur Mindestzahl.
                    var missing = pure ? 0 : a == total ? PureMinUnits - total : total - a;
                    result.Add(new SynergyStatus(rule, pure, missing, 0));
                    continue;
                }
                var b = counts.TryGetValue(rule.RaceB ?? "", out var nb) ? nb : 0;
                var missA = Math.Max(0, needed - a);
                var missB = Math.Max(0, needed - b);
                result.Add(new SynergyStatus(rule, missA == 0 && missB == 0, missA, missB));
            }
            return result;
        }

        /// <summary>Summe aller aktiven Boni für eine Figur dieser Rasse.</summary>
        public static BattleBonus BonusFor(string race, IEnumerable<SynergyStatus> statuses)
        {
            var bonus = default(BattleBonus);
            if (statuses == null) return bonus;
            foreach (var s in statuses)
                if (s.Active && s.Rule.Affects(race)) bonus += s.Rule.Bonus;
            return bonus;
        }

        /// <summary>Boni je Rasse für eine ganze Seite, in einem Schritt.</summary>
        public Dictionary<string, BattleBonus> BonusByRace(IEnumerable<string> raceOfEachUnit)
        {
            var list = new List<string>(raceOfEachUnit ?? Array.Empty<string>());
            var statuses = Evaluate(list);
            var result = new Dictionary<string, BattleBonus>();
            foreach (var race in list)
                if (race != null && !result.ContainsKey(race)) result[race] = BonusFor(race, statuses);
            return result;
        }

        /// <summary>
        /// Gibt jeder Einheit den Bonus ihrer Seite (beide Seiten getrennt gerechnet).
        /// raceOfId liefert die Rassen-ID je Einheit (null = keine Rasse).
        /// </summary>
        public List<BattleUnitSetup> Apply(IEnumerable<BattleUnitSetup> setup, Func<int, string> raceOfId)
        {
            var list = new List<BattleUnitSetup>(setup ?? throw new ArgumentNullException(nameof(setup)));
            var bySide = new Dictionary<Battlefield.Side, Dictionary<string, BattleBonus>>();
            foreach (var side in new[] { Battlefield.Side.Player, Battlefield.Side.Enemy })
            {
                var races = new List<string>();
                foreach (var s in list) if (s.Side == side) races.Add(raceOfId(s.Id));
                bySide[side] = BonusByRace(races);
            }
            for (var i = 0; i < list.Count; i++)
            {
                var s = list[i];
                var race = raceOfId(s.Id);
                if (race == null || !bySide[s.Side].TryGetValue(race, out var bonus) || bonus.IsZero) continue;
                list[i] = new BattleUnitSetup(s.Id, s.Side, s.Cell, s.Profile.WithBonus(s.Profile.Bonus + bonus)); // CP-23: Set-Bonus bleibt
            }
            return list;
        }

        public void Validate(List<string> errors)
        {
            if (SharePercent < 1 || SharePercent > 100) errors.Add("Synergien: Anteil muss zwischen 1 und 100 % liegen.");
            if (MinUnits < 1) errors.Add("Synergien: Mindestzahl muss mindestens 1 sein.");
            if (PureMinUnits < 1) errors.Add("Synergien: Mindestzahl für reine Armeen muss mindestens 1 sein.");
            var ids = new HashSet<string>();
            foreach (var r in Rules)
            {
                if (string.IsNullOrEmpty(r.Id) || !ids.Add(r.Id)) errors.Add($"Synergie „{r.Name}“: ID fehlt oder ist doppelt.");
                if (string.IsNullOrEmpty(r.RaceA)) errors.Add($"Synergie „{r.Name}“: Rasse fehlt.");
                if (r.Kind != SynergyKind.Pure && (string.IsNullOrEmpty(r.RaceB) || r.RaceB == r.RaceA))
                    errors.Add($"Synergie „{r.Name}“: braucht zwei verschiedene Rassen.");
                if (r.Kind == SynergyKind.Feud && (r.Bonus.health > 0 || r.Bonus.damage > 0 || r.Bonus.speed > 0 || r.Bonus.protection > 0))
                    errors.Add($"Synergie „{r.Name}“: Eine Fehde darf keinen Bonus geben.");
                if (r.Bonus.protection >= 100 || r.Bonus.speed <= -100 || r.Bonus.health <= -100 || r.Bonus.damage <= -100)
                    errors.Add($"Synergie „{r.Name}“: Werte sind zu extrem.");
            }
        }
    }
}
