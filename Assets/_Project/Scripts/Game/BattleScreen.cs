using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using WarOfChampions.Core;
using WarOfChampions.Core.Battlefield;
using WarOfChampions.Core.Combat;

namespace WarOfChampions.Game
{
    /// <summary>
    /// CP-08: Zeigt einen Kampf an. Die Simulation (Core.Combat.Battle) rechnet,
    /// diese Klasse spielt nur ihre Ereignisse ab: Laufen, Angriff, Treffer, Tod, Ergebnis.
    /// Ganzes Schlachtfeld im Querformat: links die eigene Armee, rechts der Gegner.
    /// </summary>
    public class BattleScreen : MonoBehaviour
    {
        /// <summary>Eine Einheit für den Kampf: Simulations-Daten + Bild.</summary>
        public struct Unit
        {
            public BattleUnitSetup Setup;
            public Sprite Sprite;
        }

        private sealed class View
        {
            public SpriteRenderer Body;
            public SpriteRenderer Ring;
            public SpriteRenderer BarBack;
            public SpriteRenderer BarFill;
            public Vector2 From;
            public Vector2 To;
            public float MoveStart;
            public float MoveDuration;
            public float LungeUntil;
            public Vector2 LungeDir;
            public float HitUntil;
            /// <summary>CP-16: Farbe des Treffer-Blitzes (rot normal, gold bei Krit).</summary>
            public Color HitColor;
            public float DeathStart = -1f;
            public bool Removed;
        }

        private sealed class Shot
        {
            public SpriteRenderer Renderer;
            public Vector2 From;
            public Vector2 To;
            public float Start;
        }

        // Farben (Eclipse Court).
        private static readonly Color Background = new Color32(0x1B, 0x16, 0x2A, 0xFF);
        private static readonly Color PlayerGround = new Color32(0x3E, 0x39, 0x6A, 0xFF);
        private static readonly Color EnemyGround = new Color32(0x4A, 0x32, 0x4E, 0xFF);
        private static readonly Color Wasteland = new Color32(0x2A, 0x22, 0x1E, 0xFF);
        private static readonly Color PlayerTeam = new Color32(0x5C, 0xC8, 0xF0, 0xFF);
        private static readonly Color EnemyTeam = new Color32(0xF0, 0x5C, 0x6A, 0xFF);
        private static readonly Color Gold = new Color32(0xF2, 0xC9, 0x4C, 0xFF);
        private static readonly Color ButtonColor = new Color32(0x2E, 0x28, 0x4A, 0xFF);
        private static readonly Color BarBackColor = new Color(0f, 0f, 0f, 0.7f);

        private const float CellW = 1.1f;
        private const float CellH = 1.9f;
        private const float ShotSeconds = 0.18f;
        private const float DeathSeconds = 0.45f;

        private Camera worldCamera;
        private Sprite white;
        private Battle battle;
        private FormationLayout layout;
        private Vector2 origin;
        private float secondsPerTick;
        private float tickTimer;
        private int nextEvent;
        private readonly Dictionary<int, View> views = new Dictionary<int, View>();
        private readonly List<Shot> shots = new List<Shot>();
        private readonly List<GameObject> spawned = new List<GameObject>();
        private Canvas canvas;
        private Text topText;
        private Text resultText;
        private Image resultPanel;
        private Text speedText;
        private SpriteRenderer againButton;
        private SpriteRenderer speedButton;
        private Action onAgain;
        private Action onMenu;
        private SpriteRenderer menuButton;
        private SpriteRenderer abortButton;
        private Text abortLabel;
        private Text menuLabel;
        private int speed = 1;
        private bool finished;

        public Battle Battle => battle;
        public bool IsRunning => battle != null && !finished;

        /// <summary>CP-22: Wird beim Ergebnis aufgerufen (z. B. Belohnung). Der Text erscheint unter dem Ergebnis.</summary>
        public Func<BattleOutcome, string> ResultExtra;

