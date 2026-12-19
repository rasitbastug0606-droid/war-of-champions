using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using WarOfChampions.Core;
using WarOfChampions.Data;

namespace WarOfChampions.EditorTools
{
    /// <summary>
    /// CP-04/CP-10/CP-14: legt die Menschen-Inhalte an und hält sie aktuell: Rasse, Standardmensch in allen
    /// 7 Seltenheiten, alle Gegenstände, Startarmee mit Inhalts-Paketen, Level. Zeichnet einfache Platzhalter-Sprites.
    /// Die Werte in diesem Skript sind die Quelle: bei jedem Lauf werden Varianten, Gegenstände, Pakete und Level
    /// auf diese Werte gesetzt (Bilder werden nur neu gezeichnet, wenn sie fehlen).
    /// Menü: War of Champions > Menschen-Inhalte anlegen.
    /// </summary>
    public static partial class HumanContentSetup
    {
        public const string DataFolder = "Assets/_Project/Data/Humans";
        public const string ArtFolder = "Assets/_Project/Art/Placeholder";

        public const string RacePath = DataFolder + "/Race_Human.asset";
        public const string VariantPath = DataFolder + "/Variant_StandardHuman.asset";
        public const string SwordPath = DataFolder + "/Item_Sword_Common.asset";
        public const string ShieldPath = DataFolder + "/Item_Shield_Common.asset";
        public const string BowPath = DataFolder + "/Item_Bow_Common.asset";
        public const string RulesFolder = "Assets/_Project/Data/Rules";
        public const string LeadershipRulesPath = RulesFolder + "/Rules_Leadership.asset";
        public const string StartingArmyPath = RulesFolder + "/StartingArmy.asset";
        public const string LevelFolder = "Assets/_Project/Data/Levels";
        public const string Level1Path = LevelFolder + "/Level_01_Grenzposten.asset";
        public const string Level2Path = LevelFolder + "/Level_06_Speerwall.asset";

        private const string FieldSpritePath = ArtFolder + "/Human_Field.png";
        private const string PortraitPath = ArtFolder + "/Human_Portrait.png";
        public const string LongswordPath = DataFolder + "/Item_Longsword_Uncommon.asset";
        public const string LongbowPath = DataFolder + "/Item_Longbow_Uncommon.asset";
        public const string LeatherArmorPath = DataFolder + "/Item_LeatherArmor_Common.asset";
        public const string ChainmailPath = DataFolder + "/Item_Chainmail_Uncommon.asset";

        // CP-14: neue Gegenstände.
        public const string DaggerPath = DataFolder + "/Item_Dagger_Common.asset";
        public const string HandAxePath = DataFolder + "/Item_HandAxe_Common.asset";
        public const string SpearPath = DataFolder + "/Item_Spear_Common.asset";
        public const string CrossbowPath = DataFolder + "/Item_Crossbow_Uncommon.asset";
        public const string IronShieldPath = DataFolder + "/Item_IronShield_Uncommon.asset";
        public const string HalberdPath = DataFolder + "/Item_Halberd_Rare.asset";
        public const string GreatAxePath = DataFolder + "/Item_GreatAxe_Rare.asset";
        public const string CompositeBowPath = DataFolder + "/Item_CompositeBow_Rare.asset";
        public const string TowerShieldPath = DataFolder + "/Item_TowerShield_Rare.asset";
        public const string ScaleArmorPath = DataFolder + "/Item_ScaleArmor_Rare.asset";
        public const string KnightSwordPath = DataFolder + "/Item_KnightSword_VeryRare.asset";
        public const string PlateArmorPath = DataFolder + "/Item_PlateArmor_VeryRare.asset";
        public const string RoyalBladePath = DataFolder + "/Item_RoyalBlade_Epic.asset";
        public const string PaladinArmorPath = DataFolder + "/Item_PaladinArmor_Epic.asset";
        public const string StormBowPath = DataFolder + "/Item_StormBow_Legendary.asset";
        public const string HeroSpearPath = DataFolder + "/Item_HeroSpear_Mythic.asset";

        // Schichten für den sichtbaren Wechsel (CP-10): gleiche Größe und Fußlinie wie das Feld-Sprite.
        public const string LayerFolder = ArtFolder + "/Layers";

        /// <summary>Ein Gegenstand, wie er in den Spieldaten stehen soll.</summary>
        private sealed class ItemSpec
        {
            public string Path, Id, Name, Description, Layer;
            public EquipmentSlot Slot;
            public Rarity Rarity;
            public ItemCategory Category;
            public Attributes Bonus;
            public WeaponStats Weapon = new WeaponStats { range = 1 };
            public int ExtraMoveTicks;
            /// <summary>CP-17: Bonus gegen Reiter (%), Ansturm-Bonus (%), Tempo eines Reittiers.</summary>
            public int VsMounted, ChargeBonus, MountSpeed;
            public System.Func<Texture2D> Draw;
        }

