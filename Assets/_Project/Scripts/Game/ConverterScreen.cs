using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WarOfChampions.Core;
using WarOfChampions.Core.Economy;
using WarOfChampions.Data;

namespace WarOfChampions.Game
{
    /// <summary>
    /// CP-21: Konverter. Übrige Gegenstände einer Seltenheit einlegen, mit sichtbarer Chance auf die nächste Stufe.
    /// Die letzte Kopie jedes Gegenstands und angelegte Ausrüstung werden nie genommen. Pech-Schutz steht dabei.
    /// </summary>
    public class ConverterScreen : UiScreen
    {
        public enum Target { All, Weapon, Armor, Shield, Mount }

        [SerializeField] private GameSession session;

        private readonly ConverterRules rules = ConverterRules.Default;
        private Rarity rarity = Rarity.Common;
        private Target target = Target.All;
        private int count = 8;
        private readonly List<UiButton> rarityTabs = new List<UiButton>();
        private readonly List<UiButton> targetTabs = new List<UiButton>();
        private Text spareText;
        private Text countText;
        private Text chanceText;
        private Text inputText;
        private Text resultText;
        private UiButton convertButton;

        private void Awake()
        {
            if (session == null) session = FindAnyObjectByType<GameSession>();
        }

        protected override void Build()
        {
            BuildCanvas("Konverter-UI");
            Label("Konverter", 24, Gold, new Vector2(0, 155));
            Label("Lege übrige Gegenstände einer Seltenheit hinein. Mit etwas Glück kommt einer der nächsten Stufe heraus.", 10, Muted, new Vector2(0, 132), new Vector2(560, 20));

            for (var i = 0; i < RarityUtil.Count - 1; i++)
            {
                var r = (Rarity)i;
                rarityTabs.Add(Button(RarityUtil.GermanName(r), 11, new Vector2(-255 + i * 102, 105), new Vector2(96, 26), () => { rarity = r; count = rules.MaxItems(r); Refresh(); },
                    textColor: ArmyText.RarityColor(r)));
            }

            spareText = Label("", 11, Muted, new Vector2(-150, 70), new Vector2(300, 20));
            Button("−", 18, new Vector2(-230, 45), new Vector2(34, 28), () => { count--; Refresh(); });
            countText = Label("", 16, Color.white, new Vector2(-170, 45), new Vector2(80, 28));
            Button("+", 18, new Vector2(-110, 45), new Vector2(34, 28), () => { count++; Refresh(); });
            Button("Für 100 %", 11, new Vector2(-45, 45), new Vector2(80, 28), () => { count = rules.MaxItems(rarity); Refresh(); });

            Label("Was soll herauskommen?", 11, Muted, new Vector2(165, 70), new Vector2(260, 20));
            var names = new[] { "Alles", "Waffe", "Rüstung", "Schild", "Reittier" };
            for (var i = 0; i < names.Length; i++)
            {
                var t = (Target)i;
                targetTabs.Add(Button(names[i], 11, new Vector2(65 + i * 52, 45), new Vector2(50, 28), () => { target = t; Refresh(); }));
            }

            chanceText = Label("", 15, Color.white, new Vector2(0, 0), new Vector2(600, 50));
            inputText = Label("", 10, Muted, new Vector2(0, -40), new Vector2(600, 30));
            convertButton = Button("Umwandeln!", 20, new Vector2(0, -85), new Vector2(200, 40), Convert, Gold, Background);
            resultText = Label("", 14, Color.white, new Vector2(0, -135), new Vector2(600, 40));
        }

        private Core.Army.Army<UnitVariantDefinition, ItemDefinition> Army => session != null ? session.Army : null;

        private bool Matches(ItemDefinition item)
        {
            switch (target)
            {
                case Target.Weapon: return item.Slot == EquipmentSlot.Weapon;
                case Target.Armor: return item.Slot == EquipmentSlot.Armor || item.Slot == EquipmentSlot.Helmet;
                case Target.Shield: return item.Slot == EquipmentSlot.Shield;
                case Target.Mount: return item.Slot == EquipmentSlot.Mount;
                default: return true;
            }
        }

        /// <summary>Mögliche Ergebnisse einer Stufe. Gibt es in der gewählten Art nichts, dann alles dieser Stufe.</summary>
        private IReadOnlyList<ItemDefinition> Pool(Rarity r)
        {
            var all = new List<ItemDefinition>();
            var match = new List<ItemDefinition>();
            if (session != null)
                foreach (var item in session.Catalog)
                    if (item != null && item.Rarity == r)
                    {
                        all.Add(item);
                        if (Matches(item)) match.Add(item);
                    }
            return match.Count > 0 ? match : all;
        }

