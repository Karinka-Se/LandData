namespace LandData.Models
{
    // Хранит результат одного расчёта для отображения в таблице.
    public class CalculationResult
    {
        // Название основания, по которому выполнен расчёт.
        public string Basis { get; set; } = "";

        // Процент, по которому рассчитывается сумма.
        public string Rate { get; set; } = "";

        // Рассчитанная сумма. Может отсутствовать, если расчёт невозможен.
        public decimal? Amount { get; set; }

        // Дополнительное пояснение к результату.
        public string Description { get; set; } = "";

        // Возвращает сумму в удобном для отображения денежном формате.
        // Если сумма не рассчитывается, выводит соответствующее сообщение.
        public string AmountText =>
            Amount.HasValue
                ? Amount.Value.ToString("N2") + " ₽"
                : "Не рассчитывается";
    }
}