        /// <summary>
        /// CP-16 (Claudes Konzept): kritische Treffer je Waffentyp (Chance %, Schaden %). Leichte, präzise Waffen
        /// treffen öfter kritisch, schwere Waffen seltener, dafür härter. Armbrust: selten, aber doppelt.
        /// </summary>
        public static (int chance, int damage) CritFor(ItemCategory category)
        {
            switch (category)
            {
                case ItemCategory.Dagger: return (25, 200);
                case ItemCategory.Sword: return (12, 150);
                case ItemCategory.Axe: return (10, 175);
                case ItemCategory.Mace: return (5, 150);
                case ItemCategory.Polearm: return (8, 150);
                case ItemCategory.Bow: return (15, 150);
                case ItemCategory.Crossbow: return (20, 200);
                case ItemCategory.Thrown: return (10, 150);
                default: return (0, 0);
            }
        }

        private static WeaponStats Melee(int damage, int ticks, int reach = 1, bool twoHanded = false) =>
            new WeaponStats { attackKind = AttackKind.Melee, range = reach, baseDamage = damage, attackTicks = ticks, twoHanded = twoHanded, damageElement = Element.Physical };

        private static WeaponStats Ranged(int range, int damage, int ticks, bool twoHanded = true) =>
            new WeaponStats { attackKind = AttackKind.Ranged, range = range, baseDamage = damage, attackTicks = ticks, twoHanded = twoHanded, damageElement = Element.Physical };

