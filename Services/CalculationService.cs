
using System.Globalization;
using System.Text.RegularExpressions;
using LandData.Models;

namespace LandData.Services
{
    public class CalculationService
    {
        public List<CalculationResult> Calculate(
            Region? region,
            decimal cadastralValue,
            DateTime calculationDate,
            bool isAuctionLease,
            decimal rentPaid)
        {
            var results = new List<CalculationResult>();

            if (region == null || cadastralValue <= 0)
                return results;

            var rules = region.Rules
                .GroupBy(x => x.Category)
                .ToDictionary(x => x.Key, x => x.First());

            // Ст. 39.18
            if (rules.TryGetValue(RuleCategory.Buyout3918, out var rule3918))
            {
                decimal percent = GetPercent(rule3918, 100m);

                AddResult(results, rule3918.CategoryName,
                    percent, cadastralValue,
                    "Выкуп по ст. 39.18.");
            }

            // Ст. 39.20 — жилой дом
            if (rules.TryGetValue(RuleCategory.Buyout3920House, out var houseRule))
            {
                decimal percent = GetPercent(houseRule, 3m);

                AddResult(results, houseRule.CategoryName,
                    percent, cadastralValue,
                    "Обычный сценарий выкупа жилого дома.");

                if (isAuctionLease)
                {
                    decimal amount = Math.Max(0, cadastralValue - rentPaid);

                    results.Add(new CalculationResult
                    {
                        Basis = houseRule.CategoryName,
                        Rate = "100% − уплаченная аренда",
                        Amount = amount,
                        Description = "Условный сценарий для аренды с торгов."
                    });
                }
            }

            // Ст. 39.20 — иные случаи
            if (rules.TryGetValue(RuleCategory.Buyout3920Other, out var otherRule))
            {
                decimal percent = calculationDate.Date <= new DateTime(2025, 12, 31)
                    ? 50m
                    : calculationDate.Date <= new DateTime(2026, 12, 31)
                        ? 70m
                        : 100m;

                AddResult(results, otherRule.CategoryName,
                    percent, cadastralValue,
                    $"Процент определяется датой расчёта: {calculationDate:dd.MM.yyyy}.");
            }

            // Перераспределение
            if (rules.TryGetValue(RuleCategory.Redistribution, out var redistributionRule))
            {
                decimal firstPercent = GetPercent(redistributionRule, 7.5m);
                decimal secondPercent = GetSecondPercent(redistributionRule, 25m);

                AddResult(results, "Перераспределение — первичное",
                    firstPercent, cadastralValue,
                    "Первичное перераспределение.");

                AddResult(results, "Перераспределение — повторное",
                    secondPercent, cadastralValue,
                    "Повторное перераспределение.");
            }

            // Выкуп через 3 года аренды
            if (rules.TryGetValue(RuleCategory.BuyoutAfter3Years, out var threeYearsRule))
            {
                decimal percent = GetPercent(threeYearsRule, 15m);

                AddResult(results, threeYearsRule.CategoryName,
                    percent, cadastralValue,
                    "При наличии предусмотренных правилом условий аренды.");
            }

            // Жилой дом КФХ
            if (rules.TryGetValue(RuleCategory.FarmHouse, out var farmRule))
            {
                results.Add(new CalculationResult
                {
                    Basis = farmRule.CategoryName,
                    Rate = "Возможно",
                    Amount = null,
                    Description = farmRule.ValueText ?? "Требуется проверка условий."
                });
            }

            // Мораторий
            if (rules.TryGetValue(RuleCategory.Moratorium, out var moratoriumRule))
            {
                results.Add(new CalculationResult
                {
                    Basis = moratoriumRule.CategoryName,
                    Rate = "Особое условие",
                    Amount = null,
                    Description = moratoriumRule.ValueText
                        ?? moratoriumRule.Comment
                        ?? "Проверьте условия моратория."
                });
            }

            return results;
        }

        private static void AddResult(
            List<CalculationResult> results,
            string basis,
            decimal percent,
            decimal cadastralValue,
            string description)
        {
            results.Add(new CalculationResult
            {
                Basis = basis,
                Rate = percent.ToString("0.##") + "%",
                Amount = cadastralValue * percent / 100m,
                Description = description
            });
        }

        private static decimal GetPercent(RegionRule rule, decimal fallback)
        {
            if (rule.ValueNumber.HasValue)
            {
                // ValueNumber хранится в долях: 0.075 = 7.5%
                return rule.ValueNumber.Value * 100m;
            }

            return ExtractPercentages(rule.ValueText).FirstOrDefault(fallback);
        }

        private static decimal GetSecondPercent(RegionRule rule, decimal fallback)
        {
            var percentages = ExtractPercentages(rule.ValueText);

            if (percentages.Count >= 2)
                return percentages[1];

            return fallback;
        }

        private static List<decimal> ExtractPercentages(string? text)
        {
            var result = new List<decimal>();

            if (string.IsNullOrWhiteSpace(text))
                return result;

            var matches = Regex.Matches(
                text,
                @"(\d+(?:[.,]\d+)?)\s*%");

            foreach (Match match in matches)
            {
                string number = match.Groups[1].Value.Replace(',', '.');

                if (decimal.TryParse(
                    number,
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out decimal value))
                {
                    result.Add(value);
                }
            }

            return result;
        }
    }
}
