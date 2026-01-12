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
CREATE TABLE IF NOT EXISTS room_categories (Id INTEGER PRIMARY KEY, Code TEXT, Description TEXT);
CREATE TABLE IF NOT EXISTS rooms (Id INTEGER PRIMARY KEY, Number TEXT, CategoryId INTEGER, Active INTEGER);
CREATE TABLE IF NOT EXISTS guests (Id INTEGER PRIMARY KEY, FullName TEXT, Phone TEXT, Email TEXT);
CREATE TABLE IF NOT EXISTS reservations (Id INTEGER PRIMARY KEY, RoomId INTEGER, GuestId INTEGER, CheckIn TEXT, CheckOut TEXT, IsWalkIn INTEGER, IsGuaranteed INTEGER, Status INTEGER, Notes TEXT);
CREATE TABLE IF NOT EXISTS advance_payments (Id INTEGER PRIMARY KEY, ReservationId INTEGER, Amount REAL, PaidOn TEXT);
CREATE TABLE IF NOT EXISTS city_ledger (Id INTEGER PRIMARY KEY, Description TEXT);
CREATE TABLE IF NOT EXISTS occupancy_status (Id INTEGER PRIMARY KEY, RoomId INTEGER, Date TEXT, Status INTEGER);
CREATE TABLE IF NOT EXISTS users (Id INTEGER PRIMARY KEY, Username TEXT, Role TEXT);
";
            cmd.ExecuteNonQuery();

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
INSERT INTO room_categories (Code, Description) VALUES ('STD', 'Standard Room');
INSERT INTO room_categories (Code, Description) VALUES ('DLX', 'Deluxe Room');
INSERT INTO rooms (Number, CategoryId, Active) VALUES ('101', 1, 1);
INSERT INTO rooms (Number, CategoryId, Active) VALUES ('102', 1, 1);
INSERT INTO rooms (Number, CategoryId, Active) VALUES ('201', 2, 1);
INSERT INTO guests (FullName, Phone, Email) VALUES ('Walkin Guest', '000-000-0000', 'guest@example.com');
INSERT INTO users (Username, Role) VALUES ('admin', 'Administrator');
";
                ins.ExecuteNonQuery();
            }
        }
    }
}
