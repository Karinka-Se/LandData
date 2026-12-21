using System.Globalization;
using System.Text.RegularExpressions;
using LandData.Models;

namespace LandData.Services
{
    // Выполняет расчёт стоимости участка по правилам региона.
    public class CalculationService
    {
        // Рассчитывает суммы по всем доступным основаниям региона.
        public List<CalculationResult> Calculate(
            Region? region,
            decimal cadastralValue,
            DateTime calculationDate,
            bool isAuctionLease,
            decimal rentPaid)
        {
            // Список, в который будут добавляться результаты расчётов.
            var results = new List<CalculationResult>();

            // Проверяем, выбран ли регион и введена ли правильная стоимость.
            if (region == null || cadastralValue <= 0)
                return results;

            // Группируем правила по категориям, чтобы быстро находить нужные.
            // Если в категории несколько правил, берём первое.
            var rules = region.Rules
                .GroupBy(x => x.Category)
                .ToDictionary(x => x.Key, x => x.First());

            // Ст. 39.18
            // Рассчитываем стоимость выкупа по этому основанию.
            if (rules.TryGetValue(RuleCategory.Buyout3918, out var rule3918))
            {
                // Получаем процент из правила или используем значение по умолчанию.
                decimal percent = GetPercent(rule3918, 100m);

                AddResult(results, rule3918.CategoryName,
                    percent, cadastralValue,
                    "Выкуп по ст. 39.18.");
            }

            // Ст. 39.20 — жилой дом
            // Рассчитываем обычный вариант выкупа жилого дома.
            if (rules.TryGetValue(RuleCategory.Buyout3920House, out var houseRule))
            {
                decimal percent = GetPercent(houseRule, 3m);

                AddResult(results, houseRule.CategoryName,
                    percent, cadastralValue,
                    "Обычный сценарий выкупа жилого дома.");

                // Дополнительно рассчитываем вариант для аренды с торгов.
                if (isAuctionLease)
                {
                    // Вычитаем уже уплаченную аренду из кадастровой стоимости.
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
            // Определяем процент в зависимости от даты расчёта.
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
            // Показываем стоимость первичного и повторного перераспределения.
            if (rules.TryGetValue(RuleCategory.Redistribution, out var redistributionRule))
            {
                // Получаем процент для первого перераспределения.
                decimal firstPercent = GetPercent(redistributionRule, 7.5m);

                // Получаем процент для повторного перераспределения.
                decimal secondPercent = GetSecondPercent(redistributionRule, 25m);

                AddResult(results, "Перераспределение — первичное",
                    firstPercent, cadastralValue,
                    "Первичное перераспределение.");

                AddResult(results, "Перераспределение — повторное",
                    secondPercent, cadastralValue,
                    "Повторное перераспределение.");
            }

            // Выкуп через 3 года аренды
            // Рассчитываем стоимость выкупа при выполнении условий аренды.
            if (rules.TryGetValue(RuleCategory.BuyoutAfter3Years, out var threeYearsRule))
            {
                decimal percent = GetPercent(threeYearsRule, 15m);

                AddResult(results, threeYearsRule.CategoryName,
                    percent, cadastralValue,
                    "При наличии предусмотренных правилом условий аренды.");
            }

            // Жилой дом КФХ
            // Показываем информацию о возможности строительства или выкупа.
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
            // Показываем информацию о действующих ограничениях.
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

            // Возвращаем все найденные результаты.
            return results;
        }

        // Добавляет результат процентного расчёта в общий список.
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

        // Получает первый процент из числового значения или текстового описания правила.
        // Если процент не найден, возвращает значение по умолчанию.
        private static decimal GetPercent(RegionRule rule, decimal fallback)
        {
            if (rule.ValueNumber.HasValue)
            {
                // ValueNumber хранится в долях: 0.075 = 7.5%.
                return rule.ValueNumber.Value * 100m;
            }

            return ExtractPercentages(rule.ValueText).FirstOrDefault(fallback);
        }

        // Получает второй процент из текстового описания правила.
        // Если второго процента нет, использует значение по умолчанию.
        private static decimal GetSecondPercent(RegionRule rule, decimal fallback)
        {
            var percentages = ExtractPercentages(rule.ValueText);

            if (percentages.Count >= 2)
                return percentages[1];

            return fallback;
        }

        // Находит все проценты, записанные в тексте правила.
        private static List<decimal> ExtractPercentages(string? text)
        {
            // Список найденных процентов.
            var result = new List<decimal>();

            // Если текст пустой, возвращаем пустой список.
            if (string.IsNullOrWhiteSpace(text))
                return result;

            // Ищем числа, после которых стоит знак процента.
            var matches = Regex.Matches(
                text,
                @"(\d+(?:[.,]\d+)?)\s*%");

            foreach (Match match in matches)
            {
                // Заменяем запятую на точку для правильного чтения числа.
                string number = match.Groups[1].Value.Replace(',', '.');

                // Преобразуем найденный текст в число и добавляем его в список.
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