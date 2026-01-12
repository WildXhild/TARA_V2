
# TARA — The Art of Reservation Automation
## Pure Reservation System — Developer PRD

---

## 1. PRODUCT OVERVIEW

**TARA** is a Windows-native **reservation intelligence and occupancy control system** for hotels.
It is intentionally **not** a PMS, billing engine, POS, or accounting system.

Primary goal:
> Provide a single source of truth for reservations, availability, clash detection, and advance payments.

Target platform:
- Windows 7–11
- Desktop (Front Office use)
- MSIX packaged (Microsoft Store ready)

---

## 2. CORE DESIGN PRINCIPLES

- Accuracy over complexity
- Operational clarity over financial depth
- Golden Ratio–based UI scaling (φ ≈ 1.618)
- Fast startup, low memory footprint
- Offline-first (local database)

---

## 3. DATABASE SCHEMA (MAX 9 TABLES)

### 1. properties
Stores hotel identity and branding.

| Field | Type | Notes |
|---|---|---|
| id | INTEGER PK |
| name | TEXT |
| address | TEXT |
| phone | TEXT |
| email | TEXT |
| logo_path | TEXT |
| brand_color_primary | TEXT |
| brand_color_secondary | TEXT |
| brand_color_tertiary | TEXT |
| created_at | DATETIME |

---

### 2. room_categories
Defines room types.

| Field | Type | Notes |
|---|---|---|
| id | INTEGER PK |
| name | TEXT |
| base_rate | DECIMAL |
| description | TEXT |

---

### 3. rooms
Individual sellable inventory units.

| Field | Type | Notes |
|---|---|---|
| id | INTEGER PK |
| room_number | TEXT |
| category_id | INTEGER FK |
| status | TEXT | VCC, OCC, FAULTY |
| is_active | BOOLEAN |

---

### 4. guests
Master guest profile database.

| Field | Type | Notes |
|---|---|---|
| id | INTEGER PK |
| first_name | TEXT |
| last_name | TEXT |
| phone | TEXT |
| email | TEXT |
| nationality | TEXT |
| created_at | DATETIME |

---

### 5. reservations
Core reservation records.

| Field | Type | Notes |
|---|---|---|
| id | INTEGER PK |
| reservation_code | TEXT | Auto-generated |
| guest_id | INTEGER FK |
| room_id | INTEGER FK |
| check_in | DATE |
| check_out | DATE |
| status | TEXT | Guaranteed, Semi, Open, Cancelled |
| created_at | DATETIME |

---

### 6. advance_payments
Pre-stay payments only.

| Field | Type | Notes |
|---|---|---|
| id | INTEGER PK |
| reservation_id | INTEGER FK |
| amount | DECIMAL |
| payment_method | TEXT |
| reference | TEXT |
| paid_at | DATETIME |

---

### 7. city_ledger
Advance balances only.

| Field | Type | Notes |
|---|---|---|
| id | INTEGER PK |
| reservation_id | INTEGER FK |
| balance | DECIMAL |
| last_updated | DATETIME |

---

### 8. occupancy_status
Tracks check-in/out status without billing.

| Field | Type | Notes |
|---|---|---|
| id | INTEGER PK |
| reservation_id | INTEGER FK |
| checked_in | BOOLEAN |
| checked_out | BOOLEAN |
| updated_at | DATETIME |

---

### 9. users
Application access control.

| Field | Type | Notes |
|---|---|---|
| id | INTEGER PK |
| username | TEXT |
| password_hash | TEXT |
| role | TEXT |
| is_active | BOOLEAN |

---

## 4. DASHBOARD MENU (SIMPLIFIED)

Top Navigation Menu:

- **Guest List**
- **Occupancy**
- **Reservations**
- **Admin**

### Menu Definitions

**Guest List**
- Current in-house guests (status-based)

**Occupancy**
- Room grid
- Daily expected occupancy
- Status colors only

**Reservations**
- Calendar View
- Make New Reservation
- Find Reservation

**Admin**
- Property Define
- Rooms Define
- User Roles

---

## 5. FUNCTIONAL RULES

- Walk-ins exist only to block availability
- Check-in/out changes occupancy only
- No financial logic during stay
- Advance payments affect reservation guarantee status
- Clash detection is mandatory and blocking

---

## 6. REPORTS (ONLY TWO)

### 1. Current Guest List
- Guest Name
- Room
- Check-in
- Check-out

### 2. Daily Expected Occupancy
- Date
- Total Rooms
- Expected Occupied
- Expected Vacant

Both reports:
- Black & white
- Print & PDF export
- Hotel branding header

---

## 7. STEP-BY-STEP BUILD PLAN

### Phase 1 — Foundation
1. Create .NET WPF solution
2. Set up MVVM structure
3. Configure SQLite database
4. Implement schema migrations

### Phase 2 — Core Data
5. Build Room & Category management
6. Build Guest master database
7. Reservation creation & editing

### Phase 3 — Intelligence
8. Clash detection engine
9. Reservation status rules
10. Walk-in handling logic

### Phase 4 — UI
11. Dashboard room grid
12. Calendar view (grid & list)
13. Golden Ratio layout system

### Phase 5 — Payments & Ledger
14. Advance payment entry
15. City ledger balance sync

### Phase 6 — Reports
16. Guest List report
17. Daily Occupancy report
18. PDF export

### Phase 7 — Security & Packaging
19. User roles & permissions
20. Licensing & demo mode
21. MSIX packaging

---

## 8. FINAL OUTCOME

TARA must feel:
- Instant
- Predictable
- Calm
- Operationally trustworthy

This PRD intentionally avoids feature creep and protects the system from becoming a billing monster.

---

**END OF DOCUMENT**
