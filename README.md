# BusBuddy — School Transportation Management System

[![Build & Test](https://github.com/Bigessfour/BusBuddy-3/actions/workflows/ci.yml/badge.svg?branch=master)](https://github.com/Bigessfour/BusBuddy-3/actions/workflows/ci.yml)
[![.NET](https://img.shields.io/badge/.NET-9.0-blue)](https://dotnet.microsoft.com/download/dotnet/9.0)
[![Syncfusion](https://img.shields.io/badge/Syncfusion-35.1.42-orange)](https://www.syncfusion.com/wpf-controls)

> **WPF desktop app for a school district transportation clerk: students, routes, buses, drivers, schedules. .NET 9 + Syncfusion, Postgres via EF Core.**
>
> Reviewer? Start with [docs/instructor-packet/](docs/instructor-packet/README.md).

### Threat model (clerk workstation)

BusBuddy is a **single locked-down clerk PC** app. There is **no in-app login**. The Windows session account is the audit actor (`IUserContextService.HasOperatorIdentity` / `GetCurrentUserForAudit`). Anyone who can launch the app and reach Postgres can read and change student PII — protect the machine and the database, not a login dialog. Multi-user auth is a separate product decision; do not treat operator identity as authentication. Domain rule: [specs/README.md](specs/README.md).

## 🎯 **Project Vision**

BusBuddy streamlines school transportation operations through route management, fleet records, and student assignment for a district transportation clerk. Built with .NET 9, Syncfusion WPF, and Postgres via EF Core. The District Map shows published routes and validated pins — **not** live bus positions.

### **Core Features**

- 🚌 **Fleet Management**: Bus inventory, maintenance and fuel records, driver assignments on routes
- 📍 **Route Planning & Maps**: Google Maps Platform Address Validation + Routes; Syncfusion SfMap with Google Map Tiles (display only)
- 👥 **Student Management**: Enrollment, school/pickup places, route assignments
- 📊 **Analytics Dashboard**: Counts and reports from the database (refresh on demand — not a live GPS feed)
- 🔧 **Maintenance Tracking**: Scheduled maintenance, repair history, compliance records
- ⚡ **Performance**: Parallel-friendly Core services and machine-local tuning for clerk workflows

**Live fleet GPS** (device breadcrumbs, parent “where is the bus,” `IsLiveTrackingEnabled`) is a **future / deferred** feature. It is **not enabled** in the current app. Domain rule: [specs/README.md](specs/README.md) and [specs/maps.md](specs/maps.md).

## 🚀 **Quick Start**

### **Prerequisites**

- **Windows 10/11** (for WPF)
- **.NET 9.0 SDK** (9.0.303 or later)
- **PowerShell 7.5.2+** (with state-of-the-art features)
- **Visual Studio Code** (recommended) or Visual Studio 2022

### **Development Environment (PowerShell Deprecated; Mac + Windows VM Support)**

**NOTE (2026)**: The original PowerShell development automation ("dd method" / bb-\* commands, hyperthreading profiles, BusBuddy-Development) is **DEPRECATED**. It was created while learning PowerShell. The author now prefers **WSL / Docker / standard dotnet**.

### On MacBook Pro (with Windows 11 VM via Parallels/UTM)

- **Mac side (recommended for .NET Core, tests, services, editing)**: Use VS Code + Dev Containers extension + the `.devcontainer` (Linux .NET 9 container via Docker Desktop).
    - Open folder → "Reopen in Container".
    - `Directory.Build.props` sets `EnableWindowsTargeting` so Mac CLI **and** OmniSharp/C# language service can load `net*-windows` TFMs (NETSDK1100). Passing `-p:EnableWindowsTargeting=true` remains valid and is still used in CI.
    - Run Core tests, use Docker Compose for Postgres (real DB for seeding/EF tests instead of InMemory).
    - WPF UI **cannot** run natively on macOS.
- **Windows 11 VM side (for full WPF app)**:
    - Share the project folder from Mac for **bootstrap** (UTM directory sharing / `Z:\`). Do not build WPF on that WebDAV share.
    - Runtime copy is `C:\dev\BusBuddy-3`, synced by `./Scripts/utm-dev-bridge.sh`. See [docs/utm-dev-bridge.md](docs/utm-dev-bridge.md).
    - In VM: Install .NET 9 SDK (ARM64 if Apple Silicon). Open `C:\dev\BusBuddy-3`.
    - Build/run `BusBuddy.WPF` from that NTFS tree (or use the helper below from your Mac).
- **Docker on Mac**: Use `docker compose` (see below) for Postgres and test isolation. Accessible from VM via Mac host IP (usually `192.168.64.1` on UTM shared net).
- **Blazor web (Linux VM / Docker)**: [BusBuddy.Web/README.md](BusBuddy.Web/README.md) — compose, migrations, Data Protection volume `/keys`, and clerk sign-in.
- **Keys & secrets**: Loaded from **macOS Passwords** at startup (`LoadApiKeysFromMacPasswords()`). See [Documentation/GCP-GEE-SECRETS-AND-AUTH.md](Documentation/GCP-GEE-SECRETS-AND-AUTH.md) and [AGENTS.md](AGENTS.md). Earth Engine is not used.

**To launch the WPF UI from your Mac terminal (the "dotnet run" experience for this hybrid setup):**

```bash
./run-wpf.sh
# or:
./Scripts/utm-dev-bridge.sh launch
```

What it does:

- Preflight `dotnet build ... -p:EnableWindowsTargeting=true` on the Mac (fast compile gate; focuses on the WPF app).
- Ensures your UTM "Windows" VM is running (starts it if stopped; re-uses if already open).
- Syncs to `C:\dev\BusBuddy-3` over SSH and launches `BusBuddy.WPF.exe` in the logged-in `Macbook` session. It does **not** use `utmctl exec` to start the GUI.
- If SSH isn't ready yet (boot/login/sshd), prints the exact manual steps (`cd C:\dev` then `pwsh -File .\Launch-BusBuddy.ps1`).

When you are already inside the VM (PowerShell 7+):

```powershell
cd C:\dev
pwsh -NoProfile -File .\Launch-BusBuddy.ps1
```

Or double-click `C:\dev\Launch-BusBuddy.cmd`. Same files also live in `C:\dev\BusBuddy-3`. That rebuilds Debug WPF on NTFS and starts the window. Windows PowerShell 5.1 fallback: `.\utm_run_in_vm.ps1` from `C:\dev\BusBuddy-3`.

Guest tests from Mac:

```bash
./Scripts/utm-dev-bridge.sh test --filter 'FullyQualifiedName~MapViewModelTests'
```

Use standard tools:

- `dotnet build BusBuddy.sln -p:EnableWindowsTargeting=true` (Mac/container preflight)
- `./run-wpf.sh` (Mac) or `cd C:\dev\BusBuddy-3` then `dotnet run --project BusBuddy.WPF/BusBuddy.WPF.csproj` (inside VM, NTFS copy only)
- Docker for services/tests.

Legacy PS modules are in `Documentation/Archive/PowerShell-Legacy/` and `Powershell/` (retained for CI/dependency scripts only). **What remains to ship:** [docs/action-items.md](docs/action-items.md). **When the project is done:** [docs/done-checklist.md](docs/done-checklist.md) (`python3 .github/scripts/check-project-done.py`). Architecture: [Documentation/diagrams/busbuddy-3-architecture.md](Documentation/diagrams/busbuddy-3-architecture.md).

### **Google Cloud & Maps Platform**

Geo is Google Maps Platform (Address Validation, Places Autocomplete, Routes) plus Syncfusion SfMap with Google Map Tiles only. Earth Engine is **not** an app dependency.

| Item                                    | Value                                                                                       |
| --------------------------------------- | ------------------------------------------------------------------------------------------- |
| GCP project (billing / Maps / `gcloud`) | [`busbuddy-507301`](https://console.cloud.google.com/iam-admin/iam?project=busbuddy-507301) |
| Legacy Coursera project                 | `new-coursera-490518` — billed historically; do not header Maps traffic there               |
| Earth Engine project                    | `ee-bigessfour` — unused by the app; do not wire                                            |

**First-time setup:**

```bash
brew install --cask google-cloud-sdk
gcloud auth login
gcloud config set project busbuddy-507301
```

Inspect enabled Maps APIs and API-key restrictions (metadata only, no key strings):

```bash
.github/scripts/gcloud-maps-status.sh
```

Cursor loads the official gcloud MCP from [`.cursor/mcp.json`](.cursor/mcp.json) (`gcloud` → `.github/scripts/run-gcloud-mcp.sh`). Reload MCP after clone. Live Address Validation / Places / Routes calls still use `GOOGLE_MAPS_API_KEY`, not `gcloud`.

On app startup (Mac), Passwords entries load into env. Geo uses the database + Google Map Tiles when `GOOGLE_MAPS_API_KEY` is set (empty basemap without a key/session — no OSM). Billing follows the GCP project that owns the API key — leave `GCP_BILLING_PROJECT` / `GOOGLE_CLOUD_PROJECT` / `GoogleMaps:QuotaProject` unset for API-key auth (`X-Goog-User-Project` causes HTTP 403 `serviceUsageConsumer` for many keys).

Full reference: [Documentation/GCP-GEE-SECRETS-AND-AUTH.md](Documentation/GCP-GEE-SECRETS-AND-AUTH.md)

### **CI/CD (solo developer)**

- Branch `feature/<topic>` → PR to `master` → gate **Build & Test** → squash auto-merge
- Local pre-push: `.github/scripts/validate-ci-local.sh`
- Details: [AGENTS.md](AGENTS.md), `.github/copilot-instructions.md`

### **Installation & Setup**

```bash
# Clone the repository
git clone https://github.com/Bigessfour/BusBuddy-3.git
cd BusBuddy

# Enhanced build with hyperthreading optimization
bb-build                 # State-of-the-art parallel build

# Run with performance monitoring
bb-run                   # Run with advanced diagnostics

# Hyperthreading-aware testing
bb-test                  # Optimized test execution

# Optional: Load PowerShell development helpers (auto-loaded)
Import-Module .\PowerShell\Modules\BusBuddy.Commands\BusBuddy.Commands.psm1
```

**✅ Current Status**: Application builds and runs successfully with modern UI.

**Development Environment**: WSL recommended for terminal/build. Use plain `dotnet` commands (PS bb-\* modules removed/deprecated).

**Syncfusion AI Assist**: MCP server @syncfusion/wpf-assistant configured in [`.cursor/mcp.json`](.cursor/mcp.json). Prefix AI prompts with `SyncfusionWPFAssistant ` for accurate WPF + Syncfusion code gen (requires your Syncfusion API key). See .github/copilot-instructions.md and https://help.syncfusion.com/wpf/ai-coding-assistant/overview .

**Syncfusion WPF Agent Skills** (Cursor): Official component skills install locally into `.agents/skills/` (not committed). BusBuddy-specific rules live in [`.cursor/skills/syncfusion-wpf-busbuddy/`](.cursor/skills/syncfusion-wpf-busbuddy/). One-time setup:

```bash
.github/scripts/setup-syncfusion-skills.sh          # all 96 components
.github/scripts/setup-syncfusion-skills.sh minimal  # interactive subset
```

See https://help.syncfusion.com/wpf/skills/component-skills .

### **📋 Current Build Status**

**Application is functional and ready for feature development:**

- ✅ **Build Status**: Clean build with 0 errors
- ✅ **Dependencies**: All packages resolved (.NET 9.0, Syncfusion 30.1.42)
- ✅ **Database**: Entity Framework migrations working with LocalDB
- ✅ **UI Framework**: WPF with Syncfusion controls operational
- ✅ **Development Tools**: PowerShell automation module available
- 🔄 **Active Development**: Ready for feature work

### **Development Setup**

```powershell
# Build and run the application
dotnet build BusBuddy.sln
dotnet run --project BusBuddy.WPF\BusBuddy.WPF.csproj

# Development helpers (optional)
Import-Module .\PowerShell\Modules\BusBuddy.Commands\BusBuddy.Commands.psm1
Test-BbAntiRegression  # Check code quality
Test-BbXaml           # Validate UI controls
```

## 📊 **Current Status (August 21, 2025)**

### **🎉 Application Status**

- ✅ **Build Status**: Clean build with .NET 9.0 and Syncfusion 30.1.42
- ✅ **Core Application**: WPF application runs successfully
- ✅ **Student Management**: Working student entry and management features
- ✅ **Route Management**: Basic route assignment functionality
- ✅ **Database**: Entity Framework with LocalDB for development
- ✅ **PowerShell Tools**: Development automation commands working
- ✅ **Syncfusion Licensing**: Proper license registration implemented
- ✅ **Log Management**: Centralized logging with consolidated workspace logs
- ✅ **Dependency Management**: Comprehensive dependency health checking and vulnerability scanning

### **🧹 Recent Legacy Cleanup (August 21, 2025)**

- ✅ **Legacy Code Removal**: Purged 13 legacy test files and documentation artifacts
- ✅ **Dead Reference Cleanup**: Removed orphaned references from FETCHABILITY-INDEX.json
- ✅ **Archive Consolidation**: Cleaned up Documentation/Archive/LegacyScripts directory
- ✅ **Root Directory Cleanup**: Removed temporary test files (TestApp.cs, TestConnection.cs, etc.)
- ✅ **Build Artifact Cleanup**: Removed legacy build logs and temporary assembly fixes
- ✅ **Documentation Hygiene**: Removed obsolete tracking files and raw link indexes
- ✅ **Dependency Management Module**: Added comprehensive PowerShell module for package management

### **Recent Progress (August 19-21, 2025)**

- ✅ **Enhanced Syncfusion License Handling**: Improved registration with validation and diagnostics
- ✅ **Centralized Logging**: All workspace logs consolidated into `logs/collected/` directory
- ✅ **PowerShell Profile Formatting**: Applied trunk formatting standards and PSScriptAnalyzer compliance
- ✅ **License Management Helper**: Added interactive `bbLicense` command for secure key management
- ✅ **Documentation Updates**: Verified Syncfusion licensing requirements and NuGet package setup
- ✅ **Dependency Health Monitoring**: Added bb-deps-check, bb-deps-update, and bb-deps-report commands
- ✅ **Codebase Hygiene**: Comprehensive legacy cleanup removing 13 obsolete files and dead references

### **Available Commands**

```powershell
# Core Development
dotnet build BusBuddy.sln           # Direct build
dotnet run --project BusBuddy.WPF   # Run application

# PowerShell Helpers (from profile)
bbBuild                  # Build with environment setup
bbRun                    # Run with proper project targeting
bbLicense                # Interactive Syncfusion license management
bbHealth                 # System health diagnostics

# Dependency Management (NEW)
bb-deps-check            # Comprehensive dependency health check
bb-deps-update           # Safe dependency updates with backups
bb-deps-dependabot       # Validate Dependabot configuration
bb-deps-report           # Generate dependency status reports

# Code Quality & Validation
bb-anti-regression       # Scan for code quality issues
bb-xaml-validate        # Validate Syncfusion controls usage
trunk check --force     # Format and lint files with trunk
```

## ⚠️ **Development Notes**

### **Current Focus Areas**

- **Feature Development**: Building student and route management functionality
- **UI Polish**: Continuing Syncfusion control implementation for professional look
- **Code Quality**: Maintaining clean architecture and following .NET best practices
- **Database**: Using Entity Framework with LocalDB for development

### **Known Development Items**

- **PowerShell Module**: Recently fixed merge conflicts and improved compliance
- **UI Consistency**: Syncfusion-only controls in Views (MCP config: `.cursor/mcp.json`)
- **Testing**: Unit test coverage being expanded as features are added
- **Documentation**: Keeping docs current with active development

### **For Production Deployment**

- Database migration to production SQL Server
- Environment-specific configuration
- Security review and hardening

### **🔧 Troubleshooting & Diagnostics**

#### **Quick Issue Resolution**

- **Syncfusion License**: Use `bbLicense` to check/set license key interactively
- **Log Analysis**: All workspace logs consolidated in `logs/collected/` for easy review
- **Code Formatting**: Use `trunk fmt --force [file]` to apply project formatting standards
- **Migration Issues**: `dotnet ef database update --force` (see [Troubleshooting Log](TROUBLESHOOTING-LOG.md))
- **Build Errors**: Run `bbHealth` for comprehensive system diagnostics

#### **Comprehensive Testing**

```powershell
# Run end-to-end CRUD validation
.\Test-EndToEndCRUD.ps1 -IncludeForeignKeyTests -GenerateReport

# Check system health
bbHealth

# Validate migration status
dotnet ef migrations list --project BusBuddy.Core

# Check Syncfusion license status
bbLicense
```

#### **Common Fixes**

| Issue                             | Quick Fix                                               | Documentation                                                                            |
| --------------------------------- | ------------------------------------------------------- | ---------------------------------------------------------------------------------------- |
| **Migration History Out of Sync** | `dotnet ef database update --force`                     | [Troubleshooting Log](TROUBLESHOOTING-LOG.md#migration-history-out-of-sync)              |
| **EF Tools Version Mismatch**     | `dotnet tool update --global dotnet-ef --version 9.0.8` | [Troubleshooting Log](TROUBLESHOOTING-LOG.md#ef-tools-version-mismatch)                  |
| **Table Mapping Errors**          | Update DbContext entity configuration                   | [Troubleshooting Log](TROUBLESHOOTING-LOG.md#table-mapping--entity-configuration-issues) |
| **FK Constraint Violations**      | Validate referential integrity with test script         | [Troubleshooting Log](TROUBLESHOOTING-LOG.md#foreign-key-constraint-violations)          |

📋 **Complete Issue Tracking**: See [TROUBLESHOOTING-LOG.md](TROUBLESHOOTING-LOG.md) for detailed solutions and verification steps.

## 🏗️ **Architecture**

> August 2025 Streamlining: Service interfaces are being migrated into `BusBuddy.Core/Services/Contracts`, experimental XAI placeholders collapsed into archive (`experiments/xai/XAI-ARCHIVE.md`), and centralized PowerShell alias registration introduced (`Register-BusBuddyAliases`).

### **Technology Stack**

| Component        | Technology                  | Version                             |
| ---------------- | --------------------------- | ----------------------------------- |
| **Framework**    | .NET                        | 9.0.303                             |
| **UI Framework** | WPF                         | Built-in                            |
| **UI Controls**  | Syncfusion Essential Studio | 33.2.10 (see Directory.Build.props) |
| **Data Access**  | Entity Framework Core       | 9.0.7                               |
| **Database**     | SQL Server / LocalDB        | Latest                              |
| **Logging**      | Serilog                     | 4.3.0                               |
| **Testing**      | NUnit                       | 4.3.1                               |
| **MVVM**         | CommunityToolkit.MVVM       | 8.3.2                               |

### **Project Structure**

```
BusBuddy/

## 🖥️ High DPI and font sizing (Syncfusion WPF v30.1.42)

- App is PerMonitorV2 DPI-aware via application manifest (`BusBuddy.WPF/app.manifest`).
- Windows-level: we use layout rounding and device pixel snapping on key windows.
- Per-monitor handling: StudentForm and StudentsView override OnDpiChanged to adjust font size and bitmap scaling quality when monitors change.
- Fonts: avoid hardcoded pixel sizes. Prefer inherited FontSize and theme/system resources. Where fixed sizes exist, they scale via window FontSize so they remain legible.
- Bitmaps/icons: prefer vector (glyphs/Segoe MDL2). When bitmaps are used, BitmapScalingMode switches to HighQuality for scale > 1.0.
- Syncfusion notes: ChromelessWindow TitleFontSize inherits window FontSize; no custom scaling needed. Use built-in theming (FluentDark/Light).

Now implemented:
- Manifest: PerMonitorV2 enabled and wired in `BusBuddy.WPF.csproj`.
- Windows: StudentForm and StudentsView set TextOptions and BitmapScalingMode and handle OnDpiChanged.

Rollout plan:
1) Apply the same pattern to the remaining views as you touch them (override OnDpiChanged, set text/bitmap options). 2) Prefer vector assets and inherited FontSize. 3) Avoid hardcoded pixel fonts; bind to window FontSize or theme resources.

Testing guidance:
- Move the window between monitors with different scaling (100% ↔ 150%/200%) and watch text/controls stay crisp. Zoom-level changes should not blur bitmaps or clip text. Use ClearType rendering for text.
├── 🏢 BusBuddy.Core/           # Business logic, data access, services
├── 🎨 BusBuddy.WPF/            # WPF UI layer with Syncfusion controls
├── 🧪 BusBuddy.Tests/          # Unit and integration tests
├── 🔧 PowerShell/              # Build automation and utilities
├── 📚 Documentation/           # Project documentation
└── 📋 Standards/               # Development standards and guidelines
```

### **Design Patterns**

- **MVVM**: Model-View-ViewModel for clean separation of concerns
- **Dependency Injection**: Built-in .NET DI container
- **Repository Pattern**: Data access abstraction
- **Command Pattern**: User actions through ICommand interface

## 🔧 **Development**

### **PowerShell Automation**

BusBuddy includes comprehensive PowerShell functions in the user profile for development tasks:

```powershell
# Essential commands (Updated August 19, 2025)
bbBuild               # Build the solution with environment setup
bbRun                 # Run the application with proper project targeting
bbLicense             # Interactive Syncfusion license management
bbHealth              # System diagnostics and health check

# Development workflow
bbClean               # Clean solution and packages
bbRestore             # Restore NuGet packages
bbTest                # Execute all tests

# Code quality and formatting
trunk check --force [file]    # Format and lint with trunk tools
bb-anti-regression           # Prevent legacy patterns
bb-xaml-validate            # Validate XAML files for Syncfusion compliance
```

### **Log Management**

All workspace logs are automatically consolidated into `logs/collected/` directory for easy analysis:

- Application logs (bootstrap, runtime, errors)
- Build artifacts and file lists
- Trunk tool logs
- Test results and coverage reports

````

### **Building**
```bash
# Standard .NET CLI approach
dotnet build BusBuddy.sln
dotnet run --project BusBuddy.WPF\BusBuddy.WPF.csproj

# Alternative: Use PowerShell helpers
Import-Module .\PowerShell\Modules\BusBuddy.Commands\BusBuddy.Commands.psm1
Invoke-BbBuild
````

### **Testing**

```bash
# Run all tests
dotnet test BusBuddy.sln

# Or use PowerShell
bb-test
```

## 🎨 **UI Design**

BusBuddy uses Syncfusion Essential Studio for WPF to provide a modern, professional user interface:

### **Key UI Components**

- **SfDataGrid**: Advanced data grid with sorting, filtering, and editing
- **DockingManager**: Professional layout management
- **SfChart**: Rich charting and visualization
- **NavigationDrawer**: Modern navigation patterns
- **SfScheduler**: Calendar and scheduling interface

### **Themes**

- **FluentDark**: Modern dark theme
- **FluentLight**: Clean light theme
- **Custom**: BusBuddy-specific styling

## 📊 **Features**

### **Core Modules**

#### **🚌 Vehicle Management**

- Fleet inventory and specifications
- Maintenance scheduling and tracking
- Driver assignments and qualifications
- Fuel consumption monitoring
- Inspection compliance

#### **📍 Route Management**

- Interactive route planning with Syncfusion SfMap and Maps Platform routing
- Stop optimization and published clocks
- Student assignment to routes
- District Map overlays for published paths and validated pins (not live GPS)
- Operational reports from stored route data

#### **👥 Student Management**

- Student enrollment and profiles
- Route assignments and pickup locations
- Attendance tracking
- Parent communication
- Special needs accommodation

#### **📈 Analytics & Reporting**

- Operational dashboards
- Performance metrics
- Cost analysis
- Compliance reporting
- Predictive maintenance

## 🛠️ **Configuration**

### **Database Setup**

```bash
# Create/update database
dotnet ef database update

# Add new migration
dotnet ef migrations add NewMigrationName
```

### **Environment Variables**

**macOS (recommended):** Store in Passwords app; Name = env var. App loads automatically — see [Documentation/GCP-GEE-SECRETS-AND-AUTH.md](Documentation/GCP-GEE-SECRETS-AND-AUTH.md).

| Variable                                       | Purpose                                                             |
| ---------------------------------------------- | ------------------------------------------------------------------- |
| `SYNCFUSION_LICENSE_KEY`                       | Syncfusion WPF license (required for UI)                            |
| `GOOGLE_MAPS_API_KEY`                          | Maps Platform (Address Validation + Places + Routes + Map Tiles)    |
| `GCP_BILLING_PROJECT` / `GOOGLE_CLOUD_PROJECT` | Leave unset for API keys (forces `X-Goog-User-Project` → often 403) |
| `ConnectionStrings__DefaultConnection`         | Database connection                                                 |
| `BUSBUDDY_CONNECTION`                          | Postgres override for Docker profiles                               |

**Windows production:** Set `GOOGLE_MAPS_API_KEY` as a machine/user env var (key created under `busbuddy-507301`). Do **not** set `GCP_BILLING_PROJECT` for API-key auth.

**Deprecated / invalid:** Earth Engine (`GEE_*`, `GoogleEarthEngineService`, project `ee-bigessfour` as an app dependency), project `busbuddy-465000`, PowerShell `bbLicense` / SecretManagement flows, cloud `XAI_API_KEY` / `GROK_API_KEY`.

### **Local AI (Ollama)**

BusBuddy uses **local Ollama** for chat and route commentary. No cloud xAI key is loaded or required. Configure `Ollama` in `appsettings.json` (`BaseUrl` default `http://localhost:11434/v1`, model `llama3.2`).

```bash
# On the machine that runs WPF (Windows VM or Windows workstation)
ollama serve
ollama pull llama3.2
```

If WPF runs in a Windows VM and Ollama is on the Mac host, set `Ollama:BaseUrl` to the Mac LAN IP (same idea as Postgres from the VM), not `localhost`. When Ollama is not running, the app keeps working and logs a **Warning** with mock/offline fallback — not an actionable Error.

### **Syncfusion License Setup**

1. **Get License**: Visit [Syncfusion Community License](https://www.syncfusion.com/products/communitylicense)
2. **Generate Key**: Login to your Syncfusion account and generate license key
3. **Set Environment**: Use `bbLicense -Set` command and paste your key when prompted
4. **Verify**: Run `bbLicense` to check status; application should start without trial dialogs

**Note**: No separate licensing NuGet package required - license registration is built into Syncfusion WPF packages.

### **Development Settings**

Configuration is managed through `appsettings.json` files in each project:

- `BusBuddy.Core/appsettings.json`: Core configuration
- `BusBuddy.WPF/appsettings.json`: UI-specific settings

## 🧪 **Testing** - Advanced NUnit Integration

### **PowerShell Testing Module** ✨ **NEW**

BusBuddy includes a comprehensive testing infrastructure with VS Code NUnit Test Runner integration:

```powershell
# Load advanced testing module
Import-Module ".\PowerShell\Modules\BusBuddy.Testing\BusBuddy.Testing.psd1"

# Quick testing commands
bb-test                    # Run all tests
bb-test -TestSuite Unit    # Run unit tests only
bb-test-watch              # Continuous testing with file monitoring
bb-test-report             # Generate comprehensive markdown report
bb-test-status             # Check current test status
```

### **Test Structure**

Legacy Phase 3/4 harness scripts have been archived (see `Documentation/Archive/LegacyScripts/INDEX.md`). Current active tests:

- **Unit Tests**: `BusBuddy.Tests/Core/` - Core business logic validation
- **Integration Tests**: `BusBuddy.Tests/Phase3Tests/` - Database and service interactions
- **Validation Tests**: `BusBuddy.Tests/ValidationTests/` - Input validation and error handling

### **Test Categories**

| Category        | Filter                 | Description                       |
| --------------- | ---------------------- | --------------------------------- |
| **All**         | No filter              | Complete test suite               |
| **Unit**        | `Category=Unit`        | Core business logic               |
| **Integration** | `Category=Integration` | Database/service interactions     |
| **Validation**  | `Category=Validation`  | Input validation & error handling |
| **Core**        | `TestName~Core`        | BusBuddy.Core project tests       |
| **WPF**         | `TestName~WPF`         | UI and presentation layer         |

### **VS Code Integration**

Legacy Phase 4 tasks removed; use standard NUnit Test Explorer or `bbTest` commands.

- **NUnit Test Runner Extension**: Automatic test discovery and execution
- **PowerShell**: `bbTest` (all) / future `bbTest -Watch` (planned)

### **Advanced Features**

- **Watch Mode**: Monitors `*.cs` and `*.xaml` files for changes, auto-runs tests
- **Detailed Reporting**: Markdown reports with metrics, environment details, and recommendations
- **Category-Based Testing**: Focus on specific test types during development
- **Microsoft Compliance**: PowerShell 7.5.2 standards-compliant automation

### **Coverage**

Test coverage reports are generated in `TestResults/` directory with detailed TRX files and comprehensive markdown reports in `Documentation/Reports/`.

## 📚 **Documentation**

### **For Developers**

- [**System Architecture**](Documentation/PHASE-2-IMPLEMENTATION-PLAN.md)
- [**Development Standards**](Standards/MASTER-STANDARDS.md)
- [**PowerShell Reference**](Documentation/PowerShell-7.5.2-Reference.md)
- [**Phase 4 Status**](Documentation/Phase4-Milestone-Report.md)

### **For AI Assistants**

- [**AI Assistant Guide**](Grok%20Resources/GROK-README.md)
- [**Repository Navigation**](Grok%20Resources/AI-ASSISTANT-GUIDE.md)

## 🤝 **Contributing**

### **Development Workflow**

1. Fork the repository
2. Create a feature branch: `git checkout -b feature/amazing-feature`
3. Follow the [development standards](Standards/MASTER-STANDARDS.md)
4. Commit changes: `git commit -m 'Add amazing feature'`
5. Push to branch: `git push origin feature/amazing-feature`
6. Open a Pull Request

### **Standards**

- ✅ **Syncfusion controls only** (no standard WPF controls)
- ✅ **Serilog logging** (no Microsoft.Extensions.Logging)
- ✅ **PowerShell 7.5.2 compliance** (no Write-Host)
- ✅ **.NET 9.0 target framework**
- ✅ **MVVM pattern** with proper separation of concerns

### **Code Quality**

- All tests must pass: `bb-test`
- Code analysis must pass: `bb-build`
- XAML validation: `bb-xaml-validate`
- PowerShell compliance: Follow Microsoft standards

## 📈 **Project Status**

### **Current Phase**: Clerk path (school → students → generate → bus/driver → fuel/maintenance)

- ✅ **Foundation**: Complete (.NET 9, Syncfusion, EF Core)
- ✅ **Testing Infrastructure**: Operational (NUnit, coverage reporting)
- ✅ **PowerShell Automation**: Core functionality stable (compliance improvements needed)
- 🟢 **UI Migration**: Syncfusion-only controls across Views (see `bb-xaml-validate` on Windows)
- 🟡 **Student Management**: Core features functional (production hardening in progress)
- 🔄 **Production Readiness**: Requires addressing known risks listed above
- 🎯 **Route Optimization**: Next major milestone

### **Quality Metrics**

- **Build Status**: ✅ Passing (0 errors, warnings documented)
- **Test Coverage**: 75%+ achieved (85% target)
- **Code Quality**: Meets development standards (production review pending)
- **Documentation**: Comprehensive for development (operational docs needed)
- **PowerShell Compliance**: 45% (Microsoft standards remediation in progress)

## 🌟 **Roadmap**

### **Upcoming Features**

- 🎯 **Student Entry System**: Complete student-to-route assignment
- 📱 **Mobile Companion**: Driver mobile app
- 🔔 **Real-time Notifications**: Parent and administrator alerts
- 🤖 **AI Route Optimization**: Machine learning for route efficiency
- 📊 **Advanced Analytics**: Predictive maintenance and cost optimization

### **Long-term Vision**

- Integration with state transportation reporting systems
- Multi-district support
- **Deferred — not enabled today:** live fleet GPS / IoT device breadcrumbs (see Core Features note and `specs/maps.md`)
- Environmental impact tracking and reporting

## 📞 **Support**

### **Getting Help**

- 📚 **Documentation**: Start with this README and linked guides
- 🔧 **PowerShell**: Use `bbHealth` for system diagnostics
- 🐛 **Issues**: Create GitHub issues for bugs or feature requests
- 💬 **Discussions**: Use GitHub discussions for questions

### **Troubleshooting**

```powershell
# System health check
bbHealth

# Build diagnostics
bb-build 2>&1 | tee build-output.log

# XAML validation
bb-xaml-validate
```

## 📄 **License**

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 🙏 **Acknowledgments**

- **Syncfusion**: Professional WPF controls
- **Microsoft**: .NET platform and development tools
- **PowerShell Team**: Advanced automation capabilities
- **NUnit Team**: Comprehensive testing framework

---

**Built with ❤️ for school transportation professionals**

_Last Updated: August 19, 2025 - Enhanced licensing, logging, and PowerShell automation_
