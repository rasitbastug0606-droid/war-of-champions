using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.UI;
using WarOfChampions.Core;
using WarOfChampions.Core.Army;
using WarOfChampions.Core.Battlefield;
using WarOfChampions.Data;

namespace WarOfChampions.Game
{
    /// <summary>
    /// CP-06: Aufstellungs-Bildschirm. Einheiten aus der Leiste unten per Finger auf die
    /// eigenen 4 Blöcke ziehen, aufgestellte Einheiten umsetzen oder zurück auf die Leiste ziehen.
    /// CP-11: Die Leiste zeigt die echte Armee des Spielers, gleiche Figuren gestapelt
    /// (gleiche Variante, Seltenheit und Ausrüstung). Jede aufgestellte Figur ist eine bestimmte Einheit.
    /// Die Regeln kommen komplett aus der Core-Logik (Formation), die Szene zeigt sie nur an.
    /// </summary>
    public class FormationScreen : MonoBehaviour
    {
        /// <summary>Feste Truppentypen für Gegner und Testkampf.</summary>
        [System.Serializable]
        public class RosterEntry
        {
            public string label = "Einheit";
            public UnitVariantDefinition variant;
            public Rarity rarity = Rarity.Common;
            public List<ItemDefinition> items = new List<ItemDefinition>();
        }

        /// <summary>Ein Stapel gleicher Figuren der eigenen Armee, wie er in der Leiste steht.</summary>
        private sealed class Group
        {
            public UnitGroup<UnitVariantDefinition, ItemDefinition> Data;
            public Sprite Sprite;
            public CombatProfile Profile;
            public string Label;
        }

        [SerializeField] private Camera worldCamera;
        [Tooltip("Zeigt den Kampf an (eigenes Objekt in der Szene).")]
        [SerializeField] private BattleScreen battleScreen;
        [Tooltip("Armee des Spielers (CP-11).")]
        [SerializeField] private GameSession session;
        [Tooltip("Truppentypen der festen Gegner-Armee: 0 = vorne, 1 = dahinter.")]
        [FormerlySerializedAs("roster")]
        [SerializeField] private List<RosterEntry> enemyTypes = new List<RosterEntry>();
        [SerializeField] private float cellSize = 2f;
        [SerializeField] private Vector2 boardOrigin = new Vector2(-15f, -4.5f);

        // Farben (Eclipse Court).
        private static readonly Color Background = new Color32(0x1B, 0x16, 0x2A, 0xFF);
        private static readonly Color CellLight = new Color32(0x4A, 0x45, 0x7A, 0xFF);
        private static readonly Color CellDark = new Color32(0x3E, 0x39, 0x6A, 0xFF);
        private static readonly Color Wasteland = new Color32(0x2A, 0x22, 0x1E, 0xFF);
        private static readonly Color Valid = new Color(0.45f, 0.9f, 0.55f, 0.55f);
        private static readonly Color Invalid = new Color(0.95f, 0.3f, 0.35f, 0.6f);
        private static readonly Color Gold = new Color32(0xF2, 0xC9, 0x4C, 0xFF);
        private static readonly Color SlotColor = new Color32(0x2E, 0x28, 0x4A, 0xFF);
        private static readonly Color SlotSelected = new Color32(0x56, 0x4E, 0xA6, 0xFF);
        private static readonly Color SlotEmpty = new Color(0.15f, 0.13f, 0.2f);
        private static readonly Color SlotArmed = new Color32(0x3A, 0x7A, 0x52, 0xFF);
        private static readonly Color FeedbackGood = new Color(0.55f, 0.95f, 0.6f);

        private Formation formation;
        private BoardMapping mapping;
        private Sprite white;
        private readonly List<Group> groups = new List<Group>();
        private readonly Dictionary<int, int> unitGroup = new Dictionary<int, int>(); // Einheit → Stapel
        private readonly Dictionary<int, SpriteRenderer> unitViews = new Dictionary<int, SpriteRenderer>();
        private readonly List<SpriteRenderer> slotViews = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> slotIcons = new List<SpriteRenderer>();
        private readonly List<Text> slotTexts = new List<Text>();
        private readonly List<CombatProfile> enemyProfiles = new List<CombatProfile>();
        private readonly List<Sprite> enemySprites = new List<Sprite>();
        private readonly List<(Text text, Vector2 world)> anchoredTexts = new List<(Text, Vector2)>();
        private SpriteRenderer highlight;
        private SpriteRenderer dragView;
        private SpriteRenderer clearButton;
        private SpriteRenderer autoButton; // CP-18
        private SpriteRenderer fightButton;
        private SpriteRenderer prevButton;
        private SpriteRenderer nextButton;
        private Text prevText;
        private Text nextText;
        private RectTransform menuButton;
        private RectTransform raceButton; // CP-15: springt zur nächsten Rasse in der Leiste
        // CP-18 (Rasit): Sandbox mit beiden Seiten. Die Gegner-Seite wird auf derselben Fläche aufgestellt und im Kampf gespiegelt.
        private bool twoSided;
        private bool editEnemy;
        private Formation mainFormation;
        private Formation enemyFormation;
        private RectTransform sideButton;
        private Text sideText;
        private Text frontLabel;
        private Text raceText;
        private Text statusText;
        private Text infoText;
        private Text synergyText; // CP-19
        private Text feedbackText;
        private float feedbackUntil;
        private Canvas canvas;
        private Vector2Int lastScreen;
        private float lastScale = -1f;
        private int page;
        private int selectedGroup = -1;
        private bool restored;
        private int armedGroup = -1;   // Antippen zum Platzieren: dieser Stapel ist „in der Hand“
        private Vector2 pressWorld;
        private Vector2 currentLift;

        // Ziehen
        private bool dragging;
        private int dragGroup = -1;
        private int dragUnitId; // 0 = neue Einheit aus der Leiste
        private float flashUntil;
        private CellCoord flashCell;

        private const int SlotsPerPage = 3;
        private static readonly Vector2 SlotSize = new Vector2(6.4f, 3.6f);
        private const float SlotGap = 0.6f;
        private const float ArrowWidth = 1.6f;
        private const float SlotY = -8.2f;

        public Formation Formation => formation;

        private Army<UnitVariantDefinition, ItemDefinition> Army => session != null ? session.Army : null;

        private void Awake()
        {
            if (worldCamera == null) worldCamera = Camera.main;
            if (session == null) session = FindAnyObjectByType<GameSession>();
            white = CreateWhiteSprite();
            mapping = new BoardMapping(FormationLayout.Default, cellSize, boardOrigin);

            foreach (var e in enemyTypes)
            {
                enemyProfiles.Add(ArmyText.Profile(e.variant, e.rarity, e.items));
                enemySprites.Add(UnitSpriteComposer.Compose(e.variant != null ? e.variant.FieldSprite : null, e.items));
            }

            BuildCanvas();
            BuildBoard();
            BuildRoster();
            highlight = CreateQuad("Markierung", Vector2.zero, Vector2.one * cellSize, Valid, 5);
            highlight.enabled = false;
            dragView = CreateSprite("Gezogene Einheit", null, Vector2.zero, 20);
            dragView.enabled = false;
            RebuildFromArmy();
        }

