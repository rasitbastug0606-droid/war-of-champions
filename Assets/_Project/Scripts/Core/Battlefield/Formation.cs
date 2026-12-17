using System.Collections.Generic;

namespace WarOfChampions.Core.Battlefield
{
    public enum PlacementResult
    {
        Ok,
        OutOfBounds,
        /// <summary>Mindestens ein Feld ist Ödland (Trennreihe oder Mitte).</summary>
        NotPlaceable,
        /// <summary>Das Feld gehört zur anderen Seite.</summary>
        WrongSide,
        Occupied,
        /// <summary>Alle eigenen Einheiten stehen schon auf dem Feld.</summary>
        CapacityReached,
        AlreadyPlaced,
        InvalidFootprint,
        /// <summary>Nicht genug Führung übrig.</summary>
        NotEnoughLeadership,
        /// <summary>Schon so viele mythische oder legendäre Einheiten wie erlaubt.</summary>
        RarityLimitReached,
    }

    /// <summary>Eine aufgestellte Einheit: Ursprung (Ecke mit kleinster Reihe und Spalte) und Größe.</summary>
    public readonly struct Placement
    {
        public readonly int UnitId;
        public readonly CellCoord Origin;
        public readonly Footprint Footprint;

        public Placement(int unitId, CellCoord origin, Footprint footprint)
        {
            UnitId = unitId;
            Origin = origin;
            Footprint = footprint;
        }

        /// <summary>Alle belegten Felder: Breite = Spalten, Tiefe = Reihen.</summary>
        public IEnumerable<CellCoord> Cells()
        {
            for (var dr = 0; dr < Footprint.depth; dr++)
                for (var dc = 0; dc < Footprint.width; dc++)
                    yield return new CellCoord(Origin.Row + dr, Origin.Column + dc);
        }
    }

    /// <summary>
    /// Die Aufstellung einer Seite. Alle Blöcke sind frei bestückbar, nicht alle Felder müssen voll sein.
    /// Kapazität = Anzahl der Einheiten, die der Spieler besitzt (jede Einheit zählt einmal, egal wie groß).
    /// Reines C#, deterministisch (gleiche Eingaben, gleiche Reihenfolge).
    /// </summary>
    public sealed class Formation
    {
        private readonly Dictionary<int, Placement> placements = new Dictionary<int, Placement>();
        private readonly Dictionary<CellCoord, int> occupied = new Dictionary<CellCoord, int>();
        private readonly List<int> order = new List<int>();

        public FormationLayout Layout { get; }
        public Side Side { get; }
        public int Capacity { get; }

        /// <summary>Führungs-Konto. null = ohne Führungs-Limit (z. B. in Tests oder Story-Gegnern ohne Budget).</summary>
        public LeadershipBudget Leadership { get; }

        public Formation(FormationLayout layout, Side side, int capacity, LeadershipBudget leadership = null)
        {
            Layout = layout ?? throw new System.ArgumentNullException(nameof(layout));
            Side = side;
            Capacity = capacity < 0 ? 0 : capacity;
            Leadership = leadership;
        }

        public int Count => placements.Count;
        public bool IsFull => Count >= Capacity;

        /// <summary>Aufstellungen in der Reihenfolge, in der sie gesetzt wurden.</summary>
        public IEnumerable<Placement> Placements
        {
            get
            {
                foreach (var id in order) yield return placements[id];
            }
        }

        public bool TryGetPlacement(int unitId, out Placement placement) => placements.TryGetValue(unitId, out placement);

        /// <summary>Welche Einheit steht hier? null = frei.</summary>
        public int? OccupantAt(CellCoord cell) => occupied.TryGetValue(cell, out var id) ? id : (int?)null;

        public PlacementResult CanPlace(int unitId, CellCoord origin, Footprint footprint)
        {
            if (placements.ContainsKey(unitId)) return PlacementResult.AlreadyPlaced;
            return CheckCells(unitId, origin, footprint, checkCapacity: true);
        }

        public PlacementResult Place(int unitId, CellCoord origin, Footprint footprint) =>
            Place(unitId, origin, footprint, DefaultEntry());

        /// <summary>Aufstellen mit Führungs-Kosten. Ohne Führungs-Konto wird entry ignoriert.</summary>
        public PlacementResult Place(int unitId, CellCoord origin, Footprint footprint, LeadershipEntry entry)
        {
            var result = CanPlace(unitId, origin, footprint, entry);
            if (result != PlacementResult.Ok) return result;
            Leadership?.Add(unitId, entry);
            Add(new Placement(unitId, origin, footprint));
            return result;
        }

