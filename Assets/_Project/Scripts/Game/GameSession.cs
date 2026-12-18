using UnityEngine;
using WarOfChampions.Core.Army;
using WarOfChampions.Data;

namespace WarOfChampions.Game
{
    /// <summary>
    /// CP-11: Hält die Armee des Spielers für alle Bildschirme (Armee, Aufstellung, Kampf).
    /// Ab CP-12 wird sie hier auch gespeichert und geladen.
    /// </summary>
    public class GameSession : MonoBehaviour
    {
        [SerializeField] private StartingArmyDefinition startingArmy;
        [SerializeField] private LeadershipRulesDefinition leadershipRules;
        [Tooltip("Spielerlevel bestimmt das Führungs-Limit.")]
        [SerializeField, Min(1)] private int playerLevel = 1;

        private Army<UnitVariantDefinition, ItemDefinition> army;

        public Army<UnitVariantDefinition, ItemDefinition> Army =>
            army ??= startingArmy != null ? startingArmy.Build() : new Army<UnitVariantDefinition, ItemDefinition>();

        public LeadershipRulesDefinition LeadershipRules => leadershipRules;
        public int PlayerLevel => playerLevel;
    }
}
