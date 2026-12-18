using UnityEngine;

namespace WarOfChampions.EditorTools
{
    /// <summary>
    /// CP-14: Platzhalter-Bilder der neuen Ausrüstung (16 × 24 Pixel, gleiche Fußlinie wie die Figur).
    /// Rechte Hand bei x = 12, linke Hand bei x = 3. Höhere Seltenheit = auffälligere Farben.
    /// Echte Sprites kommen in CP-18.
    /// </summary>
    public static partial class HumanContentSetup
    {
        private static readonly Color32 SteelDark = new Color32(0x7A, 0x80, 0x98, 0xFF);
        private static readonly Color32 Bronze = new Color32(0xC0, 0x84, 0x3C, 0xFF);
        private static readonly Color32 BronzeDark = new Color32(0x8A, 0x5A, 0x28, 0xFF);
        private static readonly Color32 Horn = new Color32(0xE6, 0xD2, 0xA8, 0xFF);
        private static readonly Color32 EpicPurple = new Color32(0xB0, 0x6E, 0xF0, 0xFF);
        private static readonly Color32 EpicLight = new Color32(0xE0, 0xC4, 0xFF, 0xFF);
        private static readonly Color32 LegendOrange = new Color32(0xF2, 0xA3, 0x3C, 0xFF);
        private static readonly Color32 MythicRed = new Color32(0xF0, 0x5A, 0x6E, 0xFF);
        private static readonly Color32 White = new Color32(0xF4, 0xF0, 0xFF, 0xFF);
        private static readonly Color32 RoyalBlue = new Color32(0x3A, 0x5C, 0xC8, 0xFF);

