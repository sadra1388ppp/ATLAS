using System.Windows;
using ATLAS.Desktop.Configuration;
using ATLAS.Desktop.Services;
using ATLAS.Desktop.ViewModels;

namespace ATLAS.Desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var apiAddress = ApiSettings.GetBaseAddress();
        var apiConnectionService = new ApiConnectionService(apiAddress);

        DataContext = new MainWindowViewModel(
            apiConnectionService,
            apiAddress);
    }
}
