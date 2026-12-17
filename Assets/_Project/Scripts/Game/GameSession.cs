using System.Collections.Generic;
using UnityEngine;
using WarOfChampions.Core.Army;
using WarOfChampions.Data;

namespace WarOfChampions.Game
{
    /// <summary>
    /// CP-11: Hält die Armee des Spielers für alle Bildschirme (Armee, Aufstellung, Kampf).
    /// CP-12: Lädt sie beim Start vom Gerät und speichert sie (Armee, Inventar, letzte Aufstellung).
    /// </summary>
    public class GameSession : MonoBehaviour
    {
        [SerializeField] private StartingArmyDefinition startingArmy;
        [SerializeField] private LeadershipRulesDefinition leadershipRules;
        [Tooltip("Spielerlevel bestimmt das Führungs-Limit.")]
        [SerializeField, Min(1)] private int playerLevel = 1;

        [Header("Katalog für den Spielstand (IDs → Spieldaten)")]
        [SerializeField] private List<UnitVariantDefinition> variants = new List<UnitVariantDefinition>();
        [SerializeField] private List<ItemDefinition> items = new List<ItemDefinition>();

        private Army<UnitVariantDefinition, ItemDefinition> army;
        private List<SavedPlacement> formation = new List<SavedPlacement>();
        private SaveStore store;
        private bool savingDisabled;

        public Army<UnitVariantDefinition, ItemDefinition> Army
        {
            get
            {
                if (army == null) Load();
                return army;
            }
        }

        public LeadershipRulesDefinition LeadershipRules => leadershipRules;
        public int PlayerLevel => playerLevel;

        /// <summary>Letzte gespeicherte Aufstellung (Einheit + Feld).</summary>
        public IReadOnlyList<SavedPlacement> SavedFormation
        {
            get
            {
                if (army == null) Load();
                return formation;
            }
        }

        public void SetFormation(IEnumerable<SavedPlacement> placements)
        {
            formation = new List<SavedPlacement>(placements);
        }

        /// <summary>Nur für Vorschaubilder: frische Startarmee, nichts lesen oder schreiben.</summary>
        public void UseFreshArmyWithoutSaving()
        {
            savingDisabled = true;
            army = BuildStart();
            formation = new List<SavedPlacement>();
        }

        public bool Save()
        {
            if (savingDisabled || army == null) return false;
            var data = ArmySave.Write(army, v => v.Id, i => i.Id, formation);
            return Store.Save(data);
        }

        private SaveStore Store => store ??= new SaveStore(Application.persistentDataPath);

        private void Load()
        {
            var data = savingDisabled ? null : Store.Load(out _);
            if (data != null)
            {
                var v = Index(variants);
                var i = Index(items);
                army = ArmySave.Read<UnitVariantDefinition, ItemDefinition>(data,
                    id => v.TryGetValue(id, out var x) ? x : null,
                    id => i.TryGetValue(id, out var x) ? x : null,
                    (variant, rarity) => variant.HasRarity(rarity));
                if (army != null && army.Units.Count > 0)
                {
                    formation = ArmySave.CleanFormation(data, army);
                    return;
                }
            }
            army = BuildStart();
            formation = new List<SavedPlacement>();
        }

        private Army<UnitVariantDefinition, ItemDefinition> BuildStart() =>
            startingArmy != null ? startingArmy.Build() : new Army<UnitVariantDefinition, ItemDefinition>();

        private static Dictionary<string, T> Index<T>(List<T> list) where T : GameDefinition
        {
            var dict = new Dictionary<string, T>();
            foreach (var d in list)
                if (d != null && !string.IsNullOrEmpty(d.Id)) dict[d.Id] = d;
            return dict;
        }

        // Handy: App geht in den Hintergrund oder wird beendet → sofort speichern.
        private void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        private void OnApplicationQuit() => Save();
    }
}