        /// <summary>
        /// Alle Gegenstände der Menschen. Gedanke dahinter (Platzhalter-Zahlen, Balancing in Phase 7):
        /// leichte Waffen schlagen oft, aber schwach (Rüstung bremst sie stark), schwere Waffen selten, aber hart.
        /// Stangenwaffen reichen 2 Felder. Bögen: kurz = schneller, lang = weiter. Armbrust = langsam, sehr hart.
        /// Schwere Rüstung und große Schilde schützen viel, machen aber langsamer.
        /// </summary>
        private static List<ItemSpec> Items() => new List<ItemSpec>
        {
            // ---- Waffen ----
            new ItemSpec { Path = DaggerPath, Id = "dagger_common", Category = ItemCategory.Dagger, Name = "Dolch", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Common,
                Description = "Schnell, aber schwach. Gegen schwere Rüstung kaum wirksam.",
                Bonus = new Attributes(0, 0, 0, 3), Weapon = Melee(3, 6), Layer = "Layer_Dagger", Draw = DrawDagger },
            new ItemSpec { Path = SwordPath, Id = "sword_common", Category = ItemCategory.Sword, Name = "Schwert", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Common,
                Description = "Ausgewogen. Passt zu einem Schild.",
                Bonus = new Attributes(2, 0, 0, 0), Weapon = Melee(6, 10), Layer = "Layer_Sword", Draw = DrawSword },
            new ItemSpec { Path = HandAxePath, Id = "hand_axe_common", Category = ItemCategory.Axe, Name = "Kurzaxt", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Common,
                Description = "Langsamer als ein Schwert, aber härtere Treffer. Gut gegen Rüstung.",
                Bonus = new Attributes(2, 0, 0, 0), Weapon = Melee(9, 13), Layer = "Layer_HandAxe", Draw = DrawHandAxe },
            new ItemSpec { Path = SpearPath, Id = "spear_common", Category = ItemCategory.Polearm, Name = "Kurzspeer", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Common,
                Description = "Kurzer Speer für eine Hand: mit Schild nutzbar, reicht aber nur 1 Feld. Stark gegen Reiter.",
                Bonus = new Attributes(1, 0, 0, 0), Weapon = Melee(6, 10), VsMounted = 50, Layer = "Layer_ShortSpear", Draw = DrawShortSpear },
            new ItemSpec { Path = BowPath, Id = "bow_common", Category = ItemCategory.Bow, Name = "Kurzbogen", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Common,
                Description = "Schießt schneller als ein Langbogen, aber nicht so weit.",
                Bonus = new Attributes(0, 0, 0, 2), Weapon = Ranged(6, 5, 13), Layer = "Layer_Bow", Draw = DrawBow },
            new ItemSpec { Path = LongswordPath, Id = "longsword_uncommon", Category = ItemCategory.Sword, Name = "Langschwert", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Uncommon,
                Description = "Zweihändig: viel mehr Schaden als das Schwert, aber kein Schild.",
                Bonus = new Attributes(4, 0, 0, 0), Weapon = Melee(12, 12, twoHanded: true), Layer = "Layer_Longsword", Draw = DrawLongsword },
            new ItemSpec { Path = LongbowPath, Id = "longbow_uncommon", Category = ItemCategory.Bow, Name = "Langbogen", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Uncommon,
                Description = "Größte Reichweite der einfachen Bögen, braucht aber länger pro Schuss.",
                Bonus = new Attributes(0, 0, 0, 4), Weapon = Ranged(8, 6, 17), Layer = "Layer_Longbow", Draw = DrawLongbow },
            new ItemSpec { Path = CrossbowPath, Id = "crossbow_uncommon", Category = ItemCategory.Crossbow, Name = "Armbrust", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Uncommon,
                Description = "Sehr harter Schuss, aber langes Nachladen. Gut gegen gepanzerte Gegner.",
                Bonus = new Attributes(0, 0, 0, 1), Weapon = Ranged(7, 14, 25), Layer = "Layer_Crossbow", Draw = DrawCrossbow },
            new ItemSpec { Path = HalberdPath, Id = "halberd_rare", Category = ItemCategory.Polearm, Name = "Hellebarde", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Rare,
                Description = "Stangenwaffe mit Axtklinge: reicht 2 Felder, trifft hart. Braucht beide Hände.",
                Bonus = new Attributes(4, 0, 0, 0), Weapon = Melee(11, 14, reach: 2, twoHanded: true), VsMounted = 75, Layer = "Layer_Halberd", Draw = DrawHalberd },
            new ItemSpec { Path = GreatAxePath, Id = "great_axe_rare", Category = ItemCategory.Axe, Name = "Streitaxt", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Rare,
                Description = "Riesige zweihändige Axt. Langsam, aber jeder Treffer sitzt.",
                Bonus = new Attributes(5, 0, 0, 0), Weapon = Melee(18, 16, twoHanded: true), Layer = "Layer_GreatAxe", Draw = DrawGreatAxe },
            new ItemSpec { Path = CompositeBowPath, Id = "composite_bow_rare", Category = ItemCategory.Bow, Name = "Kompositbogen", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Rare,
                Description = "Aus Horn und Holz: kurz wie ein Kurzbogen, fast so weit wie ein Langbogen.",
                Bonus = new Attributes(0, 0, 0, 5), Weapon = Ranged(7, 7, 13), Layer = "Layer_CompositeBow", Draw = DrawCompositeBow },
            new ItemSpec { Path = KnightSwordPath, Id = "knight_sword_very_rare", Category = ItemCategory.Sword, Name = "Ritterschwert", Slot = EquipmentSlot.Weapon, Rarity = Rarity.VeryRare,
                Description = "Fein geschmiedet. Starker Schaden, dazu etwas Schutz.",
                Bonus = new Attributes(6, 0, 2, 0), Weapon = Melee(10, 10), Layer = "Layer_KnightSword", Draw = DrawKnightSword },
            new ItemSpec { Path = RoyalBladePath, Id = "royal_blade_epic", Category = ItemCategory.Sword, Name = "Königsklinge", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Epic,
                Description = "Die Klinge der Königsgarde. Schnell und stark.",
                Bonus = new Attributes(8, 0, 2, 0), Weapon = Melee(13, 9), Layer = "Layer_RoyalBlade", Draw = DrawRoyalBlade },
            new ItemSpec { Path = StormBowPath, Id = "storm_bow_legendary", Category = ItemCategory.Bow, Name = "Sturmbogen", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Legendary,
                Description = "Legendärer Bogen mit der größten Reichweite.",
                Bonus = new Attributes(0, 0, 0, 10), Weapon = Ranged(9, 10, 14), Layer = "Layer_StormBow", Draw = DrawStormBow },
            new ItemSpec { Path = HeroSpearPath, Id = "hero_spear_mythic", Category = ItemCategory.Polearm, Name = "Heldenspeer", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Mythic,
                Description = "Mythischer Langspeer: reicht 2 Felder, zweihändig. Durchbohrt jeden Reiter.",
                Bonus = new Attributes(10, 0, 5, 0), Weapon = Melee(17, 11, reach: 2, twoHanded: true), VsMounted = 100, Layer = "Layer_HeroSpear", Draw = DrawHeroSpear },

            // ---- Schilde ----
            new ItemSpec { Path = ShieldPath, Id = "shield_common", Category = ItemCategory.Shield, Name = "Holzschild", Slot = EquipmentSlot.Shield, Rarity = Rarity.Common,
                Description = "Leicht. Hält etwas Schaden ab.",
                Bonus = new Attributes(0, 0, 4, 0), Layer = "Layer_Shield", Draw = DrawShield },
            new ItemSpec { Path = IronShieldPath, Id = "iron_shield_uncommon", Category = ItemCategory.Shield, Name = "Eisenschild", Slot = EquipmentSlot.Shield, Rarity = Rarity.Uncommon,
                Description = "Mehr Schutz als Holz, noch nicht hinderlich.",
                Bonus = new Attributes(0, 0, 7, 0), Layer = "Layer_IronShield", Draw = DrawIronShield },
            new ItemSpec { Path = TowerShieldPath, Id = "tower_shield_rare", Category = ItemCategory.Shield, Name = "Turmschild", Slot = EquipmentSlot.Shield, Rarity = Rarity.Rare,
                Description = "Mannshoch: sehr viel Schutz, aber schwer und langsam.",
                Bonus = new Attributes(0, 0, 12, 0), ExtraMoveTicks = 2, Layer = "Layer_TowerShield", Draw = DrawTowerShield },

            // ---- Rüstungen: leicht, mittel, schwer ----
            new ItemSpec { Path = LeatherArmorPath, Id = "leather_armor_common", Category = ItemCategory.LightArmor, Name = "Lederrüstung", Slot = EquipmentSlot.Armor, Rarity = Rarity.Common,
                Description = "Leicht: etwas Schutz, kein Tempoverlust.",
                Bonus = new Attributes(0, 0, 3, 0), Layer = "Layer_LeatherArmor", Draw = DrawLeatherArmor },
            new ItemSpec { Path = ChainmailPath, Id = "chainmail_uncommon", Category = ItemCategory.MediumArmor, Name = "Kettenhemd", Slot = EquipmentSlot.Armor, Rarity = Rarity.Uncommon,
                Description = "Mittel: guter Schutz, etwas langsamer.",
                Bonus = new Attributes(0, 0, 6, 0), ExtraMoveTicks = 1, Layer = "Layer_Chainmail", Draw = DrawChainmail },
            new ItemSpec { Path = ScaleArmorPath, Id = "scale_armor_rare", Category = ItemCategory.MediumArmor, Name = "Schuppenpanzer", Slot = EquipmentSlot.Armor, Rarity = Rarity.Rare,
                Description = "Mittel: mehr Schutz als das Kettenhemd, gleich schwer.",
                Bonus = new Attributes(0, 0, 9, 0), ExtraMoveTicks = 1, Layer = "Layer_ScaleArmor", Draw = DrawScaleArmor },
            new ItemSpec { Path = PlateArmorPath, Id = "plate_armor_very_rare", Category = ItemCategory.HeavyArmor, Name = "Plattenrüstung", Slot = EquipmentSlot.Armor, Rarity = Rarity.VeryRare,
                Description = "Schwer: sehr viel Schutz, aber deutlich langsamer.",
                Bonus = new Attributes(0, 0, 13, 0), ExtraMoveTicks = 3, Layer = "Layer_PlateArmor", Draw = DrawPlateArmor },
            new ItemSpec { Path = PaladinArmorPath, Id = "paladin_armor_epic", Category = ItemCategory.HeavyArmor, Name = "Paladin-Harnisch", Slot = EquipmentSlot.Armor, Rarity = Rarity.Epic,
                Description = "Meisterarbeit: schützt mehr als Platte und ist leichter.",
                Bonus = new Attributes(3, 0, 15, 0), ExtraMoveTicks = 2, Layer = "Layer_PaladinArmor", Draw = DrawPaladinArmor },
        };

