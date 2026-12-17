using System.Collections.Generic;
using UnityEngine;
using WarOfChampions.Core;

namespace WarOfChampions.Data
{
    /// <summary>Werte einer Variante auf einer bestimmten Seltenheitsstufe.</summary>
    [System.Serializable]
    public class RarityTier
    {
        public Rarity rarity;
        [Tooltip("Wird auf die Grundwerte der Rasse aufgeschlagen.")]
        public Attributes bonusAttributes;
        [Tooltip("Elemente dieser Stufe. Leer = rein physisch.")]
        public List<Element> elements = new List<Element>();
        public List<ElementResistance> resistances = new List<ElementResistance>();
    }

    /// <summary>
    /// Eine Variante einer Rasse = Herkunft/Volk (z. B. Nordmensch). Die Rolle (Ritter, Bogenschütze …)
    /// ist KEINE Variante, sie entsteht durch die Ausrüstung.
    /// Jede Variante hat eine Grund-Seltenheit und existiert nur ab dieser Stufe aufwärts.
    /// </summary>
    [CreateAssetMenu(fileName = "Variante", menuName = "War of Champions/Variante", order = 1)]
    public class UnitVariantDefinition : GameDefinition
    {
        [SerializeField] private RaceDefinition race;
        [TextArea(2, 5)]
        [SerializeField] private string description;
        [Tooltip("Niedrigste Seltenheit, in der es diese Variante gibt (z. B. Standardmensch = Gewöhnlich, Nordmensch = Ungewöhnlich).")]
        [SerializeField] private Rarity baseRarity = Rarity.Common;

        [Header("Grafik")]
        [Tooltip("Großes, detailreiches Bild für Startbildschirm, Inventar und Detailansicht.")]
        [SerializeField] private Sprite portrait;
        [Tooltip("Kleineres, klar erkennbares Bild für das Schlachtfeld.")]
        [SerializeField] private Sprite fieldSprite;

        [Header("Größe")]
        [Tooltip("Nur nötig, wenn die Variante größer ist als die Rasse (z. B. ein Riese).")]
        [SerializeField] private bool overrideFootprint;
        [SerializeField] private Footprint footprint = Footprint.Single;

        [Header("Führung")]
        [Tooltip("Eigener Aufschlag auf die Führungs-Kosten, z. B. für große Wesen wie Engel. Standard 0.")]
        [SerializeField] private int extraLeadershipCost;

        [Header("Werte pro Seltenheit")]
        [Tooltip("Mindestens die Grund-Seltenheit eintragen. Höhere Stufen ohne eigenen Eintrag übernehmen die nächstniedrigere Stufe.")]
        [SerializeField] private List<RarityTier> tiers = new List<RarityTier>();

        public RaceDefinition Race => race;
        public string Description => description;
        public Rarity BaseRarity => baseRarity;
        public Sprite Portrait => portrait;
        public Sprite FieldSprite => fieldSprite;
        public IReadOnlyList<RarityTier> Tiers => tiers;
        public Footprint Footprint => overrideFootprint || race == null ? footprint : race.Footprint;
        public int ExtraLeadershipCost => extraLeadershipCost;

        /// <summary>Führungs-Kosten dieser Variante in einer Seltenheit und Größenklasse.</summary>
        public int LeadershipCost(LeadershipRules rules, Rarity rarity, SizeClass size = SizeClass.Normal) =>
            rules.CostOf(rarity, size, extraLeadershipCost);

        /// <summary>Gibt es die Variante in dieser Seltenheit? Ja, ab der Grund-Seltenheit aufwärts.</summary>
        public bool HasRarity(Rarity rarity) => FindTier(rarity) != null;

        /// <summary>
        /// Die Werte, die für diese Seltenheit gelten: der Eintrag dieser Stufe, sonst der
        /// nächstniedrigere ab der Grund-Seltenheit. Unterhalb der Grund-Seltenheit: null.
        /// </summary>
        public RarityTier FindTier(Rarity rarity)
        {
            if (rarity < baseRarity || !RarityUtil.IsValid(rarity)) return null;
            RarityTier best = null;
            foreach (var tier in tiers)
            {
                if (tier == null || tier.rarity < baseRarity || tier.rarity > rarity) continue;
                if (best == null || tier.rarity > best.rarity) best = tier;
            }
            return best;
        }

        /// <summary>Gesamtattribute auf dieser Stufe: Grundwerte der Rasse + Bonus der Stufe.</summary>
        public bool TryGetAttributes(Rarity rarity, out Attributes attributes)
        {
            var tier = FindTier(rarity);
            if (tier == null || race == null)
            {
                attributes = default;
                return false;
            }
            attributes = race.BaseAttributes + tier.bonusAttributes;
            return true;
        }

        protected override void ValidateContent(List<string> errors)
        {
            if (race == null) errors.Add($"{name}: Rasse fehlt.");
            if (overrideFootprint) footprint.Validate(name, errors);
            if (extraLeadershipCost < 0) errors.Add($"{name}: Führungs-Aufschlag darf nicht negativ sein.");
            if (!RarityUtil.IsValid(baseRarity)) errors.Add($"{name}: Grund-Seltenheit ist ungültig.");
            var hasBaseTier = false;

            var seen = new HashSet<Rarity>();
            foreach (var tier in tiers)
            {
                if (tier == null) continue;
                if (!RarityUtil.IsValid(tier.rarity))
                {
                    errors.Add($"{name}: Ungültige Seltenheit {(int)tier.rarity}.");
                    continue;
                }
                var context = $"{name} ({RarityUtil.GermanName(tier.rarity)})";
                if (tier.rarity == baseRarity) hasBaseTier = true;
                if (tier.rarity < baseRarity)
                    errors.Add($"{context}: liegt unter der Grund-Seltenheit {RarityUtil.GermanName(baseRarity)}.");
                if (!seen.Add(tier.rarity)) errors.Add($"{context}: Seltenheit ist doppelt eingetragen.");
                tier.bonusAttributes.Validate(context, errors);
                DataValidation.ValidateElements(tier.elements, context, errors);
                DataValidation.ValidateResistances(tier.resistances, context, errors);
            }

            if (RarityUtil.IsValid(baseRarity) && !hasBaseTier)
                errors.Add($"{name}: Für die Grund-Seltenheit {RarityUtil.GermanName(baseRarity)} fehlen die Werte.");
        }

        internal void SetValues(RaceDefinition newRace, List<RarityTier> newTiers, Rarity newBaseRarity = Rarity.Common)
        {
            race = newRace;
            tiers = newTiers;
            baseRarity = newBaseRarity;
        }

        internal void SetExtraLeadershipCost(int value) => extraLeadershipCost = value;
    }
}
