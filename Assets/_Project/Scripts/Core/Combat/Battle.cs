using System;
using System.Collections.Generic;
using WarOfChampions.Core.Battlefield;

namespace WarOfChampions.Core.Combat
{
    public enum BattleOutcome
    {
        Running,
        PlayerWins,
        EnemyWins,
        Draw,
    }

    /// <summary>Eine Einheit zu Kampfbeginn.</summary>
    public readonly struct BattleUnitSetup
    {
        public readonly int Id;
        public readonly Side Side;
        public readonly CellCoord Cell;
        public readonly CombatProfile Profile;

        public BattleUnitSetup(int id, Side side, CellCoord cell, CombatProfile profile)
        {
            Id = id;
            Side = side;
            Cell = cell;
            Profile = profile ?? throw new ArgumentNullException(nameof(profile));
        }
    }

    /// <summary>Zustand einer Einheit im Kampf (nur lesen).</summary>
    public sealed class BattleUnit
    {
        public int Id { get; }
        public Side Side { get; }
        public CombatProfile Profile { get; }
        public int MaxHealth { get; }
        public int Health { get; internal set; }
        public CellCoord Cell { get; internal set; }
        public bool IsAlive => Health > 0;
        internal int MoveCooldown;
        internal int AttackCooldown;
        /// <summary>CP-16: Krit- und Fehlschlag-Leiste (0 bis 99). Bei 100 passiert es.</summary>
        internal int CritMeter;
        internal int MissMeter;
        /// <summary>CP-17: Ist gerade gelaufen: Der nächste Nahkampf-Schlag eines Reiters ist ein Ansturm.</summary>
        internal bool ChargeReady;
        /// <summary>CP-19: Übertrag (Reste in Hundertsteln) für Synergie-Schaden und -Tempo, damit kleine Prozente genau wirken.</summary>
        internal int DamageCarry;
        internal int AttackCarry;

        internal BattleUnit(BattleUnitSetup s, int maxHealth)
        {
            Id = s.Id;
            Side = s.Side;
            Profile = s.Profile;
            Cell = s.Cell;
            MaxHealth = maxHealth < 1 ? 1 : maxHealth;
            Health = MaxHealth;
        }
    }

    /// <summary>
    /// Die Kampfsimulation: reines C#, deterministisch (gleiche Aufstellung = gleicher Kampf),
    /// ohne Zufall und ohne Gleitkomma. Jede Einheit sucht das nächste feindliche Ziel,
    /// läuft hin, bis es in Reichweite ist, und greift an. Tote Einheiten verschwinden sofort.
    /// Über das Ödland darf im Kampf gelaufen und geschossen werden.
    /// CP-14: Reichweite gilt auch über eigene Einheiten hinweg. Ein Speer (Reichweite 2) trifft daher
    /// aus der zweiten Reihe, ein Langbogen schießt weiter als ein Kurzbogen. Angriffs- und Lauftempo
    /// kommen aus der Waffe und dem Gewicht der Ausrüstung.
    /// CP-16: Krits und Fehlschläge kommen über Leisten statt über Würfel (siehe BattleRules),
    /// der Kampf bleibt also ohne Zufall.
    /// </summary>
    public sealed class Battle
    {
        private readonly List<BattleUnit> units = new List<BattleUnit>();
        private readonly Dictionary<CellCoord, BattleUnit> occupied = new Dictionary<CellCoord, BattleUnit>();
        private readonly List<BattleEvent> events = new List<BattleEvent>();
        private readonly List<(BattleUnit attacker, BattleUnit target, int damage)> hits = new List<(BattleUnit, BattleUnit, int)>();

        public FormationLayout Layout { get; }
        public BattleRules Rules { get; }
        public int Tick { get; private set; }
        public BattleOutcome Outcome { get; private set; } = BattleOutcome.Running;
        public IReadOnlyList<BattleUnit> Units => units;
        /// <summary>Alle Ereignisse seit Kampfbeginn, in zeitlicher Reihenfolge.</summary>
        public IReadOnlyList<BattleEvent> Events => events;

