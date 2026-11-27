using System.Windows;
using LandData.ViewModels;

namespace LandData.Views
{
    public partial class RuleEditWindow : Window
    {
        public RuleEditWindow(RuleEditViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            viewModel.CloseRequested += () => DialogResult = true;   // закрывает окно
        }
    }
}