using System.Linq;
using System.Collections.ObjectModel;
using System.Windows.Input;
using ATLAS.Desktop.Models;
using ATLAS.Desktop.Services;

namespace ATLAS.Desktop.ViewModels;

public sealed class MainWindowViewModel : ObservableObject
{
    private string _pageTitle = "Overview";
    private string _pageSubtitle = "A clear view of your organization.";
    private string _selectedTheme;
    private string _connectionStatus = "Preview workspace · sample data";
    private string _lastUpdatedLabel = "Updated just now";
    private bool _isDashboardVisible = true;
    private bool _isUsersVisible;
    private bool _isBranchesVisible;
    private bool _isRequestsVisible;
    private bool _isTasksVisible;
    private bool _isNotificationsVisible;
    private bool _isReportsVisible;
    private bool _isSettingsVisible;
    private bool _isDashboardSelected = true;
    private bool _isUsersSelected;
    private bool _isBranchesSelected;
    private bool _isRequestsSelected;
    private bool _isTasksSelected;
    private bool _isNotificationsSelected;
    private bool _isReportsSelected;
    private bool _isSettingsSelected;

    public MainWindowViewModel(ApiDataService apiDataService, Uri apiBaseAddress)
    {
        _ = apiDataService;
        ApiBaseAddress = apiBaseAddress.ToString();
        _selectedTheme = ThemeService.LoadThemeName();
        ThemeService.Apply(_selectedTheme);
        TodayLabel = DateTime.Now.ToString("dddd, dd MMMM yyyy");
        ThemeOptions = ThemeService.ThemeOptions;

        ShowDashboardCommand = new RelayCommand(_ => Navigate("Overview"));
        ShowUsersCommand = new RelayCommand(_ => Navigate("People"));
        ShowBranchesCommand = new RelayCommand(_ => Navigate("Branches"));
        ShowRequestsCommand = new RelayCommand(_ => Navigate("Requests"));
        ShowTasksCommand = new RelayCommand(_ => Navigate("Tasks"));
        ShowNotificationsCommand = new RelayCommand(_ => Navigate("Notifications"));
        ShowReportsCommand = new RelayCommand(_ => Navigate("Reports"));
        ShowSettingsCommand = new RelayCommand(_ => Navigate("Settings"));
        RefreshCommand = new RelayCommand(_ => RefreshPreview());
        SelectThemeCommand = new RelayCommand(theme =>
        {
            if (theme is string name && ThemeService.IsSupported(name))
                SelectedTheme = name;
        });

        SeedPreviewData();
    }

    public string ApiBaseAddress { get; }
    public string TodayLabel { get; }
    public IReadOnlyList<string> ThemeOptions { get; }
    public ICommand ShowDashboardCommand { get; }
    public ICommand ShowUsersCommand { get; }
    public ICommand ShowBranchesCommand { get; }
    public ICommand ShowRequestsCommand { get; }
    public ICommand ShowTasksCommand { get; }
    public ICommand ShowNotificationsCommand { get; }
    public ICommand ShowReportsCommand { get; }
    public ICommand ShowSettingsCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand SelectThemeCommand { get; }

    public ObservableCollection<PersonPreview> People { get; } = [];
    public ObservableCollection<BranchPreview> Branches { get; } = [];
    public ObservableCollection<RequestPreview> Requests { get; } = [];
    public ObservableCollection<TaskPreview> InProgressTasks { get; } = [];
    public ObservableCollection<TaskPreview> ReviewTasks { get; } = [];
    public ObservableCollection<TaskPreview> PlannedTasks { get; } = [];
    public ObservableCollection<ActivityPreview> RecentActivities { get; } = [];
    public ObservableCollection<NotificationPreview> Notifications { get; } = [];

    public int TotalUsers => People.Count;
    public int ActiveUsers => People.Count(person => person.Status == "Active");
    public int ActiveBranches => Branches.Count(branch => branch.Status == "Active");
    public int ActiveDepartments => Branches.Sum(branch => branch.Departments);
    public int OpenRequests => Requests.Count(request => request.Status != "Completed");
    public int OpenTasks => InProgressTasks.Count + ReviewTasks.Count + PlannedTasks.Count;
    public int UnreadNotifications => Notifications.Count(notification => notification.IsUnread);
    public int TotalTasks => 34;
    public int CompletedTasks => 126;
    public int PendingApprovals => 7;
    public int TotalBranches => Branches.Count;
    public int InactiveBranches => Branches.Count(branch => branch.Status != "Active");

    public string PageTitle { get => _pageTitle; private set => SetProperty(ref _pageTitle, value); }
    public string PageSubtitle { get => _pageSubtitle; private set => SetProperty(ref _pageSubtitle, value); }
    public string ConnectionStatus { get => _connectionStatus; private set => SetProperty(ref _connectionStatus, value); }
    public string LastUpdatedLabel { get => _lastUpdatedLabel; private set => SetProperty(ref _lastUpdatedLabel, value); }

