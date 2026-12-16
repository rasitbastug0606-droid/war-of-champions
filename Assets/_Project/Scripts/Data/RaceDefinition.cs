using System.Collections.Generic;
using UnityEngine;
using WarOfChampions.Core;

namespace WarOfChampions.Data
{
    /// <summary>Eine der 8 Rassen (z. B. Mensch) mit Grundwerten, die alle ihre Varianten teilen.</summary>
    [CreateAssetMenu(fileName = "Rasse", menuName = "War of Champions/Rasse", order = 0)]
    public class RaceDefinition : GameDefinition
    {
        [TextArea(2, 5)]
        [SerializeField] private string description;
        [Tooltip("Grundattribute, auf die jede Variante ihre Werte pro Seltenheit aufschlägt.")]
        [SerializeField] private Attributes baseAttributes;
        [Tooltip("Standardgröße auf dem Raster (Fußtruppen 1×1).")]
        [SerializeField] private Footprint footprint = Footprint.Single;

        public string Description => description;
        public Attributes BaseAttributes => baseAttributes;
        public Footprint Footprint => footprint;

        protected override void ValidateContent(List<string> errors)
        {
            baseAttributes.Validate(name, errors);
            footprint.Validate(name, errors);
        }

        internal void SetValues(Attributes attributes, Footprint size)
        {
            baseAttributes = attributes;
            footprint = size;
        }
    }
}