        /// <summary>
        /// Bonus der Menschen je Seltenheit auf alle vier Attribute. Steigt fair und immer schneller,
        /// eine höhere Seltenheit ist immer stärker. Platzhalter, Balancing in Phase 7.
        /// </summary>
        public static readonly int[] HumanTierBonus = { 0, 2, 4, 7, 10, 14, 19 };

        private static readonly Color32 Leather = new Color32(0x8A, 0x55, 0x30, 0xFF);
        private static readonly Color32 LeatherDark = new Color32(0x5E, 0x38, 0x22, 0xFF);
        private static readonly Color32 Chain = new Color32(0xA4, 0xAC, 0xC4, 0xFF);
        private static readonly Color32 ChainDark = new Color32(0x6E, 0x74, 0x92, 0xFF);
        private static readonly Color32 Turquoise = new Color32(0x4C, 0xD6, 0xC8, 0xFF);
        private static readonly Color32 WoodDark = new Color32(0x6A, 0x3E, 0x22, 0xFF);

        private static readonly Color32 Steel = new Color32(0xC8, 0xD0, 0xE0, 0xFF);
        private static readonly Color32 Wood = new Color32(0x9A, 0x62, 0x34, 0xFF);
        private static readonly Color32 BowString = new Color32(0xE8, 0xE0, 0xC8, 0xFF);
        private static readonly Color32 ShieldRed = new Color32(0xB2, 0x3A, 0x48, 0xFF);

        // Eclipse-Court-Palette (Platzhalter).
        private static readonly Color32 Outline = new Color32(0x1B, 0x16, 0x2A, 0xFF);
        private static readonly Color32 Skin = new Color32(0xE8, 0xB7, 0x96, 0xFF);
        private static readonly Color32 Hair = new Color32(0x6B, 0x45, 0x2E, 0xFF);
        private static readonly Color32 Tunic = new Color32(0x7C, 0x83, 0xD6, 0xFF);
        private static readonly Color32 TunicDark = new Color32(0x56, 0x4E, 0xA6, 0xFF);
        private static readonly Color32 Gold = new Color32(0xF2, 0xC9, 0x4C, 0xFF);
        private static readonly Color32 Pants = new Color32(0x3E, 0x35, 0x5C, 0xFF);
        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        [MenuItem("War of Champions/Menschen-Inhalte anlegen")]
        public static void Run()
        {
            Directory.CreateDirectory(DataFolder);
            Directory.CreateDirectory(ArtFolder);
            Directory.CreateDirectory(RulesFolder);
            Directory.CreateDirectory(LevelFolder);

            var rules = LoadOrCreate<LeadershipRulesDefinition>(LeadershipRulesPath, out var rulesIsNew);
            if (rulesIsNew) Set(rules, so => SetIdentity(so, "leadership", "Führung"));

            Directory.CreateDirectory(LayerFolder);
            var field = CreateSprite(FieldSpritePath, DrawField(), new Vector2(0.5f, 0f), readable: true);
            var portrait = CreateSprite(PortraitPath, DrawPortrait(), new Vector2(0.5f, 0.5f));

            var race = LoadOrCreate<RaceDefinition>(RacePath, out var raceIsNew);
            if (raceIsNew)
            {
                Set(race, so =>
                {
                    SetIdentity(so, "human", "Mensch");
                    so.FindProperty("description").stringValue =
                        "Vielseitige Rasse ohne Stärken oder Schwächen. Die Rolle entsteht durch die Ausrüstung.";
                    SetAttributes(so.FindProperty("baseAttributes"), new Attributes(10, 10, 10, 10));
                });
            }

            var variant = LoadOrCreate<UnitVariantDefinition>(VariantPath, out _);
            Set(variant, so =>
            {
                SetIdentity(so, "standard_human", "Standardmensch");
                so.FindProperty("description").stringValue = "Der gewöhnliche Mensch aus dem Kernland.";
                so.FindProperty("race").objectReferenceValue = race;
                so.FindProperty("baseRarity").enumValueIndex = (int)Rarity.Common;
                so.FindProperty("portrait").objectReferenceValue = portrait;
                so.FindProperty("fieldSprite").objectReferenceValue = field;
                // CP-14: alle 7 Seltenheiten.
                var tiers = so.FindProperty("tiers");
                tiers.arraySize = RarityUtil.Count;
                for (var i = 0; i < RarityUtil.Count; i++)
                {
                    var b = HumanTierBonus[i];
                    SetTier(tiers.GetArrayElementAtIndex(i), (Rarity)i, new Attributes(b, b, b, b));
                }
            });

            var body = DrawField();
            foreach (var spec in System.Linq.Enumerable.Concat(System.Linq.Enumerable.Concat(Items(), MoreItems()), Cp17Items()))
            {
                // Reittiere haben eine eigene Bildgröße (16 × 16), daher ohne Körper-Vergleich beim Umriss.
                var layer = CreateLayer($"{LayerFolder}/{spec.Layer}.png", spec.Draw(), spec.Slot == EquipmentSlot.Mount ? null : body);
                SyncItem(spec, layer);
            }
            Object.DestroyImmediate(body);
            ApplyRaceFits(); // CP-18

            CreateStartingArmy(variant);
            MoveLevelFiles(); // CP-18: neue Reihenfolge, leicht → schwer
            CreateLevels(variant);
            CreateRaces();
            CreateMoreLevels();
            CreateCp17Levels();
            CreateCp18Levels();
            CreateSynergies(); // CP-19
            CreateItemSets(); // CP-23

            AssetDatabase.SaveAssets();
            Debug.Log("[HumanContentSetup] Fertig.");
        }

