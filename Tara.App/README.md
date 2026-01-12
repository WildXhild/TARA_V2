# TARA — Minimal Skeleton

This folder contains a small WPF + MVVM skeleton for the TARA reservation engine. It includes:

- SQLite migration bootstrap creating the required tables.
- Repository with clash detection and advance payment -> guarantee logic.
- Minimal WPF MainWindow with tabs for Guest List, Reservations, Occupancy and Admin.

How to build (requires .NET 7 SDK):

```powershell
cd src/Tara.App
dotnet build
dotnet run
```

DB file: the app currently does not hardcode DB path; pass one to repository or update bootstrap accordingly.
