using System.Collections.ObjectModel;
using System.Globalization;
using LandData.Models;
using LandData.Services;

namespace LandData.ViewModels
{
    // Управляет данными и работой калькулятора.
    public class CalculationViewModel : ViewModelBase
    {
        // Сервис, который выполняет расчёты.
        private readonly CalculationService _service = new();

        // Выбранный регион.
        private Region? _selectedRegion;

        // Введённая кадастровая стоимость в виде текста.
        private string _cadastralValueText = "";

        // Введённая сумма уплаченной аренды.
        private string _rentPaidText = "";

        // Дата, на которую выполняется расчёт.
        private DateTime _calculationDate = DateTime.Today;

        // Показывает, относится ли аренда к аренде с торгов.
        private bool _isAuctionLease;

        // Коллекция результатов, отображаемых в таблице.
        public ObservableCollection<CalculationResult> Results { get; } = new();

        // Хранит выбранный регион и запускает пересчёт при его изменении.
        public Region? SelectedRegion
        {
            get => _selectedRegion;
            set
            {
                if (SetProperty(ref _selectedRegion, value))
                    Recalculate();
            }
        }

        // Хранит кадастровую стоимость и запускает пересчёт при её изменении.
        public string CadastralValueText
        {
            get => _cadastralValueText;
            set
            {
                if (SetProperty(ref _cadastralValueText, value))
                    Recalculate();
            }
        }

        // Хранит сумму уплаченной аренды и запускает пересчёт при её изменении.
        public string RentPaidText
        {
            get => _rentPaidText;
            set
            {
                if (SetProperty(ref _rentPaidText, value))
                    Recalculate();
            }
        }

        // Хранит дату расчёта и обновляет результаты при её изменении.
        public DateTime CalculationDate
        {
            get => _calculationDate;
            set
            {
                if (SetProperty(ref _calculationDate, value))
                    Recalculate();
            }
        }

        // Хранит состояние флажка аренды с торгов.
        public bool IsAuctionLease
        {
            get => _isAuctionLease;
            set
            {
                if (SetProperty(ref _isAuctionLease, value))
                    Recalculate();
            }
        }

        // Проверяет введённые данные и возвращает сообщение об ошибке, если она есть.
        public string InputError
        {
            get
            {
                // Проверяем, введена ли кадастровая стоимость.
                if (string.IsNullOrWhiteSpace(CadastralValueText))
                    return "Введите кадастровую стоимость участка.";

                // Проверяем, что стоимость является положительным числом.
                if (!TryParseMoney(CadastralValueText, out decimal value) || value <= 0)
                    return "Введите корректную кадастровую стоимость.";

                // Проверяем, что сумма аренды неотрицательная и введена правильно.
                if (!string.IsNullOrWhiteSpace(RentPaidText) &&
                    (!TryParseMoney(RentPaidText, out decimal rent) || rent < 0))
                    return "Проверьте сумму уплаченной аренды.";

                return "";
            }
        }

        // Показывает, есть ли результаты для отображения.
        public bool HasResults => Results.Count > 0;

        // Создаёт ViewModel и при необходимости устанавливает выбранный регион.
        public CalculationViewModel(Region? region = null)
        {
            _selectedRegion = region;
        }

        // Выполняет повторный расчёт при изменении входных данных.
        private void Recalculate()
        {
            // Удаляем предыдущие результаты, чтобы показать новые.
            Results.Clear();

            // Проверяем кадастровую стоимость перед расчётом.
            if (!TryParseMoney(CadastralValueText, out decimal cadastralValue) ||
                cadastralValue <= 0)
            {
                OnPropertyChanged(nameof(InputError));
                OnPropertyChanged(nameof(HasResults));
                return;
            }

            // Если сумма аренды не указана, считаем её равной нулю.
            decimal rentPaid = 0;

            // Проверяем правильность введённой суммы аренды.
            if (!string.IsNullOrWhiteSpace(RentPaidText) &&
                !TryParseMoney(RentPaidText, out rentPaid))
            {
                OnPropertyChanged(nameof(InputError));
                OnPropertyChanged(nameof(HasResults));
                return;
            }

            // Передаём данные в сервис для выполнения расчётов.
            var results = _service.Calculate(
                SelectedRegion,
                cadastralValue,
                CalculationDate,
                IsAuctionLease,
                rentPaid);

            // Добавляем полученные результаты в коллекцию для отображения.
            foreach (var result in results)
                Results.Add(result);

            // Обновляем сообщения об ошибках и состояние наличия результатов.
            OnPropertyChanged(nameof(InputError));
            OnPropertyChanged(nameof(HasResults));
        }

        // Преобразует введённый текст в денежное число.
        // Поддерживает ввод с пробелами и десятичной запятой.
        private static bool TryParseMoney(string? text, out decimal value)
        {
            value = 0;

            // Проверяем, что пользователь что-то ввёл.
            if (string.IsNullOrWhiteSpace(text))
                return false;

            // Убираем пробелы и заменяем десятичную запятую на точку.
            string normalized = text
                .Replace(" ", "")
                .Replace("\u00A0", "")
                .Replace(',', '.');

            // Пробуем преобразовать текст в число.
            return decimal.TryParse(
                normalized,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out value);
        }
    }
}