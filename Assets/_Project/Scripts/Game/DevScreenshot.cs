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
                return;
            }
        }

        private IEnumerator Start()
        {
            yield return null;
            var screen = FindFirstObjectByType<FormationScreen>(FindObjectsInactive.Include);
            if (screen != null && battleTicks > -2)
            {
                screen.Show(FindFirstObjectByType<MenuScreen>());
                var m = FindFirstObjectByType<MenuScreen>();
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