        private List<ItemDefinition> Candidates()
        {
            var list = new List<ItemDefinition>();
            var army = Army;
            if (army == null) return list;
            foreach (var item in army.Inventory.Items)
                if (item != null && item.Rarity == rarity && army.Inventory.Count(item) > 1) list.Add(item);
            return list;
        }

        private int Spare()
        {
            var army = Army;
            var n = 0;
            foreach (var item in Candidates()) n += army.Inventory.Count(item) - 1;
            return n;
        }

        protected override void Refresh()
        {
            if (canvas == null) return;
            for (var i = 0; i < rarityTabs.Count; i++) rarityTabs[i].Image.color = (Rarity)i == rarity ? Selected : ButtonColor;
            for (var i = 0; i < targetTabs.Count; i++) targetTabs[i].Image.color = (Target)i == target ? Selected : ButtonColor;

            var spare = Spare();
            var max = rules.MaxItems(rarity);
            count = Mathf.Clamp(count, rules.MinItems, Mathf.Max(rules.MinItems, max));
            spareText.text = $"Übrig (ohne letzte Kopie): {spare} Stück";
            countText.text = $"{count} Stück";

            var next = (Rarity)((int)rarity + 1);
            var pity = session != null ? session.Progress.Pity(rarity) : 0;
            var baseChance = rules.Chance(rarity, count);
            var total = rules.ChanceWithPity(rarity, count, pity);
            var nextName = $"<color=#{ColorUtility.ToHtmlStringRGB(ArmyText.RarityColor(next))}>{RarityUtil.GermanName(next)}</color>";
            chanceText.text = $"Chance auf {nextName}: {Percent(baseChance)}" + (pity > 0 ? $" + Pech-Schutz {Percent(pity)} = <b>{Percent(total)}</b>" : "") +
                              $"\n<size=11>Sonst bekommst du 1 zufälligen Gegenstand der Stufe {RarityUtil.GermanName(rarity)}. Pro Stück {Percent(rules.PerItem(rarity))}.</size>";

            var inputs = Converter.PickInputs(Candidates(), i => Army.Inventory.Count(i), count);
            var ok = inputs.Count > 0;
            convertButton.Enabled = ok;
            convertButton.Image.color = ok ? Gold : ButtonColor;
            convertButton.Text.color = ok ? Background : Muted;
            if (!ok) inputText.text = $"<color=#F0646E>Nicht genug übrige Gegenstände: Du brauchst {count}, hast {spare}.</color>";
            else
            {
                var parts = new List<string>();
                foreach (var (item, n) in inputs) parts.Add($"{n}× {item.DisplayName}");
                inputText.text = "Wird eingelegt: " + string.Join(", ", parts);
            }
        }

        /// <summary>Promille als Prozent, z. B. 125 → „12,5 %“, 1000 → „100 %“.</summary>
        public static string Percent(int permille) => permille % 10 == 0 ? $"{permille / 10} %" : $"{permille / 10},{permille % 10} %";

        private void Convert()
        {
            var army = Army;
            if (army == null || session == null) return;
            var inputs = Converter.PickInputs(Candidates(), i => army.Inventory.Count(i), count);
            if (inputs.Count == 0) { Refresh(); return; }
            var progress = session.Progress;
            var result = Converter.Roll(rules, rarity, count, progress.Pity(rarity), progress.Random, Pool);
            if (result.Item == null) { resultText.text = "Für diese Stufe gibt es noch keine Gegenstände."; return; }
            foreach (var (item, n) in inputs)
                for (var i = 0; i < n; i++) army.Inventory.TryTake(item);
            army.Inventory.Add(result.Item);
            progress.SetPity(rarity, result.PityAfter);
            session.Save();

            var color = ColorUtility.ToHtmlStringRGB(ArmyText.RarityColor(result.Rarity));
            resultText.text = result.Upgraded
                ? $"<color=#78E68C>Glück!</color> Du bekommst <color=#{color}>{result.Item.DisplayName} ({RarityUtil.GermanName(result.Rarity)})</color>. Pech-Schutz zurück auf 0."
                : $"Diesmal nicht: <color=#{color}>{result.Item.DisplayName} ({RarityUtil.GermanName(result.Rarity)})</color>. Pech-Schutz jetzt {Percent(result.PityAfter)}.";
            Refresh();
        }

        /// <summary>Nur für Vorschaubilder.</summary>
        private void PreparePreview()
        {
            // Vorschau: ein Versuch mit 6 Ungewöhnlichen, damit das Ergebnis zu sehen ist.
            rarity = Rarity.Uncommon;
            count = 6;
            Convert();
        }
    }
}
