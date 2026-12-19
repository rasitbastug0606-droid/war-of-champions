using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using WarOfChampions.Core;
using WarOfChampions.Data;

namespace WarOfChampions.EditorTools
{
    /// <summary>
    /// CP-15: Neue Rassen (Elfen, Orks mit Goblins, Untote, Engel, Dämonen), weitere Gegenstände und Level 3 bis 5.
    /// Wie im Rest des Skripts: die Werte hier sind die Quelle, jeder Lauf setzt die Assets darauf.
    /// Zahlen sind Platzhalter, Balancing in Phase 7.
    /// </summary>
    public static partial class HumanContentSetup
    {
        // ---------- Weitere Gegenstände ----------

        public const string SlingPath = DataFolder + "/Item_Sling_Common.asset";
        public const string JavelinPath = DataFolder + "/Item_Javelin_Common.asset";
        public const string BucklerPath = DataFolder + "/Item_Buckler_Common.asset";
        public const string GambesonPath = DataFolder + "/Item_Gambeson_Uncommon.asset";
        public const string MacePath = DataFolder + "/Item_Mace_Uncommon.asset";
        public const string SabrePath = DataFolder + "/Item_Sabre_Rare.asset";
        public const string ElvenBowPath = DataFolder + "/Item_ElvenBow_VeryRare.asset";
        public const string WarHammerPath = DataFolder + "/Item_WarHammer_VeryRare.asset";
        public const string RepeatingCrossbowPath = DataFolder + "/Item_RepeatingCrossbow_Epic.asset";
        public const string DragonScalePath = DataFolder + "/Item_DragonScale_Legendary.asset";
        public const string RuneAxePath = DataFolder + "/Item_RuneAxe_Legendary.asset";
        public const string StarPlatePath = DataFolder + "/Item_StarPlate_Mythic.asset";
        public const string PhoenixBowPath = DataFolder + "/Item_PhoenixBow_Mythic.asset";
        public const string SunShieldPath = DataFolder + "/Item_SunShield_Legendary.asset";