        private static ItemDefinition Item(string path) => AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);

        /// <summary>
        /// CP-11: Startarmee (nur beim ersten Anlegen, bewusst ohne Rüstung).
        /// CP-14: Inhalts-Pakete werden immer aktualisiert; bestehende Spielstände bekommen jedes Paket einmal.
        /// </summary>
        private static void CreateStartingArmy(UnitVariantDefinition variant)
        {
            var army = LoadOrCreate<StartingArmyDefinition>(StartingArmyPath, out var isNew);
            Set(army, so =>
            {
                if (isNew)
                {
                    SetIdentity(so, "starting_army", "Startarmee");
                    var units = so.FindProperty("units");
                    units.arraySize = 3;
                    SetUnits(units.GetArrayElementAtIndex(0), variant, Rarity.Common, 12, Item(SwordPath), Item(ShieldPath));
                    SetUnits(units.GetArrayElementAtIndex(1), variant, Rarity.Common, 12, Item(BowPath));
                    SetUnits(units.GetArrayElementAtIndex(2), variant, Rarity.Uncommon, 2);
                    SetStock(so.FindProperty("inventory"), new (string, int)[]
                    {
                        (LeatherArmorPath, 8), (ChainmailPath, 3), (LongswordPath, 2), (LongbowPath, 2),
                        (SwordPath, 2), (BowPath, 2), (ShieldPath, 4),
                    });
                }

                var updates = so.FindProperty("updates");
                updates.arraySize = 1;
                var u = updates.GetArrayElementAtIndex(0);
                u.FindPropertyRelative("version").intValue = 1;
                u.FindPropertyRelative("note").stringValue = "CP-14: Menschen in allen Seltenheiten und neue Ausrüstung zum Testen.";
                var gift = u.FindPropertyRelative("units");
                var giftUnits = new (Rarity rarity, int count)[]
                {
                    (Rarity.Common, 6), (Rarity.Rare, 2), (Rarity.VeryRare, 1), (Rarity.Epic, 1), (Rarity.Legendary, 1), (Rarity.Mythic, 1),
                };
                gift.arraySize = giftUnits.Length;
                for (var i = 0; i < giftUnits.Length; i++)
                    SetUnits(gift.GetArrayElementAtIndex(i), variant, giftUnits[i].rarity, giftUnits[i].count);
                SetStock(u.FindPropertyRelative("inventory"), new (string, int)[]
                {
                    (SpearPath, 6), (DaggerPath, 3), (HandAxePath, 3), (CrossbowPath, 3), (IronShieldPath, 4),
                    (HalberdPath, 2), (GreatAxePath, 1), (CompositeBowPath, 2), (TowerShieldPath, 2), (ScaleArmorPath, 3),
                    (KnightSwordPath, 1), (PlateArmorPath, 2), (RoyalBladePath, 1), (PaladinArmorPath, 1),
                    (StormBowPath, 1), (HeroSpearPath, 1),
                });
            });
        }

