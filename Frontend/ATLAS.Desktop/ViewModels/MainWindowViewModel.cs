using System.Windows.Input;
using ATLAS.Desktop.Services;

namespace ATLAS.Desktop.ViewModels;

public sealed class MainWindowViewModel : ObservableObject
{
    private readonly IApiConnectionService _apiConnectionService;
    private string _connectionStatus = "Connection has not been checked.";
    private bool _isChecking;

    public MainWindowViewModel(
        IApiConnectionService apiConnectionService,
        Uri apiBaseAddress)
    {
        _apiConnectionService = apiConnectionService;
        ApiBaseAddress = apiBaseAddress.ToString();
        CheckConnectionCommand = new AsyncRelayCommand(CheckConnectionAsync);
    }

    public string ApiBaseAddress { get; }

    public ICommand CheckConnectionCommand { get; }

    public string ConnectionStatus
    {
        get => _connectionStatus;
        private set => SetProperty(ref _connectionStatus, value);
    }

    public bool IsChecking
    {
        get => _isChecking;
        private set => SetProperty(ref _isChecking, value);
    }

    private async Task CheckConnectionAsync()
    {
        IsChecking = true;
        ConnectionStatus = "Checking API...";

        try
        {
            var isAlive =
                await _apiConnectionService.IsApiAliveAsync();

            ConnectionStatus = isAlive
                ? "API is reachable."
                : "API is not reachable. Check that the backend is running.";
        }
        catch (Exception)
        {
            ConnectionStatus = "The API connection check failed.";
        }
        finally
        {
            IsChecking = false;
        }
    }
}
