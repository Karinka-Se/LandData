using System.Globalization;
using LandData.Models;
using LandData.Services;

namespace LandData.ViewModels
{
    public class RuleEditViewModel : ViewModelBase
    {
        private readonly RegionService _service;
        private readonly int _ruleId;
        private string _errorMessage = "";

        public string Title { get; }

        // Поля ввода. Окно только записывает в них, поэтому обычных свойств достаточно
        public string ValueText { get; set; }
        public string ValueNumberText { get; set; }      // число в процентах: "7,5"
        public DateTime? EditionDate { get; set; }
        public string Comment { get; set; }
        public string Note { get; set; }

        // Меняется после открытия окна, поэтому уведомляем через SetProperty
        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        public RelayCommand SaveCommand { get; }

        // Окно подписывается и закрывается, когда сохранение прошло
        public event Action? CloseRequested;

        public RuleEditViewModel(RegionRule rule, RegionService service)
        {
            _service = service;
            _ruleId = rule.Id;

            Title = $"{rule.Region.Name}: {rule.CategoryName}";
            ValueText = rule.ValueText ?? "";
            ValueNumberText = rule.ValueNumber is null ? "" : (rule.ValueNumber.Value * 100).ToString("0.##");
            EditionDate = rule.EditionDate;
            Comment = rule.Comment ?? "";
            Note = rule.Note ?? "";

            SaveCommand = new RelayCommand(_ => Save());
        }

        private void Save()
        {
            decimal? number = null;

            if (!string.IsNullOrWhiteSpace(ValueNumberText))
            {
                string text = ValueNumberText.Trim().Replace(',', '.');
                if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var percent)
                    || percent < 0 || percent > 100)
                {
                    ErrorMessage = "Число должно быть от 0 до 100, например: 7,5";
                    return;
                }
                number = percent / 100;      // в базе храним долю: 7,5% -> 0.075
            }

            try
            {
                _service.UpdateRule(_ruleId, Clean(ValueText), number,
                                    EditionDate, Clean(Comment), Clean(Note));
                CloseRequested?.Invoke();
            }
            catch (Exception ex)
            {
                ErrorMessage = "Не удалось сохранить данные: " + ex.Message;
            }
        }

        private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    }
}