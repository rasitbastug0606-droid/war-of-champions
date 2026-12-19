using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace WarOfChampions.Game
{
    /// <summary>
    /// CP-09: Einfaches Startmenü. „Spielen“ führt zur Aufstellung,
    /// „Großer Testkampf“ zeigt sofort 72 gegen 72 (Lesbarkeits-Test).
    /// </summary>
    public class MenuScreen : MonoBehaviour
    {
        [SerializeField] private Camera worldCamera;
        [SerializeField] private FormationScreen formationScreen;
        [SerializeField] private ArmyScreen armyScreen;
        [SerializeField] private ConverterScreen converterScreen; // CP-21
        [SerializeField] private ShopScreen shopScreen; // CP-22
        [SerializeField] private TowerScreen towerScreen; // CP-24
        [Tooltip("Hält Armee und Level-Liste (CP-14).")]
        [SerializeField] private GameSession session;

        private static readonly Color Background = new Color32(0x1B, 0x16, 0x2A, 0xFF);
        private static readonly Color Gold = new Color32(0xF2, 0xC9, 0x4C, 0xFF);
        private static readonly Color ButtonColor = new Color32(0x2E, 0x28, 0x4A, 0xFF);

        private Canvas canvas;
        private RectTransform playButton;
        private RectTransform armyButton;
        private RectTransform converterButton; // CP-21
        private RectTransform shopButton; // CP-22
        private RectTransform towerButton; // CP-24
        private Text walletText;
        private RectTransform testButton;
        private RectTransform prevLevelButton;
        private RectTransform nextLevelButton;
        private RectTransform sandboxButton;
        private Text levelName;
        private Text levelInfo;

        private void Awake()
        {
            if (worldCamera == null) worldCamera = Camera.main;
            if (session == null) session = FindAnyObjectByType<GameSession>();
            worldCamera.backgroundColor = Background;
            BuildUi();
        }

        private void OnEnable()
        {
            if (canvas != null) canvas.gameObject.SetActive(true);
        }

        private void BuildUi()
        {
            var go = new GameObject("Menü-UI");
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(640, 360);
            scaler.matchWidthOrHeight = 1f;

            var bg = new GameObject("Hintergrund").AddComponent<Image>();
            bg.transform.SetParent(canvas.transform, false);
            bg.color = Background;
            bg.raycastTarget = false;
            bg.rectTransform.anchorMin = Vector2.zero;
            bg.rectTransform.anchorMax = Vector2.one;
            bg.rectTransform.offsetMin = bg.rectTransform.offsetMax = Vector2.zero;

            Label("War of Champions", 40, Gold, new Vector2(0, 118));
            Label("Beta", 16, new Color(1f, 1f, 1f, 0.7f), new Vector2(0, 88));

            // CP-14: Level-Auswahl mit Pfeilen. Name und ein kurzer Satz zum Gegner.
            prevLevelButton = Button("<", 22, new Vector2(-225, 44), new Vector2(40, 40));
            nextLevelButton = Button(">", 22, new Vector2(225, 44), new Vector2(40, 40));
            levelName = Label("", 18, Color.white, new Vector2(0, 62));
            levelInfo = Label("", 10, new Color(1f, 1f, 1f, 0.65f), new Vector2(0, 34));
            levelInfo.horizontalOverflow = HorizontalWrapMode.Wrap; // CP-18: Beschreibung + Tipp umbrechen
            levelInfo.rectTransform.sizeDelta = new Vector2(400, 40);

            playButton = Button("Spielen", 22, new Vector2(-105, -8), new Vector2(200, 44));
            towerButton = Button("Turm", 22, new Vector2(105, -8), new Vector2(200, 44)); // CP-24
            armyButton = Button("Armee ausrüsten", 15, new Vector2(-160, -60), new Vector2(150, 38));
            converterButton = Button("Konverter", 15, new Vector2(0, -60), new Vector2(150, 38)); // CP-21
            shopButton = Button("Shop (Kisten)", 15, new Vector2(160, -60), new Vector2(150, 38)); // CP-22
            walletText = Label("", 12, Gold, new Vector2(170, 160)); // CP-22: Währungen oben rechts
            walletText.alignment = TextAnchor.MiddleRight;
            walletText.rectTransform.sizeDelta = new Vector2(280, 24);
            // CP-18 (Rasit): Sandbox: beide Seiten selbst aufstellen und kämpfen lassen.
            sandboxButton = Button("Sandbox: beide Seiten aufstellen", 13, new Vector2(0, -102), new Vector2(260, 30));
            testButton = Button("Großer Testkampf (72 gegen 72)", 11, new Vector2(0, -134), new Vector2(200, 22));
            Label("Wähle ein Level, rüste deine Figuren aus, stell sie auf, dann drück „Kampf!“.", 11, new Color(1f, 1f, 1f, 0.6f), new Vector2(0, -160));
            RefreshLevel();
        }

        private Text Label(string content, int size, Color color, Vector2 position)
        {
            var t = new GameObject(content).AddComponent<Text>();
            t.transform.SetParent(canvas.transform, false);
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.rectTransform.sizeDelta = new Vector2(500, 50);
            t.rectTransform.anchoredPosition = position;
            return t;
        }

        private RectTransform Button(string content, int size, Vector2 position, Vector2 boxSize)
        {
            var box = new GameObject(content + " Knopf").AddComponent<Image>();
            box.transform.SetParent(canvas.transform, false);
            box.color = ButtonColor;
            box.raycastTarget = false;
            box.rectTransform.sizeDelta = boxSize;
            box.rectTransform.anchoredPosition = position;
            Label(content, size, Gold, position);
            return box.rectTransform;
        }

        private void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame) return;
            var p = pointer.position.ReadValue();
            if (RectTransformUtility.RectangleContainsScreenPoint(prevLevelButton, p)) StepLevel(-1);
            else if (RectTransformUtility.RectangleContainsScreenPoint(nextLevelButton, p)) StepLevel(1);
            else if (RectTransformUtility.RectangleContainsScreenPoint(playButton, p)) Open(stress: false);
            else if (RectTransformUtility.RectangleContainsScreenPoint(sandboxButton, p)) Open(stress: false, bothSides: true);
            else if (RectTransformUtility.RectangleContainsScreenPoint(testButton, p)) Open(stress: true);
            else if (armyScreen != null && RectTransformUtility.RectangleContainsScreenPoint(armyButton, p)) OpenArmy();
            else if (converterScreen != null && RectTransformUtility.RectangleContainsScreenPoint(converterButton, p)) OpenScreen(converterScreen);
            else if (shopScreen != null && RectTransformUtility.RectangleContainsScreenPoint(shopButton, p)) OpenScreen(shopScreen);
            else if (towerScreen != null && RectTransformUtility.RectangleContainsScreenPoint(towerButton, p)) OpenScreen(towerScreen);
        }

        private void StepLevel(int delta)
        {
            if (session == null || session.Levels.Count == 0) return;
            session.SelectedLevelIndex += delta;
            RefreshLevel();
        }

        private void RefreshLevel()
        {
            if (levelName == null) return;
            var level = session != null ? session.SelectedLevel : null;
            levelName.text = level != null ? $"{LevelTitle(session.Levels, session.SelectedLevelIndex)}: {level.DisplayName}" : "Freies Spiel";
            levelInfo.text = level == null ? "" : string.IsNullOrEmpty(level.Tip) ? level.Description : $"{level.Description}\nTipp: {level.Tip}";
            if (walletText != null && session != null) walletText.text = $"Gold {session.Progress.Gold}   Kristalle {session.Progress.Crystals}" + (session.Progress.TowerFloor > 0 ? $"   Turm {session.Progress.TowerFloor}" : ""); // CP-22/24
        }

        /// <summary>CP-18: „Lernlevel“ für das Übungslevel, sonst „Level N“ (das Lernlevel zählt nicht mit).</summary>
        public static string LevelTitle(System.Collections.Generic.IReadOnlyList<Data.LevelDefinition> levels, int index)
        {
            if (levels == null || index < 0 || index >= levels.Count) return "Level";
            if (levels[index] != null && levels[index].IsTutorial) return "Lernlevel";
            var n = 0;
            for (var i = 0; i <= index; i++)
                if (levels[i] != null && !levels[i].IsTutorial) n++;
            return $"Level {n}";
        }

        private void Open(bool stress, bool bothSides = false)
        {
            canvas.gameObject.SetActive(false);
            gameObject.SetActive(false);
            formationScreen.Show(this, session != null ? session.SelectedLevel : null, bothSides);
            if (stress) formationScreen.StartStressBattle();
        }

        private void OpenArmy()
        {
            canvas.gameObject.SetActive(false);
            gameObject.SetActive(false);
            armyScreen.Show(this);
        }

        /// <summary>CP-21: Einfache Bildschirme (Konverter, später Shop und Turm).</summary>
        private void OpenScreen(UiScreen screen)
        {
            canvas.gameObject.SetActive(false);
            gameObject.SetActive(false);
            screen.Show(this);
        }

        public void Hide()
        {
            if (canvas != null) canvas.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        /// <summary>Zurück ins Menü (z. B. vom Ergebnis-Bildschirm).</summary>
        public void Show()
        {
            gameObject.SetActive(true);
            canvas.gameObject.SetActive(true);
            RefreshLevel(); // CP-22: Gold/Kristalle aktuell zeigen
        }
    }
}
