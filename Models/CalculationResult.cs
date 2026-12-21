
namespace LandData.Models
{
    public class CalculationResult
    {
        public string Basis { get; set; } = "";
        public string Rate { get; set; } = "";
        public decimal? Amount { get; set; }
        public string Description { get; set; } = "";

        public string AmountText =>
            Amount.HasValue
                ? Amount.Value.ToString("N2") + " ₽"
                : "Не рассчитывается";
    }
}