        public Battle(FormationLayout layout, IEnumerable<BattleUnitSetup> setup, BattleRules rules = null)
        {
            Layout = layout ?? throw new ArgumentNullException(nameof(layout));
            Rules = rules ?? BattleRules.Default;
            var list = new List<BattleUnitSetup>(setup ?? throw new ArgumentNullException(nameof(setup)));
            // Feste Reihenfolge nach Id, damit das Ergebnis nie von der Eingabe-Reihenfolge abhängt.
            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            var ids = new HashSet<int>();
            foreach (var s in list)
            {
                if (!ids.Add(s.Id)) throw new ArgumentException($"Einheit {s.Id} ist doppelt.");
                if (!layout.InBounds(s.Cell)) throw new ArgumentException($"Einheit {s.Id} steht außerhalb des Feldes.");
                if (occupied.ContainsKey(s.Cell)) throw new ArgumentException($"Feld {s.Cell} ist doppelt belegt.");
                var hp = s.Profile.Health(Rules);
                var unit = new BattleUnit(s, hp);
                unit.CritMeter = unit.MissMeter = Rules.MeterStart;
                units.Add(unit);
                occupied[s.Cell] = unit;
            }
            CheckEnd();
        }

        /// <summary>
        /// Baut einen Kampf aus zwei Aufstellungen. profileOf liefert die Kampfwerte je Einheit.
        /// Einheiten-Ids müssen über beide Seiten eindeutig sein. Größere Einheiten zählen im MVP mit ihrem Ursprungsfeld.
        /// </summary>
        public static Battle FromFormations(Formation player, Formation enemy, Func<int, CombatProfile> profileOf, BattleRules rules = null)
        {
            if (player == null || enemy == null) throw new ArgumentNullException(player == null ? nameof(player) : nameof(enemy));
            var setup = new List<BattleUnitSetup>();
            foreach (var p in player.Placements) setup.Add(new BattleUnitSetup(p.UnitId, player.Side, p.Origin, profileOf(p.UnitId)));
            foreach (var p in enemy.Placements) setup.Add(new BattleUnitSetup(p.UnitId, enemy.Side, p.Origin, profileOf(p.UnitId)));
            return new Battle(player.Layout, setup, rules);
        }

        public BattleUnit Find(int id)
        {
            foreach (var u in units) if (u.Id == id) return u;
            return null;
        }

        public int AliveCount(Side side)
        {
            var n = 0;
            foreach (var u in units) if (u.IsAlive && u.Side == side) n++;
            return n;
        }

        /// <summary>Spielt einen Tick. Gibt false zurück, wenn der Kampf schon vorbei ist.</summary>
        public bool Step()
        {
            if (Outcome != BattleOutcome.Running) return false;
            Tick++;

            foreach (var u in units)
            {
                if (!u.IsAlive) continue;
                if (u.AttackCooldown > 0) u.AttackCooldown--;
                if (u.MoveCooldown > 0) u.MoveCooldown--;

                var target = NearestEnemy(u);
                if (target == null) continue;

                if (Distance(u.Cell, target.Cell) <= Math.Max(1, u.Profile.Range))
                {
                    if (u.AttackCooldown == 0) Attack(u, target);
                }
                else if (u.MoveCooldown == 0)
                {
                    TryMove(u, target.Cell);
                }
            }

            ApplyHits();
            CheckEnd();
            return true;
        }

        /// <summary>Spielt bis zum Ende (spätestens MaxTicks).</summary>
        public BattleOutcome RunToEnd()
        {
            while (Step()) { }
            return Outcome;
        }

        /// <summary>Schaden eines Treffers von attacker auf target. CP-16: Ein Krit vervielfacht den Schaden vor der Rüstung.</summary>
        public int DamageOf(CombatProfile attacker, CombatProfile target, bool critical = false, bool charge = false)
        {
            var raw = attacker.HitDamage(Rules);
            if (critical) raw = raw * attacker.CritDamage(Rules) / 100;
            // CP-17: Ansturm (Reiter nach dem Laufen) und Bonus gegen Reiter (Speere, Lanzen), beides vor der Rüstung.
            if (charge) raw = raw * (Rules.ChargeDamage + attacker.Weapon.chargeBonus) / 100;
            if (target.IsMounted && attacker.Weapon.bonusVsMounted > 0) raw = raw * (100 + attacker.Weapon.bonusVsMounted) / 100;
            raw -= target.Attributes.resilience / Math.Max(1, Rules.ResilienceArmorDivisor);
            if (target.HasShield) raw -= Rules.ShieldBlock;
            // Element-Widerstand in Prozent (z. B. 25 = ein Viertel weniger).
            var resist = target.ResistanceAgainst(attacker.Weapon.damageElement);
            if (resist > 100) resist = 100;
            raw = raw * (100 - resist) / 100;
            return raw < Rules.MinimumDamage ? Rules.MinimumDamage : raw;
        }

