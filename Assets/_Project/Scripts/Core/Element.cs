namespace WarOfChampions.Core
{
    /// <summary>
    /// Schadens- und Resistenztypen (Startliste aus dem GDD, erweiterbar).
    /// Neue Werte immer hinten anhängen, damit gespeicherte Daten gültig bleiben.
    /// </summary>
    public enum Element
    {
        Physical = 0, // Physisch
        Fire = 1,     // Feuer
        Ice = 2,      // Eis
        Nature = 3,   // Natur
        Arcane = 4,   // Arkan
        Holy = 5,     // Heilig
        Dark = 6,     // Fluch/Dunkel
        Earth = 7,    // Erde/Metall
    }

    /// <summary>Resistenz gegen ein Element. Wirkung später: Reduktion = Wert / (Wert + 100).</summary>
    [System.Serializable]
    public struct ElementResistance
    {
        public Element element;
        public int value;

        public ElementResistance(Element element, int value)
        {
            this.element = element;
            this.value = value;
        }
    }
}
