using UnityEditor;
using WarOfChampions.Core;
using WarOfChampions.Data;

namespace WarOfChampions.EditorTools
{
    /// <summary>
    /// CP-18 (Rasits Wünsche 19.12.2026): Jeder darf alles reiten, aber unpassende Reittiere geben einen Malus
    /// (Ork auf Pferd, Engel auf Skelettpferd oder Höllenross …). Level neu geordnet: ein Lernlevel, dann leicht → schwer,
    /// drei neue schwere Level am Ende. Zahlen sind Platzhalter, Balancing in Phase 7.
    /// </summary>
    public static partial class HumanContentSetup
    {
        // ---------- Reittiere: Bonus oder Malus je Rasse (zusätzlich zum Bonus des Tiers) ----------

        private static (string race, Attributes change) F(string race, int str, int intel, int res, int dex) => (race, new Attributes(str, intel, res, dex));

        private static void ApplyRaceFits()
        {
            // Rasit: unpassende Reittiere geben einen Malus STATT des Bonus. Die Malus-Werte heben also den Bonus des Tiers auf
            // und gehen noch darunter (Netto ist nie positiv). Tempo und Ansturm bleiben.
            // Pferd (RES +2): vertraut für Menschen und Elfen. Pferde scheuen vor Orks, Untoten und Dämonen.
            SetFits(HorsePath, F("human", 0, 0, 1, 2), F("elf", 0, 0, 0, 2), F("orc", 0, 0, -3, -2), F("undead", 0, 0, -4, -2), F("demon", 0, 0, -4, -2));
            // Warg (STR +3, RES +1, DEX +2): das Reittier der Orks und Goblins. Wilde Wölfe dulden andere Reiter kaum.
            SetFits(WargPath, F("orc", 3, 0, 1, 2), F("human", -3, 0, -1, -4), F("elf", -3, 0, -2, -5), F("angel", -4, 0, -3, -6));
            // Schlachtross (STR +2, RES +6): für Ritter gezüchtet.
            SetFits(WarhorsePath, F("human", 2, 0, 2, 0), F("angel", 0, 0, 2, 0), F("orc", -3, 0, -8, -1), F("undead", -3, 0, -9, -2), F("demon", -3, 0, -8, -1));
            // Skelettpferd (STR +2, RES +4, DEX +1): untot. Für Untote ideal, für Engel ein Graus.
            SetFits(SkeletonHorsePath, F("undead", 3, 0, 3, 0), F("demon", 0, 0, 2, 0), F("angel", -6, 0, -8, -3), F("elf", -2, 0, -6, -2), F("human", -2, 0, -5, -1));
            // Einhorn (INT +6, RES +2, DEX +6): lässt nur reine Herzen aufsitzen.
            SetFits(UnicornPath, F("elf", 0, 4, 0, 2), F("angel", 0, 4, 2, 0), F("orc", 0, -8, -2, -8), F("undead", 0, -9, -4, -9), F("demon", 0, -10, -4, -10));
            // Höllenross (STR +8, RES +6): Feuer aus der Unterwelt.
            SetFits(HellHorsePath, F("demon", 4, 0, 4, 0), F("undead", 2, 0, 0, 0), F("angel", -12, 0, -10, 0), F("elf", -9, 0, -8, -2), F("human", -8, 0, -7, 0));
            // Pegasus (STR +2, INT +2, RES +4, DEX +8): geflügeltes Pferd des Himmels.
            SetFits(PegasusPath, F("angel", 0, 2, 0, 4), F("elf", 0, 0, 0, 2), F("demon", -3, -2, -7, -11), F("undead", -2, -2, -6, -11));
            // Greif (STR +10, RES +8, DEX +6): stolz, trägt fast jeden, Untote und Dämonen nicht.
            SetFits(GriffinPath, F("human", 2, 0, 0, 0), F("angel", 0, 0, 0, 2), F("undead", -10, 0, -11, -8), F("demon", -10, 0, -9, -6));
        }

