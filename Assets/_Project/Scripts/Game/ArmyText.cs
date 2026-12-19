using System.Collections.Generic;
using UnityEngine;
using WarOfChampions.Core;
using WarOfChampions.Data;

namespace WarOfChampions.Game
{
    /// <summary>CP-11: Kurze, verständliche Texte und Farben rund um Armee und Ausrüstung (UX: durchschaubar).</summary>
    public static class ArmyText
    {
        public static string SlotName(EquipmentSlot slot)
        {
            switch (slot)
            {
                case EquipmentSlot.Weapon: return "Waffe";
                case EquipmentSlot.Shield: return "Schild";
                case EquipmentSlot.Armor: return "Rüstung";
                case EquipmentSlot.Helmet: return "Helm";
                case EquipmentSlot.Mount: return "Reittier";
                case EquipmentSlot.Accessory: return "Accessoire";
                default: return slot.ToString();
            }
        }

        /// <summary>Farbe je Seltenheit (gängige Sammelspiel-Farben, gut unterscheidbar).</summary>
        public static Color RarityColor(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Common: return new Color32(0xD8, 0xD8, 0xE0, 0xFF);
                case Rarity.Uncommon: return new Color32(0x6E, 0xD3, 0x7A, 0xFF);
                case Rarity.Rare: return new Color32(0x5A, 0x9C, 0xF0, 0xFF);
                case Rarity.VeryRare: return new Color32(0x4C, 0xD6, 0xC8, 0xFF);
                case Rarity.Epic: return new Color32(0xB0, 0x6E, 0xF0, 0xFF);
                case Rarity.Legendary: return new Color32(0xF2, 0xA3, 0x3C, 0xFF);
                case Rarity.Mythic: return new Color32(0xF0, 0x5A, 0x6E, 0xFF);
                default: return Color.white;
            }
        }

        /// <summary>Kurzname der Ausrüstung, z. B. „Schwert · Holzschild · Lederrüstung“ oder „ohne Ausrüstung“.</summary>
        public static string Gear(IEnumerable<ItemDefinition> items)
        {
            var parts = new List<string>();
            if (items != null)
                foreach (var item in items)
                    if (item != null) parts.Add(item.DisplayName);
            return parts.Count == 0 ? "ohne Ausrüstung" : string.Join(" · ", parts);
        }

        /// <summary>Rolle in einem Wort, je nach Waffe.</summary>
        public static string Role(CombatProfile profile) =>
            profile == null ? "" : (profile.IsMounted ? "Reiter, " : "") + (profile.IsRanged ? "Fernkampf" : "Nahkampf");

        /// <summary>CP-14: Sekunden mit einer Nachkommastelle, z. B. „1,2 s“ (10 Ticks = 1 Sekunde).</summary>
        public static string Seconds(int ticks) => $"{ticks / 10},{ticks % 10} s";

        private static readonly Core.Combat.BattleRules Rules = Core.Combat.BattleRules.Default;

        public static string Stats(CombatProfile p) =>
            p == null ? "" :
            $"{Role(p)} · Reichweite {p.Range} · Schlag alle {Seconds(p.AttackTicks(Rules))}\n" +
            $"STR {p.Attributes.strength}  INT {p.Attributes.intelligence}  RES {p.Attributes.resilience}  DEX {p.Attributes.dexterity}" +
            $"\nLeben {p.Health(Rules)} · Schaden {p.HitDamage(Rules)}" + (Rules.CritsAndMisses ? $" · Krit {p.CritChance(Rules)} % ×{Factor(p.CritDamage(Rules))}" : "") +
            (p.MoveTicks(Rules) != Rules.TicksPerCell ? $"\nLaufen: {Seconds(p.MoveTicks(Rules))} pro Feld" + (p.MoveTicks(Rules) > Rules.TicksPerCell ? " (schwer)" : " (schnell)") : "") +
            SetsLine(p);

