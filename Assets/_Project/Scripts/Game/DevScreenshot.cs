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
        private int level; // CP-14: -wocLevel N = Gegner aus Level N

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
                if (a != null) a.ShowForPreview();
                battleTicks = -2;
            }
            var screen = FindAnyObjectByType<FormationScreen>(FindObjectsInactive.Include);
            if (screen != null && battleTicks > -2)
            {
                screen.Show(FindAnyObjectByType<MenuScreen>(), level > 0 && session != null ? session.SelectedLevel : null);
                var m = FindAnyObjectByType<MenuScreen>();
                if (m != null) m.Hide();
                if (stress) screen.StartStressBattleForPreview(battleTicks < 0 ? 0 : battleTicks);
                else if (battleTicks >= 0) screen.StartExampleBattleForPreview(battleTicks);
                else screen.PlaceExampleForPreview();
            }
            yield return new WaitForSeconds(1f);
            ScreenCapture.CaptureScreenshot(path);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }
    }
}
