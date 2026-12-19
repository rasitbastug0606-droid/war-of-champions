using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WarOfChampions.Core;
using WarOfChampions.Data;

namespace WarOfChampions.EditorTools
{
    /// <summary>
    /// CP-17 (Rasits Wünsche 19.12.2026): Waffen in Lang- und Kurzform, Zweihänder ohne Schild,
    /// Schildspeere nur 1 Feld weit, Speere stark gegen Reiter und Reittiere vom Pferd bis zum Greif.
    /// Zahlen sind Platzhalter, Balancing in Phase 7.
    /// </summary>
    public static partial class HumanContentSetup
    {
        public const string ShortSwordPath = DataFolder + "/Item_ShortSword_Common.asset";
        public const string LongSpearPath = DataFolder + "/Item_LongSpear_Common.asset";
        public const string ThrowingAxePath = DataFolder + "/Item_ThrowingAxe_Uncommon.asset";
        public const string LongAxePath = DataFolder + "/Item_LongAxe_Uncommon.asset";
        public const string LancePath = DataFolder + "/Item_Lance_Rare.asset";
        public const string PikePath = DataFolder + "/Item_Pike_VeryRare.asset";

        public const string HorsePath = DataFolder + "/Mount_Horse_Common.asset";
        public const string WargPath = DataFolder + "/Mount_Warg_Uncommon.asset";
        public const string WarhorsePath = DataFolder + "/Mount_Warhorse_Rare.asset";
        public const string SkeletonHorsePath = DataFolder + "/Mount_SkeletonHorse_Rare.asset";
        public const string UnicornPath = DataFolder + "/Mount_Unicorn_Epic.asset";
        public const string HellHorsePath = DataFolder + "/Mount_HellHorse_Legendary.asset";
        public const string PegasusPath = DataFolder + "/Mount_Pegasus_Legendary.asset";
        public const string GriffinPath = DataFolder + "/Mount_Griffin_Mythic.asset";

