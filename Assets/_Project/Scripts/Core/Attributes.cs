using System.Collections.Generic;

namespace WarOfChampions.Core
{
    /// <summary>
    /// Die vier Grundattribute.
    /// STR = Nahkampfschaden und Traglast, INT = Mana und Zauberstärke,
    /// RES = Schadensreduktion, DEX = Fernkampfschaden, Präzision, Krit.
    /// </summary>
    [System.Serializable]
    public struct Attributes
    {
        public int strength;
        public int intelligence;
        public int resilience;
        public int dexterity;

        public Attributes(int strength, int intelligence, int resilience, int dexterity)
        {
            this.strength = strength;
            this.intelligence = intelligence;
            this.resilience = resilience;
            this.dexterity = dexterity;
        }

        public static Attributes operator +(Attributes a, Attributes b) =>
            new Attributes(a.strength + b.strength, a.intelligence + b.intelligence,
                a.resilience + b.resilience, a.dexterity + b.dexterity);

        /// <summary>Fügt für jeden negativen Wert eine Fehlermeldung hinzu.</summary>
        public void Validate(string context, List<string> errors)
        {
            if (strength < 0) errors.Add($"{context}: STR darf nicht negativ sein ({strength}).");
            if (intelligence < 0) errors.Add($"{context}: INT darf nicht negativ sein ({intelligence}).");
            if (resilience < 0) errors.Add($"{context}: RES darf nicht negativ sein ({resilience}).");
            if (dexterity < 0) errors.Add($"{context}: DEX darf nicht negativ sein ({dexterity}).");
        }

        public override string ToString() =>
            $"STR {strength}, INT {intelligence}, RES {resilience}, DEX {dexterity}";
    }
}
