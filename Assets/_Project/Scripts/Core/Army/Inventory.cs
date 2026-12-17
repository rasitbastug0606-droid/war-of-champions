using System.Collections.Generic;

namespace WarOfChampions.Core.Army
{
    /// <summary>
    /// Zählt, wie viele Exemplare eines Gegenstands der Spieler frei (nicht angelegt) besitzt.
    /// Die Reihenfolge der Einträge bleibt so, wie sie zuerst hinzugefügt wurden (stabile Anzeige).
    /// </summary>
    public sealed class Inventory<T> where T : class
    {
        private readonly Dictionary<T, int> counts = new Dictionary<T, int>();
        private readonly List<T> order = new List<T>();

        /// <summary>Alle Gegenstände, die je im Inventar waren, auch mit Anzahl 0.</summary>
        public IReadOnlyList<T> Items => order;

        public int Count(T item) => item != null && counts.TryGetValue(item, out var n) ? n : 0;

        public int Total
        {
            get
            {
                var sum = 0;
                foreach (var n in counts.Values) sum += n;
                return sum;
            }
        }

        public void Add(T item, int amount = 1)
        {
            if (item == null || amount <= 0) return;
            if (!counts.ContainsKey(item))
            {
                counts[item] = 0;
                order.Add(item);
            }
            counts[item] += amount;
        }

        /// <summary>Nimmt ein Exemplar heraus. False, wenn keins mehr da ist.</summary>
        public bool TryTake(T item)
        {
            if (Count(item) <= 0) return false;
            counts[item]--;
            return true;
        }
    }
}
