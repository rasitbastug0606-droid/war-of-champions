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

        [Header("Level (CP-14)")]
        [Tooltip("Spielbare Level in der Reihenfolge des Menüs.")]
        [SerializeField] private List<LevelDefinition> levels = new List<LevelDefinition>();

        private Army<UnitVariantDefinition, ItemDefinition> army;
        private List<SavedPlacement> formation = new List<SavedPlacement>();
        private SaveStore store;
        private bool savingDisabled;
        private int contentVersion;
        private int selectedLevel;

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

        public IReadOnlyList<LevelDefinition> Levels => levels;

        /// <summary>Im Menü gewähltes Level (Nummer in Levels).</summary>
        public int SelectedLevelIndex
        {
            get => levels.Count == 0 ? 0 : Mathf.Clamp(selectedLevel, 0, levels.Count - 1);
            set => selectedLevel = levels.Count == 0 ? 0 : (value % levels.Count + levels.Count) % levels.Count;
        }

        public LevelDefinition SelectedLevel => levels.Count == 0 ? null : levels[SelectedLevelIndex];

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
            data.content = contentVersion;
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
                    // CP-14: Neue Inhalte, die dieser Spielstand noch nicht bekommen hat, einmalig nachliefern.
                    contentVersion = Mathf.Max(0, data.content);
                    if (startingArmy != null) contentVersion = startingArmy.ApplyUpdates(army, contentVersion);
                    return;
                }
            }
            army = BuildStart();
            formation = new List<SavedPlacement>();
        }

        /// <summary>Frische Startarmee inklusive aller Inhalts-Lieferungen.</summary>
        private Army<UnitVariantDefinition, ItemDefinition> BuildStart()
        {
            if (startingArmy == null) return new Army<UnitVariantDefinition, ItemDefinition>();
            var fresh = startingArmy.Build();
            contentVersion = startingArmy.ApplyUpdates(fresh, 0);
            return fresh;
        }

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
