using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using WarOfChampions.Core;
using WarOfChampions.Core.Army;
using WarOfChampions.Data;

namespace WarOfChampions.Game
{
    /// <summary>
    /// CP-11: Armee-Bildschirm zum Ausrüsten.
    /// Links die eigenen Figuren (gleiche gestapelt), in der Mitte die gewählte Figur groß mit ihren
    /// Plätzen, rechts das Inventar. Gegenstand antippen = anlegen, Platz antippen = ablegen.
    /// Jede Figur wird einzeln ausgerüstet; auf Wunsch gilt eine Änderung für alle gleichen Figuren.
    /// </summary>
    public class ArmyScreen : MonoBehaviour
    {
        [SerializeField] private GameSession session;

        private static readonly Color Background = new Color32(0x1B, 0x16, 0x2A, 0xFF);
        private static readonly Color Panel = new Color32(0x26, 0x20, 0x3C, 0xFF);
        private static readonly Color Row = new Color32(0x2E, 0x28, 0x4A, 0xFF);
        private static readonly Color RowSelected = new Color32(0x56, 0x4E, 0xA6, 0xFF);
        private static readonly Color RowOk = new Color32(0x2C, 0x4A, 0x3A, 0xFF);
        private static readonly Color RowBlocked = new Color32(0x4A, 0x2A, 0x34, 0xFF);
        private static readonly Color RowEmpty = new Color32(0x22, 0x1E, 0x30, 0xFF);
        private static readonly Color Gold = new Color32(0xF2, 0xC9, 0x4C, 0xFF);
        private static readonly Color Good = new Color(0.45f, 0.9f, 0.55f);
        private static readonly Color Bad = new Color(0.95f, 0.4f, 0.45f);
        private static readonly Color Muted = new Color(1f, 1f, 1f, 0.55f);

        private static readonly EquipmentSlot[] ShownSlots = { EquipmentSlot.Weapon, EquipmentSlot.Shield, EquipmentSlot.Armor };

        private const int GroupsPerPage = 6;
        private const int ItemsPerPage = 6;

        private Canvas canvas;
        private RectTransform content;
        private Font font;
        private readonly List<(RectTransform rect, Action onTap)> buttons = new List<(RectTransform, Action)>();
        private MenuScreen menu;
        private int selectedUnit;
        private int groupPage;
        private int itemPage;
        private EquipmentSlot? filter; // CP-14: Inventar nach Platz filtern (null = alle)
        private ItemSortMode sortMode = ItemSortMode.Rarity; // CP-15
        private RaceDefinition raceFilter;                  // CP-15: nur Figuren dieser Rasse (null = alle)
        private int amount = 1; // CP-13: wie viele Figuren des Stapels auf einmal ausgerüstet werden
        private string feedback = "";
        private bool feedbackGood;
        private int shownFrame = -1;

        private Army<UnitVariantDefinition, ItemDefinition> Army => session != null ? session.Army : null;

        private void Awake()
        {
            if (session == null) session = FindAnyObjectByType<GameSession>();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCanvas();
        }

        public void Show(MenuScreen from)
        {
            menu = from;
            gameObject.SetActive(true);
            canvas.gameObject.SetActive(true);
            shownFrame = Time.frameCount; // derselbe Fingertipp darf hier nichts auslösen
            feedback = "";
            var army = Army;
            if (army != null && army.Find(selectedUnit) == null)
                selectedUnit = army.Units.Count > 0 ? army.Units[0].Id : 0;
            Refresh();
        }

        private void Close()
        {
            if (session != null) session.Save();
            canvas.gameObject.SetActive(false);
            gameObject.SetActive(false);
            if (menu != null) menu.Show();
        }

        // ---------- Eingabe ----------