        /// <summary>
        /// Stapel aus der Armee neu bilden, z. B. nachdem im Armee-Bildschirm umgerüstet wurde.
        /// Aufgestellte Figuren bleiben stehen und zeigen danach ihre neue Ausrüstung.
        /// </summary>
        public void RebuildFromArmy()
        {
            var army = Army;
            var capacity = army != null ? army.Units.Count : 0;
            if (editEnemy && mainFormation != null) { formation = mainFormation; editEnemy = false; }
            if (formation == null || formation.Capacity != capacity)
            {
                var rules = session != null && session.LeadershipRules != null ? session.LeadershipRules.ToRules() : LeadershipRules.Default;
                var level = session != null ? session.PlayerLevel : 1;
                formation = new Formation(mapping.Layout, Side.Player, capacity, new LeadershipBudget(rules, rules.LimitForLevel(level)));
            }
            mainFormation = formation;
            if (enemyFormation == null || enemyFormation.Capacity != capacity)
            {
                var rules = session != null && session.LeadershipRules != null ? session.LeadershipRules.ToRules() : LeadershipRules.Default;
                var level = session != null ? session.PlayerLevel : 1;
                enemyFormation = new Formation(mapping.Layout, Side.Player, capacity, new LeadershipBudget(rules, rules.LimitForLevel(level)));
            }

            armedGroup = -1;
            groups.Clear();
            unitGroup.Clear();
            if (army != null)
                // CP-15: Stapel nach Rasse, dann höchster Seltenheit ordnen (wie im Armee-Bildschirm).
                foreach (var g in ArmyScreen.SortGroups(army.Groups(), RaceOrder(army), null))
                {
                    var index = groups.Count;
                    groups.Add(new Group
                    {
                        Data = g,
                        Sprite = UnitSpriteComposer.Compose(g.Variant.FieldSprite, g.Items),
                        Profile = ArmyText.Profile(g.Variant, g.Rarity, g.Items),
                        Label = ShortLabel(g.Items),
                    });
                    foreach (var id in g.UnitIds) unitGroup[id] = index;
                }

            // Figuren, die es nicht mehr gibt, vom Feld nehmen.
            var gone = new List<int>();
            foreach (var p in formation.Placements)
                if (!unitGroup.ContainsKey(p.UnitId)) gone.Add(p.UnitId);
            foreach (var id in gone) formation.Remove(id);
            gone.Clear();
            foreach (var p in enemyFormation.Placements)
                if (!unitGroup.ContainsKey(p.UnitId)) gone.Add(p.UnitId);
            foreach (var id in gone) enemyFormation.Remove(id);

            // CP-12: Beim ersten Mal die gespeicherte Aufstellung wiederherstellen.
            if (!restored && session != null)
            {
                restored = true;
                if (formation.Count == 0)
                    foreach (var p in session.SavedFormation)
                        if (unitGroup.TryGetValue(p.unit, out var g))
                            formation.Place(p.unit, new CellCoord(p.row, p.column), Footprint.Single, EntryOf(g));
            }

            page = Mathf.Clamp(page, 0, PageCount - 1);
            if (selectedGroup >= groups.Count) selectedGroup = -1;
            if (selectedGroup >= 0) SelectInfo(selectedGroup);
            else if (infoText != null) infoText.text = level != null && !string.IsNullOrEmpty(level.Tip) ? $"Tipp: {level.Tip}" : ""; // CP-18
            RefreshAll();
        }

        /// <summary>Für die Leiste: nur die Waffe (oder „Ohne Waffe“), der Rest steht oben rechts.</summary>
        private static string ShortLabel(IReadOnlyList<ItemDefinition> items)
        {
            foreach (var item in items)
                if (item.Slot == EquipmentSlot.Weapon) return item.DisplayName;
            return "Ohne Waffe";
        }

        private static List<RaceDefinition> RaceOrder(Army<UnitVariantDefinition, ItemDefinition> army)
        {
            var races = new List<RaceDefinition>();
            foreach (var u in army.Units)
                if (u.Variant != null && u.Variant.Race != null && !races.Contains(u.Variant.Race)) races.Add(u.Variant.Race);
            return races;
        }

        private RaceDefinition RaceOfPage(int p)
        {
            var i = p * SlotsPerPage;
            return i >= 0 && i < groups.Count ? groups[i].Data.Variant.Race : null;
        }

        /// <summary>Blättert zur ersten Seite der nächsten Rasse (nach der letzten wieder zur ersten).</summary>
        private void JumpToNextRace()
        {
            if (groups.Count == 0) return;
            var current = RaceOfPage(page);
            for (var i = page * SlotsPerPage + 1; i < groups.Count; i++)
                if (groups[i].Data.Variant.Race != current) { page = i / SlotsPerPage; Disarm(); RefreshAll(); return; }
            page = 0;
            Disarm();
            RefreshAll();
        }

        private int PageCount => Mathf.Max(1, (groups.Count + SlotsPerPage - 1) / SlotsPerPage);

        // ---------- Aufbau ----------

        private void BuildBoard()
        {
            var bg = CreateQuad("Hintergrund", Vector2.zero, new Vector2(200, 200), Background, -10);
            bg.transform.position = new Vector3(0, 0, 10);

            var layout = mapping.Layout;
            for (var row = 0; row < layout.RowsPerSide; row++)
            for (var col = 0; col < layout.Columns; col++)
            {
                var cell = new CellCoord(row, col);
                var center = mapping.CellCenter(cell);
                if (layout.IsPlaceable(cell))
                {
                    var color = (row + col) % 2 == 0 ? CellLight : CellDark;
                    CreateQuad($"Feld {row}|{col}", center, Vector2.one * (cellSize * 0.94f), color, 0);
                }
                else
                {
                    CreateQuad($"Ödland {row}|{col}", center, Vector2.one * cellSize, Wasteland, 0);
                }
            }

            for (var b = 0; b < layout.BlocksPerSide; b++)
            {
                // Block 0 ist der vorderste (rechts, Richtung Gegner) und heißt „1“.
                AddWorldText($"{b + 1}", mapping.BlockLabelPosition(b), 26, Gold);
            }

            var front = mapping.Origin + new Vector2(mapping.Width + cellSize * 1.2f, mapping.Height / 2f);
            frontLabel = AddWorldText("Gegner\n→", front, 16, new Color(1f, 1f, 1f, 0.6f));
        }

        private void BuildRoster()
        {
            var arrowSize = new Vector2(ArrowWidth, SlotSize.y);
            var prevPos = new Vector2(mapping.Origin.x + ArrowWidth / 2f, SlotY);
            prevButton = CreateQuad("Leiste zurück", prevPos, arrowSize, SlotColor, 1);
            prevText = AddWorldText("<", prevPos, 16, Gold);

            for (var i = 0; i < SlotsPerPage; i++)
            {
                var pos = SlotPosition(i);
                var slot = CreateQuad($"Leiste {i}", pos, SlotSize, SlotColor, 1);
                slotViews.Add(slot);
                var icon = CreateSprite($"Leiste {i} Bild", null, pos + new Vector2(-SlotSize.x / 2f + 1.2f, -1.5f), 2);
                icon.transform.localScale = Vector3.one * 1.6f;
                slotIcons.Add(icon);
                var label = AddWorldText("", pos + new Vector2(-SlotSize.x / 2f + 2.3f, 0), 11, Color.white);
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.pivot = new Vector2(0, 0.5f);
                label.rectTransform.sizeDelta = new Vector2(70, 50);
                slotTexts.Add(label);
            }

            var nextPos = new Vector2(SlotPosition(SlotsPerPage - 1).x + SlotSize.x / 2f + SlotGap + ArrowWidth / 2f, SlotY);
            nextButton = CreateQuad("Leiste weiter", nextPos, arrowSize, SlotColor, 1);
            nextText = AddWorldText(">", nextPos, 16, Gold);

            var clearSize = new Vector2(4.8f, 2.6f);
            var clearPos = new Vector2(mapping.Origin.x + mapping.Width - clearSize.x / 2f, SlotY);
            // CP-18: zwei halbe Knöpfe: oben automatisch aufstellen, unten alles wegnehmen.
            var half = new Vector2(clearSize.x, clearSize.y / 2f - 0.1f);
            var autoPos = clearPos + new Vector2(0, clearSize.y / 4f + 0.05f);
            autoButton = CreateQuad("Automatisch", autoPos, half, SlotColor, 1);
            AddWorldText("Automatisch", autoPos, 12, Gold);
            clearPos -= new Vector2(0, clearSize.y / 4f + 0.05f);
            clearButton = CreateQuad("Alle entfernen", clearPos, half, SlotColor, 1);
            AddWorldText("Alle entfernen", clearPos, 12, Gold);

            var fightSize = new Vector2(4.6f, 2.6f);
            var fightPos = new Vector2(mapping.Origin.x + mapping.Width + 0.8f + fightSize.x / 2f, SlotY);
            fightButton = CreateQuad("Kampf", fightPos, fightSize, Gold, 1);
            AddWorldText("Kampf!", fightPos, 18, Background);

            feedbackText = AddWorldText("", new Vector2(mapping.Origin.x + mapping.Width / 2f, mapping.Origin.y - 1.1f), 14, Invalid);
            feedbackText.rectTransform.sizeDelta = new Vector2(400, 30);
        }

