using System.Collections.Generic;
using UnityEngine;
using WarOfChampions.Core;
using WarOfChampions.Core.Battlefield;

namespace WarOfChampions.Data
{
    /// <summary>
    /// CP-14: Ein Level = eine feste Gegner-Armee. Jeder Trupp steht in einem Block (1 = vorne).
    /// Trupps im selben Block stehen hintereinander, der erste ganz vorne.
    /// </summary>
    [CreateAssetMenu(fileName = "Level", menuName = "War of Champions/Level", order = 30)]
    public class LevelDefinition : GameDefinition
    {
        [System.Serializable]
        public class Squad
        {
            public string label = "Trupp";
            public UnitVariantDefinition variant;
            public Rarity rarity = Rarity.Common;
            public List<ItemDefinition> items = new List<ItemDefinition>();
            [Tooltip("0 = vorderster Block (auf dem Bildschirm „1“), 3 = hinterster.")]
            [Range(0, 3)] public int block;
            [Min(1)] public int count = 6;
        }

        [Tooltip("Kurzer Satz für das Menü, z. B. was den Gegner ausmacht.")]
        [SerializeField] private string description;
        [Tooltip("CP-18: Lernlevel am Anfang (im Menü „Lernlevel“ statt einer Nummer).")]
        [SerializeField] private bool tutorial;
        [Tooltip("CP-18: Tipp für den Spieler, steht im Menü und beim Aufstellen. Leer = kein Tipp.")]
        [TextArea(2, 4)]
        [SerializeField] private string tip;
        [SerializeField] private List<Squad> squads = new List<Squad>();

        public string Description => description;
        public IReadOnlyList<Squad> Squads => squads;
        public bool IsTutorial => tutorial;
        public string Tip => tip;

        /// <summary>CP-24: Turm-Stockwerk (0 = normales Level). Nur zur Laufzeit, wird nicht gespeichert.</summary>
        public int TowerFloor { get; private set; }
        /// <summary>CP-24: Zusätzlicher Bonus für alle Gegner (hohe Turm-Stockwerke).</summary>
        public Core.Combat.BattleBonus EnemyBonus { get; private set; }

        /// <summary>CP-24: Level zur Laufzeit bauen (Turm). Wird nie als Asset gespeichert.</summary>
        public static LevelDefinition CreateRuntime(string id, string displayName, string description, List<Squad> squads, int towerFloor, Core.Combat.BattleBonus enemyBonus)
        {
            var level = CreateInstance<LevelDefinition>();
            level.hideFlags = HideFlags.DontSave;
            level.SetIdentity(id, displayName);
            level.description = description;
            level.squads = squads ?? new List<Squad>();
            level.TowerFloor = towerFloor;
            level.EnemyBonus = enemyBonus;
            return level;
        }

        /// <summary>Wohin jede Figur des Levels kommt (Feld + Nummer des Trupps).</summary>
        public List<(CellCoord cell, int squad)> Placements(FormationLayout layout, Side side = Side.Enemy)
        {
            var plans = new List<SquadPlan>();
            foreach (var s in squads) plans.Add(s == null ? new SquadPlan(-1, 0) : new SquadPlan(s.block, s.count));
            return LevelPlan.Place(layout, side, plans);
        }

        public int UnitCount
        {
            get
            {
                var n = 0;
                foreach (var s in squads) if (s != null) n += s.count;
                return n;
            }
        }

        protected override void ValidateContent(List<string> errors)
        {
            if (squads.Count == 0) errors.Add($"{name}: Das Level braucht mindestens einen Trupp.");
            var perBlock = new int[FormationLayout.Default.BlocksPerSide];
            for (var i = 0; i < squads.Count; i++)
            {
                var s = squads[i];
                var context = $"{name} Trupp {i + 1}";
                if (s == null || s.variant == null) { errors.Add($"{context}: Variante fehlt."); continue; }
                if (!s.variant.HasRarity(s.rarity))
                    errors.Add($"{context}: {s.variant.DisplayName} gibt es nicht als {RarityUtil.GermanName(s.rarity)}.");
                if (s.count < 1) errors.Add($"{context}: Anzahl muss mindestens 1 sein.");
                if (s.block < 0 || s.block >= perBlock.Length) { errors.Add($"{context}: Block {s.block} gibt es nicht."); continue; }
                perBlock[s.block] += s.count;
                var loadout = new Loadout<ItemDefinition>();
                foreach (var item in s.items)
                {
                    if (item == null) { errors.Add($"{context}: leerer Gegenstand."); continue; }
                    if (loadout.Get(item.Slot) != null || loadout.Equip(item) != EquipResult.Ok)
                        errors.Add($"{context}: {item.DisplayName} passt nicht zur übrigen Ausrüstung.");
                }
            }
            for (var b = 0; b < perBlock.Length; b++)
                if (perBlock[b] > FormationLayout.Default.CellsPerBlock)
                    errors.Add($"{name}: In Block {b + 1} stehen {perBlock[b]} Figuren, es passen nur {FormationLayout.Default.CellsPerBlock}.");
        }

        internal void SetSquads(List<Squad> newSquads, string newDescription = "")
        {
            squads = newSquads;
            description = newDescription;
        }
    }
}