        private void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame) return;
            if (Time.frameCount == shownFrame) return;
            var p = pointer.position.ReadValue();
            // Rückwärts, damit oben liegende Knöpfe gewinnen.
            for (var i = buttons.Count - 1; i >= 0; i--)
            {
                if (!RectTransformUtility.RectangleContainsScreenPoint(buttons[i].rect, p)) continue;
                buttons[i].onTap();
                if (session != null) session.Save();
                Refresh();
                return;
            }
        }

        // ---------- Aktionen ----------

        private void EquipItem(ItemDefinition item)
        {
            var army = Army;
            var unit = army?.Find(selectedUnit);
            if (unit == null) { Say(ArmyText.Reason(EquipResult.UnknownUnit, item), false); return; }
            var before = ProfileOf(unit);

            var targets = Targets(unit.Id);
            if (targets.Count > 1)
            {
                var check = army.CheckEquip(unit.Id, item);
                if (!check.Ok) { Say(ArmyText.Reason(check.Result, item), false); return; }
                var changed = army.EquipMany(targets, item);
                var note = changed < targets.Count ? $" (Inventar reicht nur für {changed} von {targets.Count})" : "";
                Say($"{item.DisplayName} an {changed} Figuren angelegt{note}. {ArmyText.Change(before, ProfileOf(unit))}", true);
                return;
            }

            var outcome = army.Equip(unit.Id, item);
            if (!outcome.Ok) { Say(ArmyText.Reason(outcome.Result, item), false); return; }
            var removed = new List<string>();
            foreach (var r in outcome.Removed) removed.Add(r.DisplayName);
            var off = removed.Count > 0 ? $" {string.Join(", ", removed)} zurück ins Inventar." : "";
            Say($"{item.DisplayName} angelegt.{off} {ArmyText.Change(before, ProfileOf(unit))}", true);
        }

        private void UnequipSlot(EquipmentSlot slot)
        {
            var army = Army;
            var unit = army?.Find(selectedUnit);
            var item = unit?.Loadout.Get(slot);
            if (item == null) { Say($"{ArmyText.SlotName(slot)} ist schon leer. Tippe rechts einen Gegenstand an.", false); return; }
            var before = ProfileOf(unit);
            var targets = Targets(unit.Id);
            if (targets.Count > 1)
            {
                var count = 0;
                foreach (var id in targets)
                    if (army.Unequip(id, slot)) count++;
                Say($"{item.DisplayName} bei {count} Figuren abgelegt. {ArmyText.Change(before, ProfileOf(unit))}", true);
                return;
            }
            army.Unequip(unit.Id, slot);
            Say($"{item.DisplayName} abgelegt, liegt im Inventar. {ArmyText.Change(before, ProfileOf(unit))}", true);
        }

        /// <summary>Die gewählte Figur und so viele weitere aus ihrem Stapel, wie „Anzahl“ sagt.</summary>
        private List<int> Targets(int unitId)
        {
            var ids = GroupOf(unitId).UnitIds;
            var start = ids.IndexOf(unitId);
            var n = Mathf.Clamp(amount, 1, ids.Count);
            var result = new List<int>();
            for (var i = 0; i < n; i++) result.Add(ids[(start + i) % ids.Count]);
            return result;
        }

        private void StepUnit(int delta)
        {
            var unit = Army?.Find(selectedUnit);
            if (unit == null) return;
            var ids = GroupOf(unit.Id).UnitIds;
            var index = ids.IndexOf(unit.Id);
            selectedUnit = ids[(index + delta + ids.Count) % ids.Count];
        }

        private void Say(string text, bool good)
        {
            feedback = text.Trim();
            feedbackGood = good;
        }

        private static CombatProfile ProfileOf(ArmyUnit<UnitVariantDefinition, ItemDefinition> unit) =>
            ArmyText.Profile(unit.Variant, unit.Rarity, unit.Loadout);

        private UnitGroup<UnitVariantDefinition, ItemDefinition> GroupOf(int unitId)
        {
            foreach (var g in Army.Groups())
                if (g.UnitIds.Contains(unitId)) return g;
            return null;
        }

        // ---------- Anzeige ----------

        private void BuildCanvas()
        {
            var go = new GameObject("Armee-UI");
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(640, 360);
            scaler.matchWidthOrHeight = 1f;

            var bg = Box(canvas.transform, Vector2.zero, Vector2.zero, Background);
            bg.anchorMin = Vector2.zero;
            bg.anchorMax = Vector2.one;
            bg.offsetMin = bg.offsetMax = Vector2.zero;

            content = new GameObject("Inhalt", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(canvas.transform, false);
            canvas.gameObject.SetActive(false);
        }

        private void Refresh()
        {
            buttons.Clear();
            for (var i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
            var army = Army;
            if (army == null) return;

            Label("Armee", 20, Gold, new Vector2(-305, 160), new Vector2(140, 30), TextAnchor.MiddleLeft, x0: true);
            Button("Zurück", 14, new Vector2(265, 160), new Vector2(90, 28), Row, Gold, Close);
            // CP-15: Sandbox: alles wieder auf 30 auffüllen (nur zum Testen).
            if (session != null && session.SandboxEnabled)
                Button($"Auffüllen ({session.SandboxTarget})", 11, new Vector2(170, 160), new Vector2(84, 28), Row, Gold, () =>
                {
                    var (u, i) = session.FillSandbox();
                    Say(u + i == 0 ? "Schon alles voll." : $"Sandbox: {u} Figuren und {i} Gegenstände dazu.", true);
                });
            if (!string.IsNullOrEmpty(feedback))
                Label(feedback, 11, feedbackGood ? Good : Bad, new Vector2(-10, 160), new Vector2(250, 30), TextAnchor.MiddleCenter, wrap: true);

            var groups = army.Groups();
            var unit = army.Find(selectedUnit);
            var currentGroup = unit != null ? GroupOf(unit.Id) : null;
            DrawGroups(groups, currentGroup);
            DrawUnit(unit, currentGroup);
            DrawInventory(army, unit);
        }

        private void DrawGroups(List<UnitGroup<UnitVariantDefinition, ItemDefinition>> groups, UnitGroup<UnitVariantDefinition, ItemDefinition> current)
        {
            Box(content, new Vector2(-210, -10), new Vector2(200, 300), Panel);
            Label("Deine Figuren", 12, Muted, new Vector2(-210, 128), new Vector2(190, 20), TextAnchor.MiddleLeft);
            // CP-15: Rasse wählen (antippen = nächste Rasse) und Stapel ordnen: Rasse, dann höchste Seltenheit zuerst.
            var races = RacesOf(groups);
            if (raceFilter != null && !races.Contains(raceFilter)) raceFilter = null;
            Button($"Rasse: {(raceFilter != null ? raceFilter.DisplayName : "Alle")}", 9, new Vector2(-160, 128), new Vector2(92, 18), raceFilter != null ? RowSelected : Row, Gold,
                () => { raceFilter = NextRace(races, raceFilter); groupPage = 0; });
            groups = SortGroups(groups, races, raceFilter);

            var pages = Mathf.Max(1, (groups.Count + GroupsPerPage - 1) / GroupsPerPage);
            groupPage = Mathf.Clamp(groupPage, 0, pages - 1);
            for (var i = 0; i < GroupsPerPage; i++)
            {
                var index = groupPage * GroupsPerPage + i;
                if (index >= groups.Count) break;
                var g = groups[index];
                var y = 100 - i * 38;
                var selected = current != null && g.UnitIds.Count > 0 && current.UnitIds.Contains(g.UnitIds[0]);
                var row = Button("", 10, new Vector2(-210, y), new Vector2(190, 34), selected ? RowSelected : Row, Color.white,
                    () => { selectedUnit = g.UnitIds[0]; feedback = ""; });
                Picture(row, UnitSpriteComposer.Compose(g.Variant.FieldSprite, g.Items), new Vector2(-80, 0), new Vector2(20, 30));
                Label($"{ArmyText.Gear(g.Items)}", 10, Color.white, new Vector2(-275, y + 7), new Vector2(158, 16), TextAnchor.MiddleLeft, x0: true);
                Label($"{g.Variant.DisplayName} · {RarityUtil.GermanName(g.Rarity)}  ×{g.Count}", 10, ArmyText.RarityColor(g.Rarity),
                    new Vector2(-275, y - 8), new Vector2(158, 16), TextAnchor.MiddleLeft, x0: true);
            }
            if (pages > 1) Pager(new Vector2(-210, -140), groupPage, pages, d => groupPage += d);
        }

        private void DrawUnit(ArmyUnit<UnitVariantDefinition, ItemDefinition> unit, UnitGroup<UnitVariantDefinition, ItemDefinition> group)
        {
            Box(content, new Vector2(0, -10), new Vector2(200, 300), Panel);
            if (unit == null)
            {
                Label("Keine Figur gewählt.", 12, Muted, new Vector2(0, 0), new Vector2(190, 30), TextAnchor.MiddleCenter);
                return;
            }

            Label($"{unit.Variant.DisplayName} · {RarityUtil.GermanName(unit.Rarity)}", 12, ArmyText.RarityColor(unit.Rarity),
                new Vector2(0, 128), new Vector2(190, 20), TextAnchor.MiddleCenter);
            Picture(content, UnitSpriteComposer.Compose(unit.Variant, unit.Loadout), new Vector2(0, 68), new Vector2(64, 96));

            var ids = group.UnitIds;
            Button("<", 16, new Vector2(-75, 4), new Vector2(34, 24), Row, Gold, () => StepUnit(-1));
            Label($"Figur {ids.IndexOf(unit.Id) + 1} von {ids.Count}", 11, Color.white, new Vector2(0, 4), new Vector2(110, 20), TextAnchor.MiddleCenter);
            Button(">", 16, new Vector2(75, 4), new Vector2(34, 24), Row, Gold, () => StepUnit(1));

            for (var i = 0; i < ShownSlots.Length; i++)
            {
                var slot = ShownSlots[i];
                var item = unit.Loadout.Get(slot);
                var text = item != null ? $"{ArmyText.SlotName(slot)}: {item.DisplayName}" : $"{ArmyText.SlotName(slot)}: leer";
                var color = item != null ? ArmyText.RarityColor(item.Rarity) : Muted;
                Button(text, 11, new Vector2(0, -24 - i * 25), new Vector2(180, 22), item != null ? Row : RowEmpty, color, () => UnequipSlot(slot));
            }

            Label(ArmyText.Stats(ProfileOf(unit)), 8, Color.white, new Vector2(0, -101), new Vector2(190, 36), TextAnchor.MiddleCenter);

            // Gilt für: diese Figur / alle gleichen Figuren.
            // CP-13: Anzahl wählen: 1, − / +, Alle. Gilt für die gewählte Figur und die nächsten im Stapel.
            var n = Mathf.Clamp(amount, 1, ids.Count);
            Label("Ausrüsten für:", 9, Muted, new Vector2(0, -131), new Vector2(190, 12), TextAnchor.MiddleCenter);
            Button("1", 11, new Vector2(-80, -148), new Vector2(30, 22), n == 1 ? RowSelected : Row, Color.white, () => amount = 1);
            Button("-", 16, new Vector2(-48, -148), new Vector2(30, 22), Row, Gold, () => amount = Mathf.Max(1, n - 1));
            Label($"{n} von {ids.Count}", 11, n > 1 ? Good : Color.white, new Vector2(0, -148), new Vector2(60, 20), TextAnchor.MiddleCenter);
            Button("+", 16, new Vector2(48, -148), new Vector2(30, 22), Row, Gold, () => amount = Mathf.Min(ids.Count, n + 1));
            Button("Alle", 10, new Vector2(80, -148), new Vector2(30, 22), n == ids.Count && n > 1 ? RowSelected : Row, Color.white, () => amount = ids.Count);
        }

        private void DrawInventory(Army<UnitVariantDefinition, ItemDefinition> army, ArmyUnit<UnitVariantDefinition, ItemDefinition> unit)
        {
            Box(content, new Vector2(210, -10), new Vector2(200, 300), Panel);
            Label($"Inventar · {army.Inventory.Total}", 11, Muted, new Vector2(210, 128), new Vector2(190, 20), TextAnchor.MiddleLeft);
            // CP-15: Sortieren (antippen = nächste Art): Seltenheit, Waffentyp, Schaden, Stärke, Tempo.
            Button($"Sortiert: {ItemSorting.Name(sortMode)}", 9, new Vector2(262, 128), new Vector2(92, 18), Row, Gold,
                () => { sortMode = ItemSorting.Next(sortMode); itemPage = 0; });

            // CP-14: Reiter „Alle / Waffe / Schild / Rüstung“, damit die längere Liste übersichtlich bleibt.
            Tab("Alle", null, new Vector2(138, 108), 40);
            for (var t = 0; t < ShownSlots.Length; t++)
                Tab(ArmyText.SlotName(ShownSlots[t]), ShownSlots[t], new Vector2(186 + t * 46, 108), 44);

            var items = new List<ItemDefinition>();
            foreach (var it in army.Inventory.Items)
                if (filter == null || it.Slot == filter.Value) items.Add(it);
            ItemSorting.Sort(items, sortMode);
            var pages = Mathf.Max(1, (items.Count + ItemsPerPage - 1) / ItemsPerPage);
            itemPage = Mathf.Clamp(itemPage, 0, pages - 1);
            for (var i = 0; i < ItemsPerPage; i++)
            {
                var index = itemPage * ItemsPerPage + i;
                if (index >= items.Count) break;
                var item = items[index];
                var count = army.Inventory.Count(item);
                var check = unit != null ? army.CheckEquip(unit.Id, item).Result : EquipResult.UnknownUnit;
                var color = count == 0 ? RowEmpty : check == EquipResult.Ok ? RowOk : check == EquipResult.AlreadyEquipped || unit == null ? Row : RowBlocked;
                var y = 80 - i * 33;
                Button("", 10, new Vector2(210, y), new Vector2(190, 30), color, Color.white, () => EquipItem(item));
                Label(item.DisplayName, 11, count == 0 ? Muted : ArmyText.RarityColor(item.Rarity), new Vector2(122, y + 6), new Vector2(120, 16), TextAnchor.MiddleLeft, x0: true);
                var facts = Label(ArmyText.ItemFacts(item), 8, Muted, new Vector2(122, y - 7), new Vector2(138, 12), TextAnchor.MiddleLeft, wrap: true, x0: true);
                facts.resizeTextForBestFit = true; // lange Zeilen werden kleiner statt über die Anzahl zu laufen
                facts.resizeTextMinSize = 5;
                facts.resizeTextMaxSize = 8;
                Label($"×{count}", 13, count == 0 ? Muted : Gold, new Vector2(282, y), new Vector2(40, 20), TextAnchor.MiddleRight);
            }
            if (items.Count == 0) Label("Leer.", 11, Muted, new Vector2(210, 40), new Vector2(190, 20), TextAnchor.MiddleCenter);
            if (pages > 1) Pager(new Vector2(210, -140), itemPage, pages, d => itemPage += d);
            Label("Grün = passt · Rot = geht nicht", 9, Muted, new Vector2(210, -158), new Vector2(190, 14), TextAnchor.MiddleCenter);
        }

        private static List<RaceDefinition> RacesOf(List<UnitGroup<UnitVariantDefinition, ItemDefinition>> groups)
        {
            var races = new List<RaceDefinition>();
            foreach (var g in groups)
                if (g.Variant != null && g.Variant.Race != null && !races.Contains(g.Variant.Race)) races.Add(g.Variant.Race);
            return races;
        }

        private static RaceDefinition NextRace(List<RaceDefinition> races, RaceDefinition current)
        {
            if (races.Count == 0) return null;
            var i = current == null ? -1 : races.IndexOf(current);
            return i + 1 >= races.Count ? null : races[i + 1];
        }

        /// <summary>Nur die gewählte Rasse; Reihenfolge: Rasse wie sie zuerst vorkommt, dann höchste Seltenheit, dann Stapelgröße.</summary>
        public static List<UnitGroup<UnitVariantDefinition, ItemDefinition>> SortGroups(List<UnitGroup<UnitVariantDefinition, ItemDefinition>> groups,
            List<RaceDefinition> races, RaceDefinition only)
        {
            var list = new List<UnitGroup<UnitVariantDefinition, ItemDefinition>>();
            foreach (var g in groups)
                if (only == null || (g.Variant != null && g.Variant.Race == only)) list.Add(g);
            int RaceIndex(UnitGroup<UnitVariantDefinition, ItemDefinition> g) => g.Variant == null ? int.MaxValue : races.IndexOf(g.Variant.Race);
            var order = new Dictionary<UnitGroup<UnitVariantDefinition, ItemDefinition>, int>();
            for (var i = 0; i < list.Count; i++) order[list[i]] = i;
            list.Sort((a, b) =>
            {
                var c = RaceIndex(a).CompareTo(RaceIndex(b));
                if (c != 0) return c;
                c = string.CompareOrdinal(a.Variant?.Id, b.Variant?.Id);
                if (c != 0) return c;
                c = b.Rarity.CompareTo(a.Rarity);
                return c != 0 ? c : order[a].CompareTo(order[b]);
            });
            return list;
        }

        private void Tab(string text, EquipmentSlot? slot, Vector2 position, float width)
        {
            var active = filter == slot;
            Button(text, 9, position, new Vector2(width, 18), active ? RowSelected : Row, active ? Gold : Color.white, () => { filter = slot; itemPage = 0; });
        }

        private void Pager(Vector2 center, int page, int pages, Action<int> step)
        {
            if (page > 0) Button("<", 14, center + new Vector2(-60, 0), new Vector2(40, 22), Row, Gold, () => step(-1));
            Label($"Seite {page + 1} / {pages}", 10, Muted, center, new Vector2(80, 20), TextAnchor.MiddleCenter);
            if (page < pages - 1) Button(">", 14, center + new Vector2(60, 0), new Vector2(40, 22), Row, Gold, () => step(1));
        }

        // ---------- Bausteine ----------

        private RectTransform Box(Transform parent, Vector2 position, Vector2 size, Color color)
        {
            var image = new GameObject("Kasten", typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = size;
            image.rectTransform.anchoredPosition = position;
            return image.rectTransform;
        }

        private RectTransform Button(string text, int size, Vector2 position, Vector2 boxSize, Color color, Color textColor, Action onTap)
        {
            var box = Box(content, position, boxSize, color);
            box.name = "Knopf " + text;
            if (!string.IsNullOrEmpty(text)) Label(text, size, textColor, position, boxSize, TextAnchor.MiddleCenter);
            buttons.Add((box, onTap));
            return box;
        }

        private void Picture(Transform parent, Sprite sprite, Vector2 position, Vector2 size)
        {
            if (sprite == null) return;
            var image = new GameObject("Bild", typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = size;
            image.rectTransform.anchoredPosition = position;
        }

        /// <param name="x0">Position ist der linke Rand statt der Mitte.</param>
        private Text Label(string text, int size, Color color, Vector2 position, Vector2 boxSize, TextAnchor anchor, bool wrap = false, bool x0 = false)
        {
            var t = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            t.transform.SetParent(content, false);
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.rectTransform.sizeDelta = boxSize;
            if (x0) t.rectTransform.pivot = new Vector2(0, 0.5f);
            t.rectTransform.anchoredPosition = position;
            return t;
        }

        /// <summary>Für Vorschaubilder: Bildschirm sofort zeigen und ein Beispiel umrüsten.</summary>
        public void ShowForPreview()
        {
            Show(FindAnyObjectByType<MenuScreen>(FindObjectsInactive.Include));
            var army = Army;
            if (army == null) return;
            foreach (var item in army.Inventory.Items)
                if (item.Slot == EquipmentSlot.Armor && army.Inventory.Count(item) > 0 && item.Rarity == Rarity.Uncommon)
                {
                    amount = 3;
                    EquipItem(item);
                    break;
                }
            Refresh();
        }
    }
}
