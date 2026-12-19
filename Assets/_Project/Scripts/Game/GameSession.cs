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
        [Tooltip("CP-19: Rassen-Synergien (reine Armee, Bündnisse, Fehden).")]
        [SerializeField] private SynergyRulesDefinition synergyRules;
        [Tooltip("Spielerlevel bestimmt das Führungs-Limit.")]
        [SerializeField, Min(1)] private int playerLevel = 1;

        [Header("Katalog für den Spielstand (IDs → Spieldaten)")]
        [SerializeField] private List<UnitVariantDefinition> variants = new List<UnitVariantDefinition>();
        [SerializeField] private List<ItemDefinition> items = new List<ItemDefinition>();

        [Header("Level (CP-14)")]
        [Tooltip("Spielbare Level in der Reihenfolge des Menüs.")]
        [SerializeField] private List<LevelDefinition> levels = new List<LevelDefinition>();

        [Header("Sandbox (CP-15, zum Testen)")]
        [Tooltip("An: Beim Start bekommt die Armee von jedem Gegenstand und jeder Einheit (Variante + Seltenheit) mindestens so viele. Für die Veröffentlichung ausschalten.")]
        [SerializeField] private bool sandbox = true;
        [SerializeField, Min(0)] private int sandboxTarget = Sandbox.DefaultTarget;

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

        private Core.Combat.SynergyRules synergies;
        /// <summary>CP-19: Rassen-Synergien aus den Spieldaten (ohne Asset die Standardwerte).</summary>
        public Core.Combat.SynergyRules Synergies => synergies ??= synergyRules != null ? synergyRules.ToRules() : Core.Combat.SynergyRules.Default;

        public IReadOnlyList<LevelDefinition> Levels => levels;

        /// <summary>Im Menü gewähltes Level (Nummer in Levels).</summary>
        public int SelectedLevelIndex
        {
            get => levels.Count == 0 ? 0 : Mathf.Clamp(selectedLevel, 0, levels.Count - 1);
            set => selectedLevel = levels.Count == 0 ? 0 : (value % levels.Count + levels.Count) % levels.Count;
        }

        public LevelDefinition SelectedLevel => levels.Count == 0 ? null : levels[SelectedLevelIndex];

        public bool SandboxEnabled => sandbox;
        public int SandboxTarget => sandboxTarget;

        /// <summary>CP-15: Sandbox auffüllen (alle Gegenstände und Einheiten bis SandboxTarget). Liefert, wie viel dazukam.</summary>
        public (int units, int items) FillSandbox()
        {
            var a = Army;
            var kinds = new List<(UnitVariantDefinition, Core.Rarity)>();
            foreach (var v in variants)
                if (v != null)
                    foreach (var r in Core.RarityUtil.All)
                        if (v.HasRarity(r)) kinds.Add((v, r));
            var u = Sandbox.TopUpUnits(a, kinds, sandboxTarget);
            var i = Sandbox.TopUpItems(a, items, sandboxTarget);
            Progress.TopUp(SandboxGold, SandboxCrystals); // CP-22
            return (u, i);
        }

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
            progress = new Core.Economy.PlayerProgress(12345); // feste Zahl: Vorschau immer gleich
            if (sandbox) FillSandbox(); // Vorschau zeigt, was der Spieler mit Sandbox sieht
        }

        public bool Save()
        {
            if (savingDisabled || army == null) return false;
            var data = ArmySave.Write(army, v => v.Id, i => i.Id, formation);
            data.content = contentVersion;
            data.progress = Progress.Write(); // CP-21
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
                    progress = Core.Economy.PlayerProgress.Read(data.progress, NewSeed()); // CP-21
                    AfterLoad();
                    return;
                }
            }
            army = BuildStart();
            formation = new List<SavedPlacement>();
            progress = new Core.Economy.PlayerProgress(NewSeed());
            AfterLoad();
        }

        private Core.Economy.PlayerProgress progress;
        /// <summary>CP-21: Fortschritt außerhalb der Armee (Konverter-Pech-Schutz, Zufall, später Währungen).</summary>
        public Core.Economy.PlayerProgress Progress
        {
            get
            {
                if (army == null) Load();
                return progress ??= new Core.Economy.PlayerProgress(NewSeed());
            }
        }

        private static uint NewSeed() => (uint)System.Environment.TickCount ^ 0x5DEECE66u;

        /// <summary>CP-22: Belohnung für einen Sieg gutschreiben und speichern. Liefert den Text fürs Ergebnis.</summary>
        public string RewardForWin(LevelDefinition level)
        {
            if (level == null) return null;
            if (level.TowerFloor > 0) return RewardForTower(level.TowerFloor); // CP-24
            var index = Mathf.Max(0, levels.IndexOf(level));
            var p = Progress;
            var gold = Core.Economy.Rewards.GoldForWin(index);
            var first = p.MarkWon(level.Id);
            var crystals = 0;
            if (first)
            {
                gold += Core.Economy.Rewards.FirstWinGold(index);
                crystals = Core.Economy.Rewards.FirstWinCrystals(index);
            }
            p.Add(Core.Economy.Currency.Gold, gold);
            p.Add(Core.Economy.Currency.Crystals, crystals);
            Save();
            return first ? $"Erster Sieg! +{gold} Gold, +{crystals} Kristalle" : $"+{gold} Gold";
        }

        /// <summary>CP-24: Turm-Stockwerk geschafft. Belohnung nur beim ersten Mal (Gold, alle 5 Stockwerke eine Kiste).</summary>
        public string RewardForTower(int floor)
        {
            var p = Progress;
            if (!p.ClearTowerFloor(floor)) return "Stockwerk schon geschafft, keine neue Belohnung.";
            var r = Core.Economy.Tower.RewardFor(floor);
            p.Add(Core.Economy.Currency.Gold, r.Gold);
            p.Add(Core.Economy.Currency.Crystals, r.Crystals);
            var text = $"Stockwerk {floor} geschafft! +{r.Gold} Gold" + (r.Crystals > 0 ? $", +{r.Crystals} Kristalle" : "");
            var chest = r.ChestId == null ? null : Core.Economy.Chests.Default.Find(c => c.Id == r.ChestId);
            if (chest != null)
            {
                var result = Core.Economy.Chests.Open(chest, p.ChestPity(chest.Id), p.Random, rarity => ItemsOf(rarity));
                p.SetChestPity(chest.Id, result.PityAfter);
                var names = new List<string>();
                foreach (var (item, rarity) in result.Items)
                {
                    Army.Inventory.Add(item);
                    names.Add($"<color=#{ColorUtility.ToHtmlStringRGB(ArmyText.RarityColor(rarity))}>{item.DisplayName}</color>");
                }
                text += $"\n{chest.Name}: {string.Join(", ", names)}";
            }
            Save();
            return text;
        }

        /// <summary>CP-22/24: Alle Gegenstände einer Seltenheit (für Kisten).</summary>
        public IReadOnlyList<ItemDefinition> ItemsOf(Core.Rarity rarity)
        {
            var list = new List<ItemDefinition>();
            foreach (var item in items) if (item != null && item.Rarity == rarity) list.Add(item);
            return list;
        }

        /// <summary>CP-24: Alle Einheiten-Varianten (für den Turm).</summary>
        public IReadOnlyList<UnitVariantDefinition> Variants => variants;

        /// <summary>CP-21: Alle Gegenstände aus dem Katalog (für Konverter und Kisten).</summary>
        public IReadOnlyList<ItemDefinition> Catalog => items;

        private void AfterLoad()
        {
            if (sandbox) FillSandbox();
        }

        /// <summary>CP-22: In der Sandbox genug Währung zum Testen von Shop und Kisten.</summary>
        public const int SandboxGold = 5000;
        public const int SandboxCrystals = 500;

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
