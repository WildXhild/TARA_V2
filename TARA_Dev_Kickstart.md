# TARA Developer Setup Pack
Copilot prompts, scaffolding, and backlog extracted from PRD.

---

## 1️⃣ Copilot Prompts Per File Type

### 🧠 ViewModel Prompt
```
You are generating a ViewModel for TARA — a pure hotel reservation engine.
- WPF + MVVM
- Use INotifyPropertyChanged or ObservableObject
- No business rules in UI layer
- No billing logic
- VM talks only to services/repositories
- Async commands OK
``` 

### ⚙️ Service Layer Prompt
```
You are generating a SERVICE enforcing PRD rules.
- Clash detection mandatory
- Walk-ins block rooms
- Check-in/out only updates occupancy
- Advance payments → guarantee state
- No folios or charging logic
- Throw domain exceptions
``` 

### 🎨 XAML View Prompt
```
WPF XAML view for TARA.
- MVVM only, no code-behind
- Calm layout, Golden Ratio spacing
- Bind to ViewModel
- No custom theme libraries
``` 

---

## 2️⃣ Solution Folder Scaffolding
```
/Tara
 ├─ Tara.App/ (UI)
 ├─ Tara.ViewModels/
 ├─ Tara.Domain/
 ├─ Tara.Services/
 ├─ Tara.Data/
 ├─ Tara.Reports/
 ├─ Tara.Tests/
 └─ Tara.Installer/
``` 

---

## 3️⃣ Developer Backlog

### Phase 1 — Data
1. Create WPF MVVM solution
2. Build SQLite + migrations
3. Add 9 entities
4. CRUD repos
5. Seed hotel + rooms

### Phase 2 — Reservations
6. Reservation workflow
7. Clash detector
8. Status rules

### Phase 3 — Guests
9. Guest master DB
10. Walk-in logic
11. Merge on guest profile

### Phase 4 — Occupancy
12. Check-in/check-out
13. Update occupancy_status
14. Daily projections

### Phase 5 — Payments
15. Add payments
16. Sync city ledger
17. Auto-guarantee

### Phase 6 — UI
18. Room grid
19. Calendar
20. Reservation search
21. Guest in-house

### Phase 7 — Reports
22. Guest list
23. Daily occupancy
24. Branding

### Phase 8 — Security
25. Login
26. Roles
27. Admin lock
28. MSIX

### Final
29. Perf test
30. Offline test
31. Feature freeze

---

Paste into Copilot / README / Jira.