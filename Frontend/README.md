# ATLAS Desktop

The ATLAS desktop client is a standalone WPF application built with .NET 10 and MVVM. It communicates with the backend through HTTP APIs only; it has no direct database dependency.

## UI structure

```text
ATLAS.Desktop/
├── Configuration/       # API endpoint configuration
├── Models/               # UI models and preview data contracts
├── Resources/            # Shared colors, styles and control templates
├── Services/             # API client and theme persistence
├── ViewModels/           # Navigation state, commands and presentation state
└── Views/
    └── Pages/            # One UserControl per workspace page
```

## Workspace pages

- Overview: organization metrics, request queue and recent activity.
- People: employee directory and account status.
- Branches: locations, managers, departments and headcount.
- Requests: request queue, priorities and statuses.
- Tasks: board grouped by In Progress, In Review and Planned.
- Notifications: unread updates and activity notices.
- Reports: operational metrics and visual summaries.
- Settings: workspace appearance and theme selection.

## Current delivery status

The desktop shell and all eight workspace pages are present as a visual prototype. Navigation and theme switching are interactive. Data operations, search, approvals, exports and persistence are intentionally placeholders until their backend contracts are implemented.

## Preview mode

The current UI is intentionally in preview mode. It uses in-memory sample data so that the complete navigation and visual system can be reviewed without starting the API or Worker. Preview data is not persisted and must never be treated as real organization data.

The API client and endpoint configuration remain separate so that real API-backed data can be reintroduced page by page. UI-only actions such as add, edit, approve, export and search are visual placeholders until matching backend use cases and API contracts are implemented.

## UI conventions

- WPF UserControls are separated by page.
- MainWindow hosts navigation and the shared application frame.
- MainWindowViewModel owns navigation state, preview collections and theme selection.
- Shared visual tokens and control styles live in Resources/Theme.xaml.
- ThemeService applies and persists the selected theme locally.
- Views bind to presentation models; views do not access the database or backend services directly.

## Build and run

From the repository root:

```powershell
dotnet build .\Frontend\ATLAS.Desktop\ATLAS.Desktop.csproj
dotnet run --project .\Frontend\ATLAS.Desktop\ATLAS.Desktop.csproj
```
