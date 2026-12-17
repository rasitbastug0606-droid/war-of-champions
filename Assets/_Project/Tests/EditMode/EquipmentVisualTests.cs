using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WarOfChampions.Core;
using WarOfChampions.Data;
using WarOfChampions.Game;

namespace WarOfChampions.Tests
{
    /// <summary>CP-10: Neue Ausrüstung und sichtbarer Wechsel an der Figur.</summary>
    public class EquipmentVisualTests
    {
        private const string Folder = "Assets/_Project/Data/Humans/";

        private static T Load<T>(string file) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Folder + file);
            Assert.IsNotNull(asset, $"{file} fehlt. Menü: War of Champions > Menschen-Inhalte anlegen.");
            return asset;
        }

        private static UnitVariantDefinition Standard => Load<UnitVariantDefinition>("Variant_StandardHuman.asset");
        private static ItemDefinition Sword => Load<ItemDefinition>("Item_Sword_Common.asset");
        private static ItemDefinition Shield => Load<ItemDefinition>("Item_Shield_Common.asset");
        private static ItemDefinition Bow => Load<ItemDefinition>("Item_Bow_Common.asset");
        private static ItemDefinition Longsword => Load<ItemDefinition>("Item_Longsword_Uncommon.asset");
        private static ItemDefinition Longbow => Load<ItemDefinition>("Item_Longbow_Uncommon.asset");
        private static ItemDefinition Leather => Load<ItemDefinition>("Item_LeatherArmor_Common.asset");
        private static ItemDefinition Chainmail => Load<ItemDefinition>("Item_Chainmail_Uncommon.asset");

        [TearDown]
        public void TearDown() => UnitSpriteComposer.ClearCache();

        [Test]
        public void NewItems_AreValidAndInTheRightSlot()
        {
            foreach (var item in new[] { Longsword, Longbow, Leather, Chainmail })
                CollectionAssert.IsEmpty(item.Validate(), item.name);
            Assert.AreEqual(EquipmentSlot.Armor, Leather.Slot);
            Assert.AreEqual(EquipmentSlot.Armor, Chainmail.Slot);
            Assert.AreEqual(Rarity.Uncommon, Longsword.Rarity);
            Assert.IsTrue(Longbow.IsTwoHandedWeapon);
            Assert.Greater(Chainmail.BonusAttributes.resilience, Leather.BonusAttributes.resilience);
            Assert.Greater(Longsword.Weapon.baseDamage, Sword.Weapon.baseDamage);
            Assert.Greater(Longbow.Weapon.range, Bow.Weapon.range);
        }

        [Test]
        public void AllItems_HaveReadableLayerWithSameSizeAsBody()
        {
            var body = Standard.FieldSprite;
            Assert.IsTrue(body.texture.isReadable, "Körper muss lesbar sein");
            foreach (var item in new[] { Sword, Shield, Bow, Longsword, Longbow, Leather, Chainmail })
            {
                Assert.IsNotNull(item.FieldLayer, $"{item.name}: Bild-Schicht fehlt");
                Assert.IsTrue(item.FieldLayer.texture.isReadable, $"{item.name}: Schicht nicht lesbar");
                Assert.AreEqual(body.rect.size, item.FieldLayer.rect.size, item.name);
            }
        }

        [Test]
        public void Armor_RaisesResilience()
        {
            var loadout = new Loadout<ItemDefinition>();
            loadout.Equip(Sword);
            Standard.TryGetAttributes(Rarity.Common, out var a);
            var without = CombatProfile.Build(a, null, loadout);
            loadout.Equip(Chainmail);
            var with = CombatProfile.Build(a, null, loadout);
            Assert.AreEqual(without.Attributes.resilience + Chainmail.BonusAttributes.resilience, with.Attributes.resilience);
        }

        [Test]
        public void Compose_WithoutItemsReturnsBody()
        {
            var body = Standard.FieldSprite;
            Assert.AreSame(body, UnitSpriteComposer.Compose(body, null));
            Assert.AreSame(body, UnitSpriteComposer.Compose(body, new ItemDefinition[0]));
            Assert.IsNull(UnitSpriteComposer.Compose((Sprite)null, new[] { Sword }));
        }

        [Test]
        public void Compose_EachLoadoutLooksDifferent()
        {
            var body = Standard.FieldSprite;
            var sets = new[]
            {
                new ItemDefinition[0],
                new[] { Sword, Shield },
                new[] { Sword, Shield, Leather },
                new[] { Longsword, Shield, Chainmail },
                new[] { Bow },
                new[] { Longbow, Leather },
            };
            var images = new Color32[sets.Length][];
            for (var i = 0; i < sets.Length; i++)
                images[i] = UnitSpriteComposer.ComposePixels(body, sets[i], out _, out _);
            for (var i = 0; i < sets.Length; i++)
            for (var j = i + 1; j < sets.Length; j++)
                Assert.IsFalse(Same(images[i], images[j]), $"Ausrüstung {i} und {j} sehen gleich aus");
        }

        [Test]
        public void Compose_OrderDoesNotMatterAndIsCached()
        {
            var body = Standard.FieldSprite;
            var a = UnitSpriteComposer.Compose(body, new[] { Sword, Shield, Leather });
            var b = UnitSpriteComposer.Compose(body, new[] { Leather, Shield, Sword });
            Assert.AreNotSame(body, a);
            Assert.AreSame(a, b, "gleiche Ausrüstung = dasselbe Bild");
            Assert.AreEqual(1, UnitSpriteComposer.CachedCount);
            Assert.AreEqual(body.pixelsPerUnit, a.pixelsPerUnit);
            Assert.AreEqual(body.pivot, a.pivot, "gleiche Fußlinie");
        }

        private static bool Same(Color32[] a, Color32[] b)
        {
            if (a.Length != b.Length) return false;
            for (var i = 0; i < a.Length; i++)
                if (a[i].r != b[i].r || a[i].g != b[i].g || a[i].b != b[i].b || a[i].a != b[i].a) return false;
            return true;
        }
    }
}
