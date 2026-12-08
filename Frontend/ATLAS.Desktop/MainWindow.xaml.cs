using System.Windows;
using ATLAS.Desktop.Configuration;
using ATLAS.Desktop.Services;
using ATLAS.Desktop.ViewModels;

namespace ATLAS.Desktop;

public partial class MainWindow : Window
{
    private readonly ApiDataService _apiDataService;

    public MainWindow()
    {
        InitializeComponent();

        var apiAddress = ApiSettings.GetBaseAddress();
        _apiDataService = new ApiDataService(apiAddress);
        DataContext = new MainWindowViewModel(_apiDataService, apiAddress);

        Closed += (_, _) => _apiDataService.Dispose();
    }

    private void ThemeChoice_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button { Tag: string theme } &&
            DataContext is MainWindowViewModel viewModel)
        {
            viewModel.SelectedTheme = theme;
        }
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.RefreshCommand.Execute(null);
        }
    }
}