        private static void SetFits(string itemPath, params (string race, Attributes change)[] fits)
        {
            var item = Item(itemPath);
            if (item == null) return;
            Set(item, so =>
            {
                var list = so.FindProperty("raceFits");
                list.arraySize = fits.Length;
                for (var i = 0; i < fits.Length; i++)
                {
                    var e = list.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("raceId").stringValue = fits[i].race;
                    var c = e.FindPropertyRelative("change");
                    c.FindPropertyRelative("strength").intValue = fits[i].change.strength;
                    c.FindPropertyRelative("intelligence").intValue = fits[i].change.intelligence;
                    c.FindPropertyRelative("resilience").intValue = fits[i].change.resilience;
                    c.FindPropertyRelative("dexterity").intValue = fits[i].change.dexterity;
                }
            });
        }

        // ---------- Level: Lernlevel, dann leicht → schwer ----------

        public const string Level0Path = LevelFolder + "/Level_00_Uebungsplatz.asset";
        public const string OrcHordeLevelPath = LevelFolder + "/Level_03_Orkhorde.asset";
        public const string HeavenLevelPath = LevelFolder + "/Level_09_Himmelswacht.asset";
        public const string ThroneLevelPath = LevelFolder + "/Level_10_ThronDerChampions.asset";

        /// <summary>Alte Dateien umbenennen (die Datei-ID bleibt, Spielstände merken sich nur die Nummer im Menü).</summary>
        private static void MoveLevelFiles()
        {
            Move(LevelFolder + "/Level_04_Totenacker.asset", Level4Path);
            Move(LevelFolder + "/Level_02_Speerwall.asset", Level2Path);
            Move(LevelFolder + "/Level_03_Elfenhain.asset", Level3Path);
            Move(LevelFolder + "/Level_06_Reitersturm.asset", Level6Path);
            Move(LevelFolder + "/Level_05_Hoellentor.asset", Level5Path);
            Move(LevelFolder + "/Level_07_WildeJagd.asset", Level7Path);
        }

        private static void Move(string from, string to)
        {
            if (AssetDatabase.LoadAssetAtPath<LevelDefinition>(from) == null || AssetDatabase.LoadAssetAtPath<LevelDefinition>(to) != null) return;
            var error = AssetDatabase.MoveAsset(from, to);
            if (!string.IsNullOrEmpty(error)) UnityEngine.Debug.LogError($"[HumanContentSetup] {from} → {to}: {error}");
        }