        /// <summary>CP-16: Trefferchance in Prozent: Grundwert + (DEX Angreifer − DEX Ziel) / Teiler, zwischen Minimum und 100.</summary>
        public int HitChance(CombatProfile attacker, CombatProfile target)
        {
            if (!Rules.CritsAndMisses) return 100;
            var c = Rules.BaseHitChance + (attacker.Attributes.dexterity - target.Attributes.dexterity) / Math.Max(1, Rules.HitChancePerDexterityDivisor);
            return c < Rules.MinHitChance ? Rules.MinHitChance : c > 100 ? 100 : c;
        }

        // Abstand in Feldern: auch schräg zählt 1 (wie der König beim Schach).
        public static int Distance(CellCoord a, CellCoord b) =>
            Math.Max(Math.Abs(a.Row - b.Row), Math.Abs(a.Column - b.Column));

        private BattleUnit NearestEnemy(BattleUnit u)
        {
            BattleUnit best = null;
            var bestDistance = int.MaxValue;
            foreach (var other in units)
            {
                if (!other.IsAlive || other.Side == u.Side) continue;
                var d = Distance(u.Cell, other.Cell);
                // Gleich weit: weniger Seitenabstand gewinnt, dann die kleinere Id.
                if (d < bestDistance || (d == bestDistance && best != null && Tie(u, other, best)))
                {
                    best = other;
                    bestDistance = d;
                }
            }
            return best;
        }

        private static bool Tie(BattleUnit u, BattleUnit candidate, BattleUnit current)
        {
            var dc = Math.Abs(candidate.Cell.Column - u.Cell.Column);
            var dcur = Math.Abs(current.Cell.Column - u.Cell.Column);
            if (dc != dcur) return dc < dcur;
            return candidate.Id < current.Id;
        }

        // Treffer werden gesammelt und erst am Ende des Ticks verrechnet. So schlagen beide Seiten
        // gleichzeitig zu, und niemand ist im Vorteil, nur weil er zuerst an der Reihe ist (fair, auch online).
        private void Attack(BattleUnit u, BattleUnit target)
        {
            u.AttackCooldown = AttackTicksWithBonus(u);
            var charge = u.ChargeReady && u.Profile.IsMounted && u.Profile.IsMelee;
            u.ChargeReady = false;
            u.MissMeter += 100 - HitChance(u.Profile, target.Profile);
            if (u.MissMeter >= 100)
            {
                u.MissMeter -= 100;
                events.Add(new BattleEvent(Tick, BattleEventType.Attack, u.Id, target.Id, u.Cell, target.Cell, 0, HitKind.Miss));
                return;
            }
            u.CritMeter += u.Profile.CritChance(Rules);
            var critical = u.CritMeter >= 100;
            if (critical) u.CritMeter -= 100;
            var damage = WithSynergy(u, target, DamageOf(u.Profile, target.Profile, critical, charge));
            hits.Add((u, target, damage));
            events.Add(new BattleEvent(Tick, BattleEventType.Attack, u.Id, target.Id, u.Cell, target.Cell, damage,
                critical ? HitKind.Critical : charge ? HitKind.Charge : HitKind.Normal));
        }

        /// <summary>
        /// CP-19: Synergie-Schaden des Angreifers und Schutz des Ziels. Der Rest wird übertragen:
        /// +8 % auf 5 Schaden heißt dann im Schnitt 5,4 statt immer 5. Mindestens 1 Schaden bleibt.
        /// </summary>
        private int WithSynergy(BattleUnit attacker, BattleUnit target, int damage)
        {
            var dmg = attacker.Profile.Bonus.damage;
            var prot = target.Profile.Bonus.protection;
            if (prot > 90) prot = 90;
            if (dmg == 0 && prot == 0) return damage;
            var scaled = damage * (100 + dmg) * (100 - prot) / 100 + attacker.DamageCarry; // in Hundertsteln
            var result = scaled / 100;
            attacker.DamageCarry = scaled % 100;
            return result < Rules.MinimumDamage ? Rules.MinimumDamage : result;
        }

