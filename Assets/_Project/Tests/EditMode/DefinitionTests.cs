using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using WarOfChampions.Core;
using WarOfChampions.Data;

namespace WarOfChampions.Tests
{
    /// <summary>Tests mit Beispieldaten. Die Zahlen sind nur Testwerte, kein Balancing.</summary>
    public class DefinitionTests
    {
        private readonly List<Object> created = new List<Object>();

        private T Create<T>(string id) where T : GameDefinition
        {
            var asset = ScriptableObject.CreateInstance<T>();
            asset.name = id;
            asset.SetIdentity(id, id);
            created.Add(asset);
            return asset;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in created) Object.DestroyImmediate(asset);
            created.Clear();
        }

        private RaceDefinition CreateHuman()
        {
            var human = Create<RaceDefinition>("human");
            human.SetValues(new Attributes(10, 10, 10, 10), Footprint.Single);
            return human;
        }

        private static RarityTier Tier(Rarity rarity, Attributes bonus, params Element[] elements) =>
            new RarityTier { rarity = rarity, bonusAttributes = bonus, elements = new List<Element>(elements) };

        [Test]
        public void Variant_ReturnsValuesPerRarity()
        {
            var human = CreateHuman();
            var north = Create<UnitVariantDefinition>("north_human");
            north.SetValues(human, new List<RarityTier>
            {
                Tier(Rarity.Common, new Attributes(0, 0, 0, 0)),
                Tier(Rarity.Rare, new Attributes(5, 0, 3, 2), Element.Ice),
            });

            Assert.IsTrue(north.TryGetAttributes(Rarity.Common, out var common));
            Assert.AreEqual(new Attributes(10, 10, 10, 10), common);

            Assert.IsTrue(north.TryGetAttributes(Rarity.Rare, out var rare));
            Assert.AreEqual(new Attributes(15, 10, 13, 12), rare);
            CollectionAssert.AreEqual(new[] { Element.Ice }, north.FindTier(Rarity.Rare).elements);

            // Höhere Stufen ohne eigenen Eintrag übernehmen die nächstniedrigere (hier „Selten“).
            Assert.IsTrue(north.TryGetAttributes(Rarity.Mythic, out var mythic));
            Assert.AreEqual(rare, mythic);
            Assert.IsEmpty(north.Validate());
        }

        [Test]
        public void Variant_ExistsOnlyFromBaseRarityUpwards()
        {
            var human = CreateHuman();
            var north = Create<UnitVariantDefinition>("north_human");
            north.SetValues(human, new List<RarityTier>
            {
                Tier(Rarity.Uncommon, new Attributes(2, 0, 2, 0), Element.Ice),
                Tier(Rarity.Epic, new Attributes(8, 0, 6, 2), Element.Ice),
            }, Rarity.Uncommon);

            Assert.IsEmpty(north.Validate());
            Assert.AreEqual(Rarity.Uncommon, north.BaseRarity);

            // Unter der Grund-Seltenheit gibt es die Variante nicht.
            Assert.IsFalse(north.HasRarity(Rarity.Common));

            // Ohne eigenen Eintrag gilt die nächstniedrigere Stufe.
            Assert.IsTrue(north.TryGetAttributes(Rarity.Rare, out var rare));
            Assert.AreEqual(new Attributes(12, 10, 12, 10), rare);

            Assert.IsTrue(north.TryGetAttributes(Rarity.Mythic, out var mythic));
            Assert.AreEqual(new Attributes(18, 10, 16, 12), mythic);
        }

        [Test]
        public void Variant_TierBelowBaseRarityOrMissingBaseTierIsRejected()
        {
            var human = CreateHuman();
            var desert = Create<UnitVariantDefinition>("desert_human");
            desert.SetValues(human, new List<RarityTier>
            {
                Tier(Rarity.Common, default),
                Tier(Rarity.Epic, default),
            }, Rarity.Rare);

            var errors = desert.Validate();
            // Gewöhnlich liegt unter „Selten“, und für „Selten“ selbst fehlen die Werte.
            Assert.AreEqual(2, errors.Count, string.Join("\n", errors));
        }

