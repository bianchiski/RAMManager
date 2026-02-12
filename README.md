# RAM Manager

A WPF desktop application for managing process RAM on Windows, built with .NET 8.

![.NET 8](https://img.shields.io/badge/.NET-8.0-purple)
![Windows](https://img.shields.io/badge/Platform-Windows-blue)
![License](https://img.shields.io/badge/License-MIT-green)

## Features

### Process Monitor Dashboard
- Real-time list of all running processes with PID, Name, Working Set, Private Bytes, Virtual Memory, and CPU %
- Auto-refresh every 2–10 seconds (configurable)
- Sort by any column (default: Working Set descending)
- Search/filter processes by name
- Color-coded rows by memory usage:
  - 🟢 Green: < 100 MB
  - 🟡 Yellow: < 500 MB
  - 🟠 Orange: < 1 GB
  - 🔴 Red: ≥ 1 GB

### RAM Cleaning / Working Set Trimming
- Select one or more processes and trim their working set to free unused RAM
- **Clean All** button trims all non-whitelisted processes
- Shows before/after RAM usage after cleaning
- Uses Win32 APIs via P/Invoke (`EmptyWorkingSet`, `SetProcessWorkingSetSize`)

### Memory Limits (Job Objects)
- Set a memory limit (in MB) on any process using Win32 Job Objects
- View all active limits in a dedicated panel
- Remove limits at any time
- Uses `CreateJobObject`, `SetInformationJobObject`, and `AssignProcessToJobObject` via P/Invoke

### System Overview
- Total / Available / Used physical RAM with percentage bar
- Page file usage bar
- Top 10 memory consumers (bar chart — OxyPlot)
- System-wide memory trend over time (line chart, last 30 minutes)

### Auto-Clean Rules
- Define rules: *"If available RAM drops below X%, trim all processes except whitelist"*
- Background service checks every 10 seconds
- All actions logged with timestamps

### Settings & Persistence
- Whitelist / Blacklist process names
- Configurable refresh interval (2–10 seconds)
- Auto-clean toggle and rule management
- All settings saved to `%APPDATA%/RamManager/settings.json`

## Screenshots

| Processes | System Overview | Memory Limits | Settings |
|-----------|----------------|---------------|----------|
| Process list with color-coded rows | RAM bars + charts | Job Object limits | Whitelist, rules, auto-clean |

## Requirements

- **OS**: Windows 10 / 11
- **Runtime**: [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)
- **Privileges**: Must run as **Administrator** (required for working set trimming and Job Objects)

## Build & Run

```bash
# Clone
git clone https://github.com/bianchiski/RAMManager.git
cd RAMManager/RamManager

# Restore packages
dotnet restore

# Build
dotnet build

# Run (requires Administrator)
dotnet run --project RamManager
```

> **Note**: The app manifest enforces elevation — you will get a UAC prompt when launching.

## Run Tests

```bash
dotnet test
```

22 unit tests covering converters, models, and configuration serialization.

## Project Structure

```
RamManager/
├── RamManager.sln
├── RamManager/
│   ├── App.xaml / App.xaml.cs            # Entry point, DI container, global error handling
│   ├── MainWindow.xaml / .xaml.cs        # Main window with 4-tab layout + status bar
│   ├── app.manifest                      # Requires Administrator elevation
│   │
│   ├── Native/
│   │   └── NativeApi.cs                  # All Win32 P/Invoke declarations & structs
│   │
│   ├── Models/
│   │   ├── ProcessInfo.cs                # Observable process data model
│   │   ├── MemoryLimit.cs                # Job Object limit model
│   │   ├── CleanRule.cs                  # Auto-clean rule definition
│   │   ├── AppSettings.cs               # Persisted settings model
│   │   ├── TrimResult.cs                # Before/after trim result
│   │   └── SystemMemoryInfo.cs          # System memory snapshot
│   │
│   ├── Services/
│   │   ├── ProcessMonitorService.cs      # Enumerate processes, calculate CPU %
│   │   ├── RamCleanerService.cs          # Trim working sets via P/Invoke
│   │   ├── MemoryLimitService.cs         # Job Object management
│   │   ├── SystemMemoryService.cs        # System RAM info + trend history
│   │   ├── ConfigService.cs              # JSON settings persistence
│   │   ├── AutoCleanService.cs           # Background auto-clean timer
│   │   └── I*.cs                         # Service interfaces for DI/testing
│   │
│   ├── ViewModels/
│   │   ├── MainViewModel.cs              # Orchestrator, refresh timer
│   │   ├── ProcessListViewModel.cs       # Process grid, search, trim commands
│   │   ├── SystemOverviewViewModel.cs    # RAM bars + OxyPlot charts
│   │   ├── MemoryLimitViewModel.cs       # Set/remove memory limits
│   │   └── SettingsViewModel.cs          # Whitelist, blacklist, rules, preferences
│   │
│   ├── Views/
│   │   ├── ProcessListView.xaml          # Process DataGrid with color-coded rows
│   │   ├── SystemOverviewView.xaml       # Progress bars + OxyPlot charts
│   │   ├── MemoryLimitView.xaml          # Limit editor + active limits grid
│   │   └── SettingsView.xaml             # Lists, rules, sliders, save button
│   │
│   └── Converters/
│       ├── MemoryToColorConverter.cs     # MB → Green/Yellow/Orange/Red brush
│       └── BoolToYesNoConverter.cs       # Boolean → "Yes"/"No" display
│
└── RamManager.Tests/
    ├── ConverterTests.cs                 # Color boundary tests (11 cases)
    ├── ConfigServiceTests.cs             # Serialization, defaults, calculations
    └── ModelTests.cs                     # Property change notifications, values
```

## Architecture

| Layer | Technology |
|-------|-----------|
| **UI Framework** | WPF (.NET 8, Windows only) |
| **MVVM** | [CommunityToolkit.Mvvm 8.4.0](https://github.com/CommunityToolkit/dotnet) — `ObservableObject`, `[ObservableProperty]`, `[RelayCommand]` |
| **Charts** | [OxyPlot.Wpf 2.2.0](https://github.com/oxyplot/oxyplot) — bar chart + line chart |
| **DI** | `Microsoft.Extensions.DependencyInjection` |
| **P/Invoke** | Direct Win32 interop — `psapi.dll` and `kernel32.dll` |
| **Config** | `System.Text.Json` → `%APPDATA%/RamManager/settings.json` |
| **Testing** | xUnit 2.7 |

## Win32 APIs Used

| API | DLL | Purpose |
|-----|-----|---------|
| `EmptyWorkingSet` | psapi.dll | Trim process working set |
| `SetProcessWorkingSetSize` | kernel32.dll | Alternative working set control |
| `OpenProcess` / `CloseHandle` | kernel32.dll | Obtain/release process handles |
| `CreateJobObject` | kernel32.dll | Create Job Object for memory limiting |
| `SetInformationJobObject` | kernel32.dll | Configure `JOBOBJECT_EXTENDED_LIMIT_INFORMATION` |
| `AssignProcessToJobObject` | kernel32.dll | Attach process to Job Object |
| `GlobalMemoryStatusEx` | kernel32.dll | Query system-wide memory stats |

## Error Handling

- All P/Invoke calls wrapped in try-catch — never crashes on protected/system processes
- `Win32Exception`, `InvalidOperationException` (exited process), `UnauthorizedAccessException` gracefully handled
- Inaccessible processes shown at 50% opacity in the UI
- Global `DispatcherUnhandledException` handler as safety net

## License

MIT
