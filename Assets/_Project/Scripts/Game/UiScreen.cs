using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace WarOfChampions.Game
{
    /// <summary>
    /// CP-21: Grundgerüst für einfache Bildschirme aus Texten und Knöpfen (Konverter, Shop, Turm).
    /// Ein Knopf ist ein Kasten mit Text; Antippen ruft seine Aktion auf. Farben wie im Menü (Eclipse Court).
    /// </summary>
    public abstract class UiScreen : MonoBehaviour
    {
        public static readonly Color Background = new Color32(0x1B, 0x16, 0x2A, 0xFF);
        public static readonly Color Gold = new Color32(0xF2, 0xC9, 0x4C, 0xFF);
        public static readonly Color ButtonColor = new Color32(0x2E, 0x28, 0x4A, 0xFF);
        public static readonly Color Selected = new Color32(0x56, 0x4E, 0xA6, 0xFF);
        public static readonly Color Good = new Color(0.55f, 0.95f, 0.6f);
        public static readonly Color Bad = new Color(0.95f, 0.4f, 0.45f);
        public static readonly Color Muted = new Color(1f, 1f, 1f, 0.65f);

        protected sealed class UiButton
        {
            public RectTransform Box;
            public Image Image;
            public Text Text;
            public Action OnTap;
            public bool Enabled = true;
        }

        protected Canvas canvas;
        private readonly List<UiButton> buttons = new List<UiButton>();
        protected MenuScreen menu;

        protected void BuildCanvas(string name)
        {
            var go = new GameObject(name);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 210;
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
            Button("Menü", 14, new Vector2(-280, 160), new Vector2(64, 26), BackToMenu);
        }

        protected Text Label(string content, int size, Color color, Vector2 position, Vector2? box = null, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var t = new GameObject("Text").AddComponent<Text>();
            t.transform.SetParent(canvas.transform, false);
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = box.HasValue ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.rectTransform.sizeDelta = box ?? new Vector2(500, 40);
            t.rectTransform.anchoredPosition = position;
            return t;
        }

        protected UiButton Button(string content, int size, Vector2 position, Vector2 boxSize, Action onTap, Color? color = null, Color? textColor = null)
        {
            var img = new GameObject(content + " Knopf").AddComponent<Image>();
            img.transform.SetParent(canvas.transform, false);
            img.color = color ?? ButtonColor;
            img.raycastTarget = false;
            img.rectTransform.sizeDelta = boxSize;
            img.rectTransform.anchoredPosition = position;
            var text = Label(content, size, textColor ?? Gold, position, boxSize);
            var b = new UiButton { Box = img.rectTransform, Image = img, Text = text, OnTap = onTap };
            buttons.Add(b);
            return b;
        }

        protected virtual void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame || canvas == null || !canvas.gameObject.activeSelf) return;
            var p = pointer.position.ReadValue();
            foreach (var b in buttons)
                if (b.Enabled && b.Box.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(b.Box, p))
                {
                    b.OnTap?.Invoke();
                    return;
                }
        }

        public void Show(MenuScreen from)
        {
            menu = from;
            gameObject.SetActive(true);
            if (canvas == null) Build();
            canvas.gameObject.SetActive(true);
            Refresh();
        }

        protected void BackToMenu()
        {
            OnLeave();
            if (canvas != null) canvas.gameObject.SetActive(false);
            gameObject.SetActive(false);
            if (menu != null) menu.Show();
        }

        protected abstract void Build();
        protected abstract void Refresh();
        protected virtual void OnLeave() { }
    }
}