        [TestCase(typeof(RaceDefinition), "War of Champions/Rasse")]
        [TestCase(typeof(UnitVariantDefinition), "War of Champions/Variante")]
        [TestCase(typeof(ItemDefinition), "War of Champions/Gegenstand")]
        public void Definitions_AppearInCreateMenu(System.Type type, string menuName)
        {
            var attribute = (CreateAssetMenuAttribute)System.Attribute.GetCustomAttribute(type, typeof(CreateAssetMenuAttribute));
            Assert.IsNotNull(attribute);
            Assert.AreEqual(menuName, attribute.menuName);
        }

        [Test]
        public void Variant_HasPortraitAndFieldSpriteSlots()
        {
            var variant = Create<UnitVariantDefinition>("human_basic");
            Assert.IsNull(variant.Portrait);
            Assert.IsNull(variant.FieldSprite);
        }

        [Test]
        public void Variant_UsesRaceFootprintUnlessOverridden()
        {
            var human = CreateHuman();
            var variant = Create<UnitVariantDefinition>("human_basic");
            variant.SetValues(human, new List<RarityTier> { Tier(Rarity.Common, default) });
            Assert.AreEqual(Footprint.Single, variant.Footprint);
        }

        [Test]
        public void Variant_ValidationFindsProblems()
        {
            var variant = Create<UnitVariantDefinition>("broken");
            variant.SetValues(null, new List<RarityTier>
            {
                Tier(Rarity.Common, new Attributes(-1, 0, 0, 0)),
                Tier(Rarity.Common, default, Element.Fire, Element.Fire),
            });

            var errors = variant.Validate();
            // Rasse fehlt, negativer Wert, doppelte Seltenheit, doppeltes Element.
            Assert.AreEqual(4, errors.Count, string.Join("\n", errors));
        }

        [Test]
        public void Race_NegativeBaseValuesAreRejected()
        {
            var race = Create<RaceDefinition>("bad_race");
            race.SetValues(new Attributes(5, -2, 5, 5), Footprint.Single);
            Assert.AreEqual(1, race.Validate().Count);
        }

        [Test]
        public void Definition_NeedsIdAndName()
        {
            var race = ScriptableObject.CreateInstance<RaceDefinition>();
            created.Add(race);
            race.SetValues(default, Footprint.Single);
            Assert.AreEqual(2, race.Validate().Count);
        }

        [Test]
        public void Items_BowIsRangedTwoHandedSwordIsMelee()
        {
            var sword = Create<ItemDefinition>("sword");
            sword.SetValues(EquipmentSlot.Weapon, Rarity.Common, new Attributes(2, 0, 0, 0),
                new WeaponStats { attackKind = AttackKind.Melee, range = 1, baseDamage = 6, damageElement = Element.Physical });
            var bow = Create<ItemDefinition>("bow");
            bow.SetValues(EquipmentSlot.Weapon, Rarity.Common, new Attributes(0, 0, 0, 2),
                new WeaponStats { attackKind = AttackKind.Ranged, range = 6, baseDamage = 4, twoHanded = true });
            var shield = Create<ItemDefinition>("shield");
            shield.SetValues(EquipmentSlot.Shield, Rarity.Common, new Attributes(0, 0, 3, 0), new WeaponStats { range = 1 });

            Assert.IsEmpty(sword.Validate());
            Assert.IsEmpty(bow.Validate());
            Assert.IsEmpty(shield.Validate());

            var knight = new Loadout<ItemDefinition>();
            Assert.AreEqual(EquipResult.Ok, knight.Equip(sword));
            Assert.AreEqual(EquipResult.Ok, knight.Equip(shield));

            var archer = new Loadout<ItemDefinition>();
            Assert.AreEqual(EquipResult.Ok, archer.Equip(bow));
            Assert.AreEqual(EquipResult.BlockedByTwoHandedWeapon, archer.Equip(shield));
        }

        [Test]
        public void Items_ShieldIsNeverTwoHandedEvenWithFlag()
        {
            var shield = Create<ItemDefinition>("shield");
            shield.SetValues(EquipmentSlot.Shield, Rarity.Common, default, new WeaponStats { range = 1, twoHanded = true });
            Assert.IsFalse(shield.IsTwoHandedWeapon);
        }
    }
}
