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
            so.FindProperty("boardOrigin").vector2Value = new Vector2(-15f, -4.5f);

            var variant = AssetDatabase.LoadAssetAtPath<UnitVariantDefinition>(HumanContentSetup.VariantPath);
            var sword = AssetDatabase.LoadAssetAtPath<ItemDefinition>(HumanContentSetup.SwordPath);
            var shield = AssetDatabase.LoadAssetAtPath<ItemDefinition>(HumanContentSetup.ShieldPath);
            var bow = AssetDatabase.LoadAssetAtPath<ItemDefinition>(HumanContentSetup.BowPath);
            var leather = AssetDatabase.LoadAssetAtPath<ItemDefinition>(HumanContentSetup.LeatherArmorPath);

            // CP-11: Die Armee des Spielers lebt in der GameSession (Startarmee aus den Spieldaten).
            var sessionGo = new GameObject("Spielstand");
            var session = sessionGo.AddComponent<GameSession>();
            var sso = new SerializedObject(session);
            sso.FindProperty("startingArmy").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<StartingArmyDefinition>(HumanContentSetup.StartingArmyPath);
            sso.FindProperty("leadershipRules").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<LeadershipRulesDefinition>(HumanContentSetup.LeadershipRulesPath);
            sso.FindProperty("synergyRules").objectReferenceValue = // CP-19
                AssetDatabase.LoadAssetAtPath<SynergyRulesDefinition>(HumanContentSetup.SynergyRulesPath);
            // CP-12: Katalog aller Spieldaten, damit der Spielstand IDs wieder Assets zuordnen kann.
            FillCatalog<UnitVariantDefinition>(sso.FindProperty("variants"));
            FillCatalog<ItemDefinition>(sso.FindProperty("items"));
            // CP-14: Level in Datei-Reihenfolge (Level_01, Level_02 …).
            FillCatalog<LevelDefinition>(sso.FindProperty("levels"));
            sso.ApplyModifiedPropertiesWithoutUndo();
            so.FindProperty("session").objectReferenceValue = session;

            // Feste Gegner: vorne Schwertkämpfer mit Lederrüstung, dahinter Bogenschützen.
            var enemies = so.FindProperty("enemyTypes");
            enemies.arraySize = 2;
            SetEntry(enemies.GetArrayElementAtIndex(0), "Schwertkämpfer", variant, new List<ItemDefinition> { sword, shield, leather });
            SetEntry(enemies.GetArrayElementAtIndex(1), "Bogenschütze", variant, new List<ItemDefinition> { bow });
            so.ApplyModifiedPropertiesWithoutUndo();
            screenGo.SetActive(false);

            var armyGo = new GameObject("Armee");
            var armyScreen = armyGo.AddComponent<ArmyScreen>();
            var aso = new SerializedObject(armyScreen);
            aso.FindProperty("session").objectReferenceValue = session;
            aso.ApplyModifiedPropertiesWithoutUndo();
            armyGo.SetActive(false);

            var menuGo = new GameObject("Menü");
            var menu = menuGo.AddComponent<MenuScreen>();
            var mso = new SerializedObject(menu);
            mso.FindProperty("worldCamera").objectReferenceValue = cam;
            mso.FindProperty("formationScreen").objectReferenceValue = screen;
            mso.FindProperty("armyScreen").objectReferenceValue = armyScreen;
            mso.FindProperty("converterScreen").objectReferenceValue = AddScreen<ConverterScreen>("Konverter", session); // CP-21
            mso.FindProperty("shopScreen").objectReferenceValue = AddScreen<ShopScreen>("Shop", session); // CP-22
            var tower = AddScreen<TowerScreen>("Turm", session); // CP-24
            var tso = new SerializedObject(tower);
            tso.FindProperty("formationScreen").objectReferenceValue = screen;
            tso.ApplyModifiedPropertiesWithoutUndo();
            mso.FindProperty("towerScreen").objectReferenceValue = tower;
            mso.FindProperty("session").objectReferenceValue = session;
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

        private static void FillCatalog<T>(SerializedProperty list) where T : Object
        {
            var guids = AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { "Assets/_Project/Data" });
            System.Array.Sort(guids, (a, b) => string.CompareOrdinal(AssetDatabase.GUIDToAssetPath(a), AssetDatabase.GUIDToAssetPath(b)));
            list.arraySize = guids.Length;
            for (var i = 0; i < guids.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[i]));
        }

        /// <summary>CP-21: Einfacher Bildschirm (Konverter, Shop, Turm), am Anfang ausgeblendet.</summary>
        private static T AddScreen<T>(string name, GameSession session) where T : MonoBehaviour
        {
            var go = new GameObject(name);
            var screen = go.AddComponent<T>();
            var so = new SerializedObject(screen);
            var prop = so.FindProperty("session");
            if (prop != null) prop.objectReferenceValue = session;
            so.ApplyModifiedPropertiesWithoutUndo();
            go.SetActive(false);
            return screen;
        }

        private static void SetEntry(SerializedProperty e, string label, UnitVariantDefinition variant,
            List<ItemDefinition> items)
        {
            e.FindPropertyRelative("label").stringValue = label;
            e.FindPropertyRelative("variant").objectReferenceValue = variant;
            e.FindPropertyRelative("rarity").enumValueIndex = 0;
            var list = e.FindPropertyRelative("items");
            list.arraySize = items.Count;
            for (var i = 0; i < items.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }
    }
}
