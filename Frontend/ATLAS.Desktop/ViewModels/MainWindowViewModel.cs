using System.Collections.ObjectModel;
using System.Net.Http;
using System.Windows.Input;
using ATLAS.Desktop.Models;
using ATLAS.Desktop.Services;

namespace ATLAS.Desktop.ViewModels;

public sealed class MainWindowViewModel : ObservableObject
{
    private readonly ApiDataService _apiDataService;

    private string _connectionStatus = "Checking API connection";
    private string _pageTitle = "Operations overview";
    private string _pageSubtitle = "A live view of your organization";
    private string _usersSearchText = string.Empty;
    private string _selectedUserFilter = "All accounts";
    private string _userResultsSummary = "No users loaded";
    private string _pageLabel = "Page 1";
    private bool _isBusy;
    private bool _apiIsConnected;
    private bool _isDashboardVisible = true;
    private bool _isUsersVisible;
    private bool _isBranchesVisible;
    private bool _isSettingsVisible;
    private bool _isDashboardSelected = true;
    private bool _isUsersSelected;
    private bool _isBranchesSelected;
    private bool _isSettingsSelected;
    private string _selectedTheme = "Executive";
    private bool _hasActivity;
    private bool _hasBranches;
    private bool _hasUsers;
    private int _currentUserPage = 1;
    private int _totalUserPages = 1;
    private long _totalFilteredUsers;

    public MainWindowViewModel(ApiDataService apiDataService, Uri apiBaseAddress)
    {
        _apiDataService = apiDataService;
        _selectedTheme = ThemeService.LoadThemeName();
        ThemeService.Apply(_selectedTheme);
        ApiBaseAddress = apiBaseAddress.ToString();
        TodayLabel = DateTime.Now.ToString("dddd, dd MMMM yyyy");

        UserFilterOptions = ["All accounts", "Active only", "Inactive only"];
        ThemeOptions = ThemeService.ThemeOptions;

        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        ShowDashboardCommand = new AsyncRelayCommand(ShowDashboardAsync);
        ShowUsersCommand = new AsyncRelayCommand(ShowUsersAsync);
        ShowBranchesCommand = new AsyncRelayCommand(ShowBranchesAsync);
        ShowSettingsCommand = new AsyncRelayCommand(ShowSettingsAsync);
        ApplyUserFiltersCommand = new AsyncRelayCommand(ApplyUserFiltersAsync);
        ClearUserFiltersCommand = new AsyncRelayCommand(ClearUserFiltersAsync);
        PreviousUserPageCommand = new AsyncRelayCommand(PreviousUserPageAsync);
        NextUserPageCommand = new AsyncRelayCommand(NextUserPageAsync);
    }

    public string ApiBaseAddress { get; }
    public string TodayLabel { get; }
    public IReadOnlyList<string> UserFilterOptions { get; }
    public IReadOnlyList<string> ThemeOptions { get; }

    public ICommand RefreshCommand { get; }
    public ICommand ShowDashboardCommand { get; }
    public ICommand ShowUsersCommand { get; }
    public ICommand ShowBranchesCommand { get; }
    public ICommand ShowSettingsCommand { get; }
    public ICommand ApplyUserFiltersCommand { get; }
    public ICommand ClearUserFiltersCommand { get; }
    public ICommand PreviousUserPageCommand { get; }
    public ICommand NextUserPageCommand { get; }

    public ObservableCollection<RecentActivityEntry> RecentActivities { get; } = [];
    public ObservableCollection<UserListItem> Users { get; } = [];
    public ObservableCollection<BranchListItem> Branches { get; } = [];

    public long TotalUsers { get; private set; }
    public long ActiveUsers { get; private set; }
    public long ActiveBranches { get; private set; }
    public long ActiveDepartments { get; private set; }
    public long TotalBranchCount { get; private set; }
    public long ActiveBranchCount { get; private set; }
    public long InactiveBranchCount { get; private set; }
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

    public string UsersSearchText
    {
        get => _usersSearchText;
        set => SetProperty(ref _usersSearchText, value);
    }