        /// <summary>
        /// CP-14: Zwei Level. Gegner halten sich an dasselbe Führungs-Limit wie der Spieler am Start (20).
        /// Level 1 = bisheriger Prototyp-Gegner. Level 2 = Speerwall: Speere kämpfen hinter den Schwertern mit.
        /// </summary>
        private static void CreateLevels(UnitVariantDefinition human)
        {
            var level1 = LoadOrCreate<LevelDefinition>(Level1Path, out _);
            Set(level1, so =>
            {
                SetIdentity(so, "level_01_border_post", "Grenzposten");
                so.FindProperty("description").stringValue = "12 Schwertkämpfer mit Schild, dahinter 6 Bogenschützen. Zum Aufwärmen.";
                var squads = so.FindProperty("squads");
                squads.arraySize = 2;
                SetSquad(squads.GetArrayElementAtIndex(0), "Schwertkämpfer", human, Rarity.Common, 0, 12, SwordPath, ShieldPath, LeatherArmorPath);
                SetSquad(squads.GetArrayElementAtIndex(1), "Bogenschütze", human, Rarity.Common, 1, 6, BowPath);
            });

            var level2 = LoadOrCreate<LevelDefinition>(Level2Path, out _);
            Set(level2, so =>
            {
                SetIdentity(so, "level_02_spear_wall", "Speerwall");
                so.FindProperty("description").stringValue = "Schilde vorne, Speere direkt dahinter, Armbrüste und Langbögen hinten. Schwerer!";
                var squads = so.FindProperty("squads");
                squads.arraySize = 5;
                SetSquad(squads.GetArrayElementAtIndex(0), "Schildwache", human, Rarity.Uncommon, 0, 6, SwordPath, IronShieldPath, ChainmailPath);
                SetSquad(squads.GetArrayElementAtIndex(1), "Speerträger", human, Rarity.Common, 0, 6, LongSpearPath, LeatherArmorPath);
                SetSquad(squads.GetArrayElementAtIndex(2), "Hauptmann", human, Rarity.Rare, 0, 1, HalberdPath, ChainmailPath);
                SetSquad(squads.GetArrayElementAtIndex(3), "Armbrustschütze", human, Rarity.Uncommon, 1, 6, CrossbowPath, LeatherArmorPath);
                SetSquad(squads.GetArrayElementAtIndex(4), "Langbogenschütze", human, Rarity.Uncommon, 2, 2, LongbowPath);
            });
        }