        /// <summary>Startet einen Kampf. onAgain wird bei „Nochmal“ aufgerufen.</summary>
        public void Begin(Camera cam, FormationLayout fieldLayout, IEnumerable<Unit> units, Action again, Action menu = null)
        {
            Clear();
            worldCamera = cam;
            layout = fieldLayout;
            onAgain = again;
            onMenu = menu;
            ResultExtra = null; // CP-22: Belohnung setzt der Aufrufer danach neu
            finished = false;
            speed = 1;
            white = white != null ? white : CreateWhiteSprite();

            var setup = new List<BattleUnitSetup>();
            var sprites = new Dictionary<int, Sprite>();
            foreach (var u in units)
            {
                setup.Add(u.Setup);
                sprites[u.Setup.Id] = u.Sprite;
            }
            battle = new Battle(layout, setup);
            secondsPerTick = 1f / Mathf.Max(1, battle.Rules.TicksPerSecond);
            tickTimer = 0f;
            nextEvent = 0;

            origin = new Vector2(-layout.TotalRows * CellW / 2f, -layout.Columns * CellH / 2f + 0.6f);
            BuildField();
            foreach (var u in battle.Units) CreateView(u, sprites.TryGetValue(u.Id, out var s) ? s : null);
            BuildUi();
            gameObject.SetActive(true);
        }

        public void Clear()
        {
            foreach (var go in spawned) if (go != null) Destroy(go);
            spawned.Clear();
            worldLabels.Clear();
            views.Clear();
            shots.Clear();
            battle = null;
            if (canvas != null) Destroy(canvas.gameObject);
            canvas = null;
        }

        // ---------- Aufbau ----------

        private Vector2 CellPosition(CellCoord c) =>
            origin + new Vector2((c.Row + 0.5f) * CellW, (layout.Columns - 1 - c.Column + 0.5f) * CellH);

        private void BuildField()
        {
            var bg = CreateQuad("Hintergrund", Vector2.zero, new Vector2(200, 200), Background, -10);
            bg.transform.position = new Vector3(0, 0, 10);
            foreach (var c in layout.AllCells())
            {
                var type = layout.TypeOf(c);
                var side = layout.SideOf(c);
                var color = type == CellType.Block ? (side == Side.Player ? PlayerGround : EnemyGround) : Wasteland;
                if (type == CellType.Block && (c.Row + c.Column) % 2 == 0) color *= 1.12f;
                color.a = 1f;
                CreateQuad("Feld", CellPosition(c), new Vector2(CellW * 0.96f, CellH * 0.96f), color, 0);
            }
        }

        private void CreateView(BattleUnit u, Sprite sprite)
        {
            var pos = CellPosition(u.Cell);
            var v = new View { From = pos, To = pos };
            var team = u.Side == Side.Player ? PlayerTeam : EnemyTeam;
            v.Ring = CreateQuad("Teamzeichen", pos + FeetOffset, new Vector2(CellW * 0.8f, 0.18f), team, 5);
            v.Body = CreateSprite($"Einheit {u.Id}", sprite, pos + FeetOffset, 10);
            v.Body.transform.localScale = Vector3.one * 0.9f;
            // Gegner schauen nach links.
            v.Body.flipX = u.Side == Side.Enemy;
            v.BarBack = CreateQuad("Leben", pos, new Vector2(CellW * 0.8f, 0.16f), BarBackColor, 30);
            v.BarFill = CreateQuad("Leben voll", pos, new Vector2(CellW * 0.8f, 0.16f), team, 31);
            // Lebensbalken erst zeigen, wenn die Einheit Schaden nimmt (ruhiger bei vielen Figuren).
            v.BarBack.enabled = v.BarFill.enabled = false;
            views[u.Id] = v;
        }

        private static readonly Vector2 FeetOffset = new Vector2(0f, -0.75f);

        private void BuildUi()
        {
            var go = new GameObject("Kampf-UI");
            spawned.Add(go);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(640, 360);
            scaler.matchWidthOrHeight = 1f;

            topText = CreateText("Oben", 14, Gold, TextAnchor.UpperCenter);
            var rt = topText.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0, -8);
            rt.sizeDelta = new Vector2(600, 30);