        private static List<ItemSpec> Cp17Items() => new List<ItemSpec>
        {
            // ---- Waffen: lang und kurz ----
            new ItemSpec { Path = ShortSwordPath, Id = "short_sword_common", Category = ItemCategory.Sword, Name = "Kurzschwert", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Common,
                Description = "Kurz und schnell, eine Hand. Ideal mit Schild.",
                Bonus = new Attributes(1, 0, 0, 1), Weapon = Melee(5, 8), Layer = "Layer_ShortSword", Draw = DrawShortSword },
            new ItemSpec { Path = LongSpearPath, Id = "long_spear_common", Category = ItemCategory.Polearm, Name = "Langspeer", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Common,
                Description = "Reicht 2 Felder: kämpft aus der zweiten Reihe. Braucht beide Hände, kein Schild. Stark gegen Reiter.",
                Bonus = new Attributes(1, 0, 0, 0), Weapon = Melee(6, 12, reach: 2, twoHanded: true), VsMounted = 75, Layer = "Layer_Spear", Draw = DrawSpear },
            new ItemSpec { Path = ThrowingAxePath, Id = "throwing_axe_uncommon", Category = ItemCategory.Thrown, Name = "Wurfaxt", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Uncommon,
                Description = "Kurze Reichweite, aber harte Würfe. Eine Hand, Schild möglich.",
                Bonus = new Attributes(2, 0, 0, 0), Weapon = Ranged(3, 9, 16, twoHanded: false), Layer = "Layer_ThrowingAxe", Draw = DrawThrowingAxe },
            new ItemSpec { Path = LongAxePath, Id = "long_axe_uncommon", Category = ItemCategory.Axe, Name = "Langaxt", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Uncommon,
                Description = "Axt an langem Stiel: reicht 2 Felder, trifft hart. Braucht beide Hände.",
                Bonus = new Attributes(3, 0, 0, 0), Weapon = Melee(12, 16, reach: 2, twoHanded: true), VsMounted = 25, Layer = "Layer_LongAxe", Draw = DrawLongAxe },
            new ItemSpec { Path = LancePath, Id = "lance_rare", Category = ItemCategory.Polearm, Name = "Reiterlanze", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Rare,
                Description = "Für Reiter: der Ansturm nach dem Laufen trifft doppelt. Eine Hand, Schild möglich.",
                Bonus = new Attributes(3, 0, 0, 0), Weapon = Melee(9, 12), VsMounted = 50, ChargeBonus = 50, Layer = "Layer_Lance", Draw = DrawLance },
            new ItemSpec { Path = PikePath, Id = "pike_very_rare", Category = ItemCategory.Polearm, Name = "Pike", Slot = EquipmentSlot.Weapon, Rarity = Rarity.VeryRare,
                Description = "Sehr langer Speer gegen Reiterei: reicht 2 Felder, doppelter Schaden gegen Reiter.",
                Bonus = new Attributes(4, 0, 2, 0), Weapon = Melee(10, 12, reach: 2, twoHanded: true), VsMounted = 100, Layer = "Layer_Pike", Draw = DrawPike },

            // ---- Reittiere (Platz „Reittier“): schneller, Ansturm, kosten 1 Führung mehr ----
            new ItemSpec { Path = HorsePath, Id = "mount_horse_common", Category = ItemCategory.Mount, Name = "Pferd", Slot = EquipmentSlot.Mount, Rarity = Rarity.Common,
                Description = "Macht die Figur zum Reiter: schneller und mit Ansturm. Vorsicht vor Speeren!",
                Bonus = new Attributes(0, 0, 2, 0), MountSpeed = 2, Layer = "Mount_Horse", Draw = () => DrawMount(HorseBrown, HorseDark, HairBlack) },
            new ItemSpec { Path = WargPath, Id = "mount_warg_uncommon", Category = ItemCategory.Mount, Name = "Warg", Slot = EquipmentSlot.Mount, Rarity = Rarity.Uncommon,
                Description = "Riesiger Wolf der Orks und Goblins. Beißt mit: mehr Stärke.",
                Bonus = new Attributes(3, 0, 1, 2), MountSpeed = 2, Layer = "Mount_Warg", Draw = () => DrawMount(WolfGrey, WolfDark, WolfDark, wolf: true) },
            new ItemSpec { Path = WarhorsePath, Id = "mount_warhorse_rare", Category = ItemCategory.Mount, Name = "Schlachtross", Slot = EquipmentSlot.Mount, Rarity = Rarity.Rare,
                Description = "Gepanzertes Ritterpferd: viel Schutz für Reiter.",
                Bonus = new Attributes(2, 0, 6, 0), MountSpeed = 2, Layer = "Mount_Warhorse", Draw = () => DrawMount(HorseDark, HairBlack, HairBlack, barding: true) },
            new ItemSpec { Path = SkeletonHorsePath, Id = "mount_skeleton_horse_rare", Category = ItemCategory.Mount, Name = "Skelettpferd", Slot = EquipmentSlot.Mount, Rarity = Rarity.Rare,
                Description = "Ein untotes Pferd aus Knochen. Ermüdet nie.",
                Bonus = new Attributes(2, 0, 4, 1), MountSpeed = 3, Layer = "Mount_SkeletonHorse", Draw = () => DrawMount(Bone, BoneDark, BoneDark, skeleton: true) },
            new ItemSpec { Path = UnicornPath, Id = "mount_unicorn_epic", Category = ItemCategory.Mount, Name = "Einhorn", Slot = EquipmentSlot.Mount, Rarity = Rarity.Epic,
                Description = "Magisches Reittier der Elfen. Macht flink und klug.",
                Bonus = new Attributes(0, 6, 2, 6), MountSpeed = 3, Layer = "Mount_Unicorn", Draw = () => DrawMount(White, EpicLight, EpicPurple, horn: true) },
            new ItemSpec { Path = HellHorsePath, Id = "mount_hell_horse_legendary", Category = ItemCategory.Mount, Name = "Höllenross", Slot = EquipmentSlot.Mount, Rarity = Rarity.Legendary,
                Description = "Flammendes Ross aus der Unterwelt. Rohe Kraft.",
                Bonus = new Attributes(8, 0, 6, 0), MountSpeed = 3, Layer = "Mount_HellHorse", Draw = () => DrawMount(HellBlack, HellRed, LegendOrange, flames: true) },
            new ItemSpec { Path = PegasusPath, Id = "mount_pegasus_legendary", Category = ItemCategory.Mount, Name = "Pegasus", Slot = EquipmentSlot.Mount, Rarity = Rarity.Legendary,
                Description = "Geflügeltes Pferd der Engel. Schnell und geschickt.",
                Bonus = new Attributes(2, 2, 4, 8), MountSpeed = 3, Layer = "Mount_Pegasus", Draw = () => DrawMount(White, Cloud, Gold, wings: true) },
            new ItemSpec { Path = GriffinPath, Id = "mount_griffin_mythic", Category = ItemCategory.Mount, Name = "Greif", Slot = EquipmentSlot.Mount, Rarity = Rarity.Mythic,
                Description = "Halb Adler, halb Löwe. Das stärkste Reittier.",
                Bonus = new Attributes(10, 0, 8, 6), MountSpeed = 3, Layer = "Mount_Griffin", Draw = () => DrawMount(GriffinGold, GriffinBrown, White, wings: true, beak: true) },
        };

