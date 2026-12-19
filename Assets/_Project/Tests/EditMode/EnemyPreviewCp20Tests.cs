using System.Collections.Generic;
using NUnit.Framework;
using WarOfChampions.Core;
using WarOfChampions.Game;

namespace WarOfChampions.Tests
{
    /// <summary>CP-20: Gegner-Vorschau. Übersicht der Trupps und Konter-Tipps.</summary>
    public class EnemyPreviewCp20Tests
    {
        private class Item : IItemStats
        {
            public EquipmentSlot Slot { get; set; }
            public bool IsTwoHandedWeapon => Weapon.twoHanded;
            public Attributes BonusAttributes { get; set; }
            public WeaponStats Weapon { get; set; }
            public IReadOnlyList<ElementResistance> Resistances { get; set; } = new ElementResistance[0];
            public int ExtraMoveTicks { get; set; }
        }

        private static CombatProfile Unit(bool mounted = false, bool ranged = false, int range = 1)
        {
            var l = new Loadout<Item>();
            l.Equip(new Item { Slot = EquipmentSlot.Weapon, Weapon = new WeaponStats
                { attackKind = ranged ? AttackKind.Ranged : AttackKind.Melee, range = range, baseDamage = 5, twoHanded = ranged || range > 1 } });
            if (mounted) l.Equip(new Item { Slot = EquipmentSlot.Mount });
            return CombatProfile.Build(new Attributes(10, 10, 10, 10), null, l);
        }

        [Test]
        public void Summary_CountsSquadsInOrder()
        {
            var units = new List<(string, CombatProfile)>();
            for (var i = 0; i < 6; i++) units.Add(("Schwert", Unit()));
            for (var i = 0; i < 2; i++) units.Add(("Bogen", Unit(ranged: true, range: 6)));
            var text = FormationScreen.EnemySummary(units);
            StringAssert.StartsWith("6× Schwert (Nah) · 2× Bogen (Fern 6)", text);
            StringAssert.DoesNotContain("Reiter", text);
        }

        [Test]
        public void Summary_GivesCounterTips()
        {
            var units = new List<(string, CombatProfile)>();
            for (var i = 0; i < 4; i++) units.Add(("Reiter", Unit(mounted: true)));
            for (var i = 0; i < 4; i++) units.Add(("Schwert", Unit()));
            StringAssert.Contains("Speere", FormationScreen.EnemySummary(units), "Reiter → Speere");

            units.Clear();
            for (var i = 0; i < 5; i++) units.Add(("Bogen", Unit(ranged: true, range: 6)));
            for (var i = 0; i < 5; i++) units.Add(("Schwert", Unit()));
            StringAssert.Contains("Schilde", FormationScreen.EnemySummary(units), "Fernkampf → Schilde");
        }

        [Test]
        public void Summary_EmptyArmy_SaysSo()
        {
            Assert.AreEqual("Kein Gegner.", FormationScreen.EnemySummary(new List<(string, CombatProfile)>()));
        }
    }
}
