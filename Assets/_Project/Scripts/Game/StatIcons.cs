using System.Collections.Generic;
using UnityEngine;

namespace WarOfChampions.Game
{
    /// <summary>
    /// CP-18 (Rasit 19.12.2026): Kleine Pixel-Symbole für die Werte, z. B. Schwert = Stärke, Gehirn = Intelligenz.
    /// Im Code gezeichnet (9 × 9 Pixel), dadurch keine fremden Bilder und keine Lizenzfragen.
    /// </summary>
    public static class StatIcons
    {
        public enum Kind { Strength, Intelligence, Resilience, Dexterity, Health, Damage, Crit, AttackSpeed, Range, Move }

        private static readonly Dictionary<Kind, Sprite> Cache = new Dictionary<Kind, Sprite>();

        /// <summary>Farbe des Symbols, auch für den Balken daneben.</summary>
        public static Color ColorOf(Kind kind)
        {
            switch (kind)
            {
                case Kind.Strength: return new Color32(0xE8, 0x6A, 0x50, 0xFF);
                case Kind.Intelligence: return new Color32(0xE8, 0x8C, 0xD0, 0xFF);
                case Kind.Resilience: return new Color32(0x6A, 0x9C, 0xF0, 0xFF);
                case Kind.Dexterity: return new Color32(0x6E, 0xD3, 0x7A, 0xFF);
                case Kind.Health: return new Color32(0xF0, 0x4A, 0x5A, 0xFF);
                case Kind.Damage: return new Color32(0xF2, 0x9A, 0x3C, 0xFF);
                case Kind.Crit: return new Color32(0xF2, 0xC9, 0x4C, 0xFF);
                case Kind.AttackSpeed: return new Color32(0xE0, 0xD0, 0x90, 0xFF);
                case Kind.Range: return new Color32(0x4C, 0xD6, 0xC8, 0xFF);
                case Kind.Move: return new Color32(0xC8, 0x96, 0x60, 0xFF);
                default: return Color.white;
            }
        }

        public static Sprite Get(Kind kind)
        {
            if (Cache.TryGetValue(kind, out var s) && s != null) return s;
            var (pattern, b) = PatternOf(kind);
            var a = ColorOf(kind);
            var h = pattern.Length;
            var w = pattern[0].Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var c = pattern[h - 1 - y][x]; // erste Zeile = oben
                    tex.SetPixel(x, y, c == 'a' ? a : c == 'b' ? b : Color.clear);
                }
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w);
            Cache[kind] = s;
            return s;
        }

        private static readonly Color Dark = new Color32(0x3A, 0x30, 0x50, 0xFF);
        private static readonly Color Light = new Color32(0xF4, 0xF0, 0xFF, 0xFF);
        private static readonly Color Brown = new Color32(0x8A, 0x5A, 0x34, 0xFF);

        private static (string[] rows, Color second) PatternOf(Kind kind)
        {
            switch (kind)
            {
                case Kind.Strength: // Schwert
                    return (new[] { "........a", ".......a.", "......a..", ".....a...", "..b.a....", "...b.....", "..b.b....", ".b.......", "b........" }, Brown);
                case Kind.Intelligence: // Gehirn
                    return (new[] { "..aaaaa..", ".abaabaa.", "aabaaabaa", "abaabaaba", "aaabaabaa", ".aabaaba.", "..aaaaa..", "....bb...", "....b...." }, Dark);
                case Kind.Resilience: // Schild
                    return (new[] { "bbbbbbbbb", "baaaaaaab", "baaabaaab", "baabbbaab", "baaabaaab", ".baaaaab.", ".baaaaab.", "..baaab..", "...bbb..." }, Light);
                case Kind.Dexterity: // Pfeil
                    return (new[] { "....a....", "...aaa...", "..a.a.a..", "....a....", "....a....", "....a....", "...bab...", "..b.a.b..", "...b.b..." }, Light);
                case Kind.Health: // Herz
                    return (new[] { ".........", ".aa...aa.", "abaa.aaaa", "abaaaaaaa", "aaaaaaaaa", ".aaaaaaa.", "..aaaaa..", "...aaa...", "....a...." }, Light);
                case Kind.Damage: // Treffer-Blitz
                    return (new[] { "....a....", ".a..a..a.", "..a.b.a..", "...bbb...", "aabbbbbaa", "...bbb...", "..a.b.a..", ".a..a..a.", "....a...." }, Light);
                case Kind.Crit: // Stern
                    return (new[] { "....a....", "....a....", "...aaa...", "aaaabaaaa", ".aaaaaaa.", "..aaaaa..", "..aa.aa..", ".aa...aa.", ".a.....a." }, Light);
                case Kind.AttackSpeed: // Sanduhr
                    return (new[] { "aaaaaaaaa", ".a.....a.", "..abbba..", "...aba...", "....a....", "...a.a...", "..a.b.a..", ".abbbbba.", "aaaaaaaaa" }, Brown);
                case Kind.Range: // Zielscheibe
                    return (new[] { "...aaa...", ".aa...aa.", ".a.bbb.a.", "a.b...b.a", "a.b.a.b.a", "a.b...b.a", ".a.bbb.a.", ".aa...aa.", "...aaa..." }, Light);
                case Kind.Move: // Stiefel
                    return (new[] { "..aaa....", "..aaa....", "..aaa....", "..aaa....", "..aaab...", "..aaaaa..", ".aaaaaaa.", ".aaaaaaaa", ".bbbbbbbb" }, Dark);
                default:
                    return (new[] { "a" }, Color.white);
            }
        }
    }
}
