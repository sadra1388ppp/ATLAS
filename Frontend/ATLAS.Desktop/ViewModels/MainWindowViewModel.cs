using System.Collections.ObjectModel;
using System.Net.Http;
using System.Windows.Input;
using ATLAS.Desktop.Models;
using ATLAS.Desktop.Services;

namespace ATLAS.Desktop.ViewModels;

public sealed class MainWindowViewModel : ObservableObject
{
    private readonly ApiDataService _apiDataService;
    private string _connectionStatus = "Waiting for API connection";
    private string _pageTitle = "Overview";
    private string _pageSubtitle = "Organization activity at a glance";
    private bool _isBusy;
    private bool _isDashboardVisible = true;
    private bool _isUsersVisible;

    public MainWindowViewModel(ApiDataService apiDataService, Uri apiBaseAddress)
    {
        _apiDataService = apiDataService;
        ApiBaseAddress = apiBaseAddress.ToString();

        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        ShowDashboardCommand = new AsyncRelayCommand(ShowDashboardAsync);
        ShowUsersCommand = new AsyncRelayCommand(ShowUsersAsync);
    }

    public string ApiBaseAddress { get; }
    public ICommand RefreshCommand { get; }
    public ICommand ShowDashboardCommand { get; }
    public ICommand ShowUsersCommand { get; }

    public ObservableCollection<UserListItem> Users { get; } = [];

    public long TotalUsers { get; private set; }
    public long ActiveUsers { get; private set; }
    public long ActiveBranches { get; private set; }
    public long ActiveDepartments { get; private set; }
    public long OpenRequests { get; private set; }
    public long OpenTasks { get; private set; }

    public string ConnectionStatus
    {
        get => _connectionStatus;
        private set => SetProperty(ref _connectionStatus, value);
    }

    public string PageTitle
    {
        get => _pageTitle;
        private set => SetProperty(ref _pageTitle, value);
    }

    public string PageSubtitle
    {
        get => _pageSubtitle;
        private set => SetProperty(ref _pageSubtitle, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    public bool IsDashboardVisible
    {
        get => _isDashboardVisible;
        private set => SetProperty(ref _isDashboardVisible, value);
    }

    public bool IsUsersVisible
    {
        get => _isUsersVisible;
        private set => SetProperty(ref _isUsersVisible, value);
    }

    private async Task ShowDashboardAsync()
    {
        IsDashboardVisible = true;
        IsUsersVisible = false;
        PageTitle = "Overview";
        PageSubtitle = "Organization activity at a glance";
        await LoadDashboardAsync();
    }

    private async Task ShowUsersAsync()
    {
        IsDashboardVisible = false;
        IsUsersVisible = true;
        PageTitle = "User directory";
        PageSubtitle = "Accounts registered in this ATLAS installation";
        await LoadUsersAsync();
    }

    private Task RefreshAsync()
    {
        return IsUsersVisible ? LoadUsersAsync() : LoadDashboardAsync();
    }

    private async Task LoadDashboardAsync()
    {
        IsBusy = true;
        ConnectionStatus = "Refreshing live data...";

        try
        {
            var summary = await _apiDataService.GetDashboardSummaryAsync();

            TotalUsers = summary.TotalUsers;
            ActiveUsers = summary.ActiveUsers;
            ActiveBranches = summary.ActiveBranches;
            ActiveDepartments = summary.ActiveDepartments;
            OpenRequests = summary.OpenRequests;
            OpenTasks = summary.OpenTasks;

            OnPropertyChanged(nameof(TotalUsers));
            OnPropertyChanged(nameof(ActiveUsers));
            OnPropertyChanged(nameof(ActiveBranches));
            OnPropertyChanged(nameof(ActiveDepartments));
            OnPropertyChanged(nameof(OpenRequests));
            OnPropertyChanged(nameof(OpenTasks));

            ConnectionStatus = "Connected to ATLAS API";
        }
        catch (HttpRequestException)
        {
            ConnectionStatus = "API unavailable · Start the backend and refresh";
        }
        catch (Exception)
        {
            ConnectionStatus = "Could not load dashboard data";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadUsersAsync()
    {
        IsBusy = true;
        ConnectionStatus = "Loading user directory...";

        try
        {
            var users = await _apiDataService.GetUsersAsync();
            Users.Clear();

            foreach (var user in users)
            {
                Users.Add(user);
            }

            ConnectionStatus = $"Loaded {Users.Count} user accounts";
        }
        catch (HttpRequestException)
        {
            ConnectionStatus = "API unavailable · Start the backend and refresh";
        }
        catch (Exception)
        {
            ConnectionStatus = "Could not load user accounts";
        }
        finally
        {
            IsBusy = false;
        }
    }
}