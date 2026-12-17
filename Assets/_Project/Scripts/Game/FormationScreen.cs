using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using WarOfChampions.Core;
using WarOfChampions.Core.Battlefield;
using WarOfChampions.Data;

namespace WarOfChampions.Game
{
    /// <summary>
    /// CP-06: Aufstellungs-Bildschirm. Einheiten aus der Leiste unten per Finger auf die
    /// eigenen 4 Blöcke ziehen, aufgestellte Einheiten umsetzen oder zurück auf die Leiste ziehen.
    /// Die Regeln kommen komplett aus der Core-Logik (Formation), die Szene zeigt sie nur an.
    /// </summary>
    public class FormationScreen : MonoBehaviour
    {
        [System.Serializable]
        public class RosterEntry
        {
            public string label = "Einheit";
            public UnitVariantDefinition variant;
            public Rarity rarity = Rarity.Common;
            public List<ItemDefinition> items = new List<ItemDefinition>();
            [Min(0)] public int owned = 12;
        }

        [SerializeField] private Camera worldCamera;
        [Tooltip("Zeigt den Kampf an (eigenes Objekt in der Szene).")]
        [SerializeField] private BattleScreen battleScreen;
        [SerializeField] private List<RosterEntry> roster = new List<RosterEntry>();
        [SerializeField] private LeadershipRulesDefinition leadershipRules;
        [Tooltip("Spielerlevel bestimmt das Führungs-Limit.")]
        [SerializeField, Min(1)] private int playerLevel = 1;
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

        private Formation formation;
        private BoardMapping mapping;
        private Sprite white;
        private int nextUnitId = 1;
        private readonly Dictionary<int, int> unitType = new Dictionary<int, int>();
        private readonly Dictionary<int, SpriteRenderer> unitViews = new Dictionary<int, SpriteRenderer>();
        private readonly List<SpriteRenderer> slotViews = new List<SpriteRenderer>();
        private readonly List<Text> slotTexts = new List<Text>();
        private readonly List<CombatProfile> profiles = new List<CombatProfile>();
        private readonly List<Sprite> sprites = new List<Sprite>();
        private readonly List<(Text text, Vector2 world)> anchoredTexts = new List<(Text, Vector2)>();
        private SpriteRenderer highlight;
        private SpriteRenderer dragView;
        private SpriteRenderer clearButton;
        private SpriteRenderer fightButton;
        private Text statusText;
        private Text infoText;
        private Text feedbackText;
        private float feedbackUntil;
        private Canvas canvas;
        private Vector2Int lastScreen;
        private float lastScale = -1f;

        // Ziehen
        private bool dragging;
        private int dragType = -1;
        private int dragUnitId; // 0 = neue Einheit aus der Leiste
        private float flashUntil;
        private CellCoord flashCell;

        private static readonly Vector2 SlotSize = new Vector2(10.5f, 3.6f);
        private const float SlotY = -8.2f;

        public Formation Formation => formation;

        private void Awake()
        {
            if (worldCamera == null) worldCamera = Camera.main;
            white = CreateWhiteSprite();
            var layout = FormationLayout.Default;
            var capacity = 0;
            foreach (var e in roster) capacity += e.owned;
            var rules = leadershipRules != null ? leadershipRules.ToRules() : LeadershipRules.Default;
            formation = new Formation(layout, Side.Player, capacity, new LeadershipBudget(rules, rules.LimitForLevel(playerLevel)));
            mapping = new BoardMapping(layout, cellSize, boardOrigin);

            foreach (var e in roster) profiles.Add(BuildProfile(e));
            // CP-10: Bild aus Körper + Ausrüstungs-Schichten (sichtbarer Wechsel).
            foreach (var e in roster) sprites.Add(UnitSpriteComposer.Compose(e.variant != null ? e.variant.FieldSprite : null, e.items));

            BuildCanvas();
            BuildBoard();
            BuildRoster();
            highlight = CreateQuad("Markierung", Vector2.zero, Vector2.one * cellSize, Valid, 5);
            highlight.enabled = false;
            dragView = CreateSprite("Gezogene Einheit", null, Vector2.zero, 20);
            dragView.enabled = false;
            RefreshAll();
        }

