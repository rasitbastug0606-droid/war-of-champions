using System.Collections.Generic;

namespace WarOfChampions.Core
{
    /// <summary>Gemeinsame Prüfregeln für Spieldaten.</summary>
    public static class DataValidation
    {
        public static void ValidateId(string id, string context, List<string> errors)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                errors.Add($"{context}: ID fehlt.");
                return;
            }
            foreach (var c in id)
            {
                var ok = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-';
                if (!ok)
                {
                    errors.Add($"{context}: ID „{id}“ darf nur a-z, 0-9, _ und - enthalten.");
                    return;
                }
            }
        }

        /// <summary>Resistenzen: nicht negativ, jedes Element höchstens einmal.</summary>
        public static void ValidateResistances(IReadOnlyList<ElementResistance> resistances, string context, List<string> errors)
        {
            if (resistances == null) return;
            var seen = new HashSet<Element>();
            foreach (var r in resistances)
            {
                if (r.value < 0) errors.Add($"{context}: Resistenz {r.element} darf nicht negativ sein ({r.value}).");
                if (!seen.Add(r.element)) errors.Add($"{context}: Resistenz {r.element} ist doppelt eingetragen.");
            }
        }

        /// <summary>Elemente: jedes höchstens einmal. Eine leere Liste ist erlaubt (rein physische Einheit).</summary>
        public static void ValidateElements(IReadOnlyList<Element> elements, string context, List<string> errors)
        {
            if (elements == null) return;
            var seen = new HashSet<Element>();
            foreach (var e in elements)
                if (!seen.Add(e)) errors.Add($"{context}: Element {e} ist doppelt eingetragen.");
        }
    }
}