        /// <summary>
        /// Ergänzt die Lücken: einhändige Fernwaffen (mit Schild nutzbar), Hammer gegen Rüstung, schneller Säbel,
        /// und je Seltenheit bis Mythisch mindestens eine Waffe und eine Rüstung.
        /// </summary>
        private static List<ItemSpec> MoreItems() => new List<ItemSpec>
        {
            new ItemSpec { Path = SlingPath, Id = "sling_common", Category = ItemCategory.Thrown, Name = "Schleuder", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Common,
                Description = "Einhändig, schnell, schwach. Reicht 5 Felder, Schild möglich.",
                Bonus = new Attributes(0, 0, 0, 1), Weapon = Ranged(5, 3, 10, twoHanded: false), Layer = "Layer_Sling", Draw = DrawSling },
            new ItemSpec { Path = JavelinPath, Id = "javelin_common", Category = ItemCategory.Thrown, Name = "Wurfspeer", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Common,
                Description = "Einhändig mit Schild: kurze Reichweite (4), aber kräftige Würfe.",
                Bonus = new Attributes(1, 0, 0, 0), Weapon = Ranged(4, 7, 15, twoHanded: false), VsMounted = 30, Layer = "Layer_Javelin", Draw = DrawJavelin },
            new ItemSpec { Path = BucklerPath, Id = "buckler_common", Category = ItemCategory.Shield, Name = "Faustschild", Slot = EquipmentSlot.Shield, Rarity = Rarity.Common,
                Description = "Klein und leicht: wenig Schutz, macht etwas geschickter.",
                Bonus = new Attributes(0, 0, 2, 2), Layer = "Layer_Buckler", Draw = DrawBuckler },
            new ItemSpec { Path = GambesonPath, Id = "gambeson_uncommon", Category = ItemCategory.LightArmor, Name = "Gambeson", Slot = EquipmentSlot.Armor, Rarity = Rarity.Uncommon,
                Description = "Gepolsterter Waffenrock: leicht, besser als Leder.",
                Bonus = new Attributes(0, 0, 5, 0), Layer = "Layer_Gambeson", Draw = DrawGambeson },
            new ItemSpec { Path = MacePath, Id = "mace_uncommon", Category = ItemCategory.Mace, Name = "Streitkolben", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Uncommon,
                Description = "Harte Treffer gegen Rüstung, etwas langsamer als ein Schwert.",
                Bonus = new Attributes(3, 0, 0, 0), Weapon = Melee(10, 12), Layer = "Layer_Mace", Draw = DrawMace },
            new ItemSpec { Path = SabrePath, Id = "sabre_rare", Category = ItemCategory.Sword, Name = "Säbel", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Rare,
                Description = "Leicht geschwungen: sehr schnell, aber schwächer gegen Rüstung.",
                Bonus = new Attributes(3, 0, 0, 3), Weapon = Melee(7, 8), Layer = "Layer_Sabre", Draw = DrawSabre },
            new ItemSpec { Path = ElvenBowPath, Id = "elven_bow_very_rare", Category = ItemCategory.Bow, Name = "Elfenbogen", Slot = EquipmentSlot.Weapon, Rarity = Rarity.VeryRare,
                Description = "So weit wie ein Langbogen, aber viel schneller.",
                Bonus = new Attributes(0, 0, 0, 7), Weapon = Ranged(8, 8, 12), Layer = "Layer_ElvenBow", Draw = DrawElvenBow },
            new ItemSpec { Path = WarHammerPath, Id = "war_hammer_very_rare", Category = ItemCategory.Mace, Name = "Kriegshammer", Slot = EquipmentSlot.Weapon, Rarity = Rarity.VeryRare,
                Description = "Zweihändig. Zertrümmert Rüstungen, langsam.",
                Bonus = new Attributes(6, 0, 0, 0), Weapon = Melee(20, 15, twoHanded: true), Layer = "Layer_WarHammer", Draw = DrawWarHammer },
            new ItemSpec { Path = RepeatingCrossbowPath, Id = "repeating_crossbow_epic", Category = ItemCategory.Crossbow, Name = "Repetierarmbrust", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Epic,
                Description = "Armbrust mit Magazin: viel schneller nachgeladen.",
                Bonus = new Attributes(0, 0, 0, 4), Weapon = Ranged(7, 12, 14), Layer = "Layer_RepeatingCrossbow", Draw = DrawRepeatingCrossbow },
            new ItemSpec { Path = RuneAxePath, Id = "rune_axe_legendary", Category = ItemCategory.Axe, Name = "Runenaxt", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Legendary,
                Description = "Legendäre Zweihandaxt mit leuchtenden Runen.",
                Bonus = new Attributes(10, 0, 0, 0), Weapon = Melee(24, 14, twoHanded: true), Layer = "Layer_RuneAxe", Draw = DrawRuneAxe },
            new ItemSpec { Path = SunShieldPath, Id = "sun_shield_legendary", Category = ItemCategory.Shield, Name = "Sonnenschild", Slot = EquipmentSlot.Shield, Rarity = Rarity.Legendary,
                Description = "Schützt wie ein Turmschild, ist aber leicht.",
                Bonus = new Attributes(0, 0, 13, 0), Layer = "Layer_SunShield", Draw = DrawSunShield },
            new ItemSpec { Path = DragonScalePath, Id = "dragon_scale_legendary", Category = ItemCategory.MediumArmor, Name = "Drachenschuppen", Slot = EquipmentSlot.Armor, Rarity = Rarity.Legendary,
                Description = "Mehr Schutz als Platte, kaum schwerer als ein Kettenhemd.",
                Bonus = new Attributes(2, 0, 18, 0), ExtraMoveTicks = 1, Layer = "Layer_DragonScale", Draw = DrawDragonScale },
            new ItemSpec { Path = StarPlatePath, Id = "star_plate_mythic", Category = ItemCategory.HeavyArmor, Name = "Sternenpanzer", Slot = EquipmentSlot.Armor, Rarity = Rarity.Mythic,
                Description = "Mythische Rüstung: höchster Schutz, fast kein Gewicht.",
                Bonus = new Attributes(3, 0, 24, 3), ExtraMoveTicks = 1, Layer = "Layer_StarPlate", Draw = DrawStarPlate },
            new ItemSpec { Path = PhoenixBowPath, Id = "phoenix_bow_mythic", Category = ItemCategory.Bow, Name = "Phönixbogen", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Mythic,
                Description = "Mythischer Bogen: größte Reichweite, schnell und stark.",
                Bonus = new Attributes(0, 0, 0, 12), Weapon = Ranged(9, 13, 12), Layer = "Layer_PhoenixBow", Draw = DrawPhoenixBow },
        };