        private static CombatProfile BuildProfile(RosterEntry e)
        {
            var loadout = new Loadout<ItemDefinition>();
            foreach (var item in e.items)
                if (item != null) loadout.Equip(item);
            var attributes = default(Attributes);
            IReadOnlyList<ElementResistance> resistances = null;
            if (e.variant != null && e.variant.TryGetAttributes(e.rarity, out var a))
            {
                attributes = a;
                resistances = e.variant.FindTier(e.rarity).resistances;
            }
            return CombatProfile.Build(attributes, resistances, loadout);
        }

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
            AddWorldText("Gegner\n→", front, 16, new Color(1f, 1f, 1f, 0.6f));
        }

        private void BuildRoster()
        {
            for (var i = 0; i < roster.Count; i++)
            {
                var pos = SlotPosition(i);
                var slot = CreateQuad($"Leiste {i}", pos, SlotSize, SlotColor, 1);
                slotViews.Add(slot);
                var icon = CreateSprite($"Leiste {i} Bild", sprites[i], pos + new Vector2(-SlotSize.x / 2f + 1.4f, -1.5f), 2);
                icon.transform.localScale = Vector3.one * 1.8f;
                var label = AddWorldText("", pos + new Vector2(-SlotSize.x / 2f + 2.8f, 0), 13, Color.white);
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.pivot = new Vector2(0, 0.5f);
                label.rectTransform.sizeDelta = new Vector2(160, 40);
                slotTexts.Add(label);
            }

            var clearSize = new Vector2(6f, 2.6f);
            var clearPos = new Vector2(mapping.Origin.x + mapping.Width - clearSize.x / 2f, SlotY);
            clearButton = CreateQuad("Alle entfernen", clearPos, clearSize, SlotColor, 1);
            AddWorldText("Alle entfernen", clearPos, 14, Gold);

            var fightSize = new Vector2(4.6f, 2.6f);
            var fightPos = new Vector2(mapping.Origin.x + mapping.Width + 0.8f + fightSize.x / 2f, SlotY);
            fightButton = CreateQuad("Kampf", fightPos, fightSize, Gold, 1);
            AddWorldText("Kampf!", fightPos, 18, Background);

            feedbackText = AddWorldText("", new Vector2(mapping.Origin.x + mapping.Width / 2f, mapping.Origin.y - 1.1f), 14, Invalid);
            feedbackText.rectTransform.sizeDelta = new Vector2(400, 30);
        }

        private Vector2 SlotPosition(int index) =>
            new Vector2(mapping.Origin.x + SlotSize.x / 2f + index * (SlotSize.x + 1f), SlotY);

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

            statusText = CreateText("Status", 14, Gold, TextAnchor.UpperLeft);
            var rt = statusText.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(12, -8);
            rt.sizeDelta = new Vector2(400, 40);

