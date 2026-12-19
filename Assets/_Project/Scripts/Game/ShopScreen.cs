using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WarOfChampions.Core;
using WarOfChampions.Core.Economy;
using WarOfChampions.Data;

namespace WarOfChampions.Game
{
    /// <summary>
    /// CP-22: Shop mit drei Kisten. Chancen je Seltenheit und Garantie stehen sichtbar dabei (UX-Leitlinie, Lootbox-Regeln).
    /// Bezahlt wird nur mit Spielwährung (Gold aus Siegen, Kristalle aus ersten Siegen). Kein Echtgeld.
    /// </summary>
    public class ShopScreen : UiScreen
    {
        [SerializeField] private GameSession session;

        private readonly List<ChestType> chests = Chests.Default;
        private readonly List<Text> guaranteeTexts = new List<Text>();
        private readonly List<UiButton> buyButtons = new List<UiButton>();
        private Text walletText;
        private Text resultText;

        private void Awake()
        {
            if (session == null) session = FindAnyObjectByType<GameSession>();
        }

        public static string CurrencyName(Currency c) => c == Currency.Gold ? "Gold" : "Kristalle";

        protected override void Build()
        {
            BuildCanvas("Shop-UI");
            Label("Shop", 24, Gold, new Vector2(0, 155));
            walletText = Label("", 13, Gold, new Vector2(200, 158), new Vector2(220, 24), TextAnchor.MiddleRight);
            Label("Jede Kiste enthält 3 Gegenstände. Die Chancen gelten für jeden Gegenstand einzeln.", 10, Muted, new Vector2(0, 132), new Vector2(560, 20));

            for (var i = 0; i < chests.Count; i++)
            {
                var c = chests[i];
                var x = -205 + i * 205;
                Label(c.Name, 18, Gold, new Vector2(x, 105), new Vector2(190, 26));
                var lines = new List<string>();
                for (var r = 0; r < RarityUtil.Count; r++)
                {
                    if (c.OddsPermille[r] <= 0) continue;
                    var color = ColorUtility.ToHtmlStringRGB(ArmyText.RarityColor((Rarity)r));
                    lines.Add($"<color=#{color}>{RarityUtil.GermanName((Rarity)r)}</color>  {ConverterScreen.Percent(c.OddsPermille[r])}");
                }
                Label(string.Join("\n", lines), 11, Color.white, new Vector2(x, 45), new Vector2(170, 90));
                guaranteeTexts.Add(Label("", 10, Muted, new Vector2(x, -12), new Vector2(190, 30)));
                var index = i;
                buyButtons.Add(Button($"Kaufen: {c.Price} {CurrencyName(c.Currency)}", 13, new Vector2(x, -45), new Vector2(180, 32), () => Buy(index), Gold, Background));
            }

            resultText = Label("", 13, Color.white, new Vector2(0, -105), new Vector2(600, 60));
            Label("Gold gibt es für jeden Sieg in einem Level, Kristalle für den ersten Sieg. Echtgeld gibt es nicht.", 10, Muted, new Vector2(0, -155), new Vector2(600, 20));
        }

        protected override void Refresh()
        {
            if (canvas == null || session == null) return;
            var p = session.Progress;
            walletText.text = $"Gold {p.Gold}   Kristalle {p.Crystals}";
            for (var i = 0; i < chests.Count; i++)
            {
                var c = chests[i];
                var left = Chests.UntilGuarantee(c, p.ChestPity(c.Id));
                guaranteeTexts[i].text = c.GuaranteeAfter <= 0 ? "" :
                    $"Garantie: {RarityUtil.GermanName(c.GuaranteeRarity)} oder besser spätestens in {left} {(left == 1 ? "Kiste" : "Kisten")}";
                var affordable = p.Balance(c.Currency) >= c.Price;
                buyButtons[i].Image.color = affordable ? Gold : ButtonColor;
                buyButtons[i].Text.color = affordable ? Background : Muted;
            }
        }

        private IReadOnlyList<ItemDefinition> Pool(Rarity r)
        {
            var list = new List<ItemDefinition>();
            foreach (var item in session.Catalog)
                if (item != null && item.Rarity == r) list.Add(item);
            return list;
        }

        private void Buy(int index)
        {
            if (session == null) return;
            var c = chests[index];
            var p = session.Progress;
            if (!p.TrySpend(c.Currency, c.Price))
            {
                resultText.text = $"<color=#F0646E>Zu wenig {CurrencyName(c.Currency)}: Du brauchst {c.Price}, hast {p.Balance(c.Currency)}.</color>";
                return;
            }
            var result = Chests.Open(c, p.ChestPity(c.Id), p.Random, Pool);
            p.SetChestPity(c.Id, result.PityAfter);
            var parts = new List<string>();
            foreach (var (item, rarity) in result.Items)
            {
                session.Army.Inventory.Add(item);
                var color = ColorUtility.ToHtmlStringRGB(ArmyText.RarityColor(rarity));
                parts.Add($"<color=#{color}>{item.DisplayName} ({RarityUtil.GermanName(rarity)})</color>");
            }
            session.Save();
            resultText.text = $"{c.Name} geöffnet: {string.Join(", ", parts)}" + (result.GuaranteeUsed ? "\n<color=#78E68C>Garantie eingelöst!</color>" : "") +
                              "\n<size=10>Die Gegenstände liegen jetzt im Inventar.</size>";
            Refresh();
        }

        /// <summary>Nur für Vorschaubilder: eine Eisenkiste öffnen.</summary>
        private void PreparePreview() => Buy(1);
    }
}