    public string SelectedTheme
    {
        get => _selectedTheme;
        set
        {
            if (!ThemeService.IsSupported(value) || !SetProperty(ref _selectedTheme, value))
                return;
            ThemeService.Apply(value);
            ThemeService.SaveThemeName(value);
        }
    }

    public bool ApiIsConnected => false;
    public bool IsPreviewMode => true;
    public bool IsDashboardVisible { get => _isDashboardVisible; private set => SetProperty(ref _isDashboardVisible, value); }
    public bool IsUsersVisible { get => _isUsersVisible; private set => SetProperty(ref _isUsersVisible, value); }
    public bool IsBranchesVisible { get => _isBranchesVisible; private set => SetProperty(ref _isBranchesVisible, value); }
    public bool IsRequestsVisible { get => _isRequestsVisible; private set => SetProperty(ref _isRequestsVisible, value); }
    public bool IsTasksVisible { get => _isTasksVisible; private set => SetProperty(ref _isTasksVisible, value); }
    public bool IsNotificationsVisible { get => _isNotificationsVisible; private set => SetProperty(ref _isNotificationsVisible, value); }
    public bool IsReportsVisible { get => _isReportsVisible; private set => SetProperty(ref _isReportsVisible, value); }
    public bool IsSettingsVisible { get => _isSettingsVisible; private set => SetProperty(ref _isSettingsVisible, value); }
    public bool IsDashboardSelected { get => _isDashboardSelected; private set => SetProperty(ref _isDashboardSelected, value); }
    public bool IsUsersSelected { get => _isUsersSelected; private set => SetProperty(ref _isUsersSelected, value); }
    public bool IsBranchesSelected { get => _isBranchesSelected; private set => SetProperty(ref _isBranchesSelected, value); }
    public bool IsRequestsSelected { get => _isRequestsSelected; private set => SetProperty(ref _isRequestsSelected, value); }
    public bool IsTasksSelected { get => _isTasksSelected; private set => SetProperty(ref _isTasksSelected, value); }
    public bool IsNotificationsSelected { get => _isNotificationsSelected; private set => SetProperty(ref _isNotificationsSelected, value); }
    public bool IsReportsSelected { get => _isReportsSelected; private set => SetProperty(ref _isReportsSelected, value); }
    public bool IsSettingsSelected { get => _isSettingsSelected; private set => SetProperty(ref _isSettingsSelected, value); }

    private void Navigate(string page)
    {
        IsDashboardVisible = page == "Overview";
        IsUsersVisible = page == "People";
        IsBranchesVisible = page == "Branches";
        IsRequestsVisible = page == "Requests";
        IsTasksVisible = page == "Tasks";
        IsNotificationsVisible = page == "Notifications";
        IsReportsVisible = page == "Reports";
        IsSettingsVisible = page == "Settings";

        IsDashboardSelected = IsDashboardVisible;
        IsUsersSelected = IsUsersVisible;
        IsBranchesSelected = IsBranchesVisible;
        IsRequestsSelected = IsRequestsVisible;
        IsTasksSelected = IsTasksVisible;
        IsNotificationsSelected = IsNotificationsVisible;
        IsReportsSelected = IsReportsVisible;
        IsSettingsSelected = IsSettingsVisible;

        (PageTitle, PageSubtitle) = page switch
        {
            "People" => ("People", "Employee directory and team information."),
            "Branches" => ("Branches", "Locations, teams and branch performance."),
            "Requests" => ("Requests", "Review, prioritize and track incoming work."),
            "Tasks" => ("Tasks", "Coordinate work across your organization."),
            "Notifications" => ("Notifications", "Updates that need your attention."),
            "Reports" => ("Reports", "Operational performance at a glance."),
            "Settings" => ("Settings", "Personalize your ATLAS workspace."),
            _ => ("Overview", "A clear view of your organization.")
        };
    }

    private void RefreshPreview()
    {
        LastUpdatedLabel = $"Updated {DateTime.Now:HH:mm}";
        ConnectionStatus = "Preview workspace · sample data";
    }

