using System.Collections.Generic;
using UnityEngine;
using WarOfChampions.Core;

namespace WarOfChampions.Data
{
    /// <summary>
    /// Spieldaten für die Aufstellungs-Währung „Führung“. Alle Zahlen sind Platzhalter, Balancing später.
    /// </summary>
    [CreateAssetMenu(fileName = "Fuehrung", menuName = "War of Champions/Führungs-Regeln", order = 10)]
    public class LeadershipRulesDefinition : GameDefinition
    {
        [Tooltip("Kosten je Seltenheit: Gewöhnlich, Ungewöhnlich, Selten, Sehr selten, Episch, Legendär, Mythisch.")]
        [SerializeField] private int[] costByRarity = { 1, 1, 2, 2, 3, 4, 5 };
        [Tooltip("Aufschlag je Größe: Normal, Reiter, Belagerungswaffe, großes Monster.")]
        [SerializeField] private int[] surchargeBySize = { 0, 1, 2, 2 };
        [SerializeField] private int startLimit = 20;
        [Tooltip("So viel Führung kommt pro Spielerlevel dazu.")]
        [SerializeField] private int limitPerLevel = 2;
        [Tooltip("Höchstes Limit, egal wie hoch das Level ist.")]
        [SerializeField] private int maxLimit = 60;
        [SerializeField] private int maxMythic = 1;
        [SerializeField] private int maxLegendary = 3;

        public LeadershipRules ToRules() =>
            new LeadershipRules(costByRarity, surchargeBySize, startLimit, limitPerLevel, maxMythic, maxLegendary, maxLimit);

        protected override void ValidateContent(List<string> errors)
        {
            if (costByRarity == null || costByRarity.Length != RarityUtil.Count)
                errors.Add($"{name}: Es braucht genau {RarityUtil.Count} Kosten (eine je Seltenheit).");
            else
                foreach (var c in costByRarity)
                    if (c < 1) errors.Add($"{name}: Kosten müssen mindestens 1 sein.");
            if (surchargeBySize == null || surchargeBySize.Length != 4)
                errors.Add($"{name}: Es braucht genau 4 Größen-Aufschläge.");
            else
                foreach (var s in surchargeBySize)
                    if (s < 0) errors.Add($"{name}: Aufschläge dürfen nicht negativ sein.");
            if (startLimit < 1) errors.Add($"{name}: Startlimit muss mindestens 1 sein.");
            if (limitPerLevel < 0) errors.Add($"{name}: Zuwachs pro Level darf nicht negativ sein.");
            if (maxLimit < startLimit) errors.Add($"{name}: Höchstlimit muss mindestens so groß wie das Startlimit sein.");
            if (maxMythic < 0 || maxLegendary < 0) errors.Add($"{name}: Höchstzahlen dürfen nicht negativ sein.");
        }

        internal void SetValues(int[] costs, int[] surcharges, int start, int perLevel, int mythic, int legendary)
        {
            costByRarity = costs;
            surchargeBySize = surcharges;
            startLimit = start;
            limitPerLevel = perLevel;
            maxMythic = mythic;
            maxLegendary = legendary;
        }
    }
}
