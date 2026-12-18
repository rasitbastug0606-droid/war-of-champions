using NUnit.Framework;
using UnityEditor;
using WarOfChampions.Core;
using WarOfChampions.Data;

namespace WarOfChampions.Tests
{
    /// <summary>CP-04: Die echten Menschen-Assets im Projekt und ihre Rollen durch Ausrüstung.</summary>
    public class HumanContentTests
    {
        private const string Folder = "Assets/_Project/Data/Humans/";

        private static T Load<T>(string file) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Folder + file);
            Assert.IsNotNull(asset, $"{file} fehlt. Menü: War of Champions > Menschen-Inhalte anlegen.");
            return asset;
        }

        private static RaceDefinition Race => Load<RaceDefinition>("Race_Human.asset");
        private static UnitVariantDefinition Standard => Load<UnitVariantDefinition>("Variant_StandardHuman.asset");
        private static ItemDefinition Sword => Load<ItemDefinition>("Item_Sword_Common.asset");
        private static ItemDefinition Shield => Load<ItemDefinition>("Item_Shield_Common.asset");
        private static ItemDefinition Bow => Load<ItemDefinition>("Item_Bow_Common.asset");

        private static CombatProfile Equip(Rarity rarity, params ItemDefinition[] items)
        {
            var loadout = new Loadout<ItemDefinition>();
            foreach (var item in items) Assert.AreEqual(EquipResult.Ok, loadout.Equip(item), item.name);
            Assert.IsTrue(Standard.TryGetAttributes(rarity, out var attributes));
            return CombatProfile.Build(attributes, Standard.FindTier(rarity).resistances, loadout);
        }

        [Test]
        public void AllHumanAssetsAreValid()
        {
            CollectionAssert.IsEmpty(Race.Validate());
            CollectionAssert.IsEmpty(Standard.Validate());
            CollectionAssert.IsEmpty(Sword.Validate());
            CollectionAssert.IsEmpty(Shield.Validate());
            CollectionAssert.IsEmpty(Bow.Validate());
        }

        [Test]
        public void StandardHuman_HasAllSevenRaritiesFromCommon()
        {
            Assert.AreSame(Race, Standard.Race);
            Assert.AreEqual(Rarity.Common, Standard.BaseRarity);
            Assert.AreEqual(7, Standard.Tiers.Count);
            foreach (var r in RarityUtil.All) Assert.IsTrue(Standard.HasRarity(r), r.ToString());
            Assert.IsTrue(Standard.HasRarity(Rarity.Common));
            Assert.IsTrue(Standard.HasRarity(Rarity.Uncommon));
            Assert.IsTrue(Standard.HasRarity(Rarity.Rare));
        }

        [Test]
        public void StandardHuman_GetsStrongerWithRarity()
        {
            Standard.TryGetAttributes(Rarity.Common, out var common);
            Standard.TryGetAttributes(Rarity.Uncommon, out var uncommon);
            Standard.TryGetAttributes(Rarity.Rare, out var rare);
            Assert.Less(common.strength, uncommon.strength);
            Assert.Less(uncommon.strength, rare.strength);
        }

        [Test]
        public void StandardHuman_HasPlaceholderSprites()
        {
            Assert.IsNotNull(Standard.Portrait, "Portrait fehlt");
            Assert.IsNotNull(Standard.FieldSprite, "Feld-Sprite fehlt");
            Assert.AreEqual(UnityEngine.FilterMode.Point, Standard.FieldSprite.texture.filterMode);
        }

        [Test]
        public void HumanWithSwordAndShield_IsMeleeFighter()
        {
            var knight = Equip(Rarity.Common, Sword, Shield);
            Assert.IsTrue(knight.IsMelee);
            Assert.AreEqual(1, knight.Range);
            Assert.IsTrue(knight.HasShield);
            Standard.TryGetAttributes(Rarity.Common, out var naked);
            Assert.Greater(knight.Attributes.strength, naked.strength, "Schwert gibt STR");
            Assert.Greater(knight.Attributes.resilience, naked.resilience, "Schild gibt RES");
        }

        [Test]
        public void HumanWithBow_IsRangedFighter()
        {
            var archer = Equip(Rarity.Common, Bow);
            Assert.IsTrue(archer.IsRanged);
            Assert.Greater(archer.Range, 1);
            Assert.IsFalse(archer.HasShield);
        }

        [Test]
        public void HumanWithBow_CannotCarryShield()
        {
            var loadout = new Loadout<ItemDefinition>();
            loadout.Equip(Bow);
            Assert.AreEqual(EquipResult.BlockedByTwoHandedWeapon, loadout.Equip(Shield));
        }

        [Test]
        public void HumanWithoutWeapon_FightsUnarmedInMelee()
        {
            var unarmed = Equip(Rarity.Common);
            Assert.IsTrue(unarmed.IsMelee);
            Assert.AreEqual(CombatProfile.Unarmed.baseDamage, unarmed.Weapon.baseDamage);
        }
    }
}