        private Vector2 SlotPosition(int index) =>
            new Vector2(mapping.Origin.x + ArrowWidth + SlotGap + SlotSize.x / 2f + index * (SlotSize.x + SlotGap), SlotY);

        private void BuildCanvas()
        {
            var go = new GameObject("UI");
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(640, 360);
            scaler.matchWidthOrHeight = 1f;

            // CP-13: Menü-Knopf oben links (Aufstellung verlassen).
            var menuBox = new GameObject("Menü-Knopf").AddComponent<Image>();
            menuBox.transform.SetParent(canvas.transform, false);
            menuBox.color = SlotColor;
            menuBox.raycastTarget = false;
            menuButton = menuBox.rectTransform;
            menuButton.anchorMin = menuButton.anchorMax = menuButton.pivot = new Vector2(0, 1);
            menuButton.anchoredPosition = new Vector2(8, -6);
            menuButton.sizeDelta = new Vector2(64, 26);
            var menuText = CreateText("Menü-Text", 14, Gold, TextAnchor.MiddleCenter);
            menuText.text = "Menü";
            var mrt = menuText.rectTransform;
            mrt.anchorMin = mrt.anchorMax = mrt.pivot = new Vector2(0, 1);
            mrt.anchoredPosition = new Vector2(8, -6);
            mrt.sizeDelta = new Vector2(64, 26);

            // CP-15: Rasse-Knopf unten links: springt in der Leiste zur nächsten Rasse.
            var raceBox = new GameObject("Rasse-Knopf").AddComponent<Image>();
            raceBox.transform.SetParent(canvas.transform, false);
            raceBox.color = SlotColor;
            raceBox.raycastTarget = false;
            raceButton = raceBox.rectTransform;
            raceButton.anchorMin = raceButton.anchorMax = raceButton.pivot = new Vector2(0, 0);
            raceButton.anchoredPosition = new Vector2(8, 26);
            raceButton.sizeDelta = new Vector2(78, 40);
            raceText = CreateText("Rasse-Text", 11, Gold, TextAnchor.MiddleCenter);
            var rrt = raceText.rectTransform;
            rrt.anchorMin = rrt.anchorMax = rrt.pivot = new Vector2(0, 0);
            rrt.anchoredPosition = new Vector2(8, 26);
            rrt.sizeDelta = new Vector2(78, 40);

            // CP-18: Seite wechseln (nur in der Sandbox mit beiden Seiten).
            var sideBox = new GameObject("Seiten-Knopf").AddComponent<Image>();
            sideBox.transform.SetParent(canvas.transform, false);
            sideBox.color = SlotColor;
            sideBox.raycastTarget = false;
            sideButton = sideBox.rectTransform;
            sideButton.anchorMin = sideButton.anchorMax = sideButton.pivot = new Vector2(0, 0);
            sideButton.anchoredPosition = new Vector2(8, 150);
            sideButton.sizeDelta = new Vector2(78, 54);
            sideText = CreateText("Seiten-Text", 11, Gold, TextAnchor.MiddleCenter);
            var srt = sideText.rectTransform;
            srt.anchorMin = srt.anchorMax = srt.pivot = new Vector2(0, 0);
            srt.anchoredPosition = new Vector2(8, 150);
            srt.sizeDelta = new Vector2(78, 54);

            statusText = CreateText("Status", 13, Gold, TextAnchor.UpperLeft);
            var rt = statusText.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(84, -8);
            rt.sizeDelta = new Vector2(400, 40);

            // CP-19: aktive Synergien unter der Führung (grün = Bonus, rot = Malus).
            synergyText = CreateText("Synergien", 11, Color.white, TextAnchor.UpperLeft);
            synergyText.supportRichText = true;
            rt = synergyText.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(84, -25);
            rt.sizeDelta = new Vector2(400, 30);

            infoText = CreateText("Info", 11, Color.white, TextAnchor.UpperRight);
            rt = infoText.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 1);
            rt.anchoredPosition = new Vector2(-12, -8);
            rt.sizeDelta = new Vector2(330, 60);
            infoText.horizontalOverflow = HorizontalWrapMode.Wrap; // CP-19: lange Tipps umbrechen statt über die Führung zu laufen
        }

        private Text CreateText(string name, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(canvas.transform, false);
            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private Text AddWorldText(string content, Vector2 world, int size, Color color)
        {
            var text = CreateText("Text", size, color, TextAnchor.MiddleCenter);
            text.text = content;
            text.rectTransform.sizeDelta = new Vector2(120, 40);
            anchoredTexts.Add((text, world));
            return text;
        }

        private void PlaceWorldTexts()
        {
            var scale = canvas.scaleFactor <= 0 ? 1f : canvas.scaleFactor;
            foreach (var (text, world) in anchoredTexts)
            {
                var screen = worldCamera.WorldToScreenPoint(new Vector3(world.x, world.y, 0));
                text.rectTransform.anchorMin = text.rectTransform.anchorMax = Vector2.zero;
                text.rectTransform.anchoredPosition = new Vector2(screen.x, screen.y) / scale;
            }
        }

        // ---------- Eingabe ----------

        private void Update()
        {
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (screen != lastScreen || !Mathf.Approximately(canvas.scaleFactor, lastScale))
            {
                lastScreen = screen;
                lastScale = canvas.scaleFactor;
                Canvas.ForceUpdateCanvases();
                PlaceWorldTexts();
            }

            var pointer = Pointer.current;
            if (pointer == null) return;
            var screenPos = pointer.position.ReadValue();
            var world = (Vector2)worldCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0));
            // Auf dem Handy die Figur etwas über dem Finger zeigen, damit man das Ziel sieht.
            var lift = pointer is Touchscreen ? new Vector2(0, cellSize * 0.9f) : Vector2.zero;
            currentLift = lift;

            if (pointer.press.wasPressedThisFrame && !dragging && RectTransformUtility.RectangleContainsScreenPoint(raceButton, screenPos))
            {
                JumpToNextRace();
                return;
            }
            if (pointer.press.wasPressedThisFrame && !dragging && RectTransformUtility.RectangleContainsScreenPoint(sideButton, screenPos))
            {
                if (twoSided) SwitchSide(); else TogglePreview(); // CP-20
                return;
            }
            if (pointer.press.wasPressedThisFrame && !dragging && RectTransformUtility.RectangleContainsScreenPoint(menuButton, screenPos))
            {
                if (session != null) session.Save();
                BackToMenu();
                return;
            }
            if (pointer.press.wasPressedThisFrame) BeginDrag(world);
            if (dragging) UpdateDrag(world + lift);
            if (dragging && pointer.press.wasReleasedThisFrame) EndDrag(world + lift);

