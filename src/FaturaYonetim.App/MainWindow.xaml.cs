using System.Windows;
using FaturaYonetim.App.ViewModels;

namespace FaturaYonetim.App;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
