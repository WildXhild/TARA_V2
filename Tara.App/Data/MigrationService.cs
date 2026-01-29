using Microsoft.Data.Sqlite;
using System;

namespace Tara.App.Data
{
    public static class MigrationService
    {
        public static void EnsureDatabase(string filePath)
        {
            var cs = new SqliteConnectionStringBuilder { DataSource = filePath }.ToString();
            using var conn = new SqliteConnection(cs);
            conn.Open();

            // Create the minimal set of tables (id simple integer primary keys)
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS properties (Id INTEGER PRIMARY KEY, Name TEXT);
CREATE TABLE IF NOT EXISTS room_categories (Id INTEGER PRIMARY KEY, Code TEXT, Description TEXT, Price REAL DEFAULT 0.0);
CREATE TABLE IF NOT EXISTS rooms (Id INTEGER PRIMARY KEY, Number TEXT, CategoryId INTEGER, Active INTEGER);
CREATE TABLE IF NOT EXISTS guests (Id INTEGER PRIMARY KEY, FullName TEXT, Phone TEXT, Email TEXT);
CREATE TABLE IF NOT EXISTS reservations (Id INTEGER PRIMARY KEY, RoomId INTEGER, GuestId INTEGER, CheckIn TEXT, CheckOut TEXT, IsWalkIn INTEGER, IsGuaranteed INTEGER, Status INTEGER, Notes TEXT);
CREATE TABLE IF NOT EXISTS advance_payments (Id INTEGER PRIMARY KEY, ReservationId INTEGER, Amount REAL, PaidOn TEXT);
CREATE TABLE IF NOT EXISTS city_ledger (Id INTEGER PRIMARY KEY, Description TEXT, Amount REAL, TransactionDate TEXT, ReservationId INTEGER, Username TEXT);
CREATE TABLE IF NOT EXISTS occupancy_status (Id INTEGER PRIMARY KEY, RoomId INTEGER, Date TEXT, Status INTEGER);
CREATE TABLE IF NOT EXISTS users (Id INTEGER PRIMARY KEY, Username TEXT, Role TEXT, PasswordHash TEXT);
CREATE TABLE IF NOT EXISTS app_settings (Key TEXT PRIMARY KEY, Value TEXT);
";
            cmd.ExecuteNonQuery();

            // Ensure BookingId column exists on existing databases
            try
            {
                using var addCol = conn.CreateCommand();
                addCol.CommandText = "ALTER TABLE reservations ADD COLUMN BookingId TEXT;";
                addCol.ExecuteNonQuery();
            }
            catch { /* ignore if column already exists */ }

            // Ensure PasswordHash column exists on users table for older DBs
            try
            {
                using var addUserHash = conn.CreateCommand();
                addUserHash.CommandText = "ALTER TABLE users ADD COLUMN PasswordHash TEXT;";
                addUserHash.ExecuteNonQuery();
            }
            catch { /* ignore if column already exists */ }

            // Ensure Price column exists on room_categories for older DBs
            try
            {
                using var addPrice = conn.CreateCommand();
                addPrice.CommandText = "ALTER TABLE room_categories ADD COLUMN Price REAL DEFAULT 0.0;";
                addPrice.ExecuteNonQuery();
            }
            catch { /* ignore if column already exists */ }

            // Seed minimal sample data if empty (property, categories, rooms, guest, user)
            using var chk = conn.CreateCommand();
            chk.CommandText = "SELECT COUNT(1) FROM properties";
            var chkObj = chk.ExecuteScalar();
            var c = chkObj == null || chkObj == DBNull.Value ? 0L : Convert.ToInt64(chkObj);
            if (c == 0)
            {
                using var ins = conn.CreateCommand();
                ins.CommandText = @"
INSERT INTO properties (Name) VALUES ('Demo Hotel');
INSERT INTO room_categories (Code, Description, Price) VALUES ('STD', 'Standard Room', 50.00);
INSERT INTO room_categories (Code, Description, Price) VALUES ('DLX', 'Deluxe Room', 120.00);
INSERT INTO rooms (Number, CategoryId, Active) VALUES ('101', 1, 1);
INSERT INTO rooms (Number, CategoryId, Active) VALUES ('102', 1, 1);
INSERT INTO rooms (Number, CategoryId, Active) VALUES ('201', 2, 1);
INSERT INTO guests (FullName, Phone, Email) VALUES ('Walkin Guest', '000-000-0000', 'guest@example.com');
                INSERT INTO users (Username, Role, PasswordHash) VALUES ('admin', 'Administrator', '');
INSERT INTO app_settings (Key, Value) VALUES ('ActivationStatus', 'NotActivated');
";
                ins.ExecuteNonQuery();
            }

            // Add new columns to guests and reservations if they don't exist
            try
            {
                using var addGuestCols = conn.CreateCommand();
                addGuestCols.CommandText = "ALTER TABLE guests ADD COLUMN Address TEXT;";
                addGuestCols.ExecuteNonQuery();
                addGuestCols.CommandText = "ALTER TABLE guests ADD COLUMN DiscountType TEXT;";
                addGuestCols.ExecuteNonQuery();
                addGuestCols.CommandText = "ALTER TABLE guests ADD COLUMN DiscountValue REAL DEFAULT 0;";
                addGuestCols.ExecuteNonQuery();
                addGuestCols.CommandText = "ALTER TABLE guests ADD COLUMN BreakfastInclusive INTEGER DEFAULT 0;";
                addGuestCols.ExecuteNonQuery();
                addGuestCols.CommandText = "ALTER TABLE guests ADD COLUMN VipHost TEXT;";
                addGuestCols.ExecuteNonQuery();
            }
            catch { }

            try
            {
                using var addResCols = conn.CreateCommand();
                addResCols.CommandText = "ALTER TABLE reservations ADD COLUMN GuestType TEXT;";
                addResCols.ExecuteNonQuery();
                addResCols.CommandText = "ALTER TABLE reservations ADD COLUMN PaymentMethod TEXT;";
                addResCols.ExecuteNonQuery();
                addResCols.CommandText = "ALTER TABLE reservations ADD COLUMN BreakfastInclusive INTEGER DEFAULT 0;";
                addResCols.ExecuteNonQuery();
                addResCols.CommandText = "ALTER TABLE reservations ADD COLUMN DiscountType TEXT;";
                addResCols.ExecuteNonQuery();
                addResCols.CommandText = "ALTER TABLE reservations ADD COLUMN DiscountValue REAL DEFAULT 0;";
                addResCols.ExecuteNonQuery();
                addResCols.CommandText = "ALTER TABLE reservations ADD COLUMN BaseRate REAL DEFAULT 0;";
                addResCols.ExecuteNonQuery();
                addResCols.CommandText = "ALTER TABLE reservations ADD COLUMN FinalRate REAL DEFAULT 0;";
                addResCols.ExecuteNonQuery();
                addResCols.CommandText = "ALTER TABLE reservations ADD COLUMN Staff TEXT;";
                addResCols.ExecuteNonQuery();
                addResCols.CommandText = "ALTER TABLE reservations ADD COLUMN ReservedBy TEXT;";
                addResCols.ExecuteNonQuery();
            }
            catch { }

            // Ensure Username column exists on city_ledger for audit tracking
            try
            {
                using var addCityUser = conn.CreateCommand();
                addCityUser.CommandText = "ALTER TABLE city_ledger ADD COLUMN Username TEXT;";
                addCityUser.ExecuteNonQuery();
            }
            catch { }

            // Ensure Amount column exists on city_ledger (older DBs may lack it)
            try
            {
                using var addCityAmount = conn.CreateCommand();
                addCityAmount.CommandText = "ALTER TABLE city_ledger ADD COLUMN Amount REAL DEFAULT 0.0;";
                addCityAmount.ExecuteNonQuery();
            }
            catch { }

            // Ensure GuestId column exists on city_ledger to associate guest-level payments
            try
            {
                using var addCityGuest = conn.CreateCommand();
                addCityGuest.CommandText = "ALTER TABLE city_ledger ADD COLUMN GuestId INTEGER;";
                addCityGuest.ExecuteNonQuery();
            }
            catch { }

            // Ensure audit_log exists and has Username column
            try
            {
                using var createAudit = conn.CreateCommand();
                createAudit.CommandText = @"CREATE TABLE IF NOT EXISTS audit_log (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ReservationId INTEGER,
    Message TEXT,
    CreatedOn TEXT,
    Username TEXT
);";
                createAudit.ExecuteNonQuery();
            }
            catch { }
        }
    }
}