        private static void SetSquad(SerializedProperty e, string label, UnitVariantDefinition variant, Rarity rarity, int block, int count, params string[] itemPaths)
        {
            e.FindPropertyRelative("label").stringValue = label;
            e.FindPropertyRelative("variant").objectReferenceValue = variant;
            e.FindPropertyRelative("rarity").enumValueIndex = (int)rarity;
            e.FindPropertyRelative("block").intValue = block;
            e.FindPropertyRelative("count").intValue = count;
            var list = e.FindPropertyRelative("items");
            list.arraySize = itemPaths.Length;
            for (var i = 0; i < itemPaths.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = Item(itemPaths[i]);
        }

        private static void SetStock(SerializedProperty inv, (string path, int count)[] stock)
        {
            inv.arraySize = stock.Length;
            for (var i = 0; i < stock.Length; i++)
            {
                var e = inv.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("item").objectReferenceValue = Item(stock[i].path);
                e.FindPropertyRelative("count").intValue = stock[i].count;
            }
        }

        private static void SetUnits(SerializedProperty e, UnitVariantDefinition variant, Rarity rarity, int count, params ItemDefinition[] items)
        {
            e.FindPropertyRelative("variant").objectReferenceValue = variant;
            e.FindPropertyRelative("rarity").enumValueIndex = (int)rarity;
            e.FindPropertyRelative("count").intValue = count;
            var list = e.FindPropertyRelative("items");
            list.arraySize = items.Length;
            for (var i = 0; i < items.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        /// <summary>Gegenstand anlegen oder auf die Werte aus Items() setzen. Die ID bleibt immer gleich (Spielstände).</summary>
        private static void SyncItem(ItemSpec spec, Sprite layer)
        {
            var item = LoadOrCreate<ItemDefinition>(spec.Path, out _);
            Set(item, so =>
            {
                SetIdentity(so, spec.Id, spec.Name);
                so.FindProperty("description").stringValue = spec.Description ?? "";
                so.FindProperty("slot").enumValueIndex = (int)spec.Slot;
                so.FindProperty("rarity").enumValueIndex = (int)spec.Rarity;
                so.FindProperty("category").enumValueIndex = (int)spec.Category;
                so.FindProperty("extraMoveTicks").intValue = spec.ExtraMoveTicks;
                so.FindProperty("mountSpeed").intValue = spec.Slot == EquipmentSlot.Mount ? spec.MountSpeed : 0;
                SetAttributes(so.FindProperty("bonusAttributes"), spec.Bonus);
                if (layer != null) so.FindProperty("fieldLayer").objectReferenceValue = layer;
                var w = so.FindProperty("weapon");
                var weapon = spec.Weapon;
                w.FindPropertyRelative("attackKind").enumValueIndex = (int)weapon.attackKind;
                w.FindPropertyRelative("range").intValue = weapon.range;
                w.FindPropertyRelative("baseDamage").intValue = weapon.baseDamage;
                w.FindPropertyRelative("damageElement").enumValueIndex = (int)weapon.damageElement;
                w.FindPropertyRelative("twoHanded").boolValue = weapon.twoHanded;
                w.FindPropertyRelative("attackTicks").intValue = weapon.attackTicks;
                var (critChance, critDamage) = spec.Slot == EquipmentSlot.Weapon ? CritFor(spec.Category) : (0, 0);
                w.FindPropertyRelative("bonusVsMounted").intValue = spec.VsMounted;
                w.FindPropertyRelative("chargeBonus").intValue = spec.ChargeBonus;
                w.FindPropertyRelative("critChance").intValue = critChance;
                w.FindPropertyRelative("critDamage").intValue = critDamage;
            });
        }

        private static T LoadOrCreate<T>(string path, out bool isNew) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            isNew = asset == null;
            if (isNew)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static void Set(Object target, System.Action<SerializedObject> edit)
        {
            var so = new SerializedObject(target);
            edit(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void SetIdentity(SerializedObject so, string id, string displayName)
        {
            so.FindProperty("id").stringValue = id;
            so.FindProperty("displayName").stringValue = displayName;
        }

        private static void SetAttributes(SerializedProperty p, Attributes a)
        {
            p.FindPropertyRelative("strength").intValue = a.strength;
            p.FindPropertyRelative("intelligence").intValue = a.intelligence;
            p.FindPropertyRelative("resilience").intValue = a.resilience;
            p.FindPropertyRelative("dexterity").intValue = a.dexterity;
        }

        private static void SetTier(SerializedProperty tier, Rarity rarity, Attributes bonus)
        {
            tier.FindPropertyRelative("rarity").enumValueIndex = (int)rarity;
            SetAttributes(tier.FindPropertyRelative("bonusAttributes"), bonus);
            tier.FindPropertyRelative("elements").arraySize = 0;
            tier.FindPropertyRelative("resistances").arraySize = 0;
        }

        // ---------- Platzhalter-Grafik ----------

        private static Sprite CreateSprite(string path, Texture2D texture, Vector2 pivot, bool readable = false)
        {
            if (!File.Exists(path))
            {
                File.WriteAllBytes(path, texture.EncodeToPNG());
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMode = (int)SpriteImportMode.Single;
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
                settings.readable = readable;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            else if (readable)
            {
                // Für zusammengesetzte Figuren muss das Spiel die Pixel lesen dürfen.
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer != null && !importer.isReadable)
                {
                    importer.isReadable = true;
                    importer.SaveAndReimport();
                }
            }
            Object.DestroyImmediate(texture);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Bild-Schicht mit eigenem Umriss dort, wo sie über den Körper hinausragt.</summary>
        private static Sprite CreateLayer(string path, Texture2D layer, Texture2D body)
        {
            AddOutline(layer, body);
            layer.Apply();
            return CreateSprite(path, layer, new Vector2(0.5f, 0f), readable: true);
        }

        /// <summary>Schwert in der rechten Hand.</summary>
        private static Texture2D DrawSword()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 11, 13, 18, Steel);  // Klinge
            Fill(t, 12, 10, 14, 10, Gold);   // Parierstange
            Fill(t, 13, 8, 13, 9, Wood);     // Griff
            return t;
        }

        /// <summary>Langschwert: längere Klinge, breite Parierstange, türkiser Stein.</summary>
        private static Texture2D DrawLongsword()
        {
            var t = NewTexture(16, 24);
            Fill(t, 13, 11, 13, 22, Steel);
            Fill(t, 11, 10, 15, 10, Gold);
            Set(t, 13, 10, Turquoise);
            Fill(t, 13, 7, 13, 9, WoodDark);
            Set(t, 13, 6, Gold);             // Knauf
            return t;
        }

        /// <summary>Holzschild am linken Arm.</summary>
        private static Texture2D DrawShield()
        {
            var t = NewTexture(16, 24);
            Fill(t, 0, 8, 3, 14, ShieldRed);
            Fill(t, 0, 11, 3, 11, Gold);
            Set(t, 1, 11, Gold);
            return t;
        }

        /// <summary>Kurzbogen vorne, Köcher auf dem Rücken.</summary>
        private static Texture2D DrawBow()
        {
            var t = NewTexture(16, 24);
            Fill(t, 14, 9, 14, 17, Wood);
            Set(t, 13, 8, Wood);
            Set(t, 13, 18, Wood);
            Fill(t, 12, 9, 12, 17, BowString);
            Fill(t, 5, 12, 6, 15, Wood);
            return t;
        }

        /// <summary>Langbogen: deutlich höher, dunkles Holz mit goldenen Spitzen.</summary>
        private static Texture2D DrawLongbow()
        {
            var t = NewTexture(16, 24);
            Fill(t, 14, 6, 14, 19, WoodDark);
            Set(t, 13, 5, Gold);
            Set(t, 13, 20, Gold);
            Fill(t, 12, 6, 12, 19, BowString);
            Fill(t, 5, 11, 6, 15, Leather);  // Köcher
            Set(t, 6, 15, Turquoise);         // Federn
            return t;
        }

        /// <summary>Lederrüstung: braune Weste mit Schulterpolstern und Gurt.</summary>
        private static Texture2D DrawLeatherArmor()
        {
            var t = NewTexture(16, 24);
            Fill(t, 4, 9, 11, 15, Leather);
            Fill(t, 4, 10, 11, 10, LeatherDark);  // Gurt
            Fill(t, 7, 10, 8, 10, Gold);          // Schnalle
            Fill(t, 7, 11, 8, 15, LeatherDark);   // Schnürung
            Fill(t, 3, 14, 4, 15, LeatherDark);   // Schulterpolster
            Fill(t, 11, 14, 12, 15, LeatherDark);
            return t;
        }

        /// <summary>Kettenhemd: graues Kettengeflecht an Körper und Armen, dazu eine Kettenhaube.</summary>
        private static Texture2D DrawChainmail()
        {
            var t = NewTexture(16, 24);
            for (var y = 8; y <= 15; y++)
                for (var x = 4; x <= 11; x++)
                    Set(t, x, y, (x + y) % 2 == 0 ? Chain : ChainDark);
            Fill(t, 3, 12, 3, 15, Chain);         // Ärmel
            Fill(t, 12, 12, 12, 15, Chain);
            Fill(t, 4, 10, 11, 10, Gold);         // Gürtel bleibt sichtbar
            Fill(t, 5, 20, 10, 22, Chain);        // Haube
            Fill(t, 5, 17, 5, 19, ChainDark);
            Fill(t, 10, 17, 10, 19, ChainDark);
            Fill(t, 6, 16, 9, 16, ChainDark);     // Halsschutz
            return t;
        }
        /// <summary>Feld-Sprite 16×24: kleine, klare Silhouette.</summary>
        private static Texture2D DrawField()
        {
            var t = DrawBody();
            AddOutline(t);
            t.Apply();
            return t;
        }

        private static Texture2D DrawBody()
        {
            var t = NewTexture(16, 24);
            Fill(t, 5, 0, 6, 1, Outline);   // Stiefel
            Fill(t, 9, 0, 10, 1, Outline);
            Fill(t, 5, 2, 6, 7, Pants);     // Beine
            Fill(t, 9, 2, 10, 7, Pants);
            Fill(t, 4, 8, 11, 15, Tunic);   // Körper
            Fill(t, 4, 8, 11, 8, TunicDark);
            Fill(t, 4, 10, 11, 10, Gold);   // Gürtel
            Fill(t, 3, 9, 3, 11, Skin);     // Hände
            Fill(t, 12, 9, 12, 11, Skin);
            Fill(t, 3, 12, 3, 15, TunicDark); // Ärmel
            Fill(t, 12, 12, 12, 15, TunicDark);
            Fill(t, 5, 16, 10, 21, Skin);   // Kopf
            Fill(t, 5, 20, 10, 22, Hair);   // Haare
            Fill(t, 5, 17, 5, 19, Hair);
            Fill(t, 10, 17, 10, 19, Hair);
            Set(t, 7, 18, Outline);         // Augen
            Set(t, 9, 18, Outline);
            return t;
        }

        /// <summary>Portrait 48×48: Kopf und Schultern, größer und detailreicher.</summary>
        private static Texture2D DrawPortrait()
        {
            var t = NewTexture(48, 48);
            Fill(t, 6, 0, 41, 12, Tunic);      // Schultern
            Fill(t, 6, 0, 41, 2, TunicDark);
            Fill(t, 18, 9, 29, 12, Gold);      // Kragen
            Fill(t, 20, 12, 27, 16, Skin);     // Hals
            Fill(t, 15, 16, 32, 36, Skin);     // Gesicht
            Fill(t, 14, 33, 33, 42, Hair);     // Haare
            Fill(t, 14, 22, 15, 33, Hair);
            Fill(t, 32, 22, 33, 33, Hair);
            Fill(t, 18, 27, 20, 29, Outline);  // Augen
            Fill(t, 27, 27, 29, 29, Outline);
            Set(t, 19, 29, new Color32(0xFF, 0xFF, 0xFF, 0xFF)); // Lichtpunkt im Auge
            Set(t, 28, 29, new Color32(0xFF, 0xFF, 0xFF, 0xFF));
            Fill(t, 23, 22, 24, 25, new Color32(0xD0, 0x98, 0x7A, 0xFF)); // Nase
            Fill(t, 21, 19, 26, 19, new Color32(0x9C, 0x4A, 0x4A, 0xFF)); // Mund
            AddOutline(t);
            t.Apply();
            return t;
        }

        private static Texture2D NewTexture(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color32[w * h];
            for (var i = 0; i < pixels.Length; i++) pixels[i] = Clear;
            t.SetPixels32(pixels);
            return t;
        }

        private static void Fill(Texture2D t, int x0, int y0, int x1, int y1, Color32 c)
        {
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                    Set(t, x, y, c);
        }

        private static void Set(Texture2D t, int x, int y, Color32 c)
        {
            if (x >= 0 && y >= 0 && x < t.width && y < t.height) t.SetPixel(x, y, c);
        }

        /// <summary>Dicker dunkler Umriss: jedes leere Pixel neben einer Figur wird Umriss.</summary>
        private static void AddOutline(Texture2D t) => AddOutline(t, null);

        /// <summary>Wie oben, aber nur dort, wo auch der Körper (falls angegeben) leer ist.</summary>
        private static void AddOutline(Texture2D t, Texture2D body)
        {
            var src = t.GetPixels32();
            var under = body != null ? body.GetPixels32() : null;
            int w = t.width, h = t.height;
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                if (src[y * w + x].a != 0) continue;
                if (under != null && under[y * w + x].a != 0) continue;
                var touches = false;
                for (var dy = -1; dy <= 1 && !touches; dy++)
                for (var dx = -1; dx <= 1 && !touches; dx++)
                {
                    if (dx != 0 && dy != 0) continue;
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    if (src[ny * w + nx].a != 0) touches = true;
                }
                if (touches) t.SetPixel(x, y, Outline);
            }
        }
    }
}