        public PlacementResult CanPlace(int unitId, CellCoord origin, Footprint footprint, LeadershipEntry entry)
        {
            var result = CanPlace(unitId, origin, footprint);
            if (result != PlacementResult.Ok || Leadership == null) return result;
            switch (Leadership.CanAdd(entry))
            {
                case LeadershipResult.NotEnoughLeadership: return PlacementResult.NotEnoughLeadership;
                case LeadershipResult.TooManyMythic:
                case LeadershipResult.TooManyLegendary: return PlacementResult.RarityLimitReached;
                default: return PlacementResult.Ok;
            }
        }

        private LeadershipEntry DefaultEntry() =>
            new LeadershipEntry(Leadership?.Rules.CostOf(Rarity.Common, SizeClass.Normal) ?? 1, Rarity.Common);

        public PlacementResult Place(int unitId, CellCoord origin) => Place(unitId, origin, Footprint.Single);

        /// <summary>Prüft, ob eine aufgestellte Einheit dorthin umgesetzt werden darf (ändert nichts).</summary>
        public PlacementResult CanMove(int unitId, CellCoord newOrigin)
        {
            if (!placements.TryGetValue(unitId, out var current)) return PlacementResult.OutOfBounds;
            return CheckCells(unitId, newOrigin, current.Footprint, checkCapacity: false);
        }

        /// <summary>Setzt eine bereits aufgestellte Einheit um. Bei Fehler bleibt sie, wo sie war.</summary>
        public PlacementResult Move(int unitId, CellCoord newOrigin)
        {
            if (!placements.TryGetValue(unitId, out var current)) return Place(unitId, newOrigin);
            var result = CheckCells(unitId, newOrigin, current.Footprint, checkCapacity: false);
            if (result != PlacementResult.Ok) return result;
            RemoveCells(unitId);
            Add(new Placement(unitId, newOrigin, current.Footprint));
            return result;
        }

        public bool Remove(int unitId)
        {
            if (!RemoveCells(unitId)) return false;
            Leadership?.Remove(unitId);
            return true;
        }

        private bool RemoveCells(int unitId)
        {
            if (!placements.TryGetValue(unitId, out var p)) return false;
            foreach (var cell in p.Cells()) occupied.Remove(cell);
            placements.Remove(unitId);
            order.Remove(unitId);
            return true;
        }

        public void Clear()
        {
            placements.Clear();
            occupied.Clear();
            order.Clear();
            Leadership?.Clear();
        }

        /// <summary>
        /// Die gleiche Aufstellung gespiegelt auf die andere Seite
        /// (z. B. für Story-Gegner oder später die Sicht des Online-Gegners).
        /// </summary>
        public Formation Mirrored()
        {
            var other = new Formation(Layout, Side == Side.Player ? Side.Enemy : Side.Player, Capacity);
            foreach (var p in Placements)
            {
                // Die gespiegelte Einheit beginnt an der gespiegelten letzten Reihe.
                var lastRow = new CellCoord(p.Origin.Row + p.Footprint.depth - 1, p.Origin.Column);
                other.Add(new Placement(p.UnitId, Layout.Mirror(lastRow), p.Footprint));
            }
            return other;
        }

        private PlacementResult CheckCells(int unitId, CellCoord origin, Footprint footprint, bool checkCapacity)
        {
            var footprintErrors = new List<string>();
            footprint.Validate("Aufstellung", footprintErrors);
            if (footprintErrors.Count > 0) return PlacementResult.InvalidFootprint;

            var probe = new Placement(unitId, origin, footprint);
            foreach (var cell in probe.Cells())
            {
                if (!Layout.InBounds(cell)) return PlacementResult.OutOfBounds;
                var side = Layout.SideOf(cell);
                if (side != null && side != Side) return PlacementResult.WrongSide;
                if (!Layout.IsPlaceable(cell)) return PlacementResult.NotPlaceable;
                if (occupied.TryGetValue(cell, out var other) && other != unitId) return PlacementResult.Occupied;
            }
            if (checkCapacity && IsFull) return PlacementResult.CapacityReached;
            return PlacementResult.Ok;
        }

        private void Add(Placement p)
        {
            placements[p.UnitId] = p;
            order.Add(p.UnitId);
            foreach (var cell in p.Cells()) occupied[cell] = p.UnitId;
        }
    }
}