        // ---------- Bilder ----------

        private static readonly Color32 HorseBrown = new Color32(0x8E, 0x5A, 0x34, 0xFF);
        private static readonly Color32 HorseDark = new Color32(0x5E, 0x3A, 0x22, 0xFF);
        private static readonly Color32 HairBlack = new Color32(0x2A, 0x22, 0x22, 0xFF);
        private static readonly Color32 WolfGrey = new Color32(0x8A, 0x8C, 0x96, 0xFF);
        private static readonly Color32 WolfDark = new Color32(0x56, 0x58, 0x64, 0xFF);
        private static readonly Color32 Bone = new Color32(0xE6, 0xE0, 0xD0, 0xFF);
        private static readonly Color32 BoneDark = new Color32(0x9A, 0x94, 0x86, 0xFF);
        private static readonly Color32 HellBlack = new Color32(0x3A, 0x1E, 0x26, 0xFF);
        private static readonly Color32 HellRed = new Color32(0xC0, 0x3A, 0x2E, 0xFF);
        private static readonly Color32 Cloud = new Color32(0xC8, 0xD8, 0xF4, 0xFF);
        private static readonly Color32 GriffinGold = new Color32(0xD8, 0xA8, 0x4A, 0xFF);
        private static readonly Color32 GriffinBrown = new Color32(0x8A, 0x5E, 0x2E, 0xFF);

        /// <summary>
        /// Reittier, 16 × 16 Pixel, Kopf nach rechts (zum Gegner). Der Reiter wird beim Zusammensetzen
        /// um MountLift Pixel angehoben und sitzt auf dem Rücken (y 7 bis 11).
        /// </summary>
        private static Texture2D DrawMount(Color32 coat, Color32 dark, Color32 mane,
            bool wolf = false, bool barding = false, bool skeleton = false, bool horn = false, bool flames = false, bool wings = false, bool beak = false)
        {
            var t = NewTexture(16, 16);
            // Beine
            Fill(t, 3, 0, 3, 5, dark); Fill(t, 5, 0, 5, 5, coat);
            Fill(t, 10, 0, 10, 5, dark); Fill(t, 12, 0, 12, 5, coat);
            // Körper
            Fill(t, 2, 6, 13, 10, coat);
            Fill(t, 2, 6, 13, 6, dark);
            // Hals und Kopf
            Fill(t, 12, 9, 13, 12, coat);
            Fill(t, 13, 12, 15, 14, coat);
            Set(t, 14, 13, Outline);       // Auge
            Fill(t, 11, 11, 11, 13, mane);  // Mähne
            // Schweif
            Fill(t, 0, 7, 1, 10, mane);
            if (wolf) { Set(t, 14, 15, dark); Set(t, 12, 15, dark); Fill(t, 15, 12, 15, 12, White); }
            if (barding) { Fill(t, 2, 7, 13, 9, SteelDark); Fill(t, 4, 8, 11, 8, ShieldRed); Fill(t, 13, 12, 14, 14, SteelDark); }
            if (skeleton) { for (var x = 3; x <= 12; x += 2) Set(t, x, 8, BoneDark); Set(t, 14, 13, MythicRed); }
            if (horn) { Set(t, 15, 15, Gold); Set(t, 14, 15, Gold); }
            if (flames) { Fill(t, 0, 7, 1, 11, LegendOrange); Fill(t, 11, 11, 11, 14, LegendOrange); Set(t, 3, 0, LegendOrange); Set(t, 12, 0, LegendOrange); Set(t, 14, 13, Gold); }
            if (wings) { Fill(t, 4, 11, 8, 12, mane); Fill(t, 3, 13, 6, 13, mane); Set(t, 2, 14, mane); }
            if (beak) { Set(t, 15, 12, Gold); Set(t, 15, 13, Gold); Fill(t, 13, 14, 14, 15, White); }
            return t;
        }