    private void SeedPreviewData()
    {
        People.Add(new("AM", "Amelia Morgan", "Operations Director", "Management", "Central Office", "amelia.morgan@atlas.local", "Active"));
        People.Add(new("JL", "James Lewis", "Branch Manager", "Operations", "North District", "james.lewis@atlas.local", "Active"));
        People.Add(new("SK", "Sofia Khan", "HR Specialist", "People", "Central Office", "sofia.khan@atlas.local", "Active"));
        People.Add(new("DW", "Daniel Wright", "Finance Analyst", "Finance", "West District", "daniel.wright@atlas.local", "Active"));
        People.Add(new("EP", "Emma Parker", "Support Lead", "Customer Care", "East District", "emma.parker@atlas.local", "Active"));
        People.Add(new("OB", "Oliver Brown", "Department Coordinator", "Operations", "South District", "oliver.brown@atlas.local", "Inactive"));
        People.Add(new("MC", "Mia Chen", "IT Administrator", "Technology", "Central Office", "mia.chen@atlas.local", "Active"));
        People.Add(new("NF", "Noah Fischer", "Branch Supervisor", "Operations", "North District", "noah.fischer@atlas.local", "Active"));
        People.Add(new("IS", "Isabella Scott", "Accountant", "Finance", "West District", "isabella.scott@atlas.local", "Active"));
        People.Add(new("LP", "Lucas Patel", "Service Specialist", "Customer Care", "East District", "lucas.patel@atlas.local", "Inactive"));

        Branches.Add(new("CO", "Central Office", "BR-001", "Sofia · Headquarters", "Amelia Morgan", 48, 8, "Active"));
        Branches.Add(new("ND", "North District", "BR-002", "Plovdiv · North", "James Lewis", 32, 5, "Active"));
        Branches.Add(new("WD", "West District", "BR-003", "Pernik · West", "Daniel Wright", 24, 4, "Active"));
        Branches.Add(new("ED", "East District", "BR-004", "Varna · East", "Emma Parker", 29, 5, "Active"));
        Branches.Add(new("SD", "South District", "BR-005", "Blagoevgrad · South", "Oliver Brown", 18, 3, "Inactive"));
        Branches.Add(new("RC", "Regional Center", "BR-006", "Burgas · Coastal", "Mia Chen", 21, 4, "Active"));

        Requests.Add(new("REQ-2048", "New employee onboarding", "People", "Sofia Khan", "Human Resources", "Today · 09:42", "High", "In review"));
        Requests.Add(new("REQ-2047", "Equipment allocation", "Operations", "James Lewis", "North District", "Today · 09:18", "Normal", "Open"));
        Requests.Add(new("REQ-2046", "Quarterly budget approval", "Finance", "Daniel Wright", "Finance", "Yesterday", "Urgent", "In review"));
        Requests.Add(new("REQ-2045", "Access permission update", "IT", "Emma Parker", "Customer Care", "Yesterday", "Normal", "Open"));
        Requests.Add(new("REQ-2044", "Branch maintenance", "Facilities", "Noah Fischer", "North District", "12 Dec", "Low", "Completed"));
        Requests.Add(new("REQ-2043", "Annual leave request", "People", "Isabella Scott", "Finance", "11 Dec", "Normal", "Open"));

        InProgressTasks.Add(new("Review Q4 operating plan", "Consolidate regional updates and prepare the final review.", "Amelia Morgan", "Today", "High", 72));
        InProgressTasks.Add(new("Update employee directory", "Verify team assignments for the new quarter.", "Sofia Khan", "Tomorrow", "Normal", 45));
        InProgressTasks.Add(new("Prepare branch audit", "Collect outstanding documents from regional offices.", "James Lewis", "14 Dec", "Normal", 28));
        ReviewTasks.Add(new("Approve travel expenses", "Final review of submitted expense records.", "Daniel Wright", "Today", "Normal", 90));
        ReviewTasks.Add(new("Confirm access matrix", "Validate role permissions for department leads.", "Mia Chen", "15 Dec", "High", 100));
        PlannedTasks.Add(new("Regional performance report", "Prepare the monthly branch performance summary.", "Emma Parker", "18 Dec", "Low", 0));
        PlannedTasks.Add(new("New starter checklist", "Refresh the onboarding checklist and owners.", "Sofia Khan", "19 Dec", "Normal", 0));

        RecentActivities.Add(new("SK", "Employee profile updated", "Sofia Khan updated the employee directory.", "12 min ago", "People"));
        RecentActivities.Add(new("JL", "Branch request submitted", "James Lewis submitted an equipment request.", "38 min ago", "Requests"));
        RecentActivities.Add(new("DW", "Budget report uploaded", "Daniel Wright added the Q4 finance report.", "1 hour ago", "Reports"));
        RecentActivities.Add(new("MC", "Access review completed", "Mia Chen completed a permissions review.", "2 hours ago", "Security"));
        RecentActivities.Add(new("EP", "Team task assigned", "Emma Parker assigned a new support task.", "3 hours ago", "Tasks"));

        Notifications.Add(new("SK", "Onboarding request needs review", "A new employee onboarding request was submitted by Sofia Khan.", "5 min ago", "Requests", true));
        Notifications.Add(new("JL", "Branch information updated", "North District updated its team information.", "32 min ago", "Branches", true));
        Notifications.Add(new("DW", "Q4 report is ready", "The finance report is ready for management review.", "1 hour ago", "Reports", true));
        Notifications.Add(new("MC", "Weekly access review completed", "All assigned access checks have been completed.", "Yesterday", "System", false));
        Notifications.Add(new("EP", "New task assigned to you", "Review the customer care monthly summary.", "Yesterday", "Tasks", false));
    }
}
