using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WarOfChampions.Core;
using WarOfChampions.Core.Battlefield;
using WarOfChampions.Game;

namespace WarOfChampions.EditorTools
{
    /// <summary>
    /// Rendert ein Vorschaubild der Aufstellungs-Szene mit einer Beispiel-Aufstellung nach
    /// Builds/Preview/Formation.png (ohne UI-Texte). Für Reviews ohne Handy.
    /// Kommandozeile: -executeMethod WarOfChampions.EditorTools.PreviewCapture.CaptureFormation
    /// </summary>
    public static class PreviewCapture
    {
        [MenuItem("War of Champions/Vorschaubild Aufstellung")]
        public static void CaptureFormation()
        {
            EditorSceneManager.OpenScene(FormationSceneSetup.ScenePath);
            var screen = Object.FindFirstObjectByType<FormationScreen>();
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(FormationScreen).GetMethod("Awake", flags).Invoke(screen, null);

            // Beispiel: vorne Schwertkämpfer, im zweiten Block Bogenschützen.
            var formation = screen.Formation;
            var types = (System.Collections.Generic.Dictionary<int, int>)typeof(FormationScreen)
                .GetField("unitType", flags).GetValue(screen);
            var id = 1000;
            foreach (var cell in formation.Layout.CellsOfBlock(Side.Player, 0))
                if (cell.Row == 14 || cell.Row == 13) { formation.Place(id, cell); types[id++] = 0; }
            foreach (var cell in formation.Layout.CellsOfBlock(Side.Player, 1))
                if (cell.Row == 9 && types.Count < 24) { formation.Place(id, cell); types[id++] = 1; }
            typeof(FormationScreen).GetMethod("RefreshAll", flags).Invoke(screen, null);

            var frames = 0;
            EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                // Ein paar Editor-Takte warten, bis alle Texturen auf der Grafikkarte sind.
                if (++frames < 30) return;
                EditorApplication.update -= tick;
                Render();
            };
            EditorApplication.update += tick;
        }

        private static void Render()
        {
            foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                if (sr.sprite != null && sr.sprite.texture != null && sr.sprite.texture.width > 2)
                {
                    Debug.Log($"[PreviewCapture] {sr.name}: {sr.sprite.name} {sr.sprite.texture.width}x{sr.sprite.texture.height} {sr.sprite.texture.graphicsFormat} mat={sr.sharedMaterial?.shader?.name} color={sr.color}");
                    break;
                }
            var cam = Camera.main;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;

            Directory.CreateDirectory("Builds/Preview");
            File.WriteAllBytes("Builds/Preview/Formation.png", tex.EncodeToPNG());
            Debug.Log("[PreviewCapture] Builds/Preview/Formation.png");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
    }
}