        private static Texture2D DrawShortSword()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 11, 13, 15, Steel);
            Fill(t, 12, 10, 14, 10, SteelDark);
            Fill(t, 13, 8, 13, 9, Wood);
            return t;
        }

        /// <summary>Kurzspeer: kurzer Schaft, reicht nicht über den Kopf.</summary>
        private static Texture2D DrawShortSpear()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 6, 13, 16, Wood);
            Fill(t, 13, 17, 13, 18, Steel);
            Set(t, 12, 17, Steel);
            Set(t, 14, 17, Steel);
            return t;
        }

        private static Texture2D DrawThrowingAxe()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 8, 13, 14, Wood);
            Fill(t, 14, 12, 15, 15, Steel);
            Fill(t, 5, 12, 5, 15, WoodDark); // zweite Axt am Gürtel
            Set(t, 4, 15, SteelDark);
            return t;
        }

        private static Texture2D DrawLongAxe()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 3, 13, 21, WoodDark);
            Fill(t, 14, 17, 15, 22, Steel);
            Set(t, 12, 20, SteelDark);
            return t;
        }

        private static Texture2D DrawLance()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 8, 13, 23, White);
            Fill(t, 13, 14, 13, 16, ShieldRed);
            Fill(t, 12, 8, 14, 9, SteelDark); // Handschutz
            return t;
        }

        private static Texture2D DrawPike()
        {
            var t = NewTexture(16, 24);
            Fill(t, 14, 1, 14, 21, Wood);
            Fill(t, 14, 22, 14, 23, Steel);
            Set(t, 13, 22, Steel);
            Set(t, 15, 22, Steel);
            return t;
        }

        // ---------- Level 6 und 7: Reiter ----------

        public const string Level6Path = LevelFolder + "/Level_07_Reitersturm.asset";
        public const string Level7Path = LevelFolder + "/Level_08_WildeJagd.asset";

        /// <summary>Gegner halten sich an das Start-Führungs-Limit (30). Reiter kosten 1 Führung mehr.</summary>
        private static void CreateCp17Levels()
        {
            var human = Variant(VariantPath);
            var skeleton = Variant(SkeletonVariantPath);
            var demon = Variant(DemonVariantPath);

            var level6 = LoadOrCreate<LevelDefinition>(Level6Path, out _);
            Set(level6, so =>
            {
                SetIdentity(so, "level_06_cavalry_charge", "Reitersturm");
                so.FindProperty("description").stringValue = "Ritter auf Pferden stürmen heran. Speere und Piken halten sie auf!";
                var s = so.FindProperty("squads");
                s.arraySize = 3;
                SetSquad(s.GetArrayElementAtIndex(0), "Ritter", human, Rarity.Rare, 0, 4, LancePath, IronShieldPath, ScaleArmorPath, WarhorsePath);
                SetSquad(s.GetArrayElementAtIndex(1), "Reiter", human, Rarity.Uncommon, 0, 6, SabrePath, IronShieldPath, ChainmailPath, HorsePath);
                SetSquad(s.GetArrayElementAtIndex(2), "Bogenschützen", human, Rarity.Common, 1, 6, BowPath, LeatherArmorPath);
            });

            var level7 = LoadOrCreate<LevelDefinition>(Level7Path, out _);
            Set(level7, so =>
            {
                SetIdentity(so, "level_07_wild_hunt", "Wilde Jagd");
                so.FindProperty("description").stringValue = "Skelettreiter und Höllenreiter, dahinter Knochen mit Langspeeren. Untote und Dämonen im Schattenpakt.";
                var s = so.FindProperty("squads");
                s.arraySize = 3;
                SetSquad(s.GetArrayElementAtIndex(0), "Höllenreiter", demon, Rarity.Uncommon, 0, 4, GreatAxePath, ScaleArmorPath, HellHorsePath);
                SetSquad(s.GetArrayElementAtIndex(1), "Skelettreiter", skeleton, Rarity.Uncommon, 0, 7, SabrePath, IronShieldPath, ChainmailPath, SkeletonHorsePath);
                SetSquad(s.GetArrayElementAtIndex(2), "Knochenspeer", skeleton, Rarity.Common, 1, 4, LongSpearPath, GambesonPath);
            });
        }
    }
}
