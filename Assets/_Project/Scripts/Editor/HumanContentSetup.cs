using System.IO;
using UnityEditor;
using UnityEngine;
using WarOfChampions.Core;
using WarOfChampions.Data;

namespace WarOfChampions.EditorTools
{
    /// <summary>
    /// CP-04: legt die Menschen-Inhalte an (Rasse, Standardmensch, Schwert, Schild, Bogen)
    /// und zeichnet einfache Platzhalter-Sprites. Vorhandene Assets werden nicht überschrieben.
    /// Menü: War of Champions > Menschen-Inhalte anlegen.
    /// </summary>
    public static class HumanContentSetup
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

        private const string FieldSpritePath = ArtFolder + "/Human_Field.png";
        private const string PortraitPath = ArtFolder + "/Human_Portrait.png";
        public const string LongswordPath = DataFolder + "/Item_Longsword_Uncommon.asset";
        public const string LongbowPath = DataFolder + "/Item_Longbow_Uncommon.asset";
        public const string LeatherArmorPath = DataFolder + "/Item_LeatherArmor_Common.asset";
        public const string ChainmailPath = DataFolder + "/Item_Chainmail_Uncommon.asset";

        // Schichten für den sichtbaren Wechsel (CP-10): gleiche Größe und Fußlinie wie das Feld-Sprite.
        public const string LayerFolder = ArtFolder + "/Layers";
        private const string SwordLayerPath = LayerFolder + "/Layer_Sword.png";
        private const string LongswordLayerPath = LayerFolder + "/Layer_Longsword.png";
        private const string ShieldLayerPath = LayerFolder + "/Layer_Shield.png";
        private const string BowLayerPath = LayerFolder + "/Layer_Bow.png";
        private const string LongbowLayerPath = LayerFolder + "/Layer_Longbow.png";
        private const string LeatherLayerPath = LayerFolder + "/Layer_LeatherArmor.png";
        private const string ChainmailLayerPath = LayerFolder + "/Layer_Chainmail.png";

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

            var rules = LoadOrCreate<LeadershipRulesDefinition>(LeadershipRulesPath, out var rulesIsNew);
            if (rulesIsNew) Set(rules, so => SetIdentity(so, "leadership", "Führung"));

            Directory.CreateDirectory(LayerFolder);
            var field = CreateSprite(FieldSpritePath, DrawField(), new Vector2(0.5f, 0f), readable: true);
            var portrait = CreateSprite(PortraitPath, DrawPortrait(), new Vector2(0.5f, 0.5f));
            var body = DrawField();
            var swordLayer = CreateLayer(SwordLayerPath, DrawSword(), body);
            var longswordLayer = CreateLayer(LongswordLayerPath, DrawLongsword(), body);
            var shieldLayer = CreateLayer(ShieldLayerPath, DrawShield(), body);
            var bowLayer = CreateLayer(BowLayerPath, DrawBow(), body);
            var longbowLayer = CreateLayer(LongbowLayerPath, DrawLongbow(), body);
            var leatherLayer = CreateLayer(LeatherLayerPath, DrawLeatherArmor(), body);
            var chainLayer = CreateLayer(ChainmailLayerPath, DrawChainmail(), body);
            Object.DestroyImmediate(body);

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

            var variant = LoadOrCreate<UnitVariantDefinition>(VariantPath, out var variantIsNew);
            if (variantIsNew)
            {
                Set(variant, so =>
                {
                    SetIdentity(so, "standard_human", "Standardmensch");
                    so.FindProperty("description").stringValue = "Der gewöhnliche Mensch aus dem Kernland.";
                    so.FindProperty("race").objectReferenceValue = race;
                    so.FindProperty("baseRarity").enumValueIndex = (int)Rarity.Common;
                    so.FindProperty("portrait").objectReferenceValue = portrait;
                    so.FindProperty("fieldSprite").objectReferenceValue = field;
                    var tiers = so.FindProperty("tiers");
                    tiers.arraySize = 3;
                    SetTier(tiers.GetArrayElementAtIndex(0), Rarity.Common, new Attributes(0, 0, 0, 0));
                    SetTier(tiers.GetArrayElementAtIndex(1), Rarity.Uncommon, new Attributes(2, 2, 2, 2));
                    SetTier(tiers.GetArrayElementAtIndex(2), Rarity.Rare, new Attributes(4, 4, 4, 4));
                });
            }