            UpdateFlash();
        }

        private void BeginDrag(Vector2 world)
        {
            pressWorld = world;
            if (Contains(fightButton, world))
            {
                if (PlayerFormation.Count == 0) ShowFeedback(twoSided ? "Stell zuerst deine Seite auf." : "Stell zuerst Truppen auf.");
                else if (twoSided && enemyFormation.Count == 0) ShowFeedback("Stell auch die Gegner-Seite auf (Knopf „Seite“ links).");
                else StartBattle();
                return;
            }

            // CP-20: In der Gegner-Vorschau nur ansehen: eine Figur antippen zeigt ihre Werte.
            if (previewEnemy)
            {
                if (mapping.TryGetCell(world, out var shown)) SelectEnemy(shown);
                else ShowFeedback("Tippe „Zurück zum Aufstellen“, um deine Armee zu ändern.");
                return;
            }

            if (Contains(autoButton, world))
            {
                AutoPlace();
                return;
            }

            if (Contains(clearButton, world))
            {
                formation.Clear();
                Disarm();
                RefreshAll();
                return;
            }

            if (Contains(prevButton, world) && page > 0) { page--; Disarm(); RefreshAll(); return; }
            if (Contains(nextButton, world) && page < PageCount - 1) { page++; Disarm(); RefreshAll(); return; }

            for (var i = 0; i < slotViews.Count; i++)
            {
                if (!Contains(slotViews[i], world)) continue;
                var g = page * SlotsPerPage + i;
                if (g >= groups.Count) return;
                SelectInfo(g);
                if (Remaining(g) <= 0) return;
                StartDrag(g, 0);
                return;
            }

            // Antippen zum Platzieren: Stapel ist gewählt, freies Feld antippen.
            if (armedGroup >= 0 && mapping.TryGetCell(world, out var tapCell) && formation.OccupantAt(tapCell) == null)
            {
                TapPlace(tapCell);
                return;
            }

            if (mapping.TryGetCell(world, out var cell) && formation.OccupantAt(cell) is int id && unitGroup.TryGetValue(id, out var group))
            {
                SelectInfo(group);
                StartDrag(group, id);
                if (unitViews.TryGetValue(id, out var view)) view.color = new Color(1, 1, 1, 0.35f);
            }
        }

        private void StartDrag(int group, int unitId)
        {
            dragging = true;
            dragGroup = group;
            dragUnitId = unitId;
            dragView.sprite = groups[group].Sprite;
            dragView.enabled = true;
        }

        private void UpdateDrag(Vector2 world)
        {
            dragView.transform.position = new Vector3(world.x, world.y - cellSize * 0.4f, 0);
            if (mapping.TryGetCell(world, out var cell))
            {
                highlight.enabled = true;
                highlight.transform.position = mapping.CellCenter(cell);
                highlight.color = Check(cell) == PlacementResult.Ok ? Valid : Invalid;
            }
            else
            {
                highlight.enabled = false;
            }
        }

        private void EndDrag(Vector2 world)
        {
            dragging = false;
            dragView.enabled = false;
            highlight.enabled = false;

            // Nur angetippt (Finger kaum bewegt): nichts verschieben.
            var tapped = Vector2.Distance(world - currentLift, pressWorld) < cellSize * 0.4f;
            if (tapped)
            {
                if (dragUnitId == 0) ToggleArm(dragGroup);
                RefreshAll();
                return;
            }

            if (mapping.TryGetCell(world, out var cell))
            {
                var result = Check(cell);
                if (result == PlacementResult.Ok)
                {
                    if (dragUnitId == 0) PlaceNew(dragGroup, cell);
                    else formation.Move(dragUnitId, cell);
                }
                else
                {
                    flashCell = cell;
                    flashUntil = Time.time + 0.35f;
                    ShowFeedback(Reason(result));
                }
            }
            else if (dragUnitId != 0)
            {
                // Vom Feld heruntergezogen: zurück in die Leiste.
                formation.Remove(dragUnitId);
            }

            RefreshAll();
        }

        private PlacementResult Check(CellCoord cell)
        {
            if (dragUnitId != 0) return formation.CanMove(dragUnitId, cell);
            var next = NextFreeUnit(dragGroup);
            return next == 0 ? PlacementResult.CapacityReached : formation.CanPlace(next, cell, Footprint.Single, EntryOf(dragGroup));
        }

        private LeadershipEntry EntryOf(int group)
        {
            var g = groups[group].Data;
            var cost = g.Variant.LeadershipCost(formation.Leadership.Rules, g.Rarity, ItemDefinition.SizeOf(g.Items)); // CP-17: Reiter +1
            return new LeadershipEntry(cost, g.Rarity);
        }

        /// <summary>Kurzer, verständlicher Grund, warum es nicht geht (UX: klare Rückmeldung).</summary>
        private static string Reason(PlacementResult r)
        {
            switch (r)
            {
                case PlacementResult.NotPlaceable: return "Ödland: hier kann niemand stehen.";
                case PlacementResult.Occupied: return "Feld ist schon belegt.";
                case PlacementResult.WrongSide: return "Das ist die Seite des Gegners.";
                case PlacementResult.CapacityReached: return "Alle deine Einheiten stehen schon.";
                case PlacementResult.NotEnoughLeadership: return "Nicht genug Führung übrig.";
                case PlacementResult.RarityLimitReached: return "Zu viele mythische oder legendäre Einheiten.";
                default: return "Hier geht das nicht.";
            }
        }

        private void ShowFeedback(string message) => ShowFeedback(message, false);

        private void ShowFeedback(string message, bool good)
        {
            feedbackText.text = message;
            feedbackText.color = good ? FeedbackGood : Invalid;
            feedbackUntil = Time.time + 2f;
        }

        private void UpdateFlash()
        {
            if (feedbackUntil > 0 && Time.time > feedbackUntil)
            {
                feedbackText.text = "";
                feedbackUntil = 0;
            }
            if (dragging) return;
            var active = Time.time < flashUntil;
            if (active)
            {
                highlight.enabled = true;
                highlight.transform.position = mapping.CellCenter(flashCell);
                highlight.color = Invalid;
            }
            else if (flashUntil > 0)
            {
                highlight.enabled = false;
                flashUntil = 0;
            }
        }

        /// <summary>Beispiel für Vorschaubilder: vorne der erste Stapel, im zweiten Block der zweite.</summary>
        public void PlaceExampleForPreview()
        {
            if (groups.Count == 0) return;
            // Bewaffnete Stapel zuerst (mit der Sandbox stehen sonst unbewaffnete Mythische vorne).
            var armed = new List<int>();
            for (var i = 0; i < groups.Count && armed.Count < 2; i++)
                foreach (var item in groups[i].Data.Items)
                    if (item != null && item.IsWeapon) { armed.Add(i); break; }
            if (armed.Count == 0) armed.Add(0);
            var first = armed[0];
            foreach (var cell in formation.Layout.CellsOfBlock(Side.Player, 0))
                if (cell.Row >= 13 && Remaining(first) > 0) PlaceNew(first, cell);
            if (armed.Count > 1)
                foreach (var cell in formation.Layout.CellsOfBlock(Side.Player, 1))
                    if (cell.Row == 9 && Remaining(armed[1]) > 0) PlaceNew(armed[1], cell);
            SelectInfo(first);
            RefreshAll();
        }

        /// <summary>
        /// CP-18 (Rasit: „sehr angenehm für den Spieler“): Ein Tipp stellt eine sinnvolle Armee auf.
        /// Nimmt die stärksten bewaffneten Stapel (Stärke pro Führungspunkt, höchstens 6 Figuren je Stapel),
        /// stellt Schilde ganz nach vorne, dann Nahkämpfer, Speere mit Reichweite 2 direkt dahinter, Fernkämpfer hinten.
        /// </summary>
        private void AutoPlace()
        {
            formation.Clear();
            Disarm();
            var budget = formation.Leadership.Limit;
            var candidates = new List<int>();
            for (var g = 0; g < groups.Count; g++)
                if (groups[g].Profile.Weapon.baseDamage > 0 || groups[g].Profile.Range > 1) candidates.Add(g);
            candidates.Sort((a, b) => Value(groups[b].Profile, EntryOf(b).Cost).CompareTo(Value(groups[a].Profile, EntryOf(a).Cost)));

            // Figuren auswählen, bis die Führung verbraucht ist.
            var chosen = new List<int>();
            var spent = 0;
            foreach (var g in candidates)
            {
                var cost = EntryOf(g).Cost;
                var n = 0;
                while (n < 6 && n < groups[g].Data.Count && spent + cost <= budget) { chosen.Add(g); spent += cost; n++; }
            }
            // Vorne → hinten nach Rolle, Felder von vorne nach hinten füllen.
            chosen.Sort((a, b) => RoleRank(groups[a].Profile).CompareTo(RoleRank(groups[b].Profile)));
            var cells = new List<CellCoord>(formation.Layout.AllCells());
            cells.RemoveAll(c => formation.Layout.SideOf(c) != Side.Player);
            cells.Sort((a, b) => b.Row != a.Row ? b.Row.CompareTo(a.Row) : a.Column.CompareTo(b.Column));
            var next = 0;
            foreach (var g in chosen)
            {
                var id = NextFreeUnit(g);
                while (id != 0 && next < cells.Count)
                {
                    var cell = cells[next];
                    var result = formation.CanPlace(id, cell, Footprint.Single, EntryOf(g));
                    if (result == PlacementResult.Ok) { formation.Place(id, cell, Footprint.Single, EntryOf(g)); next++; break; }
                    if (result == PlacementResult.Occupied || result == PlacementResult.NotPlaceable || result == PlacementResult.WrongSide || result == PlacementResult.OutOfBounds) { next++; continue; }
                    break; // z. B. Grenze für Mythische/Legendäre erreicht: diese Figur auslassen
                }
            }
            ShowFeedback(formation.Count > 0 ? $"{formation.Count} Figuren automatisch aufgestellt. Du kannst alles noch ändern." : "Keine bewaffneten Figuren. Rüste zuerst aus.", formation.Count > 0);
            RefreshAll();
        }

        public void AutoPlaceForPreview() => AutoPlace();

        private Formation PlayerFormation => mainFormation ?? formation;

        /// <summary>CP-18: Sandbox: zwischen eigener Seite und Gegner-Seite wechseln.</summary>
        private void SwitchSide()
        {
            editEnemy = !editEnemy;
            formation = editEnemy ? enemyFormation : mainFormation;
            Disarm();
            ShowFeedback(editEnemy ? "Jetzt stellst du die GEGNER auf. Sie kämpfen gespiegelt gegen deine Seite." : "Jetzt stellst du DEINE Seite auf.", true);
            RefreshAll();
        }

        public void ShowBothSidesForPreview()
        {
            AutoPlace();
            SwitchSide();
            AutoPlace();
        }

        /// <summary>CP-18: 0 = Schild + Nahkampf (ganz vorne), 1 = Nahkampf, 2 = Reichweite 2, 3 = Fernkampf, 4 = weite Fernkampf.</summary>
        public static int RoleRank(CombatProfile p)
        {
            if (p.IsRanged) return p.Range >= 6 ? 4 : 3;
            if (p.Range >= 2) return 2;
            return p.HasShield ? 0 : 1;
        }

        /// <summary>CP-18: grobe Stärke pro Führungspunkt (Leben × Schaden pro Sekunde, Fernkampf etwas höher).</summary>
        public static float Value(CombatProfile p, int cost)
        {
            var rules = Core.Combat.BattleRules.Default;
            var dps = p.HitDamage(rules) * 10f / Mathf.Max(1, p.AttackTicks(rules));
            var v = Mathf.Sqrt(p.Health(rules) * dps) * (p.IsRanged ? 1.2f : 1f);
            return v / Mathf.Max(1, cost);
        }

        /// <summary>Stapel antippen = „in die Hand nehmen“, nochmal antippen = loslassen.</summary>
        private void ToggleArm(int group)
        {
            if (armedGroup == group || group < 0 || Remaining(group) <= 0) { Disarm(); return; }
            armedGroup = group;
            ShowFeedback($"Tippe auf freie Felder, um „{groups[group].Label}“ aufzustellen.", true);
        }

        private void Disarm()
        {
            if (armedGroup < 0) return;
            armedGroup = -1;
            feedbackText.text = "";
        }

        /// <summary>Eine Figur des gewählten Stapels auf das angetippte Feld stellen.</summary>
        private void TapPlace(CellCoord cell)
        {
            var group = armedGroup;
            var next = NextFreeUnit(group);
            var result = next == 0 ? PlacementResult.CapacityReached : formation.CanPlace(next, cell, Footprint.Single, EntryOf(group));
            if (result != PlacementResult.Ok)
            {
                flashCell = cell;
                flashUntil = Time.time + 0.35f;
                ShowFeedback(Reason(result));
                return;
            }
            PlaceNew(group, cell);
            if (Remaining(group) <= 0)
            {
                Disarm();
                ShowFeedback($"Alle „{groups[group].Label}“ stehen.", true);
            }
            RefreshAll();
        }

        private void PlaceNew(int group, CellCoord cell)
        {
            var id = NextFreeUnit(group);
            if (id != 0) formation.Place(id, cell, Footprint.Single, EntryOf(group));
        }

        /// <summary>Erste Figur dieses Stapels, die noch nicht auf dem Feld steht (0 = keine).</summary>
        private int NextFreeUnit(int group)
        {
            if (group < 0 || group >= groups.Count) return 0;
            foreach (var id in groups[group].Data.UnitIds)
                if (!formation.TryGetPlacement(id, out _)) return id;
            return 0;
        }

        // ---------- Menü ----------

        private MenuScreen menu;

        private LevelDefinition level;
        private readonly List<CombatProfile> levelProfiles = new List<CombatProfile>();
        private readonly List<Sprite> levelSprites = new List<Sprite>();

        /// <summary>Aufstellung zeigen (aus dem Menü). CP-14: mit dem gewählten Level als Gegner.</summary>
        public void Show(MenuScreen from, LevelDefinition chosenLevel = null, bool bothSides = false)
        {
            menu = from;
            if (twoSided != bothSides && mainFormation != null) { formation = mainFormation; editEnemy = false; }
            previewEnemy = false; // CP-20
            twoSided = bothSides;
            SetLevel(bothSides ? null : chosenLevel);
            gameObject.SetActive(true);
            if (canvas != null)
            {
                canvas.gameObject.SetActive(true);
                RebuildFromArmy();
            }
            lastScreen = default;
        }

        private void BackToMenu()
        {
            if (menu == null) { BackFromBattle(); return; }
            gameObject.SetActive(true);
            canvas.gameObject.SetActive(false);
            gameObject.SetActive(false);
            menu.Show();
        }

        /// <summary>Lesbarkeits-Test: alle 72 Felder pro Seite voll, vorne Schwertkämpfer, hinten Bogenschützen.</summary>
        public void StartStressBattle()
        {
            if (battleScreen == null || enemyTypes.Count == 0) return;
            var layout = formation.Layout;
            var units = new List<BattleScreen.Unit>();
            var id = 1;
            foreach (var side in new[] { Side.Player, Side.Enemy })
                for (var block = 0; block < layout.BlocksPerSide; block++)
                {
                    var type = block < 2 || enemyTypes.Count < 2 ? 0 : 1;
                    foreach (var cell in layout.CellsOfBlock(side, block))
                        units.Add(new BattleScreen.Unit
                        {
                            Setup = new Core.Combat.BattleUnitSetup(id++, side, cell, enemyProfiles[type]),
                            Sprite = enemySprites[type],
                        });
                }
            dragging = false;
            canvas.gameObject.SetActive(false);
            gameObject.SetActive(false);
            battleScreen.Begin(worldCamera, layout, units, BackFromBattle, BackToMenu);
        }

        public void StartStressBattleForPreview(int ticks)
        {
            StartStressBattle();
            if (battleScreen != null) battleScreen.FastForward(ticks);
        }

        // ---------- Kampf ----------

        /// <summary>CP-14: Gegner-Armee aus einem Level (Spieldaten). Kampfwerte und Bilder je Trupp einmal berechnen.</summary>
        private void SetLevel(LevelDefinition chosen)
        {
            level = chosen;
            levelProfiles.Clear();
            levelSprites.Clear();
            if (level == null) return;
            foreach (var s in level.Squads)
            {
                var profile = s == null ? null : ArmyText.Profile(s.variant, s.rarity, s.items);
                if (profile != null && !level.EnemyBonus.IsZero) profile = profile.WithBonus(profile.Bonus + level.EnemyBonus); // CP-24: hohe Turm-Stockwerke
                levelProfiles.Add(profile);
                levelSprites.Add(s == null || s.variant == null ? null : UnitSpriteComposer.Compose(s.variant.FieldSprite, s.items));
            }
        }

        /// <summary>Gegner: das gewählte Level, sonst die feste Prototyp-Aufstellung (12 Schwertkämpfer, 6 Bogenschützen). CP-19: mit Rasse.</summary>
        /// <summary>CP-20: Eine Gegner-Figur mit allem, was Kampf und Vorschau brauchen.</summary>
        private sealed class EnemyUnit
        {
            public CellCoord Cell;
            public CombatProfile Profile;
            public Sprite Sprite;
            public RaceDefinition Race;
            public UnitVariantDefinition Variant;
            public Rarity Rarity;
            public IReadOnlyList<ItemDefinition> Items;
            /// <summary>Trupp-Name, z. B. „Goblinspeer“. Gleicher Name = gleicher Trupp in der Übersicht.</summary>
            public string Label;
        }

        private List<EnemyUnit> EnemyUnits()
        {
            var result = new List<EnemyUnit>();
            if (twoSided)
            {
                // CP-18: selbst aufgestellte Gegner-Seite, gespiegelt auf die andere Hälfte.
                foreach (var p in enemyFormation.Placements)
                    if (unitGroup.TryGetValue(p.UnitId, out var g))
                    {
                        var d = groups[g].Data;
                        result.Add(new EnemyUnit { Cell = formation.Layout.Mirror(p.Origin), Profile = groups[g].Profile, Sprite = groups[g].Sprite,
                            Race = d.Variant.Race, Variant = d.Variant, Rarity = d.Rarity, Items = d.Items, Label = $"{d.Variant.DisplayName} {groups[g].Label}" });
                    }
                return result;
            }
            if (level != null)
            {
                foreach (var (cell, squad) in level.Placements(formation.Layout))
                    if (levelProfiles[squad] != null)
                    {
                        var s = level.Squads[squad];
                        result.Add(new EnemyUnit { Cell = cell, Profile = levelProfiles[squad], Sprite = levelSprites[squad],
                            Race = s.variant != null ? s.variant.Race : null, Variant = s.variant, Rarity = s.rarity, Items = s.items, Label = s.label });
                    }
                return result;
            }
            foreach (var (cell, type) in EnemyArmy())
            {
                var e = enemyTypes[type];
                result.Add(new EnemyUnit { Cell = cell, Profile = enemyProfiles[type], Sprite = enemySprites[type],
                    Race = e.variant != null ? e.variant.Race : null, Variant = e.variant, Rarity = e.rarity, Items = e.items, Label = e.label });
            }
            return result;
        }

        private List<(CellCoord cell, int type)> EnemyArmy()
        {
            var list = new List<(CellCoord, int)>();
            if (enemyTypes.Count == 0) return list;
            var layout = formation.Layout;
            var front = new List<CellCoord>(layout.CellsOfBlock(Side.Enemy, 0));
            front.Sort((a, b) => a.Row != b.Row ? a.Row.CompareTo(b.Row) : a.Column.CompareTo(b.Column));
            for (var i = 0; i < 12 && i < front.Count; i++) list.Add((front[i], 0));
            if (enemyTypes.Count > 1)
            {
                var second = new List<CellCoord>(layout.CellsOfBlock(Side.Enemy, 1));
                second.Sort((a, b) => a.Row != b.Row ? a.Row.CompareTo(b.Row) : a.Column.CompareTo(b.Column));
                for (var i = 0; i < 6 && i < second.Count; i++) list.Add((second[i], 1));
            }
            return list;
        }

        // ---------- CP-19: Synergien ----------

        private Core.Combat.SynergyRules Synergies => session != null ? session.Synergies : Core.Combat.SynergyRules.Default;

        private static string RaceId(RaceDefinition race) => race != null ? race.Id : null;

        /// <summary>Rassen der aufgestellten Figuren einer Aufstellung (für die Anzeige).</summary>
        private List<string> RacesOf(Formation f, Dictionary<string, string> names)
        {
            var list = new List<string>();
            if (f == null) return list;
            foreach (var p in f.Placements)
            {
                if (!unitGroup.TryGetValue(p.UnitId, out var g)) continue;
                var race = groups[g].Data.Variant.Race;
                list.Add(RaceId(race));
                if (race != null) names[race.Id] = race.DisplayName;
            }
            return list;
        }

        /// <summary>
        /// Eine Zeile wie „Heiliger Bund: Schutz +8 %“ (grün), „Erbfeinde: Schaden −10 %“ (rot) und ein grauer Hinweis
        /// „Noch 2 Engel: Heiliger Bund“. Leer, wenn nichts aufgestellt ist.
        /// </summary>
        public static string SynergyLine(Core.Combat.SynergyRules rules, List<string> races, IReadOnlyDictionary<string, string> names)
        {
            if (rules == null || races == null || races.Count == 0) return "";
            var statuses = rules.Evaluate(races);
            var counts = Core.Combat.SynergyRules.Count(races, out _);
            string Name(string id) => id != null && names != null && names.TryGetValue(id, out var n) ? n : id;
            var active = new List<string>();
            string hint = null;
            var hintMissing = int.MaxValue;
            foreach (var s in statuses)
            {
                var r = s.Rule;
                if (s.Active)
                {
                    var color = r.Kind == Core.Combat.SynergyKind.Feud ? "#F0646E" : "#78E68C";
                    active.Add($"<color={color}>{r.Name}: {r.Bonus}</color>");
                    continue;
                }
                // Hinweis nur für Bündnisse, bei denen schon eine der Rassen steht (der kleinste Abstand gewinnt).
                if (r.Kind != Core.Combat.SynergyKind.Alliance) continue;
                var hasA = counts.ContainsKey(r.RaceA);
                var hasB = counts.ContainsKey(r.RaceB);
                if (!hasA && !hasB) continue;
                var missing = s.MissingA + s.MissingB;
                if (missing > 4 || missing >= hintMissing) continue; // nur nahe Ziele zeigen
                hintMissing = missing;
                var parts = new List<string>();
                if (s.MissingA > 0) parts.Add($"{s.MissingA}× {Name(r.RaceA)}");
                if (s.MissingB > 0) parts.Add($"{s.MissingB}× {Name(r.RaceB)}");
                hint = $"Noch {string.Join(" + ", parts)} für {r.Name}";
            }
            var line = active.Count == 0 ? "Synergien: keine" : "Synergien: " + string.Join("  ·  ", active);
            var pure = statuses.Exists(x => x.Active && x.Rule.Kind == Core.Combat.SynergyKind.Pure);
            return hint != null && !pure ? $"{line}    <color=#A8A4C8>{hint}</color>" : line;
        }

        private void RefreshSynergies()
        {
            if (synergyText == null) return;
            var names = new Dictionary<string, string>();
            foreach (var g in groups) // Namen aller Rassen der Armee, auch wenn sie noch nicht aufgestellt sind
            {
                var race = g.Data.Variant != null ? g.Data.Variant.Race : null;
                if (race != null) names[race.Id] = race.DisplayName;
            }
            synergyText.text = SynergyLine(Synergies, RacesOf(formation, names), names);
        }

        // ---------- CP-20: Gegner-Vorschau ----------

        private bool previewEnemy;
        private readonly List<EnemyUnit> previewUnits = new List<EnemyUnit>();

        public void ShowEnemyForPreview() { if (!previewEnemy) TogglePreview(); }

        private void TogglePreview()
        {
            previewEnemy = !previewEnemy;
            selectedEnemy = -1;
            previewUnits.Clear();
            if (previewEnemy) previewUnits.AddRange(EnemyUnits());
            Disarm();
            dragging = false;
            dragView.enabled = false;
            ShowFeedback(previewEnemy ? "Das ist der Gegner. Tippe eine Figur an, um ihre Werte zu sehen." : "Jetzt stellst du wieder DEINE Armee auf.", true);
            if (!previewEnemy) infoText.text = level != null && !string.IsNullOrEmpty(level.Tip) ? $"Tipp: {level.Tip}" : "";
            RefreshAll();
        }

        /// <summary>Kurze Übersicht der Gegner-Trupps, z. B. „12× Goblinspeer (Nahkampf, Reichweite 2)“, mit Konter-Tipp.</summary>
        public static string EnemySummary(IEnumerable<(string label, CombatProfile profile)> units)
        {
            var order = new List<string>();
            var counts = new Dictionary<string, (int n, CombatProfile p)>();
            int total = 0, mounted = 0, ranged = 0, reach = 0;
            foreach (var (label, p) in units)
            {
                if (p == null) continue;
                total++;
                if (p.IsMounted) mounted++;
                if (p.IsRanged) ranged++;
                if (p.IsMelee && p.Range >= 2) reach++;
                var key = label ?? "?";
                if (!counts.ContainsKey(key)) { order.Add(key); counts[key] = (0, p); }
                counts[key] = (counts[key].n + 1, p);
            }
            if (total == 0) return "Kein Gegner.";
            var parts = new List<string>();
            foreach (var key in order)
            {
                var (n, p) = counts[key];
                var role = p.IsMounted ? "Reiter" : p.IsRanged ? $"Fern {p.Range}" : p.Range > 1 ? $"Nah {p.Range}" : "Nah";
                parts.Add($"{n}× {key} ({role})");
            }
            var text = string.Join(" · ", parts);
            var tips = new List<string>();
            if (mounted * 4 >= total) tips.Add("Viele Reiter: Speere und Lanzen treffen sie härter.");
            if (ranged * 5 >= total * 2) tips.Add("Viele Fernkämpfer: Schilde nach vorne, schnelle Reiter stürmen.");
            if (reach * 4 >= total) tips.Add("Viele Stangenwaffen: Fernkämpfer halten sie auf Abstand.");
            return tips.Count == 0 ? text : $"{text}\n<color=#F2C94C>{string.Join(" ", tips)}</color>";
        }

        private void RefreshEnemyPreviewTexts()
        {
            var names = new Dictionary<string, string>();
            var races = new List<string>();
            var list = new List<(string, CombatProfile)>();
            foreach (var e in previewUnits)
            {
                races.Add(RaceId(e.Race));
                if (e.Race != null) names[e.Race.Id] = e.Race.DisplayName;
                list.Add((e.Label, e.Profile));
            }
            // Gegner-Synergien ohne Hinweise (die gelten nur für die eigene Armee).
            var line = SynergyLine(Synergies, races, names);
            var cut = line.IndexOf("    <color=#A8A4C8>", System.StringComparison.Ordinal);
            synergyText.text = cut >= 0 ? line.Substring(0, cut) : line;
            if (selectedEnemy < 0) infoText.text = EnemySummary(list);
        }

        private int selectedEnemy = -1;

        /// <summary>Werte einer Gegner-Figur oben rechts (wie bei den eigenen Figuren).</summary>
        private void SelectEnemy(CellCoord shownCell)
        {
            selectedEnemy = -1;
            for (var i = 0; i < previewUnits.Count; i++)
                if (formation.Layout.Mirror(previewUnits[i].Cell) == shownCell) selectedEnemy = i;
            if (selectedEnemy < 0) { RefreshEnemyPreviewTexts(); return; }
            var e = previewUnits[selectedEnemy];
            var p = e.Profile;
            var a = p.Attributes;
            var rules = Core.Combat.BattleRules.Default;
            infoText.text = $"{e.Label} · {(e.Variant != null ? e.Variant.DisplayName : "")} · {RarityUtil.GermanName(e.Rarity)} · {ArmyText.Gear(e.Items)}\n" +
                            $"{ArmyText.Role(p)} · Reichweite {p.Range}{(p.HasShield ? " · Schild" : "")} · Leben {p.Health(rules)} · Schaden {p.HitDamage(rules)} · STR {a.strength} RES {a.resilience} DEX {a.dexterity}";
        }

        private void StartBattle()
        {
            if (battleScreen == null) return;
            if (session != null) session.Save();
            var units = new List<BattleScreen.Unit>();
            var raceOf = new Dictionary<int, string>(); // CP-19: Rasse je Einheit für die Synergien
            foreach (var p in PlayerFormation.Placements)
            {
                if (!unitGroup.TryGetValue(p.UnitId, out var g)) continue;
                raceOf[p.UnitId] = RaceId(groups[g].Data.Variant.Race);
                units.Add(new BattleScreen.Unit
                {
                    Setup = new Core.Combat.BattleUnitSetup(p.UnitId, Side.Player, p.Origin, groups[g].Profile),
                    Sprite = groups[g].Sprite,
                });
            }
            var enemyId = 100000;
            foreach (var e in EnemyUnits())
            {
                raceOf[enemyId] = RaceId(e.Race);
                units.Add(new BattleScreen.Unit
                {
                    Setup = new Core.Combat.BattleUnitSetup(enemyId++, Side.Enemy, e.Cell, e.Profile),
                    Sprite = e.Sprite,
                });
            }

            // CP-19: Synergien für beide Seiten einrechnen (gleiche Regeln für alle).
            var setups = new List<Core.Combat.BattleUnitSetup>();
            foreach (var u in units) setups.Add(u.Setup);
            var boosted = Synergies.Apply(setups, id => raceOf.TryGetValue(id, out var r) ? r : null);
            for (var i = 0; i < units.Count; i++) units[i] = new BattleScreen.Unit { Setup = boosted[i], Sprite = units[i].Sprite };

            dragging = false;
            canvas.gameObject.SetActive(false);
            gameObject.SetActive(false);
            battleScreen.Begin(worldCamera, formation.Layout, units, BackFromBattle, BackToMenu);
            // CP-22: Sieg in einem Level gibt Gold (beim ersten Mal mehr und Kristalle). Sandbox gibt nichts.
            var rewardLevel = twoSided ? null : level;
            if (rewardLevel != null && session != null)
                battleScreen.ResultExtra = outcome => outcome == Core.Combat.BattleOutcome.PlayerWins ? session.RewardForWin(rewardLevel) : null;
        }

        private void BackFromBattle()
        {
            gameObject.SetActive(true);
            canvas.gameObject.SetActive(true);
            lastScreen = default;
            previewEnemy = false; // CP-20: nach dem Kampf wieder aufstellen
            RefreshAll();
        }

        /// <summary>Für Vorschaubilder: Beispiel aufstellen, Kampf starten und ein Stück vorspulen.</summary>
        public void StartExampleBattleForPreview(int ticks)
        {
            if (formation.Count == 0) PlaceExampleForPreview();
            StartBattle();
            if (battleScreen != null) battleScreen.FastForward(ticks);
        }

        // ---------- Anzeige ----------

        private int Remaining(int group)
        {
            var left = 0;
            foreach (var id in groups[group].Data.UnitIds)
                if (!formation.TryGetPlacement(id, out _)) left++;
            return left;
        }

        private void RefreshAll()
        {
            // Einheiten auf dem Feld neu zeichnen.
            foreach (var view in unitViews.Values) Destroy(view.gameObject);
            unitViews.Clear();
            if (previewEnemy)
            {
                // CP-20: Gegner gespiegelt auf dieselbe Fläche, damit man ihn in Ruhe ansehen kann.
                for (var i = 0; i < previewUnits.Count; i++)
                {
                    var cell = formation.Layout.Mirror(previewUnits[i].Cell);
                    var pos = mapping.CellCenter(cell) - new Vector2(0, cellSize * 0.4f);
                    unitViews[-1 - i] = CreateSprite($"Gegner {i}", previewUnits[i].Sprite, pos, 10 + cell.Column);
                }
            }
            else foreach (var p in formation.Placements)
            {
                if (!unitGroup.TryGetValue(p.UnitId, out var g)) continue;
                var pos = mapping.CellCenter(p.Origin) - new Vector2(0, cellSize * 0.4f);
                unitViews[p.UnitId] = CreateSprite($"Einheit {p.UnitId}", groups[g].Sprite, pos, 10 + p.Origin.Column);
            }

            for (var i = 0; i < SlotsPerPage; i++)
            {
                var g = page * SlotsPerPage + i;
                var has = g < groups.Count;
                slotIcons[i].sprite = has ? groups[g].Sprite : null;
                if (!has)
                {
                    slotTexts[i].text = "";
                    slotViews[i].color = SlotEmpty;
                    continue;
                }
                var left = Remaining(g);
                var data = groups[g].Data;
                slotTexts[i].text = $"{groups[g].Label}\n{left} von {data.Count}";
                slotTexts[i].color = ArmyText.RarityColor(data.Rarity);
                slotViews[i].color = g == armedGroup ? SlotArmed : g == selectedGroup ? SlotSelected : (left > 0 ? SlotColor : SlotEmpty);
            }

            if (raceText != null)
            {
                var race = RaceOfPage(page);
                raceText.text = race != null ? $"{race.DisplayName}\nnächste >" : "";
            }
            var paged = PageCount > 1;
            prevButton.enabled = nextButton.enabled = paged;
            prevText.text = paged && page > 0 ? "<" : "";
            nextText.text = paged && page < PageCount - 1 ? ">" : "";

            var l = formation.Leadership;
            var levelLabel = twoSided ? (editEnemy ? "GEGNER-Seite    " : "DEINE Seite    ") : level != null ? $"{level.DisplayName} ({level.UnitCount} Gegner)    " : "";
            if (sideButton != null)
            {
                // CP-20: Ohne Sandbox heißt der Knopf „Gegner ansehen“.
                sideText.text = twoSided ? (editEnemy ? "Seite:\nGegner\n(wechseln)" : "Seite:\nDu\n(wechseln)")
                    : previewEnemy ? "Zurück\nzum\nAufstellen" : "Gegner\nansehen";
                sideButton.GetComponent<Image>().color = previewEnemy ? SlotArmed : SlotColor;
            }
            if (frontLabel != null) frontLabel.text = (twoSided && editEnemy) || previewEnemy ? "Deine\nArmee\n→" : "Gegner\n→";
            if (previewEnemy)
            {
                statusText.text = $"GEGNER: {(level != null ? level.DisplayName : "Testgegner")} · {previewUnits.Count} Figuren";
                statusText.color = Invalid;
                RefreshEnemyPreviewTexts();
                return; // Vorschau: nichts speichern, nichts verändern
            }
            statusText.text = $"{levelLabel}Führung {l.Spent}/{l.Limit}    Einheiten {formation.Count}/{formation.Capacity}";
            statusText.color = l.Remaining > 0 ? Gold : Invalid;
            RefreshSynergies(); // CP-19

            if (session != null && !editEnemy) // CP-18: die Gegner-Seite der Sandbox wird nicht gespeichert
            {
                var saved = new List<SavedPlacement>();
                foreach (var p in formation.Placements)
                    saved.Add(new SavedPlacement { unit = p.UnitId, row = p.Origin.Row, column = p.Origin.Column });
                session.SetFormation(saved);
            }
        }

        private void SelectInfo(int group)
        {
            if (group < 0 || group >= groups.Count) return;
            selectedGroup = group;
            var g = groups[group];
            var shield = g.Profile.HasShield ? " · Schild" : "";
            var a = g.Profile.Attributes;
            infoText.text = $"{g.Data.Variant.DisplayName} · {RarityUtil.GermanName(g.Data.Rarity)} ×{g.Data.Count} · {ArmyText.Gear(g.Data.Items)}\n" +
                            $"{ArmyText.Role(g.Profile)} · Reichweite {g.Profile.Range}{shield} · Führung {EntryOf(group).Cost} · STR {a.strength} RES {a.resilience} DEX {a.dexterity}";
            RefreshSlotColors();
        }

        private void RefreshSlotColors()
        {
            for (var i = 0; i < SlotsPerPage; i++)
            {
                var g = page * SlotsPerPage + i;
                if (g >= groups.Count) continue;
                slotViews[i].color = g == armedGroup ? SlotArmed : g == selectedGroup ? SlotSelected : (Remaining(g) > 0 ? SlotColor : SlotEmpty);
            }
        }

        // ---------- Hilfen ----------

        private static bool Contains(SpriteRenderer r, Vector2 world) =>
            r != null && r.enabled && r.bounds.Contains(new Vector3(world.x, world.y, r.bounds.center.z));

        private SpriteRenderer CreateQuad(string name, Vector2 center, Vector2 size, Color color, int order)
        {
            var r = CreateSprite(name, white, center, order);
            r.color = color;
            r.transform.localScale = new Vector3(size.x, size.y, 1);
            return r;
        }

        private SpriteRenderer CreateSprite(string name, Sprite sprite, Vector2 position, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
            return r;
        }

        private static Sprite CreateWhiteSprite()
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var w = new Color32(255, 255, 255, 255);
            tex.SetPixels32(new[] { w, w, w, w });
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        }
    }
}