        /// <summary>Dolch: kurze Klinge.</summary>
        private static Texture2D DrawDagger()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 11, 13, 14, Steel);
            Fill(t, 12, 10, 14, 10, SteelDark);
            Fill(t, 13, 8, 13, 9, LeatherDark);
            return t;
        }

        /// <summary>Handaxt: kurzer Stiel, Klinge nach außen.</summary>
        private static Texture2D DrawHandAxe()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 8, 13, 17, Wood);
            Fill(t, 14, 14, 15, 17, Steel);
            Set(t, 15, 13, Steel);
            Set(t, 15, 18, Steel);
            Fill(t, 12, 15, 12, 16, SteelDark);
            return t;
        }

        /// <summary>Speer: langer Schaft, der über den Kopf ragt, Eisenspitze.</summary>
        private static Texture2D DrawSpear()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 4, 13, 20, Wood);
            Fill(t, 13, 21, 13, 23, Steel);
            Set(t, 12, 21, Steel);
            Set(t, 14, 21, Steel);
            return t;
        }

        /// <summary>Hellebarde: Schaft, Axtklinge und Spitze.</summary>
        private static Texture2D DrawHalberd()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 3, 13, 21, WoodDark);
            Fill(t, 13, 22, 13, 23, Steel);
            Fill(t, 14, 17, 15, 21, Steel);
            Fill(t, 12, 19, 12, 20, SteelDark);
            Set(t, 13, 16, Gold);
            return t;
        }

        /// <summary>Streitaxt: großer Doppelkopf, zweihändig.</summary>
        private static Texture2D DrawGreatAxe()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 5, 13, 20, WoodDark);
            Fill(t, 14, 16, 15, 21, Steel);
            Fill(t, 11, 17, 12, 20, Steel);
            Set(t, 13, 18, Gold);
            return t;
        }

        /// <summary>Armbrust: waagerechter Schaft, Bogen aus Stahl vorne.</summary>
        private static Texture2D DrawCrossbow()
        {
            var t = NewTexture(16, 24);
            Fill(t, 10, 11, 14, 11, Wood);
            Fill(t, 15, 8, 15, 14, SteelDark);
            Fill(t, 14, 9, 14, 9, BowString);
            Fill(t, 14, 13, 14, 13, BowString);
            Set(t, 15, 11, Steel);
            Fill(t, 5, 12, 6, 14, Leather); // Bolzentasche
            Set(t, 5, 15, Steel);
            return t;
        }

        /// <summary>Kompositbogen: kurz, geschwungen, helles Horn mit Bronze.</summary>
        private static Texture2D DrawCompositeBow()
        {
            var t = NewTexture(16, 24);
            Fill(t, 14, 10, 14, 16, Horn);
            Set(t, 15, 9, Bronze);
            Set(t, 15, 17, Bronze);
            Set(t, 13, 9, Horn);
            Set(t, 13, 17, Horn);
            Fill(t, 12, 10, 12, 16, BowString);
            Fill(t, 5, 12, 6, 15, BronzeDark);
            Set(t, 6, 15, Gold);
            return t;
        }

        /// <summary>Ritterschwert: lange Klinge, Goldgriff, blauer Stein.</summary>
        private static Texture2D DrawKnightSword()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 11, 13, 22, White);
            Fill(t, 11, 10, 15, 10, Gold);
            Set(t, 13, 10, RoyalBlue);
            Fill(t, 13, 7, 13, 9, Gold);
            Set(t, 13, 6, RoyalBlue);
            return t;
        }

        /// <summary>Königsklinge (episch): violett leuchtende Klinge.</summary>
        private static Texture2D DrawRoyalBlade()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 11, 13, 22, EpicLight);
            Fill(t, 14, 13, 14, 21, EpicPurple);
            Fill(t, 11, 10, 15, 10, Gold);
            Set(t, 13, 10, EpicPurple);
            Fill(t, 13, 7, 13, 9, Gold);
            Set(t, 13, 23, EpicLight);
            return t;
        }

        /// <summary>Sturmbogen (legendär): großer goldener Bogen mit orangem Glühen.</summary>
        private static Texture2D DrawStormBow()
        {
            var t = NewTexture(16, 24);
            Fill(t, 14, 5, 14, 20, LegendOrange);
            Fill(t, 15, 8, 15, 17, Gold);
            Set(t, 13, 4, Gold);
            Set(t, 13, 21, Gold);
            Fill(t, 12, 5, 12, 20, White);
            Fill(t, 5, 11, 6, 15, LegendOrange);
            Set(t, 6, 16, White);
            return t;
        }

        /// <summary>Heldenspeer (mythisch): roter Schaft mit Goldringen, glühende Spitze.</summary>
        private static Texture2D DrawHeroSpear()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 4, 13, 20, MythicRed);
            Set(t, 13, 8, Gold);
            Set(t, 13, 14, Gold);
            Fill(t, 13, 21, 13, 23, White);
            Set(t, 12, 21, Gold);
            Set(t, 14, 21, Gold);
            return t;
        }

        /// <summary>Eisenschild: Stahl mit dunklem Rand und Buckel.</summary>
        private static Texture2D DrawIronShield()
        {
            var t = NewTexture(16, 24);
            Fill(t, 0, 8, 3, 14, Steel);
            Fill(t, 0, 8, 0, 14, SteelDark);
            Fill(t, 0, 8, 3, 8, SteelDark);
            Fill(t, 0, 14, 3, 14, SteelDark);
            Set(t, 2, 11, Gold);
            return t;
        }

        /// <summary>Turmschild: mannshoch, blau mit Goldkreuz.</summary>
        private static Texture2D DrawTowerShield()
        {
            var t = NewTexture(16, 24);
            Fill(t, 0, 3, 3, 18, RoyalBlue);
            Fill(t, 0, 3, 3, 3, SteelDark);
            Fill(t, 0, 18, 3, 18, SteelDark);
            Fill(t, 1, 6, 2, 15, Gold);
            Fill(t, 0, 12, 3, 12, Gold);
            return t;
        }

        /// <summary>Schuppenpanzer: Bronzeschuppen.</summary>
        private static Texture2D DrawScaleArmor()
        {
            var t = NewTexture(16, 24);
            for (var y = 8; y <= 15; y++)
                for (var x = 4; x <= 11; x++)
                    Set(t, x, y, (x + (y / 2)) % 2 == 0 ? Bronze : BronzeDark);
            Fill(t, 3, 13, 4, 15, Bronze);
            Fill(t, 11, 13, 12, 15, Bronze);
            Fill(t, 4, 10, 11, 10, LeatherDark);
            return t;
        }

        /// <summary>Plattenrüstung: glatter Stahl, große Schultern, Helm.</summary>
        private static Texture2D DrawPlateArmor()
        {
            var t = NewTexture(16, 24);
            Fill(t, 4, 8, 11, 15, Steel);
            Fill(t, 7, 9, 8, 15, White);           // Grat in der Mitte
            Fill(t, 4, 10, 11, 10, SteelDark);
            Fill(t, 2, 13, 4, 15, SteelDark);      // Schulterplatten
            Fill(t, 11, 13, 13, 15, SteelDark);
            Fill(t, 3, 9, 3, 12, Steel);           // Armschienen
            Fill(t, 12, 9, 12, 12, Steel);
            Fill(t, 5, 17, 10, 22, Steel);         // Helm
            Fill(t, 6, 18, 9, 18, Outline);        // Sehschlitz
            Fill(t, 7, 22, 8, 23, ShieldRed);      // Helmbusch
            return t;
        }

        /// <summary>Paladin-Harnisch: weiß-goldene Platte mit Umhang-Saum.</summary>
        private static Texture2D DrawPaladinArmor()
        {
            var t = NewTexture(16, 24);
            Fill(t, 4, 8, 11, 15, White);
            Fill(t, 7, 9, 8, 14, Gold);            // Goldkreuz
            Fill(t, 5, 12, 10, 12, Gold);
            Fill(t, 4, 10, 11, 10, EpicPurple);
            Fill(t, 2, 13, 4, 15, Gold);
            Fill(t, 11, 13, 13, 15, Gold);
            Fill(t, 5, 21, 10, 22, Gold);          // Stirnreif
            Set(t, 7, 22, EpicPurple);
            return t;
        }
    }
}
