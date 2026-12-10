
using System.Windows;
using LandData.Services;

namespace LandData.Views
{
    public partial class HistoryWindow : Window
    {
        public HistoryWindow()
        {
            InitializeComponent();

            var service = new RegionService();
            DataContext = service.GetHistory();
        }
    }
}