        private static void CreateCp18Levels()
        {
            var human = Variant(VariantPath);
            var elf = Variant(ElfVariantPath);
            var goblin = Variant(GoblinVariantPath);
            var orc = Variant(OrcVariantPath);
            var angel = Variant(AngelVariantPath);
            var demon = Variant(DemonVariantPath);

            var level0 = LoadOrCreate<LevelDefinition>(Level0Path, out _);
            Set(level0, so =>
            {
                SetIdentity(so, "level_00_training", "Übungsplatz");
                so.FindProperty("description").stringValue = "Ein paar Rekruten mit Dolchen. Hier lernst du die Grundlagen.";
                so.FindProperty("tutorial").boolValue = true;
                var s = so.FindProperty("squads");
                s.arraySize = 2;
                SetSquad(s.GetArrayElementAtIndex(0), "Rekrut", human, Rarity.Common, 0, 4, DaggerPath);
                SetSquad(s.GetArrayElementAtIndex(1), "Übungsschütze", human, Rarity.Common, 1, 2, BowPath);
            });

            var level8 = LoadOrCreate<LevelDefinition>(OrcHordeLevelPath, out _);
            Set(level8, so =>
            {
                SetIdentity(so, "level_08_orc_horde", "Orkhorde");
                so.FindProperty("description").stringValue = "Goblins auf Wargen stürmen vor, dahinter Orks mit Kriegshämmern und Schleudern.";
                var s = so.FindProperty("squads");
                s.arraySize = 4;
                SetSquad(s.GetArrayElementAtIndex(0), "Wargreiter", goblin, Rarity.Uncommon, 0, 5, SabrePath, BucklerPath, WargPath);
                SetSquad(s.GetArrayElementAtIndex(1), "Orkbrecher", orc, Rarity.Rare, 0, 4, WarHammerPath, ScaleArmorPath);
                SetSquad(s.GetArrayElementAtIndex(2), "Orkhauer", orc, Rarity.Uncommon, 1, 4, GreatAxePath, ChainmailPath);
                SetSquad(s.GetArrayElementAtIndex(3), "Goblinschleuder", goblin, Rarity.Common, 1, 4, SlingPath);
            });

            var level9 = LoadOrCreate<LevelDefinition>(HeavenLevelPath, out _);
            Set(level9, so =>
            {
                SetIdentity(so, "level_09_heaven_watch", "Himmelswacht");
                so.FindProperty("description").stringValue = "Engel: stark in allem. Vorne Speere mit großem Schild, dahinter Bögen, Pegasus-Ritter greifen an.";
                var s = so.FindProperty("squads");
                s.arraySize = 3;
                SetSquad(s.GetArrayElementAtIndex(0), "Pegasusritter", angel, Rarity.Epic, 0, 2, KnightSwordPath, SunShieldPath, PlateArmorPath, PegasusPath);
                SetSquad(s.GetArrayElementAtIndex(1), "Himmelsspeer", angel, Rarity.VeryRare, 0, 4, SpearPath, TowerShieldPath, PlateArmorPath);
                SetSquad(s.GetArrayElementAtIndex(2), "Himmelsschütze", angel, Rarity.Uncommon, 1, 4, CompositeBowPath, ChainmailPath);
            });

            var level10 = LoadOrCreate<LevelDefinition>(ThroneLevelPath, out _);
            Set(level10, so =>
            {
                SetIdentity(so, "level_10_throne", "Thron der Champions");
                so.FindProperty("description").stringValue = "Das letzte Level: ein mythischer Champion auf dem Greif, Höllenfürsten und elfische Meisterschützen.";
                var s = so.FindProperty("squads");
                s.arraySize = 4;
                SetSquad(s.GetArrayElementAtIndex(0), "Champion", human, Rarity.Mythic, 0, 1, RoyalBladePath, SunShieldPath, StarPlatePath, GriffinPath);
                SetSquad(s.GetArrayElementAtIndex(1), "Höllenfürst", demon, Rarity.Legendary, 0, 2, RuneAxePath, DragonScalePath, HellHorsePath);
                SetSquad(s.GetArrayElementAtIndex(2), "Meisterschütze", elf, Rarity.Epic, 1, 2, StormBowPath, PaladinArmorPath);
                SetSquad(s.GetArrayElementAtIndex(3), "Leibwache", human, Rarity.VeryRare, 0, 2, HalberdPath, PlateArmorPath);
            });

            // Tipps: was der Spieler hier lernt.
            SetTip(Level0Path, "Tippe unten eine Figur an und dann ein Feld. Schilde nach vorne (Block 1), Bögen dahinter. Dann „Kampf!“.");
            SetTip(Level1Path, "Schilde vorne halten die Schwerter auf, Bögen dahinter schießen über sie hinweg.");
            SetTip(Level4Path, "Skelette sind langsam. Viele Bögen schießen sie nieder, bevor sie ankommen.");
            SetTip(Level2Path, "Langspeere schlagen aus der zweiten Reihe. Stell eigene Speere direkt hinter deine Schilde.");
            SetTip(Level3Path, "Elfen schießen weit, halten aber wenig aus. Reiter sind schnell bei ihnen.");
            SetTip(Level6Path, "Speere, Piken und Hellebarden machen viel mehr Schaden gegen Reiter.");
            SetTip(Level5Path, "Dämonen mit großen Äxten treffen hart. Schwere Rüstung und Schilde helfen.");
            SetTip(Level7Path, "Viele Reiter: eine Reihe Piken oder Langspeere hält sie auf.");
            SetTip(OrcHordeLevelPath, "Wargreiter sind schnell. Ein Wall aus Schilden und Speeren fängt sie ab.");
            SetTip(HeavenLevelPath, "Engel haben hohe Werte. Waffen mit viel Krit (Dolch, Armbrust) helfen.");
            SetTip(ThroneLevelPath, "Nimm deine besten Figuren. Pass auf, welches Reittier zu welcher Rasse passt.");
        }

        private static void SetTip(string levelPath, string tip)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(levelPath);
            if (level != null) Set(level, so => so.FindProperty("tip").stringValue = tip);
        }
    }
}
