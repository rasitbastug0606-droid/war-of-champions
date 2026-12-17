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
                for (var j = 0; j < args.Length - 1; j++)
                    if (args[j] == "-wocBattleTicks" && int.TryParse(args[j + 1], out var t)) shot.battleTicks = t;
                return;
            }
        }

        private IEnumerator Start()
        {
            yield return null;
            var screen = FindFirstObjectByType<FormationScreen>();
            if (screen != null)
            {
                if (battleTicks >= 0) screen.StartExampleBattleForPreview(battleTicks);
                else screen.PlaceExampleForPreview();
            }
            yield return new WaitForSeconds(1f);
            ScreenCapture.CaptureScreenshot(path);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }
    }
}
