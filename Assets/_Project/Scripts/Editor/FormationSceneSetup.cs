using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using WarOfChampions.Data;
using WarOfChampions.Game;

namespace WarOfChampions.EditorTools
{
    /// <summary>
    /// CP-06: baut die Szene „Formation“ (Aufstellung) und setzt sie als Start-Szene der App.
    /// Menü: War of Champions > Aufstellungs-Szene anlegen.
    /// </summary>
    public static class FormationSceneSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Formation.unity";

        [MenuItem("War of Champions/Aufstellungs-Szene anlegen")]
        public static void Run()
        {
            HumanContentSetup.Run();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 360f / 2f / ProjectSetup.PixelsPerUnit;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x1B, 0x16, 0x2A, 0xFF);
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<UniversalAdditionalCameraData>();
            var ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = ProjectSetup.PixelsPerUnit;
            ppc.refResolutionX = 640;
            ppc.refResolutionY = 360;
            // Ohne Render-Texture-Upscaling, damit Finger-Positionen exakt umgerechnet werden.
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.PixelSnapping;

            var battleGo = new GameObject("Kampf");
            var battle = battleGo.AddComponent<BattleScreen>();
            battleGo.SetActive(false);

            var screenGo = new GameObject("Aufstellung");
            var screen = screenGo.AddComponent<FormationScreen>();
            var so = new SerializedObject(screen);
            so.FindProperty("battleScreen").objectReferenceValue = battle;
            so.FindProperty("worldCamera").objectReferenceValue = cam;
            so.FindProperty("leadershipRules").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<LeadershipRulesDefinition>(HumanContentSetup.LeadershipRulesPath);
            so.FindProperty("boardOrigin").vector2Value = new Vector2(-15f, -4.5f);

            var variant = AssetDatabase.LoadAssetAtPath<UnitVariantDefinition>(HumanContentSetup.VariantPath);
            var sword = AssetDatabase.LoadAssetAtPath<ItemDefinition>(HumanContentSetup.SwordPath);
            var shield = AssetDatabase.LoadAssetAtPath<ItemDefinition>(HumanContentSetup.ShieldPath);
            var bow = AssetDatabase.LoadAssetAtPath<ItemDefinition>(HumanContentSetup.BowPath);
            var swordsman = AssetDatabase.LoadAssetAtPath<Sprite>(HumanContentSetup.SwordsmanSpritePath);
            var archer = AssetDatabase.LoadAssetAtPath<Sprite>(HumanContentSetup.ArcherSpritePath);

            var roster = so.FindProperty("roster");
            roster.arraySize = 2;
            SetEntry(roster.GetArrayElementAtIndex(0), "Schwertkämpfer", variant, new List<ItemDefinition> { sword, shield }, swordsman, 12);
            SetEntry(roster.GetArrayElementAtIndex(1), "Bogenschütze", variant, new List<ItemDefinition> { bow }, archer, 12);
            so.ApplyModifiedPropertiesWithoutUndo();
            screenGo.SetActive(false);

            var menuGo = new GameObject("Menü");
            var menu = menuGo.AddComponent<MenuScreen>();
            var mso = new SerializedObject(menu);
            mso.FindProperty("worldCamera").objectReferenceValue = cam;
            mso.FindProperty("formationScreen").objectReferenceValue = screen;
            mso.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene(ProjectSetup.BootScenePath, false),
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[FormationSceneSetup] Fertig.");
        }

        private static void SetEntry(SerializedProperty e, string label, UnitVariantDefinition variant,
            List<ItemDefinition> items, Sprite sprite, int owned)
        {
            e.FindPropertyRelative("label").stringValue = label;
            e.FindPropertyRelative("variant").objectReferenceValue = variant;
            e.FindPropertyRelative("rarity").enumValueIndex = 0;
            e.FindPropertyRelative("fieldSprite").objectReferenceValue = sprite;
            e.FindPropertyRelative("owned").intValue = owned;
            var list = e.FindPropertyRelative("items");
            list.arraySize = items.Count;
            for (var i = 0; i < items.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }
    }
}