    public string SelectedUserFilter
    {
        get => _selectedUserFilter;
        set => SetProperty(ref _selectedUserFilter, value);
    }

    public string UserResultsSummary
    {
        get => _userResultsSummary;
        private set => SetProperty(ref _userResultsSummary, value);
    }

    public string PageLabel
    {
        get => _pageLabel;
        private set => SetProperty(ref _pageLabel, value);
    }

    public int CurrentUserPage
    {
        get => _currentUserPage;
        private set
        {
            if (SetProperty(ref _currentUserPage, value))
            {
                OnPropertyChanged(nameof(CanGoToPreviousPage));
            }
        }
    }

    public bool CanGoToPreviousPage => CurrentUserPage > 1;
    public bool CanGoToNextPage => CurrentUserPage < _totalUserPages;

    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    public bool ApiIsConnected
    {
        get => _apiIsConnected;
        private set => SetProperty(ref _apiIsConnected, value);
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

    public bool IsBranchesVisible
    {
        get => _isBranchesVisible;
        private set => SetProperty(ref _isBranchesVisible, value);
    }

    public bool IsSettingsVisible
    {
        get => _isSettingsVisible;
        private set => SetProperty(ref _isSettingsVisible, value);
    }

    public bool IsDashboardSelected
    {
        get => _isDashboardSelected;
        private set => SetProperty(ref _isDashboardSelected, value);
    }

    public bool IsUsersSelected
    {
        get => _isUsersSelected;
        private set => SetProperty(ref _isUsersSelected, value);
    }

    public bool IsBranchesSelected
    {
        get => _isBranchesSelected;
        private set => SetProperty(ref _isBranchesSelected, value);
    }

    public bool IsSettingsSelected
    {
        get => _isSettingsSelected;
        private set => SetProperty(ref _isSettingsSelected, value);
    }

    public string SelectedTheme
    {
        get => _selectedTheme;
        set
        {
            if (!ThemeService.IsSupported(value) || !SetProperty(ref _selectedTheme, value))
            {
                return;
            }

            ThemeService.Apply(value);
            ThemeService.SaveThemeName(value);
        }
    }

    public bool HasActivity
    {
        get => _hasActivity;
        private set => SetProperty(ref _hasActivity, value);
    }

    public bool HasBranches
    {
        get => _hasBranches;
        private set => SetProperty(ref _hasBranches, value);
    }

    public bool HasUsers
    {
        get => _hasUsers;
        private set => SetProperty(ref _hasUsers, value);
    }

    private async Task ShowDashboardAsync()
    {
        SetActivePage("Overview");
        PageTitle = "Operations overview";
        PageSubtitle = "A live view of your organization";
        await LoadDashboardAsync();
    }

    private async Task ShowUsersAsync()
    {
        SetActivePage("Users");
        PageTitle = "User directory";
        PageSubtitle = "Search and review accounts registered in ATLAS";
        CurrentUserPage = 1;
        await LoadUsersAsync();
    }

    private async Task ShowBranchesAsync()
    {
        SetActivePage("Branches");
        PageTitle = "Branch directory";
        PageSubtitle = "Your organization's locations and departments";
        await LoadBranchesAsync();
    }

    private Task ShowSettingsAsync()
    {
        SetActivePage("Settings");
        PageTitle = "Settings";
        PageSubtitle = "Appearance";
        return Task.CompletedTask;
    }

    private Task RefreshAsync()
    {
        if (IsSettingsVisible) return Task.CompletedTask;
        if (IsUsersVisible) return LoadUsersAsync();
        if (IsBranchesVisible) return LoadBranchesAsync();
        return LoadDashboardAsync();
    }

    private async Task ApplyUserFiltersAsync()
    {
        CurrentUserPage = 1;
        await LoadUsersAsync();
    }

    private async Task ClearUserFiltersAsync()
    {
        UsersSearchText = string.Empty;
        SelectedUserFilter = "All accounts";
        CurrentUserPage = 1;
        await LoadUsersAsync();
    }

    private async Task PreviousUserPageAsync()
    {
        if (!CanGoToPreviousPage) return;
        CurrentUserPage--;
        await LoadUsersAsync();
    }

    private async Task NextUserPageAsync()
    {
        if (!CanGoToNextPage) return;
        CurrentUserPage++;
        await LoadUsersAsync();
    }

    private void SetActivePage(string page)
    {
        IsDashboardVisible = page == "Overview";
        IsUsersVisible = page == "Users";
        IsBranchesVisible = page == "Branches";
        IsSettingsVisible = page == "Settings";

        IsDashboardSelected = IsDashboardVisible;
        IsUsersSelected = IsUsersVisible;
        IsBranchesSelected = IsBranchesVisible;
        IsSettingsSelected = IsSettingsVisible;
    }

    private async Task LoadDashboardAsync()
    {
        IsBusy = true;
        ConnectionStatus = "Refreshing workspace data";

        try
        {
            var summaryTask = _apiDataService.GetDashboardMetricsAsync();
            var activityTask = _apiDataService.GetRecentActivityAsync();

            await Task.WhenAll(summaryTask, activityTask);

            var summary = await summaryTask;
            var activities = await activityTask;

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

            RecentActivities.Clear();
            foreach (var activity in activities)
            {
                RecentActivities.Add(activity);
            }

            HasActivity = RecentActivities.Count > 0;
            ApiIsConnected = true;
            ConnectionStatus = "All systems operational";
        }
        catch (HttpRequestException)
        {
            ApiIsConnected = false;
            ConnectionStatus = "API unavailable · Start the backend";
            HasActivity = RecentActivities.Count > 0;
        }
        catch (Exception)
        {
            ApiIsConnected = false;
            ConnectionStatus = "Workspace data could not be loaded";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadUsersAsync()
    {
        IsBusy = true;
        ConnectionStatus = "Loading user directory";

        try
        {
            bool? isActive = SelectedUserFilter switch
            {
                "Active only" => true,
                "Inactive only" => false,
                _ => null
            };

            var result = await _apiDataService.GetUsersAsync(
                CurrentUserPage,
                25,
                UsersSearchText,
                isActive);

            Users.Clear();
            foreach (var user in result.Items)
            {
                Users.Add(user);
            }

            HasUsers = Users.Count > 0;
            _totalFilteredUsers = result.TotalCount;
            _totalUserPages = Math.Max(1, result.TotalPages);
            PageLabel = $"Page {result.Page} of {_totalUserPages}";
            UserResultsSummary = $"{_totalFilteredUsers:N0} account(s) found";
            CurrentUserPage = result.Page;

            OnPropertyChanged(nameof(CanGoToPreviousPage));
            OnPropertyChanged(nameof(CanGoToNextPage));

            ApiIsConnected = true;
            ConnectionStatus = "User directory synchronized";
        }
        catch (HttpRequestException)
        {
            ApiIsConnected = false;
            ConnectionStatus = "API unavailable · Start the backend";
            UserResultsSummary = "Could not reach the API";
        }
        catch (Exception)
        {
            ConnectionStatus = "User directory could not be loaded";
            UserResultsSummary = "Unable to load accounts";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadBranchesAsync()
    {
        IsBusy = true;
        ConnectionStatus = "Loading organization structure";

        try
        {
            var branches = await _apiDataService.GetBranchesAsync();

            Branches.Clear();
            foreach (var branch in branches)
            {
                Branches.Add(branch);
            }

            HasBranches = Branches.Count > 0;
            TotalBranchCount = Branches.Count;
            ActiveBranchCount = Branches.Count(branch => branch.IsActive);
            InactiveBranchCount = TotalBranchCount - ActiveBranchCount;

            OnPropertyChanged(nameof(TotalBranchCount));
            OnPropertyChanged(nameof(ActiveBranchCount));
            OnPropertyChanged(nameof(InactiveBranchCount));

            ApiIsConnected = true;
            ConnectionStatus = $"{Branches.Count:N0} branch(es) loaded";
        }
        catch (HttpRequestException)
        {
            ApiIsConnected = false;
            ConnectionStatus = "API unavailable · Start the backend";
        }
        catch (Exception)
        {
            ConnectionStatus = "Organization data could not be loaded";
        }
        finally
        {
            IsBusy = false;
        }
    }
}