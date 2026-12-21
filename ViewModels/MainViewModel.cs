using System.Collections.ObjectModel;
using LandData.Models;
using LandData.Services;
using System.Windows;
using System.Windows.Input;

namespace LandData.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private readonly RegionService _service = new();
        private List<Region> _allRegions;
        private RegionRule? _selectedRule;
        private string _searchText = "";
        private Region? _selectedRegion;


        public CalculationViewModel Calculation { get; }


        private readonly ExcelExportService _exportService = new();

        public ICommand ExportAllCommand { get; }
        public ICommand ExportFilteredCommand { get; }
        public ICommand ShowHistoryCommand { get; }

        // Список, который показывает окно (после фильтра по поиску)
        public ObservableCollection<Region> Regions { get; } = new();

        public MainViewModel()
        {
            _allRegions = _service.GetAll();
            ApplyFilter();

            Calculation = new CalculationViewModel();

            EditRuleCommand = new RelayCommand(_ => EditRule(), _ => SelectedRule != null);

            ExportAllCommand = new RelayCommand(_ => ExportAll());
            ExportFilteredCommand = new RelayCommand(_ => ExportFiltered());
            ShowHistoryCommand = new RelayCommand(_ => ShowHistory());
        }

        public string SearchText
        {
            get => _searchText;
            set { if (SetProperty(ref _searchText, value)) ApplyFilter(); }
        }


        public Region? SelectedRegion
        {
            get => _selectedRegion;
            set
            {
                if (SetProperty(ref _selectedRegion, value))
                {
                    Calculation.SelectedRegion = value;
                }
            }
        }


        private void ApplyFilter()
        {
            string text = SearchText.Trim();
            var found = _allRegions.Where(r =>
                text == "" ||
                r.Name.Contains(text, StringComparison.CurrentCultureIgnoreCase) ||
                r.Code.StartsWith(text));

            Regions.Clear();
            foreach (var region in found) Regions.Add(region);
        }

        public RegionRule? SelectedRule
        {
            get => _selectedRule;
            set => SetProperty(ref _selectedRule, value);
        }

        public ICommand EditRuleCommand { get; }

        private void EditRule()
        {
            if (SelectedRule == null) return;

            int regionId = SelectedRegion?.Id ?? 0;
            var viewModel = new RuleEditViewModel(SelectedRule, _service);
            var window = new Views.RuleEditWindow(viewModel) { Owner = Application.Current.MainWindow };

            if (window.ShowDialog() == true)
                Reload(regionId);
        }

        // Перечитываем базу и возвращаемся к тому же региону
        private void Reload(int regionId)
        {
            _allRegions = _service.GetAll();
            ApplyFilter();
            SelectedRegion = Regions.FirstOrDefault(r => r.Id == regionId);
        }


        private void ExportAll()
        {
            ExportRegions(_allRegions);
        }

        private void ExportFiltered()
        {
            ExportRegions(Regions);
        }

        private void ExportRegions(IEnumerable<Region> regions)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Экспорт данных в Excel",
                Filter = "Файлы Excel (*.xlsx)|*.xlsx",
                FileName = "Данные_регионов.xlsx",
                DefaultExt = ".xlsx",
                AddExtension = true
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                _exportService.Export(regions, dialog.FileName);

                MessageBox.Show(
                    "Экспорт успешно завершён!",
                    "Экспорт Excel",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка экспорта: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void ShowHistory()
        {
            var window = new Views.HistoryWindow
            {
                Owner = Application.Current.MainWindow
            };

            window.ShowDialog();
        }

    }
}