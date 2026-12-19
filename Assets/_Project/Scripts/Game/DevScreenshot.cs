using System;
using System.Collections;
using UnityEngine;
using WarOfChampions.Core.Battlefield;

namespace WarOfChampions.Game
{
    /// <summary>
    /// Nur für Entwickler-Builds: Mit „-wocScreenshot &lt;Pfad&gt;“ gestartet, stellt die App eine
    /// Beispiel-Aufstellung auf, speichert ein Bildschirmfoto und beendet sich. Für Reviews ohne Handy.
    /// </summary>
    public class DevScreenshot : MonoBehaviour
    {
        private string path;
        private int battleTicks = -1;
        private bool stress;
        private bool army;
        private bool autoPlace; // CP-18: -wocAuto = „Automatisch“ drücken
        private bool bothSides; // CP-18: -wocBothSides = Sandbox mit beiden Seiten
        private int armyView; // CP-18: -wocArmyView N (0 Waffen, 1 Werte, 2 Reittier)
        private int level; // CP-14: -wocLevel N = Gegner aus Level N
        private bool enemyPreview; // CP-20: -wocEnemy = Gegner ansehen
        private string screenName; // CP-21: -wocScreen Konverter = einfachen Bildschirm zeigen

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (!Debug.isDebugBuild) return;
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (args[i] != "-wocScreenshot") continue;
                var go = new GameObject("DevScreenshot");
                var shot = go.AddComponent<DevScreenshot>();
                shot.path = args[i + 1];
                for (var j = 0; j < args.Length; j++)
                    if (args[j] == "-wocBattleTicks" && j + 1 < args.Length && int.TryParse(args[j + 1], out var t)) shot.battleTicks = t;
                    else if (args[j] == "-wocMenu") shot.battleTicks = -2;
                    else if (args[j] == "-wocStress") shot.stress = true;
                    else if (args[j] == "-wocArmy") shot.army = true;
                    else if (args[j] == "-wocAuto") shot.autoPlace = true;
                    else if (args[j] == "-wocBothSides") shot.bothSides = true;
                    else if (args[j] == "-wocEnemy") shot.enemyPreview = true;
                    else if (args[j] == "-wocScreen" && j + 1 < args.Length) shot.screenName = args[j + 1];
                    else if (args[j] == "-wocArmyView" && j + 1 < args.Length && int.TryParse(args[j + 1], out var av)) { shot.army = true; shot.armyView = av; }
                    else if (args[j] == "-wocLevel" && j + 1 < args.Length && int.TryParse(args[j + 1], out var lv)) shot.level = lv;
                return;
            }
        }

        private IEnumerator Start()
        {
            yield return null;
            var session = FindAnyObjectByType<GameSession>();
            if (session != null)
            {
                session.UseFreshArmyWithoutSaving();
                if (level > 0) session.SelectedLevelIndex = level - 1;
            }
            if (army)
            {
                var m0 = FindAnyObjectByType<MenuScreen>();
                if (m0 != null) m0.Hide();
                var a = FindAnyObjectByType<ArmyScreen>(FindObjectsInactive.Include);
                if (a != null) a.ShowForPreview(armyView);
                battleTicks = -2;
            }
            if (!string.IsNullOrEmpty(screenName))
            {
                var m1 = FindAnyObjectByType<MenuScreen>();
                foreach (var s in FindObjectsByType<UiScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (s.gameObject.name == screenName) { if (m1 != null) m1.Hide(); s.Show(m1); s.SendMessage("PreparePreview", SendMessageOptions.DontRequireReceiver); }
                battleTicks = -2;
            }
            var screen = FindAnyObjectByType<FormationScreen>(FindObjectsInactive.Include);
            if (screen != null && battleTicks > -2)
            {
                screen.Show(FindAnyObjectByType<MenuScreen>(), level > 0 && session != null ? session.SelectedLevel : null, bothSides);
                var m = FindAnyObjectByType<MenuScreen>();
                if (m != null) m.Hide();
                if (bothSides && battleTicks >= 0) screen.ShowBothSidesForPreview();
                if (stress) screen.StartStressBattleForPreview(battleTicks < 0 ? 0 : battleTicks);
                else if (battleTicks >= 0) screen.StartExampleBattleForPreview(battleTicks);
                else if (bothSides) screen.ShowBothSidesForPreview();
                else if (autoPlace) screen.AutoPlaceForPreview();
                else screen.PlaceExampleForPreview();
                if (enemyPreview && battleTicks < 0) screen.ShowEnemyForPreview();
            }
            yield return new WaitForSeconds(1f);
            ScreenCapture.CaptureScreenshot(path);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }
    }
}
