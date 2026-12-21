
using System.Collections.ObjectModel;
using System.Globalization;
using LandData.Models;
using LandData.Services;

namespace LandData.ViewModels
{
    public class CalculationViewModel : ViewModelBase
    {
        private readonly CalculationService _service = new();

        private Region? _selectedRegion;
        private string _cadastralValueText = "";
        private string _rentPaidText = "";
        private DateTime _calculationDate = DateTime.Today;
        private bool _isAuctionLease;

        public ObservableCollection<CalculationResult> Results { get; } = new();

        public Region? SelectedRegion
        {
            get => _selectedRegion;
            set
            {
                if (SetProperty(ref _selectedRegion, value))
                    Recalculate();
            }
        }

        public string CadastralValueText
        {
            get => _cadastralValueText;
            set
            {
                if (SetProperty(ref _cadastralValueText, value))
                    Recalculate();
            }
        }

        public string RentPaidText
        {
            get => _rentPaidText;
            set
            {
                if (SetProperty(ref _rentPaidText, value))
                    Recalculate();
            }
        }

        public DateTime CalculationDate
        {
            get => _calculationDate;
            set
            {
                if (SetProperty(ref _calculationDate, value))
                    Recalculate();
            }
        }

        public bool IsAuctionLease
        {
            get => _isAuctionLease;
            set
            {
                if (SetProperty(ref _isAuctionLease, value))
                    Recalculate();
            }
        }

        public string InputError
        {
            get
            {
                if (string.IsNullOrWhiteSpace(CadastralValueText))
                    return "Введите кадастровую стоимость участка.";

                if (!TryParseMoney(CadastralValueText, out decimal value) || value <= 0)
                    return "Введите корректную кадастровую стоимость.";

                if (!string.IsNullOrWhiteSpace(RentPaidText) &&
                    (!TryParseMoney(RentPaidText, out decimal rent) || rent < 0))
                    return "Проверьте сумму уплаченной аренды.";

                return "";
            }
        }

        public bool HasResults => Results.Count > 0;

        public CalculationViewModel(Region? region = null)
        {
            _selectedRegion = region;
        }

        private void Recalculate()
        {
            Results.Clear();

            if (!TryParseMoney(CadastralValueText, out decimal cadastralValue) ||
                cadastralValue <= 0)
            {
                OnPropertyChanged(nameof(InputError));
                OnPropertyChanged(nameof(HasResults));
                return;
            }

            decimal rentPaid = 0;

            if (!string.IsNullOrWhiteSpace(RentPaidText) &&
                !TryParseMoney(RentPaidText, out rentPaid))
            {
                OnPropertyChanged(nameof(InputError));
                OnPropertyChanged(nameof(HasResults));
                return;
            }

            var results = _service.Calculate(
                SelectedRegion,
                cadastralValue,
                CalculationDate,
                IsAuctionLease,
                rentPaid);

            foreach (var result in results)
                Results.Add(result);

            OnPropertyChanged(nameof(InputError));
            OnPropertyChanged(nameof(HasResults));
        }

        private static bool TryParseMoney(string? text, out decimal value)
        {
            value = 0;

            if (string.IsNullOrWhiteSpace(text))
                return false;

            string normalized = text
                .Replace(" ", "")
                .Replace("\u00A0", "")
                .Replace(',', '.');

            return decimal.TryParse(
                normalized,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out value);
        }
    }
}