            infoText = CreateText("Info", 12, Color.white, TextAnchor.UpperRight);
            rt = infoText.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 1);
            rt.anchoredPosition = new Vector2(-12, -8);
            rt.sizeDelta = new Vector2(330, 60);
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

            if (pointer.press.wasPressedThisFrame) BeginDrag(world);
            if (dragging) UpdateDrag(world + lift);
            if (dragging && pointer.press.wasReleasedThisFrame) EndDrag(world + lift);

            UpdateFlash();
        }

        private void BeginDrag(Vector2 world)
        {
            if (Contains(fightButton, world))
            {
                if (formation.Count == 0) ShowFeedback("Stell zuerst Truppen auf.");
                else StartBattle();
                return;
            }

            if (Contains(clearButton, world))
            {
                formation.Clear();
                unitType.Clear();
                RefreshAll();
                return;
            }

            for (var i = 0; i < slotViews.Count; i++)
            {
                if (!Contains(slotViews[i], world)) continue;
                SelectInfo(i);
                if (Remaining(i) <= 0) return;
                StartDrag(i, 0);
                return;
            }

            if (mapping.TryGetCell(world, out var cell) && formation.OccupantAt(cell) is int id)
            {
                SelectInfo(unitType[id]);
                StartDrag(unitType[id], id);
                if (unitViews.TryGetValue(id, out var view)) view.color = new Color(1, 1, 1, 0.35f);
            }
        }

        private void StartDrag(int type, int unitId)
        {
            dragging = true;
            dragType = type;
            dragUnitId = unitId;
            dragView.sprite = sprites[type];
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

            if (mapping.TryGetCell(world, out var cell))
            {
                var result = Check(cell);
                if (result == PlacementResult.Ok)
                {
                    if (dragUnitId == 0)
                    {
                        PlaceNew(dragType, cell);
                    }
                    else
                    {
                        formation.Move(dragUnitId, cell);
                    }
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
                unitType.Remove(dragUnitId);
            }

            RefreshAll();
        }

        private PlacementResult Check(CellCoord cell) =>
            dragUnitId == 0 ? formation.CanPlace(nextUnitId, cell, Footprint.Single, EntryOf(dragType)) : formation.CanMove(dragUnitId, cell);

        private LeadershipEntry EntryOf(int type)
        {
            var e = roster[type];
            var cost = e.variant != null
                ? e.variant.LeadershipCost(formation.Leadership.Rules, e.rarity)
                : formation.Leadership.Rules.CostOf(e.rarity, SizeClass.Normal);
            return new LeadershipEntry(cost, e.rarity);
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

        private void ShowFeedback(string message)
        {
            feedbackText.text = message;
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

        /// <summary>Beispiel für Vorschaubilder: vorne Schwertkämpfer, im zweiten Block Bogenschützen.</summary>
        public void PlaceExampleForPreview()
        {
            foreach (var cell in formation.Layout.CellsOfBlock(Side.Player, 0))
                if (cell.Row >= 13 && Remaining(0) > 0) PlaceNew(0, cell);
            if (roster.Count > 1)
                foreach (var cell in formation.Layout.CellsOfBlock(Side.Player, 1))
                    if (cell.Row == 9 && Remaining(1) > 0) PlaceNew(1, cell);
            SelectInfo(0);
            RefreshAll();
        }

        private void PlaceNew(int type, CellCoord cell)
        {
            var id = nextUnitId++;
            if (formation.Place(id, cell, Footprint.Single, EntryOf(type)) == PlacementResult.Ok) unitType[id] = type;
        }

        // ---------- Menü ----------

        private MenuScreen menu;

        /// <summary>Aufstellung zeigen (aus dem Menü).</summary>
        public void Show(MenuScreen from)
        {
            menu = from;
            gameObject.SetActive(true);
            if (canvas != null) canvas.gameObject.SetActive(true);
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
            if (battleScreen == null) return;
            var layout = formation.Layout;
            var units = new List<BattleScreen.Unit>();
            var id = 1;
            foreach (var side in new[] { Side.Player, Side.Enemy })
                for (var block = 0; block < layout.BlocksPerSide; block++)
                {
                    var type = block < 2 || roster.Count < 2 ? 0 : 1;
                    foreach (var cell in layout.CellsOfBlock(side, block))
                        units.Add(new BattleScreen.Unit
                        {
                            Setup = new Core.Combat.BattleUnitSetup(id++, side, cell, profiles[type]),
                            Sprite = sprites[type],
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

        /// <summary>Feste Gegner-Aufstellung für den Prototyp: vorne 12 Schwertkämpfer, dahinter 6 Bogenschützen.</summary>
        private List<(CellCoord cell, int type)> EnemyArmy()
        {
            var list = new List<(CellCoord, int)>();
            var layout = formation.Layout;
            var front = new List<CellCoord>(layout.CellsOfBlock(Side.Enemy, 0));
            front.Sort((a, b) => a.Row != b.Row ? a.Row.CompareTo(b.Row) : a.Column.CompareTo(b.Column));
            for (var i = 0; i < 12 && i < front.Count; i++) list.Add((front[i], 0));
            if (roster.Count > 1)
            {
                var second = new List<CellCoord>(layout.CellsOfBlock(Side.Enemy, 1));
                second.Sort((a, b) => a.Row != b.Row ? a.Row.CompareTo(b.Row) : a.Column.CompareTo(b.Column));
                for (var i = 0; i < 6 && i < second.Count; i++) list.Add((second[i], 1));
            }
            return list;
        }

        private void StartBattle()
        {
            if (battleScreen == null) return;
            var units = new List<BattleScreen.Unit>();
            foreach (var p in formation.Placements)
            {
                var type = unitType[p.UnitId];
                units.Add(new BattleScreen.Unit
                {
                    Setup = new Core.Combat.BattleUnitSetup(p.UnitId, Side.Player, p.Origin, profiles[type]),
                    Sprite = sprites[type],
                });
            }
            var enemyId = 100000;
            foreach (var (cell, type) in EnemyArmy())
            {
                units.Add(new BattleScreen.Unit
                {
                    Setup = new Core.Combat.BattleUnitSetup(enemyId++, Side.Enemy, cell, profiles[type]),
                    Sprite = sprites[type],
                });
            }

            dragging = false;
            canvas.gameObject.SetActive(false);
            gameObject.SetActive(false);
            battleScreen.Begin(worldCamera, formation.Layout, units, BackFromBattle, BackToMenu);
        }

        private void BackFromBattle()
        {
            gameObject.SetActive(true);
            canvas.gameObject.SetActive(true);
            lastScreen = default;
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

        private int Remaining(int type)
        {
            var placed = 0;
            foreach (var kv in unitType) if (kv.Value == type) placed++;
            return roster[type].owned - placed;
        }

        private void RefreshAll()
        {
            // Einheiten auf dem Feld neu zeichnen.
            foreach (var view in unitViews.Values) Destroy(view.gameObject);
            unitViews.Clear();
            foreach (var p in formation.Placements)
            {
                var sprite = sprites[unitType[p.UnitId]];
                var pos = mapping.CellCenter(p.Origin) - new Vector2(0, cellSize * 0.4f);
                unitViews[p.UnitId] = CreateSprite($"Einheit {p.UnitId}", sprite, pos, 10 + p.Origin.Column);
            }

            for (var i = 0; i < roster.Count; i++)
            {
                var left = Remaining(i);
                slotTexts[i].text = $"{roster[i].label}\n{left} von {roster[i].owned} · Führung {EntryOf(i).Cost}";
                slotViews[i].color = left > 0 ? SlotColor : new Color(0.15f, 0.13f, 0.2f);
            }

            var l = formation.Leadership;
            statusText.text = $"Führung  {l.Spent} / {l.Limit}      Einheiten  {formation.Count} / {formation.Capacity}";
            statusText.color = l.Remaining > 0 ? Gold : Invalid;
        }

        private void SelectInfo(int type)
        {
            var p = profiles[type];
            var kind = p.IsMelee ? "Nahkampf" : "Fernkampf";
            var shield = p.HasShield ? " · mit Schild" : "";
            infoText.text = $"{roster[type].label}: {kind} · Reichweite {p.Range}{shield}\n{p.Attributes}";
            for (var i = 0; i < slotViews.Count; i++)
                slotViews[i].color = i == type ? SlotSelected : (Remaining(i) > 0 ? SlotColor : new Color(0.15f, 0.13f, 0.2f));
        }

        // ---------- Hilfen ----------

        private static bool Contains(SpriteRenderer r, Vector2 world) =>
            r != null && r.bounds.Contains(new Vector3(world.x, world.y, r.bounds.center.z));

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
