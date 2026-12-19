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

        private static readonly EquipmentSlot[] ShownSlots = { EquipmentSlot.Weapon, EquipmentSlot.Shield, EquipmentSlot.Armor, EquipmentSlot.Mount };

        private const int GroupsPerPage = 6;
        private const int ItemsPerPage = 12; // CP-17: Raster 4 × 3
        private const int TileColumns = 4;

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
        private ItemDefinition selectedItem;                // CP-17: angetippter Gegenstand im Raster
        private bool showStats;                             // CP-18: alle Werte der Figur zeigen
        private int subFilter;                              // CP-18: Unterkategorie (0 = alle)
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
                Say($"{item.DisplayName} an {changed} Figuren angelegt{note}. {ArmyText.Change(before, ProfileOf(unit))}{ArmyText.SetChange(before, ProfileOf(unit))}{FitNote(item, unit)}", true);
                return;
            }

            var outcome = army.Equip(unit.Id, item);
            if (!outcome.Ok) { Say(ArmyText.Reason(outcome.Result, item), false); return; }
            var removed = new List<string>();
            foreach (var r in outcome.Removed) removed.Add(r.DisplayName);
            var off = removed.Count > 0 ? $" {string.Join(", ", removed)} zurück ins Inventar." : "";
            Say($"{item.DisplayName} angelegt.{off} {ArmyText.Change(before, ProfileOf(unit))}{ArmyText.SetChange(before, ProfileOf(unit))}{FitNote(item, unit)}", true);
        }

        /// <summary>CP-18: Hinweis, wenn das Reittier gut oder schlecht zur Rasse passt.</summary>
        private static string FitNote(ItemDefinition item, ArmyUnit<UnitVariantDefinition, ItemDefinition> unit)
        {
            var text = ArmyText.FitText(item, unit.Variant.Race);
            return text.Length > 0 ? " " + text : "";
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
                Say($"{item.DisplayName} bei {count} Figuren abgelegt. {ArmyText.Change(before, ProfileOf(unit))}{ArmyText.SetChange(before, ProfileOf(unit))}", true);
                return;
            }
            army.Unequip(unit.Id, slot);
            Say($"{item.DisplayName} abgelegt, liegt im Inventar. {ArmyText.Change(before, ProfileOf(unit))}{ArmyText.SetChange(before, ProfileOf(unit))}", true);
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
            {
                var fb = Label(feedback, 11, feedbackGood ? Good : Bad, new Vector2(-10, 160), new Vector2(250, 30), TextAnchor.MiddleCenter, wrap: true);
                fb.verticalOverflow = VerticalWrapMode.Truncate; // CP-18: lange Meldungen verkleinern statt überlaufen
                fb.resizeTextForBestFit = true;
                fb.resizeTextMinSize = 7;
                fb.resizeTextMaxSize = 11;
            }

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
            // CP-18: Figur antippen = alle Werte mit Balken (wie in Brotato), nochmal = zurück.
            if (showStats)
            {
                DrawStatsPanel(unit);
                return;
            }
            Button("", 10, new Vector2(0, 72), new Vector2(70, 88), new Color(0, 0, 0, 0), Color.white, () => showStats = true);
            Picture(content, UnitSpriteComposer.Compose(unit.Variant, unit.Loadout), new Vector2(0, 72), new Vector2(64, 88));
            Button("Werte", 9, new Vector2(72, 104), new Vector2(40, 16), Row, Gold, () => showStats = true);

            var ids = group.UnitIds;
            Button("<", 16, new Vector2(-75, 12), new Vector2(34, 22), Row, Gold, () => StepUnit(-1));
            Label($"Figur {ids.IndexOf(unit.Id) + 1} von {ids.Count}", 11, Color.white, new Vector2(0, 12), new Vector2(110, 20), TextAnchor.MiddleCenter);
            Button(">", 16, new Vector2(75, 12), new Vector2(34, 22), Row, Gold, () => StepUnit(1));

            for (var i = 0; i < ShownSlots.Length; i++)
            {
                var slot = ShownSlots[i];
                var item = unit.Loadout.Get(slot);
                var text = item != null ? $"{ArmyText.SlotName(slot)}: {item.DisplayName}" : $"{ArmyText.SlotName(slot)}: leer";
                var color = item != null ? ArmyText.RarityColor(item.Rarity) : Muted;
                Button(text, 11, new Vector2(0, -10 - i * 21), new Vector2(180, 19), item != null ? Row : RowEmpty, color, () => UnequipSlot(slot));
            }

            // CP-18: Kurzwerte mit Symbolen statt einer Textzeile; alle Werte gibt es nach Antippen der Figur.
            var p = ProfileOf(unit);
            var a = p.Attributes;
            Chip(StatIcons.Kind.Strength, a.strength.ToString(), new Vector2(-70, -96), 44);
            Chip(StatIcons.Kind.Intelligence, a.intelligence.ToString(), new Vector2(-23, -96), 44);
            Chip(StatIcons.Kind.Resilience, a.resilience.ToString(), new Vector2(23, -96), 44);
            Chip(StatIcons.Kind.Dexterity, a.dexterity.ToString(), new Vector2(70, -96), 44);
            Chip(StatIcons.Kind.Health, p.Health(Rules).ToString(), new Vector2(-62, -114), 60);
            Chip(StatIcons.Kind.Damage, p.HitDamage(Rules).ToString(), new Vector2(0, -114), 60);
            Chip(StatIcons.Kind.Range, $"{p.Range} {(p.IsRanged ? "Fern" : "Nah")}", new Vector2(62, -114), 60);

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

        private static readonly Core.Combat.BattleRules Rules = Core.Combat.BattleRules.Default;

        /// <summary>CP-18: Symbol + Zahl in einem kleinen Kasten.</summary>
        private void Chip(StatIcons.Kind kind, string value, Vector2 center, float width)
        {
            Box(content, center, new Vector2(width, 16), Row);
            Picture(content, StatIcons.Get(kind), center + new Vector2(-width / 2 + 9, 0), new Vector2(11, 11));
            Label(value, 10, Color.white, center + new Vector2(-width / 2 + 17, 0), new Vector2(width - 18, 16), TextAnchor.MiddleLeft, x0: true);
        }

        /// <summary>CP-18: Alle Werte der Figur als Liste mit Symbol, Balken und Zahl.</summary>
        private void DrawStatsPanel(ArmyUnit<UnitVariantDefinition, ItemDefinition> unit)
        {
            var p = ProfileOf(unit);
            var a = p.Attributes;
            Button("Zurück", 10, new Vector2(0, -150), new Vector2(80, 16), Row, Gold, () => showStats = false);
            Picture(content, UnitSpriteComposer.Compose(unit.Variant, unit.Loadout), new Vector2(-75, 100), new Vector2(26, 36));
            var role = ArmyText.Role(p) + (p.HasShield ? ", Schild" : "");
            Label(role, 10, Muted, new Vector2(-58, 108), new Vector2(150, 14), TextAnchor.MiddleLeft, x0: true);
            Label(ArmyText.Gear(unit.Loadout.All), 8, Muted, new Vector2(-58, 94), new Vector2(150, 12), TextAnchor.MiddleLeft, x0: true);

            var ticks = p.AttackTicks(Rules);
            var move = p.MoveTicks(Rules);
            var y = 72f;
            void AddRow(StatIcons.Kind kind, string name, string value, float fill)
            {
                StatRow(kind, name, value, fill, y);
                y -= 19;
            }
            AddRow(StatIcons.Kind.Health, "Leben", p.Health(Rules).ToString(), p.Health(Rules) / 200f);
            AddRow(StatIcons.Kind.Damage, "Schaden", p.HitDamage(Rules).ToString(), p.HitDamage(Rules) / 40f);
            AddRow(StatIcons.Kind.AttackSpeed, "Schlag alle", ArmyText.Seconds(ticks), 6f / Mathf.Max(1, ticks));
            AddRow(StatIcons.Kind.Range, "Reichweite", $"{p.Range} {(p.IsRanged ? "Fern" : "Nah")}", p.Range / 7f);
            if (Rules.CritsAndMisses) AddRow(StatIcons.Kind.Crit, "Krit", $"{p.CritChance(Rules)} % ×{ArmyText.Factor(p.CritDamage(Rules))}", p.CritChance(Rules) / (float)Rules.MaxCritChance);
            AddRow(StatIcons.Kind.Move, "Laufen", $"{ArmyText.Seconds(move)}/Feld", (float)Rules.MinTicksPerCell / Mathf.Max(1, move));
            AddRow(StatIcons.Kind.Strength, "Stärke", a.strength.ToString(), a.strength / 40f);
            AddRow(StatIcons.Kind.Intelligence, "Intelligenz", a.intelligence.ToString(), a.intelligence / 40f);
            AddRow(StatIcons.Kind.Resilience, "Widerstand", a.resilience.ToString(), a.resilience / 40f);
            AddRow(StatIcons.Kind.Dexterity, "Geschick", a.dexterity.ToString(), a.dexterity / 40f);

            // CP-23: Getragene Sets (ab Legendär) mit ihrem Bonus.
            if (p.Sets.Count > 0)
                Label(ArmyText.SetsLine(p).Trim('\n'), 9, Color.white, new Vector2(0, -97), new Vector2(190, 14), TextAnchor.MiddleCenter);

            // Passt das Reittier zur Rasse?
            var mount = unit.Loadout.Get(EquipmentSlot.Mount);
            if (mount != null)
            {
                var fit = ArmyText.FitText(mount, unit.Variant.Race);
                if (fit.Length > 0)
                    Label(fit, 9, mount.FitScore(unit.Variant.Race) >= 0 ? Good : Bad, new Vector2(0, -112), new Vector2(190, 14), TextAnchor.MiddleCenter);
            }
            Label("Stärke = Nahkampf-Schaden · Geschick = Fernkampf-Schaden\nWiderstand = mehr Leben, weniger Schaden", 7, Muted,
                new Vector2(0, -129), new Vector2(190, 18), TextAnchor.MiddleCenter);
        }

        private void StatRow(StatIcons.Kind kind, string name, string value, float fill, float y)
        {
            Picture(content, StatIcons.Get(kind), new Vector2(-86, y), new Vector2(12, 12));
            Label(name, 9, Color.white, new Vector2(-77, y), new Vector2(56, 14), TextAnchor.MiddleLeft, x0: true);
            Box(content, new Vector2(10, y), new Vector2(64, 8), RowEmpty);
            var w = 64f * Mathf.Clamp01(fill);
            if (w > 0) Box(content, new Vector2(10 - 32 + w / 2, y), new Vector2(w, 8), StatIcons.ColorOf(kind));
            Label(value, 9, Color.white, new Vector2(46, y), new Vector2(54, 14), TextAnchor.MiddleLeft, x0: true);
        }

        private void DrawInventory(Army<UnitVariantDefinition, ItemDefinition> army, ArmyUnit<UnitVariantDefinition, ItemDefinition> unit)
        {
            Box(content, new Vector2(210, -10), new Vector2(200, 300), Panel);
            var race = unit != null ? unit.Variant.Race : null;

            // CP-17 (Rasit 19.12.2026): Raster wie in Sammelspielen. Oben steht, wie viele VERSCHIEDENE Gegenstände
            // es in der gewählten Kategorie gibt (nicht die Stückzahl). Die Stückzahl steht klein an jedem Feld.
            // CP-18: Unterkategorien je Reiter, z. B. Waffen → Nahkampf / Fernkampf / Zweihand.
            var subs = SubTabs(filter);
            if (subs == null || subFilter >= subs.Length) subFilter = 0;
            var items = new List<ItemDefinition>();
            foreach (var it in army.Inventory.Items)
                if (army.Inventory.Count(it) > 0 && (filter == null || it.Slot == filter.Value) && SubMatch(it, filter, subFilter, race)) items.Add(it);
            ItemSorting.Sort(items, sortMode);
            var title = subs != null && subFilter > 0 ? SubTitle(filter, subFilter) : TabTitle(filter);
            Label($"{title} · {items.Count} {(items.Count == 1 ? "Art" : "Arten")}", 10, Muted, new Vector2(210, 128), new Vector2(190, 20), TextAnchor.MiddleLeft);
            // CP-15: Sortieren (antippen = nächste Art): Seltenheit, Waffentyp, Schaden, Stärke, Tempo.
            Button($"Sortiert: {ItemSorting.Name(sortMode)}", 9, new Vector2(262, 128), new Vector2(92, 18), Row, Gold,
                () => { sortMode = ItemSorting.Next(sortMode); itemPage = 0; });

            Tab("Alle", null, new Vector2(130, 110), 36);
            for (var t = 0; t < ShownSlots.Length; t++)
                Tab(TabName(ShownSlots[t]), ShownSlots[t], new Vector2(170 + t * 40, 110), 38);
            if (subs != null)
            {
                var w = 190f / subs.Length;
                for (var s = 0; s < subs.Length; s++)
                {
                    var index = s;
                    var active = subFilter == s;
                    Button(subs[s], 8, new Vector2(115 + w / 2 + s * w, 93), new Vector2(w - 2, 14), active ? RowSelected : RowEmpty, active ? Gold : Muted,
                        () => { subFilter = index; itemPage = 0; });
                }
            }

            var pages = Mathf.Max(1, (items.Count + ItemsPerPage - 1) / ItemsPerPage);
            itemPage = Mathf.Clamp(itemPage, 0, pages - 1);
            if (selectedItem != null && !items.Contains(selectedItem)) selectedItem = null;
            var body = unit != null ? unit.Variant.FieldSprite : null;
            for (var i = 0; i < ItemsPerPage; i++)
            {
                var index = itemPage * ItemsPerPage + i;
                if (index >= items.Count) break;
                var item = items[index];
                var count = army.Inventory.Count(item);
                var check = unit != null ? army.CheckEquip(unit.Id, item).Result : EquipResult.UnknownUnit;
                var color = check == EquipResult.Ok ? RowOk : check == EquipResult.AlreadyEquipped || unit == null ? Row : RowBlocked;
                var pos = new Vector2(210 + (i % TileColumns - 1.5f) * 46, 62 - (i / TileColumns) * 47);
                var selected = item == selectedItem;
                // Rahmen in Seltenheitsfarbe, innen grün/rot = passt/geht nicht.
                Box(content, pos, new Vector2(44, 44), selected ? Color.white : ArmyText.RarityColor(item.Rarity));
                var it2 = item;
                Button("", 10, pos, new Vector2(40, 40), color, Color.white, () => TapItem(it2));
                Picture(content, body != null ? UnitSpriteComposer.Compose(body, new[] { item }) : item.FieldLayer, pos + new Vector2(0, 2), new Vector2(26, 36));
                Label($"×{count}", 8, Gold, pos + new Vector2(1, -14), new Vector2(36, 10), TextAnchor.MiddleRight);
                // CP-18: Reittier passt zur Rasse der Figur (▲ grün) oder nicht (▼ rot).
                var fit = item.FitScore(race);
                if (fit != 0) Label(fit > 0 ? "▲" : "▼", 9, fit > 0 ? Good : Bad, pos + new Vector2(-17, 14), new Vector2(10, 10), TextAnchor.MiddleLeft, x0: true);
            }
            if (items.Count == 0) Label("Leer.", 11, Muted, new Vector2(210, 40), new Vector2(190, 20), TextAnchor.MiddleCenter);

            // Ausgewählter Gegenstand: Name, Werte, ob es passt, Knopf zum Anlegen.
            if (selectedItem != null)
            {
                var item = selectedItem;
                var check = unit != null ? army.CheckEquip(unit.Id, item).Result : EquipResult.UnknownUnit;
                Label($"{item.DisplayName} · {RarityUtil.GermanName(item.Rarity)} · {ItemSorting.CategoryName(item.Category)}", 10,
                    ArmyText.RarityColor(item.Rarity), new Vector2(114, -66), new Vector2(192, 14), TextAnchor.MiddleLeft, x0: true);
                var facts = Label(ArmyText.ItemFacts(item), 8, Color.white, new Vector2(114, -90), new Vector2(128, 30), TextAnchor.MiddleLeft, wrap: true, x0: true);
                facts.verticalOverflow = VerticalWrapMode.Truncate; // damit „passend verkleinern“ wirkt
                facts.resizeTextForBestFit = true;
                facts.resizeTextMinSize = 5;
                facts.resizeTextMaxSize = 8;
                var ok = check == EquipResult.Ok;
                Button(ok ? "Anlegen" : "Geht nicht", 10, new Vector2(278, -90), new Vector2(58, 24), ok ? RowOk : RowBlocked, ok ? Good : Bad, () => EquipItem(item));
                if (!ok && check != EquipResult.AlreadyEquipped)
                    Label(ArmyText.Reason(check, item), 8, Bad, new Vector2(114, -111), new Vector2(192, 12), TextAnchor.MiddleLeft, x0: true);
                else if (item.FitScore(race) != 0)
                    Label(ArmyText.FitText(item, race), 8, item.FitScore(race) > 0 ? Good : Bad, new Vector2(114, -111), new Vector2(192, 12), TextAnchor.MiddleLeft, x0: true);
            }
            else Label("Gegenstand antippen = ansehen, nochmal = anlegen", 8, Muted, new Vector2(210, -88), new Vector2(190, 14), TextAnchor.MiddleCenter);

            if (pages > 1) Pager(new Vector2(210, -134), itemPage, pages, d => itemPage += d);
            Label(filter == EquipmentSlot.Mount ? "▲ passt zur Rasse · ▼ passt schlecht (Malus)" : "Grün = passt · Rot = geht nicht", 9, Muted,
                new Vector2(210, -158), new Vector2(190, 14), TextAnchor.MiddleCenter);
        }

        /// <summary>CP-18: Unterkategorien je Reiter. null = keine.</summary>
        public static string[] SubTabs(EquipmentSlot? slot)
        {
            switch (slot)
            {
                case EquipmentSlot.Weapon: return new[] { "Alle", "Nah", "Fern", "2 Hände", "1 Hand" };
                case EquipmentSlot.Shield: return new[] { "Alle", "Leicht", "Schwer" };
                case EquipmentSlot.Armor: return new[] { "Alle", "Leicht", "Mittel", "Schwer" };
                case EquipmentSlot.Mount: return new[] { "Alle", "Passt gut", "Schnell" };
                default: return null;
            }
        }

        /// <summary>CP-18: Überschrift für eine Unterkategorie, z. B. „Nahkampf“ oder „Zweihänder“.</summary>
        private static string SubTitle(EquipmentSlot? slot, int sub)
        {
            if (slot == EquipmentSlot.Weapon) return new[] { "Waffen", "Nahkampf", "Fernkampf", "Zweihänder", "Einhänder" }[sub];
            if (slot == EquipmentSlot.Shield) return sub == 1 ? "Leichte Schilde" : "Schwere Schilde";
            if (slot == EquipmentSlot.Armor) return new[] { "Rüstung", "Leicht", "Mittel", "Schwer" }[sub];
            if (slot == EquipmentSlot.Mount) return sub == 1 ? "Passt gut" : "Schnell";
            return TabTitle(slot);
        }

        /// <summary>CP-18: Gehört der Gegenstand zur gewählten Unterkategorie?</summary>
        public static bool SubMatch(ItemDefinition item, EquipmentSlot? slot, int sub, RaceDefinition race)
        {
            if (sub <= 0 || item == null) return true;
            switch (slot)
            {
                case EquipmentSlot.Weapon:
                    if (sub == 1) return item.Weapon.attackKind == AttackKind.Melee;
                    if (sub == 2) return item.Weapon.attackKind == AttackKind.Ranged;
                    if (sub == 3) return item.IsTwoHandedWeapon;
                    return !item.IsTwoHandedWeapon;
                case EquipmentSlot.Shield:
                    return sub == 1 ? item.ExtraMoveTicks == 0 : item.ExtraMoveTicks > 0;
                case EquipmentSlot.Armor:
                    if (sub == 1) return item.Category == ItemCategory.LightArmor;
                    if (sub == 2) return item.Category == ItemCategory.MediumArmor;
                    return item.Category == ItemCategory.HeavyArmor;
                case EquipmentSlot.Mount:
                    return sub == 1 ? item.FitScore(race) > 0 : item.MountSpeed >= 3;
                default:
                    return true;
            }
        }

        /// <summary>CP-17: Erstes Antippen wählt aus, zweites legt an.</summary>
        private void TapItem(ItemDefinition item)
        {
            if (selectedItem == item) EquipItem(item);
            else selectedItem = item;
        }

        private static string TabName(EquipmentSlot slot)
        {
            switch (slot)
            {
                case EquipmentSlot.Weapon: return "Waffen";
                case EquipmentSlot.Shield: return "Schilde";
                case EquipmentSlot.Armor: return "Rüstung";
                case EquipmentSlot.Mount: return "Reittier";
                default: return ArmyText.SlotName(slot);
            }
        }

        private static string TabTitle(EquipmentSlot? slot) => slot == null ? "Inventar" : TabName(slot.Value);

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
            Button(text, 8, position, new Vector2(width, 18), active ? RowSelected : Row, active ? Gold : Color.white, () => { if (filter != slot) subFilter = 0; filter = slot; itemPage = 0; });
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
        public void ShowForPreview(int view = 0)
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
            // CP-17: Detailanzeige zeigen (Pike braucht 2 Hände, die Figur trägt einen Schild = rot mit Grund).
            foreach (var item in army.Inventory.Items)
                if (item.Id == "pike_very_rare") selectedItem = item;
            // CP-18: 0 = Waffen → Zweihand, 1 = alle Werte, 2 = Ork wählt ein Reittier.
            filter = EquipmentSlot.Weapon;
            subFilter = 3;
            if (view == 1)
            {
                foreach (var item in army.Inventory.Items)
                    if (item.Id == "mount_horse_common") EquipItem(item);
                showStats = true;
            }
            if (view == 2)
            {
                foreach (var u in army.Units)
                    if (u.Variant != null && u.Variant.Id == "orc") { selectedUnit = u.Id; break; }
                filter = EquipmentSlot.Mount;
                subFilter = 0;
                foreach (var item in army.Inventory.Items)
                    if (item.Id == "mount_horse_common") selectedItem = item;
            }
            Refresh();
        }
    }
}
