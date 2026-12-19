using UnityEditor;
using WarOfChampions.Core.Combat;
using WarOfChampions.Data;

namespace WarOfChampions.EditorTools
{
    /// <summary>
    /// CP-23 (Rasit 19.12.2026): Ausrüstungs-Sets, nur ab Legendär. Zahlen und Teile kommen aus ItemSets.Default
    /// und werden bei jedem Lauf in die Spieldaten geschrieben (ein Asset je Set, die Teile verweisen darauf).
    /// </summary>
    public static partial class HumanContentSetup
    {
        private static ItemDefinition ItemById(string id)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:ItemDefinition"))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null && item.Id == id) return item;
            }
            return null;
        }

        private static void CreateItemSets()
        {
            foreach (var (set, itemIds) in ItemSets.Default)
            {
                var asset = LoadOrCreate<ItemSetDefinition>($"{RulesFolder}/Set_{set.Id}.asset", out _);
                Set(asset, so =>
                {
                    SetIdentity(so, set.Id, set.Name);
                    so.FindProperty("pieces").intValue = set.Pieces;
                    WriteBonus(so.FindProperty("bonus2"), set.Bonus2);
                    WriteBonus(so.FindProperty("bonus3"), set.Bonus3);
                });
                foreach (var id in itemIds)
                {
                    var item = ItemById(id);
                    if (item == null) { UnityEngine.Debug.LogError($"[HumanContentSetup] Set {set.Name}: Gegenstand {id} fehlt."); continue; }
                    Set(item, so => so.FindProperty("itemSet").objectReferenceValue = asset);
                }
            }
        }

        private static void WriteBonus(SerializedProperty b, BattleBonus v)
        {
            b.FindPropertyRelative("health").intValue = v.health;
            b.FindPropertyRelative("damage").intValue = v.damage;
            b.FindPropertyRelative("speed").intValue = v.speed;
            b.FindPropertyRelative("protection").intValue = v.protection;
        }
    }
}
