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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (!Debug.isDebugBuild) return;
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (args[i] != "-wocScreenshot") continue;
                var go = new GameObject("DevScreenshot");
                go.AddComponent<DevScreenshot>().path = args[i + 1];
                return;
            }
        }

        private IEnumerator Start()
        {
            yield return null;
            var screen = FindFirstObjectByType<FormationScreen>();
            if (screen != null) screen.PlaceExampleForPreview();
            yield return new WaitForSeconds(1f);
            ScreenCapture.CaptureScreenshot(path);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }
    }
}