        private static readonly Color32 Rune = new Color32(0x6E, 0xE8, 0xFF, 0xFF);
        private static readonly Color32 DragonGreen = new Color32(0x3E, 0x9A, 0x6A, 0xFF);
        private static readonly Color32 DragonDark = new Color32(0x24, 0x62, 0x44, 0xFF);
        private static readonly Color32 Padding = new Color32(0xD8, 0xC8, 0x9A, 0xFF);
        private static readonly Color32 PaddingDark = new Color32(0xA8, 0x96, 0x6A, 0xFF);

        private static Texture2D DrawSling()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 10, 13, 13, Leather);
            Set(t, 14, 14, LeatherDark);
            Set(t, 14, 15, SteelDark); // Stein
            return t;
        }

        private static Texture2D DrawJavelin()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 7, 13, 18, Wood);
            Fill(t, 13, 19, 13, 20, Steel);
            Fill(t, 5, 12, 6, 16, WoodDark); // weitere Speere auf dem Rücken
            return t;
        }

        private static Texture2D DrawBuckler()
        {
            var t = NewTexture(16, 24);
            Fill(t, 1, 9, 3, 11, SteelDark);
            Set(t, 2, 10, Gold);
            return t;
        }

        private static Texture2D DrawGambeson()
        {
            var t = NewTexture(16, 24);
            for (var y = 8; y <= 15; y++)
                for (var x = 4; x <= 11; x++)
                    Set(t, x, y, y % 2 == 0 ? Padding : PaddingDark);
            Fill(t, 4, 10, 11, 10, LeatherDark);
            Fill(t, 3, 12, 3, 15, Padding);
            Fill(t, 12, 12, 12, 15, Padding);
            return t;
        }

        private static Texture2D DrawMace()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 8, 13, 15, WoodDark);
            Fill(t, 12, 16, 14, 18, SteelDark);
            Set(t, 13, 19, Steel);
            Set(t, 11, 17, Steel);
            Set(t, 15, 17, Steel);
            return t;
        }

        private static Texture2D DrawSabre()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 11, 13, 17, Steel);
            Set(t, 14, 18, Steel);
            Set(t, 14, 19, Steel);
            Fill(t, 12, 10, 14, 10, Gold);
            Fill(t, 13, 8, 13, 9, LeatherDark);
            return t;
        }

        private static Texture2D DrawElvenBow()
        {
            var t = NewTexture(16, 24);
            Fill(t, 14, 6, 14, 19, DragonGreen);
            Set(t, 15, 9, Gold);
            Set(t, 15, 16, Gold);
            Set(t, 13, 5, White);
            Set(t, 13, 20, White);
            Fill(t, 12, 6, 12, 19, BowString);
            Fill(t, 5, 11, 6, 15, DragonDark);
            Set(t, 6, 16, White);
            return t;
        }

        private static Texture2D DrawWarHammer()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 5, 13, 19, WoodDark);
            Fill(t, 11, 18, 15, 21, SteelDark);
            Fill(t, 12, 19, 14, 20, Steel);
            return t;
        }

        private static Texture2D DrawRepeatingCrossbow()
        {
            var t = NewTexture(16, 24);
            Fill(t, 10, 11, 14, 11, WoodDark);
            Fill(t, 15, 8, 15, 14, EpicPurple);
            Fill(t, 12, 12, 13, 14, Wood);   // Magazin
            Set(t, 15, 11, Gold);
            Fill(t, 5, 12, 6, 14, Leather);
            return t;
        }

        private static Texture2D DrawRuneAxe()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 5, 13, 20, WoodDark);
            Fill(t, 14, 15, 15, 21, Steel);
            Fill(t, 11, 16, 12, 20, Steel);
            Set(t, 15, 18, Rune);
            Set(t, 11, 18, Rune);
            Set(t, 13, 18, LegendOrange);
            return t;
        }

        private static Texture2D DrawSunShield()
        {
            var t = NewTexture(16, 24);
            Fill(t, 0, 7, 3, 15, LegendOrange);
            Fill(t, 0, 7, 3, 7, Gold);
            Fill(t, 0, 15, 3, 15, Gold);
            Fill(t, 1, 10, 2, 12, White);
            return t;
        }

        private static Texture2D DrawDragonScale()
        {
            var t = NewTexture(16, 24);
            for (var y = 8; y <= 15; y++)
                for (var x = 4; x <= 11; x++)
                    Set(t, x, y, (x + (y / 2)) % 2 == 0 ? DragonGreen : DragonDark);
            Fill(t, 2, 13, 4, 15, DragonDark);
            Fill(t, 11, 13, 13, 15, DragonDark);
            Fill(t, 4, 10, 11, 10, LegendOrange);
            return t;
        }

        private static Texture2D DrawStarPlate()
        {
            var t = NewTexture(16, 24);
            Fill(t, 4, 8, 11, 15, RoyalBlue);
            Set(t, 6, 13, White);
            Set(t, 9, 11, White);
            Set(t, 7, 9, White);
            Fill(t, 4, 10, 11, 10, MythicRed);
            Fill(t, 2, 13, 4, 15, Gold);
            Fill(t, 11, 13, 13, 15, Gold);
            Fill(t, 5, 17, 10, 22, RoyalBlue);
            Fill(t, 6, 18, 9, 18, Outline);
            Fill(t, 7, 22, 8, 23, Gold);
            return t;
        }

        private static Texture2D DrawPhoenixBow()
        {
            var t = NewTexture(16, 24);
            Fill(t, 14, 5, 14, 20, MythicRed);
            Fill(t, 15, 8, 15, 17, LegendOrange);
            Set(t, 13, 4, Gold);
            Set(t, 13, 21, Gold);
            Fill(t, 12, 5, 12, 20, Gold);
            Fill(t, 5, 11, 6, 15, MythicRed);
            Set(t, 6, 16, LegendOrange);
            return t;
        }

        // ---------- Rassen ----------

        public const string ElfVariantPath = "Assets/_Project/Data/Elves/Variant_WoodElf.asset";
        public const string GoblinVariantPath = "Assets/_Project/Data/Orcs/Variant_Goblin.asset";
        public const string OrcVariantPath = "Assets/_Project/Data/Orcs/Variant_Orc.asset";
        public const string SkeletonVariantPath = "Assets/_Project/Data/Undead/Variant_Skeleton.asset";
        public const string AngelVariantPath = "Assets/_Project/Data/Angels/Variant_HeavenGuard.asset";
        public const string DemonVariantPath = "Assets/_Project/Data/Demons/Variant_HellWarrior.asset";

        /// <summary>Aussehen eines Platzhalter-Körpers (gleiche Größe und Hände wie der Mensch, damit die Ausrüstung passt).</summary>
        private sealed class Look
        {
            public Color32 Skin, Hair, Tunic, TunicDark, Pants;
            public bool Bald, PointedEars, BigEars, Tusks, Skull, Wings, Halo, Horns;
        }

        private sealed class RaceSpec
        {
            public string Folder, RaceFile, RaceId, RaceName, RaceText;
            public Attributes Base;
        }

        private sealed class VariantSpec
        {
            public string Path, Id, Name, Text, Sprite;
            public RaceDefinition Race;
            public Rarity BaseRarity;
            public int ExtraLeadership;
            public Attributes Extra; // zusätzlich zu den Stufen-Boni (nie negativ)
            public Look Look;
        }

        private static void CreateRaces()
        {
            var elf = SyncRace(new RaceSpec { Folder = "Elves", RaceFile = "Race_Elf", RaceId = "elf", RaceName = "Elf",
                RaceText = "Flink und klug, aber zerbrechlich. Hervorragende Schützen.", Base = new Attributes(8, 13, 7, 14) });
            var orc = SyncRace(new RaceSpec { Folder = "Orcs", RaceFile = "Race_Orc", RaceId = "orc", RaceName = "Ork",
                RaceText = "Grünhäute: von flinken Goblins bis zu starken Orks.", Base = new Attributes(9, 6, 8, 11) });
            var undead = SyncRace(new RaceSpec { Folder = "Undead", RaceFile = "Race_Undead", RaceId = "undead", RaceName = "Untoter",
                RaceText = "Zäh und stark, aber ungeschickt. Kennt keine Angst.", Base = new Attributes(11, 8, 9, 7) });
            var angel = SyncRace(new RaceSpec { Folder = "Angels", RaceFile = "Race_Angel", RaceId = "angel", RaceName = "Engel",
                RaceText = "Stark in allem, aber selten und teuer in der Führung.", Base = new Attributes(12, 14, 12, 12) });
            var demon = SyncRace(new RaceSpec { Folder = "Demons", RaceFile = "Race_Demon", RaceId = "demon", RaceName = "Dämon",
                RaceText = "Rohe Kraft. Selten und teuer in der Führung.", Base = new Attributes(15, 11, 10, 10) });

            SyncVariant(new VariantSpec { Path = ElfVariantPath, Id = "wood_elf", Name = "Waldelf", Race = elf, BaseRarity = Rarity.Common,
                Text = "Elf aus den tiefen Wäldern.", Sprite = "WoodElf_Field",
                Look = new Look { Skin = new Color32(0xF0, 0xD2, 0xB8, 0xFF), Hair = new Color32(0xE8, 0xD2, 0x7A, 0xFF),
                    Tunic = new Color32(0x4E, 0x9A, 0x5A, 0xFF), TunicDark = new Color32(0x2E, 0x6A, 0x3E, 0xFF), Pants = new Color32(0x5E, 0x48, 0x2E, 0xFF), PointedEars = true } });
            SyncVariant(new VariantSpec { Path = GoblinVariantPath, Id = "goblin", Name = "Goblin", Race = orc, BaseRarity = Rarity.Common,
                Text = "Klein, flink und gerissen. Am besten mit Schleuder oder Speer.", Sprite = "Goblin_Field",
                Look = new Look { Skin = new Color32(0x7A, 0xB0, 0x4A, 0xFF), Hair = new Color32(0x4E, 0x7A, 0x2E, 0xFF),
                    Tunic = new Color32(0x8A, 0x6A, 0x3A, 0xFF), TunicDark = new Color32(0x5E, 0x46, 0x26, 0xFF), Pants = new Color32(0x4A, 0x3A, 0x2A, 0xFF), Bald = true, BigEars = true } });
            SyncVariant(new VariantSpec { Path = OrcVariantPath, Id = "orc", Name = "Ork", Race = orc, BaseRarity = Rarity.Uncommon,
                Text = "Groß und stark. Gibt es erst ab Ungewöhnlich.", Sprite = "Orc_Field", Extra = new Attributes(5, 0, 4, 0),
                Look = new Look { Skin = new Color32(0x5A, 0x8A, 0x3A, 0xFF), Hair = new Color32(0x22, 0x1E, 0x1E, 0xFF),
                    Tunic = new Color32(0x8A, 0x3A, 0x3A, 0xFF), TunicDark = new Color32(0x5E, 0x26, 0x2A, 0xFF), Pants = new Color32(0x3A, 0x2E, 0x2A, 0xFF), Tusks = true } });
            SyncVariant(new VariantSpec { Path = SkeletonVariantPath, Id = "skeleton", Name = "Skelettkrieger", Race = undead, BaseRarity = Rarity.Common,
                Text = "Ein auferstandener Krieger aus Knochen.", Sprite = "Skeleton_Field",
                Look = new Look { Skin = new Color32(0xE6, 0xE0, 0xD0, 0xFF), Hair = new Color32(0xE6, 0xE0, 0xD0, 0xFF),
                    Tunic = new Color32(0x3A, 0x3A, 0x48, 0xFF), TunicDark = new Color32(0x26, 0x26, 0x32, 0xFF), Pants = new Color32(0x2E, 0x2E, 0x3A, 0xFF), Bald = true, Skull = true } });
            SyncVariant(new VariantSpec { Path = AngelVariantPath, Id = "heaven_guard", Name = "Himmelswächter", Race = angel, BaseRarity = Rarity.Uncommon, ExtraLeadership = 1,
                Text = "Ein Engel der Wacht. Kostet 1 Führung mehr.", Sprite = "HeavenGuard_Field",
                Look = new Look { Skin = new Color32(0xF4, 0xD8, 0xC0, 0xFF), Hair = Gold,
                    Tunic = new Color32(0xF4, 0xF0, 0xFF, 0xFF), TunicDark = new Color32(0xC0, 0xC4, 0xE8, 0xFF), Pants = new Color32(0x9A, 0xA0, 0xD0, 0xFF), Wings = true, Halo = true } });
            SyncVariant(new VariantSpec { Path = DemonVariantPath, Id = "hell_warrior", Name = "Höllenkrieger", Race = demon, BaseRarity = Rarity.Uncommon, ExtraLeadership = 1,
                Text = "Ein Krieger aus der Unterwelt. Kostet 1 Führung mehr.", Sprite = "HellWarrior_Field",
                Look = new Look { Skin = new Color32(0xC0, 0x48, 0x48, 0xFF), Hair = new Color32(0x22, 0x16, 0x1E, 0xFF),
                    Tunic = new Color32(0x5A, 0x2A, 0x3A, 0xFF), TunicDark = new Color32(0x3A, 0x1A, 0x28, 0xFF), Pants = new Color32(0x2A, 0x16, 0x20, 0xFF), Horns = true } });
        }

        private static RaceDefinition SyncRace(RaceSpec r)
        {
            var folder = "Assets/_Project/Data/" + r.Folder;
            Directory.CreateDirectory(folder);
            var race = LoadOrCreate<RaceDefinition>($"{folder}/{r.RaceFile}.asset", out _);
            Set(race, so =>
            {
                SetIdentity(so, r.RaceId, r.RaceName);
                so.FindProperty("description").stringValue = r.RaceText;
                SetAttributes(so.FindProperty("baseAttributes"), r.Base);
            });
            return race;
        }

        private static void SyncVariant(VariantSpec v)
        {
            var field = CreateSprite($"{ArtFolder}/{v.Sprite}.png", DrawRaceField(v.Look), new Vector2(0.5f, 0f), readable: true);
            var variant = LoadOrCreate<UnitVariantDefinition>(v.Path, out _);
            Set(variant, so =>
            {
                SetIdentity(so, v.Id, v.Name);
                so.FindProperty("description").stringValue = v.Text;
                so.FindProperty("race").objectReferenceValue = v.Race;
                so.FindProperty("baseRarity").enumValueIndex = (int)v.BaseRarity;
                so.FindProperty("fieldSprite").objectReferenceValue = field;
                so.FindProperty("extraLeadershipCost").intValue = v.ExtraLeadership;
                var tiers = so.FindProperty("tiers");
                var count = RarityUtil.Count - (int)v.BaseRarity;
                tiers.arraySize = count;
                for (var i = 0; i < count; i++)
                {
                    var rarity = (Rarity)((int)v.BaseRarity + i);
                    var b = HumanTierBonus[(int)rarity];
                    SetTier(tiers.GetArrayElementAtIndex(i), rarity, new Attributes(b, b, b, b) + v.Extra);
                }
            });
        }

        private static Texture2D DrawRaceField(Look l)
        {
            var t = NewTexture(16, 24);
            if (l.Wings)
            {
                var wing = new Color32(0xF4, 0xF0, 0xFF, 0xFF);
                Fill(t, 0, 11, 2, 19, wing);
                Fill(t, 13, 11, 15, 19, wing);
                Fill(t, 1, 9, 1, 10, wing);
                Fill(t, 14, 9, 14, 10, wing);
            }
            Fill(t, 5, 0, 6, 1, Outline);
            Fill(t, 9, 0, 10, 1, Outline);
            Fill(t, 5, 2, 6, 7, l.Pants);
            Fill(t, 9, 2, 10, 7, l.Pants);
            Fill(t, 4, 8, 11, 15, l.Tunic);
            Fill(t, 4, 8, 11, 8, l.TunicDark);
            Fill(t, 4, 10, 11, 10, Gold);
            Fill(t, 3, 9, 3, 11, l.Skin);
            Fill(t, 12, 9, 12, 11, l.Skin);
            Fill(t, 3, 12, 3, 15, l.TunicDark);
            Fill(t, 12, 12, 12, 15, l.TunicDark);
            if (l.Skull)
            {
                // Rippen statt Bauch.
                for (var y = 11; y <= 15; y += 2) Fill(t, 5, y, 10, y, l.Skin);
                Fill(t, 7, 9, 8, 15, l.Skin);
            }
            Fill(t, 5, 16, 10, 21, l.Skin);
            if (!l.Bald)
            {
                Fill(t, 5, 20, 10, 22, l.Hair);
                Fill(t, 5, 17, 5, 19, l.Hair);
                Fill(t, 10, 17, 10, 19, l.Hair);
            }
            else Fill(t, 5, 21, 10, 21, l.Hair);
            if (l.Skull)
            {
                Fill(t, 6, 18, 7, 19, Outline);
                Fill(t, 8, 18, 9, 19, Outline);
                Fill(t, 6, 16, 9, 16, Outline);
                Set(t, 7, 16, l.Skin);
                Set(t, 9, 16, l.Skin);
            }
            else
            {
                Set(t, 7, 18, Outline);
                Set(t, 9, 18, Outline);
            }
            if (l.PointedEars) { Set(t, 4, 18, l.Skin); Set(t, 11, 18, l.Skin); Set(t, 3, 19, l.Skin); Set(t, 12, 19, l.Skin); }
            if (l.BigEars) { Fill(t, 3, 18, 4, 19, l.Skin); Fill(t, 11, 18, 12, 19, l.Skin); Set(t, 7, 18, Gold); Set(t, 9, 18, Gold); }
            if (l.Tusks) { Set(t, 6, 17, White); Set(t, 9, 17, White); }
            if (l.Horns)
            {
                var horn = new Color32(0xE6, 0xD8, 0xC0, 0xFF);
                Set(t, 5, 23, horn); Set(t, 4, 22, horn);
                Set(t, 10, 23, horn); Set(t, 11, 22, horn);
                Set(t, 7, 18, LegendOrange); Set(t, 9, 18, LegendOrange);
            }
            if (l.Halo) Fill(t, 6, 23, 9, 23, Gold);
            AddOutline(t);
            t.Apply();
            return t;
        }

        // ---------- Level 3 bis 5 ----------

        public const string Level3Path = LevelFolder + "/Level_05_Elfenhain.asset";
        public const string Level4Path = LevelFolder + "/Level_02_Totenacker.asset";
        public const string Level5Path = LevelFolder + "/Level_04_Hoellentor.asset";

        private static UnitVariantDefinition Variant(string path) => AssetDatabase.LoadAssetAtPath<UnitVariantDefinition>(path);

        /// <summary>Gegner halten sich an das Start-Führungs-Limit (30).</summary>
        private static void CreateMoreLevels()
        {
            var elf = Variant(ElfVariantPath);
            var goblin = Variant(GoblinVariantPath);
            var orc = Variant(OrcVariantPath);
            var skeleton = Variant(SkeletonVariantPath);
            var demon = Variant(DemonVariantPath);

            var level3 = LoadOrCreate<LevelDefinition>(Level3Path, out _);
            Set(level3, so =>
            {
                SetIdentity(so, "level_03_elven_grove", "Elfenhain");
                so.FindProperty("description").stringValue = "Wenige Elfen vorne, dafür viele Bogenschützen mit großer Reichweite.";
                var s = so.FindProperty("squads");
                s.arraySize = 4;
                SetSquad(s.GetArrayElementAtIndex(0), "Elfenklinge", elf, Rarity.Common, 0, 6, SwordPath, BucklerPath, LeatherArmorPath);
                SetSquad(s.GetArrayElementAtIndex(1), "Elfenspeer", elf, Rarity.Uncommon, 0, 6, LongSpearPath, GambesonPath);
                SetSquad(s.GetArrayElementAtIndex(2), "Waldläufer", elf, Rarity.Common, 1, 8, LongbowPath);
                SetSquad(s.GetArrayElementAtIndex(3), "Meisterschütze", elf, Rarity.Rare, 2, 3, ElvenBowPath);
            });

            var level4 = LoadOrCreate<LevelDefinition>(Level4Path, out _);
            Set(level4, so =>
            {
                SetIdentity(so, "level_04_graveyard", "Totenacker");
                so.FindProperty("description").stringValue = "Eine Masse aus Skeletten. Langsam, aber zäh und zahlreich.";
                var s = so.FindProperty("squads");
                s.arraySize = 4;
                SetSquad(s.GetArrayElementAtIndex(0), "Knochenwache", skeleton, Rarity.Common, 0, 12, SwordPath, ShieldPath);
                SetSquad(s.GetArrayElementAtIndex(1), "Knochenspeer", skeleton, Rarity.Uncommon, 0, 6, LongSpearPath);
                SetSquad(s.GetArrayElementAtIndex(2), "Knochenhauer", skeleton, Rarity.Uncommon, 1, 6, HandAxePath);
                SetSquad(s.GetArrayElementAtIndex(3), "Grabritter", skeleton, Rarity.Rare, 1, 2, GreatAxePath, ChainmailPath);
            });

            var level5 = LoadOrCreate<LevelDefinition>(Level5Path, out _);
            Set(level5, so =>
            {
                SetIdentity(so, "level_05_hell_gate", "Höllentor");
                so.FindProperty("description").stringValue = "Goblins mit Speer und Schleuder, dahinter Orks und Dämonen mit schweren Waffen.";
                var s = so.FindProperty("squads");
                s.arraySize = 5;
                SetSquad(s.GetArrayElementAtIndex(0), "Goblinspeer", goblin, Rarity.Common, 0, 12, SpearPath, BucklerPath, GambesonPath);
                SetSquad(s.GetArrayElementAtIndex(1), "Höllenkrieger", demon, Rarity.Uncommon, 0, 3, GreatAxePath, ChainmailPath);
                SetSquad(s.GetArrayElementAtIndex(2), "Orkbrecher", orc, Rarity.Uncommon, 1, 2, WarHammerPath, ScaleArmorPath);
                SetSquad(s.GetArrayElementAtIndex(3), "Goblinschleuder", goblin, Rarity.Uncommon, 1, 8, SlingPath);
                SetSquad(s.GetArrayElementAtIndex(4), "Goblinwerfer", goblin, Rarity.Common, 2, 2, JavelinPath, BucklerPath);
            });
        }
    }
}
