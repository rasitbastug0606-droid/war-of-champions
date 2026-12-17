using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WarOfChampions.Core;
using WarOfChampions.Core.Battlefield;
using WarOfChampions.Data;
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

        /// <summary>
        /// CP-10: dieselbe Figur in mehreren Ausrüstungen nebeneinander, 12-fach vergrößert,
        /// nach Builds/Preview/Equipment.png. Kommandozeile: -executeMethod WarOfChampions.EditorTools.PreviewCapture.CaptureEquipment
        /// </summary>
        [MenuItem("War of Champions/Vorschaubild Ausrüstung")]
        public static void CaptureEquipment()
        {
            HumanContentSetup.Run();
            ItemDefinition Item(string path) => AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            var variant = AssetDatabase.LoadAssetAtPath<UnitVariantDefinition>(HumanContentSetup.VariantPath);
            var sword = Item(HumanContentSetup.SwordPath);
            var shield = Item(HumanContentSetup.ShieldPath);
            var bow = Item(HumanContentSetup.BowPath);
            var longsword = Item(HumanContentSetup.LongswordPath);
            var longbow = Item(HumanContentSetup.LongbowPath);
            var leather = Item(HumanContentSetup.LeatherArmorPath);
            var chain = Item(HumanContentSetup.ChainmailPath);
            var sets = new[]
            {
                new ItemDefinition[0],
                new[] { sword, shield },
                new[] { sword, shield, leather },
                new[] { longsword, shield, chain },
                new[] { bow },
                new[] { longbow, leather },
            };

            const int scale = 12, pad = 4;
            var body = variant.FieldSprite;
            int fw = (int)body.rect.width, fh = (int)body.rect.height;
            int w = sets.Length * (fw + pad) + pad, h = fh + 2 * pad;
            var tex = new Texture2D(w * scale, h * scale, TextureFormat.RGBA32, false);
            var bg = new Color32(0x1B, 0x16, 0x2A, 0xFF);
            var fill = new Color32[tex.width * tex.height];
            for (var i = 0; i < fill.Length; i++) fill[i] = bg;
            for (var s = 0; s < sets.Length; s++)
            {
                var px = UnitSpriteComposer.ComposePixels(body, sets[s], out _, out _);
                var ox = pad + s * (fw + pad);
                for (var y = 0; y < fh; y++)
                for (var x = 0; x < fw; x++)
                {
                    var c = px[y * fw + x];
                    if (c.a == 0) continue;
                    for (var dy = 0; dy < scale; dy++)
                    for (var dx = 0; dx < scale; dx++)
                        fill[((pad + y) * scale + dy) * tex.width + (ox + x) * scale + dx] = c;
                }
            }
            tex.SetPixels32(fill);
            tex.Apply();
            Directory.CreateDirectory("Builds/Preview");
            File.WriteAllBytes("Builds/Preview/Equipment.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log("[PreviewCapture] Builds/Preview/Equipment.png");
            if (Application.isBatchMode) EditorApplication.Exit(0);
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