        /// <summary>CP-19: Angriffspause mit Tempo-Bonus (+15 % = 15 % mehr Schläge), mit Übertrag für genaue Werte.</summary>
        private int AttackTicksWithBonus(BattleUnit u)
        {
            var ticks = u.Profile.AttackTicks(Rules);
            var speed = 100 + u.Profile.Bonus.speed;
            if (speed == 100) return ticks;
            if (speed < 10) speed = 10;
            var total = ticks * 100 + u.AttackCarry;
            var result = total / speed;
            u.AttackCarry = total % speed;
            return result < 1 ? 1 : result;
        }

        private void ApplyHits()
        {
            foreach (var (attacker, target, damage) in hits)
            {
                if (!target.IsAlive) continue;
                target.Health -= damage;
                if (target.Health > 0) continue;
                target.Health = 0;
                occupied.Remove(target.Cell);
                events.Add(new BattleEvent(Tick, BattleEventType.Death, target.Id, attacker.Id, target.Cell, target.Cell, 0));
            }
            hits.Clear();
        }

        private void TryMove(BattleUnit u, CellCoord goal)
        {
            var dr = Math.Sign(goal.Row - u.Cell.Row);
            var dc = Math.Sign(goal.Column - u.Cell.Column);
            // Erst schräg, dann gerade nach vorne, dann seitlich, dann um ein Hindernis herum.
            var options = new[]
            {
                new CellCoord(u.Cell.Row + dr, u.Cell.Column + dc),
                new CellCoord(u.Cell.Row + dr, u.Cell.Column),
                new CellCoord(u.Cell.Row, u.Cell.Column + dc),
                new CellCoord(u.Cell.Row + dr, u.Cell.Column - 1),
                new CellCoord(u.Cell.Row + dr, u.Cell.Column + 1),
            };
            var current = Distance(u.Cell, goal);
            foreach (var next in options)
            {
                if (next == u.Cell || !Layout.InBounds(next) || occupied.ContainsKey(next)) continue;
                // Nur Schritte, die nicht weiter weg führen.
                if (Distance(next, goal) > current) continue;
                var from = u.Cell;
                occupied.Remove(from);
                u.Cell = next;
                u.ChargeReady = true;
                occupied[next] = u;
                u.MoveCooldown = u.Profile.MoveTicks(Rules);
                events.Add(new BattleEvent(Tick, BattleEventType.Move, u.Id, 0, from, next, 0));
                return;
            }
        }

        private void CheckEnd()
        {
            var player = AliveCount(Side.Player);
            var enemy = AliveCount(Side.Enemy);
            if (player > 0 && enemy > 0 && Tick < Rules.MaxTicks) return;

            if (player > 0 && enemy == 0) Outcome = BattleOutcome.PlayerWins;
            else if (enemy > 0 && player == 0) Outcome = BattleOutcome.EnemyWins;
            else if (player == 0 && enemy == 0) Outcome = BattleOutcome.Draw;
            else
            {
                // Zeit abgelaufen: wer mehr Lebenspunkte (in Prozent) übrig hat, gewinnt.
                var p = HealthShare(Side.Player);
                var e = HealthShare(Side.Enemy);
                Outcome = p > e ? BattleOutcome.PlayerWins : e > p ? BattleOutcome.EnemyWins : BattleOutcome.Draw;
            }
            events.Add(new BattleEvent(Tick, BattleEventType.End, 0, 0, default, default, (int)Outcome));
        }

        /// <summary>Übrige Lebenspunkte einer Seite in Promille ihrer Start-Lebenspunkte.</summary>
        public int HealthShare(Side side)
        {
            long now = 0, max = 0;
            foreach (var u in units)
            {
                if (u.Side != side) continue;
                now += u.Health;
                max += u.MaxHealth;
            }
            return max == 0 ? 0 : (int)(now * 1000 / max);
        }
    }
}