        /// <summary>CP-23: Rückmeldung, wenn sich ein Set-Bonus ändert, z. B. „ Set Drachenblut 2/3 aktiv: Schaden +8 %.“</summary>
        public static string SetChange(CombatProfile before, CombatProfile after)
        {
            if (before == null || after == null) return "";
            var parts = new List<string>();
            foreach (var s in after.Sets)
            {
                var old = 0;
                foreach (var o in before.Sets) if (o.Set.Id == s.Set.Id) old = o.Worn;
                if (s.Worn != old && !s.Bonus.IsZero) parts.Add($"Set {s.Set.Name} {s.Worn}/{s.Set.Pieces} aktiv: {s.Bonus}");
                else if (s.Worn != old) parts.Add($"Set {s.Set.Name} {s.Worn}/{s.Set.Pieces} (ab 2 Teilen Bonus)");
            }
            foreach (var o in before.Sets)
            {
                var still = false;
                foreach (var s in after.Sets) if (s.Set.Id == o.Set.Id && s.Worn >= 2) still = true;
                if (!still && o.Worn >= 2) parts.Add($"Set {o.Set.Name}: Bonus weg");
            }
            return parts.Count == 0 ? "" : " " + string.Join(". ", parts) + ".";
        }

        /// <summary>CP-23: Getragene Sets, z. B. „Set Drachenblut 2/3: Schaden +8 %“. Leer = kein Set.</summary>
        public static string SetsLine(CombatProfile p)
        {
            if (p == null || p.Sets.Count == 0) return "";
            var parts = new List<string>();
            foreach (var s in p.Sets) parts.Add(s.ToString());
            return "\n<color=#F0A040>" + string.Join(" · ", parts) + "</color>";
        }

        /// <summary>CP-16: Prozent als Faktor, z. B. 150 → „1,5“, 200 → „2“.</summary>
        public static string Factor(int percent) =>
            percent % 100 == 0 ? (percent / 100).ToString() : $"{percent / 100},{percent % 100 / 10}";

        /// <summary>CP-14: Kurzbeschreibung eines Gegenstands fürs Inventar, z. B. „Reichweite 2 · 1,1 s · einhändig“.</summary>
        public static string ItemFacts(ItemDefinition item)
        {
            if (item == null) return "";
            var parts = new List<string>();
            if (item.IsWeapon)
            {
                var w = item.Weapon;
                parts.Add(w.attackKind == AttackKind.Ranged ? $"Fern {w.range}" : w.range > 1 ? $"Reichweite {w.range}" : "Nah");
                parts.Add($"Schaden {w.baseDamage}");
                var ticks = w.attackTicks > 0 ? w.attackTicks : w.attackKind == AttackKind.Ranged ? Rules.RangedAttackTicks : Rules.MeleeAttackTicks;
                parts.Add(Seconds(ticks));
                if (Rules.CritsAndMisses && w.critChance > 0) parts.Add($"Krit {w.critChance} %" + (w.critDamage > 0 && w.critDamage != Rules.DefaultCritDamage ? $" ×{Factor(w.critDamage)}" : ""));
                if (w.twoHanded) parts.Add("2 Hände");
                if (w.bonusVsMounted > 0) parts.Add($"gegen Reiter +{w.bonusVsMounted} %");
                if (w.chargeBonus > 0) parts.Add($"Ansturm +{w.chargeBonus} %");
            }
            var b = item.BonusAttributes;
            if (b.strength > 0) parts.Add($"STR +{b.strength}");
            if (b.resilience > 0) parts.Add($"RES +{b.resilience}");
            if (b.dexterity > 0) parts.Add($"DEX +{b.dexterity}");
            if (b.intelligence > 0) parts.Add($"INT +{b.intelligence}");
            if (item.ExtraMoveTicks > 0) parts.Add("schwer");
            if (item.IsMount) parts.Add($"Reiter · Laufen {Seconds(System.Math.Max(Rules.MinTicksPerCell, Rules.TicksPerCell - item.MountSpeed))} pro Feld");
            if (item.Set != null && item.Rarity >= Core.Combat.ItemSet.MinRarity) parts.Add($"Set {item.Set.Name}"); // CP-23
            // Geschützte Leerzeichen: ein Teil wie „Krit 8 %“ wird beim Umbrechen nie auseinandergerissen.
            return string.Join(" · ", parts.ConvertAll(p => p.Replace(' ', '\u00A0')));
        }

