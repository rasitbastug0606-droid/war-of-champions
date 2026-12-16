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

        private const string FieldSpritePath = ArtFolder + "/Human_Field.png";
        private const string PortraitPath = ArtFolder + "/Human_Portrait.png";
        public const string SwordsmanSpritePath = ArtFolder + "/Human_Field_SwordShield.png";
        public const string ArcherSpritePath = ArtFolder + "/Human_Field_Bow.png";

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

            var field = CreateSprite(FieldSpritePath, DrawField(), new Vector2(0.5f, 0f));
            var portrait = CreateSprite(PortraitPath, DrawPortrait(), new Vector2(0.5f, 0.5f));
            CreateSprite(SwordsmanSpritePath, DrawSwordsman(), new Vector2(0.5f, 0f));
            CreateSprite(ArcherSpritePath, DrawArcher(), new Vector2(0.5f, 0f));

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

            CreateItem(SwordPath, "sword_common", "Schwert", EquipmentSlot.Weapon, new Attributes(2, 0, 0, 0),
                new WeaponStats { attackKind = AttackKind.Melee, range = 1, baseDamage = 6, damageElement = Element.Physical });
            CreateItem(ShieldPath, "shield_common", "Holzschild", EquipmentSlot.Shield, new Attributes(0, 0, 4, 0),
                new WeaponStats { range = 1 });
            CreateItem(BowPath, "bow_common", "Kurzbogen", EquipmentSlot.Weapon, new Attributes(0, 0, 0, 2),
                new WeaponStats { attackKind = AttackKind.Ranged, range = 6, baseDamage = 5, damageElement = Element.Physical, twoHanded = true });

            AssetDatabase.SaveAssets();
            Debug.Log("[HumanContentSetup] Fertig.");
        }

        private static void CreateItem(string path, string id, string displayName, EquipmentSlot slot, Attributes bonus, WeaponStats weapon)
        {
            var item = LoadOrCreate<ItemDefinition>(path, out var isNew);
            if (!isNew) return;
            Set(item, so =>
            {
                SetIdentity(so, id, displayName);
                so.FindProperty("slot").enumValueIndex = (int)slot;
                so.FindProperty("rarity").enumValueIndex = (int)Rarity.Common;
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

        private static Sprite CreateSprite(string path, Texture2D texture, Vector2 pivot)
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
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            Object.DestroyImmediate(texture);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Mensch mit Schwert (rechts) und Schild (links): Nahkämpfer.</summary>
        private static Texture2D DrawSwordsman()
        {
            var t = DrawBody();
            Fill(t, 13, 10, 13, 18, Steel);  // Klinge
            Fill(t, 12, 10, 14, 10, Gold);   // Parierstange
            Fill(t, 13, 8, 13, 9, Wood);     // Griff
            Fill(t, 0, 8, 3, 14, ShieldRed); // Schild
            Fill(t, 0, 11, 3, 11, Gold);
            Fill(t, 1, 8, 2, 14, ShieldRed);
            Set(t, 1, 11, Gold);
            AddOutline(t);
            t.Apply();
            return t;
        }

        /// <summary>Mensch mit Bogen: Fernkämpfer.</summary>
        private static Texture2D DrawArcher()
        {
            var t = DrawBody();
            Fill(t, 14, 9, 14, 17, Wood);    // Bogen
            Set(t, 13, 8, Wood);
            Set(t, 13, 18, Wood);
            Fill(t, 12, 9, 12, 17, BowString);  // Sehne
            Fill(t, 5, 12, 6, 15, Wood);     // Köcher auf dem Rücken
            AddOutline(t);
            t.Apply();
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
        private static void AddOutline(Texture2D t)
        {
            var src = t.GetPixels32();
            int w = t.width, h = t.height;
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                if (src[y * w + x].a != 0) continue;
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
