using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WarOfChampions.Core;
using WarOfChampions.Core.Economy;
using WarOfChampions.Data;

namespace WarOfChampions.Game
{
    /// <summary>
    /// CP-24: Turm-Modus. Zeigt das nächste Stockwerk (Gegner, Belohnung) und startet den Kampf in der normalen Aufstellung.
    /// Belohnung gibt es nur beim ersten Schaffen. Alle 5 Stockwerke eine Kiste.
    /// </summary>
    public class TowerScreen : UiScreen
    {
        [SerializeField] private GameSession session;
        [SerializeField] private FormationScreen formationScreen;

        private Text floorText;
        private Text enemyText;
        private Text rewardText;
        private Text nextChestText;
        private UiButton fightButton;
        private LevelDefinition next;

        private void Awake()
        {
            if (session == null) session = FindAnyObjectByType<GameSession>();
            if (formationScreen == null) formationScreen = FindAnyObjectByType<FormationScreen>(FindObjectsInactive.Include);
        }

        protected override void Build()
        {
            BuildCanvas("Turm-UI");
            Label("Turm", 24, Gold, new Vector2(0, 155));
            Label("Endlose Stockwerke, jedes schwerer als das letzte. Beim ersten Schaffen gibt es eine Belohnung, alle 5 Stockwerke eine Kiste.", 10, Muted, new Vector2(0, 132), new Vector2(600, 20));
            floorText = Label("", 20, Color.white, new Vector2(0, 98), new Vector2(500, 30));
            enemyText = Label("", 11, Color.white, new Vector2(0, 50), new Vector2(560, 60));
            enemyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            rewardText = Label("", 13, Good, new Vector2(0, 2), new Vector2(560, 24));
            nextChestText = Label("", 11, Muted, new Vector2(0, -20), new Vector2(560, 20));
            fightButton = Button("Aufstellen und kämpfen", 18, new Vector2(0, -65), new Vector2(260, 40), Fight, Gold, Background);
            Label("Tipp: Erst „Gegner ansehen“, dann passend aufstellen. Synergien und Sets helfen hier besonders.", 10, Muted, new Vector2(0, -150), new Vector2(600, 20));
        }

        private int NextFloor => session != null ? session.Progress.TowerFloor + 1 : 1;

        protected override void Refresh()
        {
            if (canvas == null || session == null) return;
            var floor = NextFloor;
            next = TowerLevels.Build(floor, session.Variants, session.Catalog, session.LeadershipRules != null ? session.LeadershipRules.ToRules() : null);
            floorText.text = floor == 1 ? "Stockwerk 1" : $"Stockwerk {floor}   <size=12>(geschafft: {floor - 1})</size>";
            if (next == null)
            {
                enemyText.text = "Keine Einheiten im Spiel gefunden.";
                fightButton.Enabled = false;
                return;
            }
            var units = new List<(string, CombatProfile)>();
            foreach (var s in next.Squads)
            {
                var p = ArmyText.Profile(s.variant, s.rarity, s.items);
                if (!next.EnemyBonus.IsZero) p = p.WithBonus(p.Bonus + next.EnemyBonus);
                for (var i = 0; i < s.count; i++) units.Add((s.label, p));
            }
            enemyText.text = $"{next.Description}\n{FormationScreen.EnemySummary(units)}";
            rewardText.text = "Belohnung: " + Tower.Describe(Tower.RewardFor(floor), ChestName);
            var chestFloor = floor;
            while (Tower.RewardFor(chestFloor).ChestId == null) chestFloor++;
            nextChestText.text = chestFloor == floor ? "Auf diesem Stockwerk wartet eine Kiste!" :
                $"Nächste Kiste auf Stockwerk {chestFloor}: {ChestName(Tower.RewardFor(chestFloor).ChestId)}";
            fightButton.Enabled = formationScreen != null;
        }

        private static string ChestName(string id)
        {
            var c = Chests.Default.Find(x => x.Id == id);
            return c != null ? c.Name : id;
        }

        private void Fight()
        {
            if (next == null || formationScreen == null) return;
            OnLeave();
            if (canvas != null) canvas.gameObject.SetActive(false);
            gameObject.SetActive(false);
            formationScreen.Show(menu, next);
        }
    }
}