            resultPanel = new GameObject("Ergebnis-Hintergrund").AddComponent<Image>();
            resultPanel.transform.SetParent(canvas.transform, false);
            resultPanel.color = new Color(0.08f, 0.06f, 0.13f, 0.85f);
            resultPanel.raycastTarget = false;
            var prt = resultPanel.rectTransform;
            prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = new Vector2(0, 30);
            prt.sizeDelta = new Vector2(330, 110);
            resultPanel.enabled = false;

            resultText = CreateText("Ergebnis", 40, Gold, TextAnchor.MiddleCenter);
            rt = resultText.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0, 30);
            rt.sizeDelta = new Vector2(600, 120);
            resultText.enabled = false;

            var buttonY = origin.y - 2.2f;
            speedButton = CreateQuad("Tempo", new Vector2(origin.x + 3f, buttonY), new Vector2(5f, 2.2f), ButtonColor, 40);
            speedText = AddWorldLabel("Tempo 1×", speedButton.transform.position, 14, Gold);
            againButton = CreateQuad("Nochmal", new Vector2(-4f, buttonY), new Vector2(7f, 2.4f), ButtonColor, 40);
            AddWorldLabel("Nochmal", againButton.transform.position, 18, Gold);
            againButton.gameObject.SetActive(false);
            againLabel.enabled = false;
            menuButton = CreateQuad("Menü", new Vector2(4f, buttonY), new Vector2(7f, 2.4f), ButtonColor, 40);
            menuLabel = AddWorldLabel("Menü", menuButton.transform.position, 18, Gold);
            menuButton.gameObject.SetActive(false);
            menuLabel.enabled = false;
            // CP-13: Kampf jederzeit abbrechen, zurück ins Menü (oben links).
            abortButton = CreateQuad("Abbrechen", new Vector2(origin.x + 2.5f, 9.4f), new Vector2(4.6f, 2.2f), ButtonColor, 40);
            abortLabel = AddWorldLabel("Menü", abortButton.transform.position, 14, Gold);
            UpdateTopText();
        }

        private Text againLabel;
        private readonly List<(Text text, Vector2 world)> worldLabels = new List<(Text, Vector2)>();

        private Text AddWorldLabel(string content, Vector2 world, int size, Color color)
        {
            var t = CreateText("Text", size, color, TextAnchor.MiddleCenter);
            t.text = content;
            t.rectTransform.sizeDelta = new Vector2(160, 40);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = Vector2.zero;
            worldLabels.Add((t, world));
            if (content == "Nochmal") againLabel = t;
            return t;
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

        // ---------- Ablauf ----------

        private void Update()
        {
            if (battle == null) return;
            PlaceLabels();

            if (!finished)
            {
                tickTimer += Time.deltaTime * speed;
                // Höchstens ein paar Ticks pro Bild, damit ein Ruckler nicht alles überspringt.
                var budget = 8;
                while (tickTimer >= secondsPerTick && budget-- > 0)
                {
                    tickTimer -= secondsPerTick;
                    battle.Step();
                    PlayNewEvents();
                    if (battle.Outcome != BattleOutcome.Running)
                    {
                        ShowResult();
                        break;
                    }
                }
                UpdateTopText();
            }

            Animate();
            HandleInput();
        }

        private void PlayNewEvents()
        {
            var events = battle.Events;
            for (; nextEvent < events.Count; nextEvent++)
            {
                var e = events[nextEvent];
                switch (e.Type)
                {
                    case BattleEventType.Move:
                        if (views.TryGetValue(e.UnitId, out var mv))
                        {
                            mv.From = CurrentPosition(mv);
                            mv.To = CellPosition(e.To);
                            mv.MoveStart = Time.time;
                            var mover = battle.Find(e.UnitId); // CP-17: Reiter laufen schneller, schwere Rüstung langsamer
                            mv.MoveDuration = (mover != null ? mover.Profile.MoveTicks(battle.Rules) : battle.Rules.TicksPerCell) * secondsPerTick / speed;
                        }
                        break;
                    case BattleEventType.Attack:
                        OnAttack(e);
                        break;
                    case BattleEventType.Death:
                        if (views.TryGetValue(e.UnitId, out var dv)) dv.DeathStart = Time.time;
                        break;
                }
            }
        }

        private void OnAttack(BattleEvent e)
        {
            if (!views.TryGetValue(e.UnitId, out var a) || !views.TryGetValue(e.TargetId, out var t)) return;
            var attacker = battle.Find(e.UnitId);
            var from = CurrentPosition(a);
            var to = CurrentPosition(t);
            if (attacker != null && attacker.Profile.IsRanged)
            {
                var r = CreateQuad("Pfeil", from, new Vector2(0.5f, 0.08f), new Color(0.95f, 0.9f, 0.75f), 25);
                var dir = to - from;
                r.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                shots.Add(new Shot { Renderer = r, From = from, To = to, Start = Time.time });
            }
            else
            {
                a.LungeDir = (to - from).normalized;
                a.LungeUntil = Time.time + 0.15f;
            }
            // CP-16: Fehlschlag = kein Blitz. Krit = längerer goldener Blitz.
            if (e.Hit != HitKind.Miss)
            {
                var crit = e.Hit == HitKind.Critical || e.Hit == HitKind.Charge; // CP-17: Ansturm blitzt wie ein Krit
                t.HitUntil = Time.time + (crit ? 0.25f : 0.12f);
                t.HitColor = crit ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.55f, 0.55f);
            }
            var target = battle.Find(e.TargetId);
            if (target != null)
            {
                t.BarBack.enabled = t.BarFill.enabled = true;
                var share = Mathf.Clamp01((float)target.Health / target.MaxHealth);
                t.BarFill.transform.localScale = new Vector3(CellW * 0.8f * share, 0.16f, 1f);
            }
        }

        private Vector2 CurrentPosition(View v)
        {
            if (v.MoveDuration <= 0f) return v.To;
            var k = Mathf.Clamp01((Time.time - v.MoveStart) / v.MoveDuration);
            return Vector2.Lerp(v.From, v.To, k);
        }

        private void Animate()
        {
            foreach (var v in views.Values)
            {
                if (v.Removed) continue;
                var pos = CurrentPosition(v);
                if (Time.time < v.LungeUntil) pos += v.LungeDir * 0.3f;
                v.Body.transform.position = pos + FeetOffset;
                v.Ring.transform.position = pos + FeetOffset;
                var barPos = pos + new Vector2(0f, 0.95f);
                v.BarBack.transform.position = barPos;
                var fillWidth = v.BarFill.transform.localScale.x;
                v.BarFill.transform.position = barPos - new Vector2((CellW * 0.8f - fillWidth) / 2f, 0f);
                v.Body.color = Time.time < v.HitUntil ? v.HitColor : Color.white;

                if (v.DeathStart >= 0f)
                {
                    // Kurze, unblutige Todesanimation: kippen, schrumpfen, verblassen, dann weg.
                    var k = (Time.time - v.DeathStart) / (DeathSeconds / speed);
                    if (k >= 1f)
                    {
                        v.Removed = true;
                        v.Body.gameObject.SetActive(false);
                        v.Ring.gameObject.SetActive(false);
                        v.BarBack.gameObject.SetActive(false);
                        v.BarFill.gameObject.SetActive(false);
                        continue;
                    }
                    var fade = 1f - k;
                    v.Body.color = new Color(1f, 1f, 1f, fade);
                    v.Body.transform.localScale = Vector3.one * 0.9f * (0.6f + 0.4f * fade);
                    v.Body.transform.rotation = Quaternion.Euler(0, 0, (v.Body.flipX ? -1 : 1) * 70f * k);
                    v.Ring.color = new Color(v.Ring.color.r, v.Ring.color.g, v.Ring.color.b, fade);
                    v.BarBack.enabled = v.BarFill.enabled = false;
                }
            }

            for (var i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i];
                var k = (Time.time - s.Start) / (ShotSeconds / speed);
                if (k >= 1f)
                {
                    Destroy(s.Renderer.gameObject);
                    shots.RemoveAt(i);
                    continue;
                }
                s.Renderer.transform.position = Vector2.Lerp(s.From, s.To, k) + new Vector2(0f, 0.4f * Mathf.Sin(k * Mathf.PI));
            }
        }

        private void UpdateTopText()
        {
            var seconds = battle.Tick / battle.Rules.TicksPerSecond;
            topText.text = $"Deine Armee  {battle.AliveCount(Side.Player)}      Zeit {seconds / 60}:{seconds % 60:00}      Gegner  {battle.AliveCount(Side.Enemy)}";
        }

        private void ShowResult()
        {
            finished = true;
            resultText.enabled = true;
            resultPanel.enabled = true;
            switch (battle.Outcome)
            {
                case BattleOutcome.PlayerWins:
                    resultText.text = "Sieg!";
                    resultText.color = Gold;
                    break;
                case BattleOutcome.EnemyWins:
                    resultText.text = "Niederlage";
                    resultText.color = EnemyTeam;
                    break;
                default:
                    resultText.text = "Unentschieden";
                    resultText.color = Color.white;
                    break;
            }
            resultText.text += $"\n<size=16>Übrig: {battle.AliveCount(Side.Player)} von dir, {battle.AliveCount(Side.Enemy)} Gegner</size>";
            var extra = ResultExtra?.Invoke(battle.Outcome); // CP-22: Belohnung
            ResultExtra = null; // nur einmal pro Kampf
            if (!string.IsNullOrEmpty(extra)) resultText.text += $"\n<size=14>{extra}</size>";
            resultText.supportRichText = true;
            againButton.gameObject.SetActive(true);
            againLabel.enabled = true;
            abortButton.gameObject.SetActive(false);
            abortLabel.enabled = false;
            if (onMenu != null)
            {
                menuButton.gameObject.SetActive(true);
                menuLabel.enabled = true;
            }
        }

        private void HandleInput()
        {
            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame) return;
            var s = pointer.position.ReadValue();
            var world = (Vector2)worldCamera.ScreenToWorldPoint(new Vector3(s.x, s.y, 0));

            if (finished && Contains(againButton, world))
            {
                Clear();
                gameObject.SetActive(false);
                onAgain?.Invoke();
                return;
            }
            if (finished && Contains(menuButton, world))
            {
                Clear();
                gameObject.SetActive(false);
                onMenu?.Invoke();
                return;
            }
            if (!finished && Contains(abortButton, world))
            {
                var back = onMenu ?? onAgain;
                Clear();
                gameObject.SetActive(false);
                back?.Invoke();
                return;
            }
            if (!finished && Contains(speedButton, world))
            {
                speed = speed == 1 ? 2 : speed == 2 ? 4 : 1;
                speedText.text = $"Tempo {speed}×";
            }
        }

        private void PlaceLabels()
        {
            if (canvas == null) return;
            var scale = canvas.scaleFactor <= 0 ? 1f : canvas.scaleFactor;
            foreach (var (text, world) in worldLabels)
            {
                if (text == null) continue;
                var p = worldCamera.WorldToScreenPoint(new Vector3(world.x, world.y, 0));
                text.rectTransform.anchoredPosition = new Vector2(p.x, p.y) / scale;
            }
        }

        /// <summary>Für Vorschaubilder: spielt den Kampf ein Stück vor.</summary>
        public void FastForward(int ticks)
        {
            for (var i = 0; i < ticks && battle.Step(); i++) { }
            PlayNewEvents();
            foreach (var v in views.Values) v.MoveDuration = 0f;
            if (battle.Outcome != BattleOutcome.Running) ShowResult();
            UpdateTopText();
        }

        // ---------- Hilfen ----------

        private static bool Contains(SpriteRenderer r, Vector2 world) =>
            r != null && r.gameObject.activeInHierarchy && r.bounds.Contains(new Vector3(world.x, world.y, r.bounds.center.z));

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
            spawned.Add(go);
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
