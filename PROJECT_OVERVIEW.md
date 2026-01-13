# Project Overview

## Languages, Structure, and Workflow (500-word overview)

This project is a Windows desktop application built with C# and XAML running on the .NET 7 runtime. The codebase follows a layered MVVM (Model–View–ViewModel) architecture that separates UI, presentation logic, domain models, and data access. C# is used for all application logic, domain models, repositories, view models, services, and tests; XAML describes the UI (Views and App.xaml) and exposes bindings that the view models implement. Project files (*.csproj) declare dependencies and target net7.0-windows, so the app uses modern .NET features while remaining Windows-specific due to WPF and Windows APIs.

The repository layout supports focused responsibilities: Models/ holds domain entities (reservations, guests, rooms); ViewModels/ contains MainViewModel, ReservationsViewModel, and RelayCommand enabling data binding, commands, and change notifications; Views/ contains XAML files and code-behind for UI composition; Repositories/ and Data/ encapsulate persistence with an ISqliteRepository abstraction and SqliteRepository implementation; Reports/ isolates reporting logic; Tara.Tests/ houses unit and integration tests. Build artifacts live under bin/ and obj/ as usual.

This structure directly influences developer workflow. The MVVM split allows parallel work: UI designers iterate on XAML in Views without touching business logic; backend or domain changes are implemented in Models and Repositories and verified via automated tests. Because view models expose observable properties and commands, developers can write comprehensive unit tests in Tara.Tests that exercise behavior without launching the UI, enabling fast feedback loops and higher test coverage.

.NET and Visual Studio/VS Code tooling accelerate development: strong intellisense, live XAML designers, refactorings, build caching, and debuggers reduce iteration time. Targeting net7.0-windows means CI must run on Windows-hosted runners or use Windows containers to build and run UI tests; packaging and distribution are Windows-focused. The presence of MigrationService.cs implies a codified database migration path that developers should run locally and include in CI to keep schema consistent.

Repository patterns and interface-driven design make components mockable for tests and easier to replace or refactor. Clear folder boundaries reduce merge conflicts and clarify code ownership: front-end (XAML + Views), presentation (ViewModels), domain (Models), and persistence (Repositories). For onboarding, a short checklist should include installing the .NET 7 SDK, restoring NuGet packages, running migrations or initializing local SQLite, and executing unit tests in Tara.Tests.

Trade-offs: using WPF/XAML ties the app to Windows which simplifies deep OS integration but prevents cross-platform deployments without a rewrite. The layered approach increases initial complexity but pays off with maintainability and parallel development velocity.

Overall, C#/XAML + MVVM combined with a repository pattern produces a predictable, testable, and team-friendly workflow: quick UI iteration, isolated unit testing, and straightforward data layer replacement, at the cost of Windows-specific build requirements and the discipline needed to keep UI and logic decoupled.

---

## GitHub Repository Short Description (suggested)

- Tagline (one line): Modern .NET WPF reservation manager — MVVM, SQLite, and test-ready architecture.

- Short README blurb (2–3 sentences): Tara is a Windows desktop reservation management application built with C# and WPF (XAML) on .NET 7. It follows an MVVM architecture with a repository abstraction for SQLite persistence and a dedicated Tara.Tests project for unit and integration tests. Ideal for teams seeking a testable, maintainable desktop solution with clear separation of UI, business logic, and data.

You can copy the tagline to your GitHub repo description field and place the README blurb at the top of README.md for the repository root.
