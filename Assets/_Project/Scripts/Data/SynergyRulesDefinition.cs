using System.Collections.Generic;
using UnityEngine;
using WarOfChampions.Core.Combat;

namespace WarOfChampions.Data
{
    /// <summary>
    /// CP-19: Spieldaten für Rassen-Synergien: reine Armee, Bündnisse (Bonus) und Fehden (Malus).
    /// Werte in Prozent, alles Platzhalter fürs Balancing.
    /// </summary>
    [CreateAssetMenu(fileName = "Synergien", menuName = "War of Champions/Synergie-Regeln", order = 11)]
    public class SynergyRulesDefinition : GameDefinition
    {
        [System.Serializable]
        public class Entry
        {
            public string id;
            public string displayName;
            public SynergyKind kind;
            public RaceDefinition raceA;
            [Tooltip("Nur bei Bündnis und Fehde.")]
            public RaceDefinition raceB;
            public BattleBonus bonus;
        }

        [Tooltip("Eine Rasse zählt ab so viel Prozent der aufgestellten Figuren.")]
        [SerializeField, Range(1, 100)] private int sharePercent = 25;
        [SerializeField, Min(1)] private int minUnits = 3;
        [Tooltip("Reine Armee: mindestens so viele Figuren.")]
        [SerializeField, Min(1)] private int pureMinUnits = 6;
        [SerializeField] private List<Entry> entries = new List<Entry>();

        public IReadOnlyList<Entry> Entries => entries;

        public SynergyRules ToRules()
        {
            var r = new SynergyRules { SharePercent = sharePercent, MinUnits = minUnits, PureMinUnits = pureMinUnits };
            foreach (var e in entries)
                if (e != null && e.raceA != null)
                    r.Rules.Add(new SynergyRule(e.id, e.displayName, e.kind, e.raceA.Id, e.raceB != null ? e.raceB.Id : null, e.bonus));
            return r;
        }

        protected override void ValidateContent(List<string> errors)
        {
            foreach (var e in entries)
                if (e == null || e.raceA == null || (e.kind != SynergyKind.Pure && e.raceB == null))
                    errors.Add($"{name}: Eintrag „{e?.displayName}“ hat keine Rasse.");
            ToRules().Validate(errors);
        }

        internal void SetValues(int share, int min, int pureMin, List<Entry> list)
        {
            sharePercent = share;
            minUnits = min;
            pureMinUnits = pureMin;
            entries = list;
        }
    }
}
