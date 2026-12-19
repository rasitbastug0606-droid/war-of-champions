using UnityEditor;
using WarOfChampions.Core.Combat;
using WarOfChampions.Data;

namespace WarOfChampions.EditorTools
{
    /// <summary>
    /// CP-19 (Rasits Idee 19.12.2026): Rassen-Synergien. Reine Armee, Bündnisse (Bonus) und Fehden (Malus).
    /// Die Zahlen kommen aus SynergyRules.Default und werden bei jedem Lauf in die Spieldaten geschrieben.
    /// </summary>
    public static partial class HumanContentSetup
    {
        public const string SynergyRulesPath = RulesFolder + "/Rules_Synergies.asset";

        private static RaceDefinition RaceById(string id)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:RaceDefinition"))
            {
                var race = AssetDatabase.LoadAssetAtPath<RaceDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (race != null && race.Id == id) return race;
            }
            return null;
        }

        private static void CreateSynergies()
        {
            var asset = LoadOrCreate<SynergyRulesDefinition>(SynergyRulesPath, out _);
            var rules = SynergyRules.Default;
            Set(asset, so =>
            {
                SetIdentity(so, "synergies", "Synergien");
                so.FindProperty("sharePercent").intValue = rules.SharePercent;
                so.FindProperty("minUnits").intValue = rules.MinUnits;
                so.FindProperty("pureMinUnits").intValue = rules.PureMinUnits;
                var list = so.FindProperty("entries");
                list.arraySize = rules.Rules.Count;
                for (var i = 0; i < rules.Rules.Count; i++)
                {
                    var r = rules.Rules[i];
                    var e = list.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("id").stringValue = r.Id;
                    e.FindPropertyRelative("displayName").stringValue = r.Name;
                    e.FindPropertyRelative("kind").enumValueIndex = (int)r.Kind;
                    e.FindPropertyRelative("raceA").objectReferenceValue = RaceById(r.RaceA);
                    e.FindPropertyRelative("raceB").objectReferenceValue = r.RaceB != null ? RaceById(r.RaceB) : null;
                    var b = e.FindPropertyRelative("bonus");
                    b.FindPropertyRelative("health").intValue = r.Bonus.health;
                    b.FindPropertyRelative("damage").intValue = r.Bonus.damage;
                    b.FindPropertyRelative("speed").intValue = r.Bonus.speed;
                    b.FindPropertyRelative("protection").intValue = r.Bonus.protection;
                }
            });
        }
    }
}