        /// <summary>CP-18: Wie gut ein Reittier zur Rasse passt, mit dem, was am Ende gilt, z. B. „Ork: passt schlecht, Malus (RES −1, DEX −2)“. Leer = neutral.</summary>
        public static string FitText(ItemDefinition item, RaceDefinition race)
        {
            if (item == null || race == null) return "";
            var score = item.FitScore(race);
            if (score == 0) return "";
            var a = item.BonusAttributes + item.FitFor(race); // was am Ende wirklich gilt (Bonus des Tiers + Passung)
            var parts = new List<string>();
            void Add(string name, int v)
            {
                if (v != 0) parts.Add($"{name} {(v > 0 ? "+" : "−")}{System.Math.Abs(v)}");
            }
            Add("STR", a.strength);
            Add("INT", a.intelligence);
            Add("RES", a.resilience);
            Add("DEX", a.dexterity);
            var effect = parts.Count == 0 ? "kein Bonus" : string.Join(", ", parts);
            return $"{race.DisplayName}: {(score > 0 ? "passt gut" : "passt schlecht, Malus")} ({effect})";
        }

        /// <summary>Warum es nicht geht, in einem kurzen Satz.</summary>
        public static string Reason(EquipResult result, ItemDefinition item)
        {
            switch (result)
            {
                case EquipResult.Ok: return "";
                case EquipResult.NotInInventory: return $"Kein freies Exemplar von {item?.DisplayName} mehr.";
                case EquipResult.AlreadyEquipped: return "Trägt die Figur schon.";
                case EquipResult.BlockedByTwoHandedWeapon: return "Geht nicht: Die Waffe braucht beide Hände.";
                case EquipResult.BlocksShield: return "Geht nicht: Erst den Schild ablegen.";
                case EquipResult.UnknownUnit: return "Wähle zuerst eine Figur.";
                default: return "Passt hier nicht.";
            }
        }

        /// <summary>Unterschiede zweier Profile, z. B. „RES 13 → 19“. Leer, wenn sich nichts ändert.</summary>
        public static string Change(CombatProfile before, CombatProfile after)
        {
            if (before == null || after == null) return "";
            var parts = new List<string>();
            void Add(string name, int a, int b)
            {
                if (a != b) parts.Add($"{name} {a} → {b}");
            }
            if (before.IsRanged != after.IsRanged) parts.Add($"{Role(before)} → {Role(after)}");
            Add("Reichweite", before.Range, after.Range);
            var ta = before.AttackTicks(Rules);
            var tb = after.AttackTicks(Rules);
            if (ta != tb) parts.Add($"Schlag alle {Seconds(ta)} → {Seconds(tb)}");
            Add("Schaden", before.HitDamage(Rules), after.HitDamage(Rules));
            var ca = before.CritChance(Rules);
            var cb = after.CritChance(Rules);
            if (ca != cb) parts.Add($"Krit {ca} % → {cb} %");
            var ma = before.MoveTicks(Rules);
            var mb = after.MoveTicks(Rules);
            if (ma != mb) parts.Add(mb > ma ? "langsamer" : "schneller");
            Add("STR", before.Attributes.strength, after.Attributes.strength);
            Add("INT", before.Attributes.intelligence, after.Attributes.intelligence);
            Add("RES", before.Attributes.resilience, after.Attributes.resilience);
            Add("DEX", before.Attributes.dexterity, after.Attributes.dexterity);
            return string.Join(", ", parts);
        }

        /// <summary>Kampfwerte einer Figur: Rasse + Variante + Seltenheit + Ausrüstung.</summary>
        public static CombatProfile Profile(UnitVariantDefinition variant, Rarity rarity, Loadout<ItemDefinition> loadout)
        {
            var attributes = default(Attributes);
            IReadOnlyList<ElementResistance> resistances = null;
            if (variant != null && variant.TryGetAttributes(rarity, out var a))
            {
                attributes = a;
                resistances = variant.FindTier(rarity).resistances;
            }
            // CP-18: Reittiere geben je nach Rasse Bonus oder Malus (Ork auf Pferd, Engel auf Höllenross …).
            if (variant != null && loadout != null)
                foreach (var item in loadout.All)
                    if (item != null) attributes = attributes + item.FitFor(variant.Race);
            return CombatProfile.Build(attributes, resistances, loadout);
        }

        public static CombatProfile Profile(UnitVariantDefinition variant, Rarity rarity, IEnumerable<ItemDefinition> items)
        {
            var loadout = new Loadout<ItemDefinition>();
            if (items != null)
                foreach (var item in items)
                    if (item != null) loadout.Equip(item);
            return Profile(variant, rarity, loadout);
        }
    }
}