            CreateItem(SwordPath, "sword_common", "Schwert", EquipmentSlot.Weapon, Rarity.Common, swordLayer, new Attributes(2, 0, 0, 0),
                new WeaponStats { attackKind = AttackKind.Melee, range = 1, baseDamage = 6, damageElement = Element.Physical });
            CreateItem(ShieldPath, "shield_common", "Holzschild", EquipmentSlot.Shield, Rarity.Common, shieldLayer, new Attributes(0, 0, 4, 0),
                new WeaponStats { range = 1 });
            CreateItem(BowPath, "bow_common", "Kurzbogen", EquipmentSlot.Weapon, Rarity.Common, bowLayer, new Attributes(0, 0, 0, 2),
                new WeaponStats { attackKind = AttackKind.Ranged, range = 6, baseDamage = 5, damageElement = Element.Physical, twoHanded = true });
            CreateItem(LongswordPath, "longsword_uncommon", "Langschwert", EquipmentSlot.Weapon, Rarity.Uncommon, longswordLayer, new Attributes(4, 0, 0, 0),
                new WeaponStats { attackKind = AttackKind.Melee, range = 1, baseDamage = 8, damageElement = Element.Physical });
            CreateItem(LongbowPath, "longbow_uncommon", "Langbogen", EquipmentSlot.Weapon, Rarity.Uncommon, longbowLayer, new Attributes(0, 0, 0, 4),
                new WeaponStats { attackKind = AttackKind.Ranged, range = 7, baseDamage = 6, damageElement = Element.Physical, twoHanded = true });
            CreateItem(LeatherArmorPath, "leather_armor_common", "Lederrüstung", EquipmentSlot.Armor, Rarity.Common, leatherLayer, new Attributes(0, 0, 3, 0),
                new WeaponStats { range = 1 });
            CreateItem(ChainmailPath, "chainmail_uncommon", "Kettenhemd", EquipmentSlot.Armor, Rarity.Uncommon, chainLayer, new Attributes(0, 0, 6, 0),
                new WeaponStats { range = 1 });

            CreateStartingArmy(variant);

            AssetDatabase.SaveAssets();
            Debug.Log("[HumanContentSetup] Fertig.");
        }

        /// <summary>CP-11: Startarmee. Bewusst ohne Rüstung, damit man das Ausrüsten gleich ausprobieren kann.</summary>
        private static void CreateStartingArmy(UnitVariantDefinition variant)
        {
            var army = LoadOrCreate<StartingArmyDefinition>(StartingArmyPath, out var isNew);
            if (!isNew) return;
            ItemDefinition Item(string path) => AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            Set(army, so =>
            {
                SetIdentity(so, "starting_army", "Startarmee");
                var units = so.FindProperty("units");
                units.arraySize = 3;
                SetUnits(units.GetArrayElementAtIndex(0), variant, Rarity.Common, 12, Item(SwordPath), Item(ShieldPath));
                SetUnits(units.GetArrayElementAtIndex(1), variant, Rarity.Common, 12, Item(BowPath));
                SetUnits(units.GetArrayElementAtIndex(2), variant, Rarity.Uncommon, 2);
                var inv = so.FindProperty("inventory");
                var stock = new (string path, int count)[]
                {
                    (LeatherArmorPath, 8), (ChainmailPath, 3), (LongswordPath, 2), (LongbowPath, 2),
                    (SwordPath, 2), (BowPath, 2), (ShieldPath, 4),
                };
                inv.arraySize = stock.Length;
                for (var i = 0; i < stock.Length; i++)
                {
                    var e = inv.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("item").objectReferenceValue = Item(stock[i].path);
                    e.FindPropertyRelative("count").intValue = stock[i].count;
                }
            });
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

        private static void CreateItem(string path, string id, string displayName, EquipmentSlot slot, Rarity rarity,
            Sprite layer, Attributes bonus, WeaponStats weapon)
        {
            var item = LoadOrCreate<ItemDefinition>(path, out var isNew);
            // Bestehende Gegenstände behalten ihre Werte, bekommen aber ihre Bild-Schicht, falls sie fehlt.
            if (item.FieldLayer == null && layer != null)
                Set(item, so => so.FindProperty("fieldLayer").objectReferenceValue = layer);
            if (!isNew) return;
            Set(item, so =>
            {
                SetIdentity(so, id, displayName);
                so.FindProperty("slot").enumValueIndex = (int)slot;
                so.FindProperty("rarity").enumValueIndex = (int)rarity;
                SetAttributes(so.FindProperty("bonusAttributes"), bonus);
                var w = so.FindProperty("weapon");
                w.FindPropertyRelative("attackKind").enumValueIndex = (int)weapon.attackKind;
                w.FindPropertyRelative("range").intValue = weapon.range;
                w.FindPropertyRelative("baseDamage").intValue = weapon.baseDamage;
                w.FindPropertyRelative("damageElement").enumValueIndex = (int)weapon.damageElement;
                w.FindPropertyRelative("twoHanded").boolValue = weapon.twoHanded;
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
