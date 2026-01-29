using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using Tara.App.Models;

namespace Tara.App.Repositories
{
    public class SqliteRepository : ISqliteRepository
    {
        public event EventHandler? ReservationsChanged;
        private readonly string _dbPath;

        public SqliteRepository(string dbPath)
        {
            _dbPath = dbPath;
        }

        private SqliteConnection GetConnection() => new(new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString());

        public Room? GetRoomById(long id)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Number, CategoryId, Active FROM rooms WHERE Id=$id";
            cmd.Parameters.AddWithValue("$id", id);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;
            return new Room
            {
                Id = r.GetInt64(0),
                Number = r.GetString(1),
                CategoryId = r.GetInt64(2),
                Active = r.GetInt32(3) == 1
            };
        }

        public IEnumerable<Guest> GetGuests()
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, FullName, Phone, Email, Address, DiscountType, DiscountValue, BreakfastInclusive, VipHost FROM guests";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                yield return new Guest
                {
                    Id = r.GetInt64(0),
                    FullName = r.IsDBNull(1) ? string.Empty : r.GetString(1),
                    Phone = r.IsDBNull(2) ? null : r.GetString(2),
                    Email = r.IsDBNull(3) ? null : r.GetString(3),
                    Address = r.IsDBNull(4) ? null : r.GetString(4),
                    DiscountType = r.IsDBNull(5) ? null : r.GetString(5),
                    DiscountValue = r.IsDBNull(6) ? 0m : Convert.ToDecimal(r.GetDouble(6)),
                    BreakfastInclusive = r.IsDBNull(7) ? false : r.GetInt32(7) == 1,
                    VipHost = r.IsDBNull(8) ? null : r.GetString(8)
                };
            }
        }

        public Guest? GetGuest(long id)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, FullName, Phone, Email, Address, DiscountType, DiscountValue, BreakfastInclusive, VipHost FROM guests WHERE Id=$id";
            cmd.Parameters.AddWithValue("$id", id);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;
            return new Guest
            {
                Id = r.GetInt64(0),
                FullName = r.IsDBNull(1) ? string.Empty : r.GetString(1),
                Phone = r.IsDBNull(2) ? null : r.GetString(2),
                Email = r.IsDBNull(3) ? null : r.GetString(3),
                Address = r.IsDBNull(4) ? null : r.GetString(4),
                DiscountType = r.IsDBNull(5) ? null : r.GetString(5),
                DiscountValue = r.IsDBNull(6) ? 0m : Convert.ToDecimal(r.GetDouble(6)),
                BreakfastInclusive = r.IsDBNull(7) ? false : r.GetInt32(7) == 1,
                VipHost = r.IsDBNull(8) ? null : r.GetString(8)
            };
        }

        public long CreateGuest(Guest g)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO guests (FullName, Phone, Email, Address, DiscountType, DiscountValue, BreakfastInclusive, VipHost) VALUES ($n, $p, $e, $a, $dt, $dv, $bi, $vh); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$n", g.FullName ?? string.Empty);
            cmd.Parameters.AddWithValue("$p", g.Phone ?? string.Empty);
            cmd.Parameters.AddWithValue("$e", g.Email ?? string.Empty);
            cmd.Parameters.AddWithValue("$a", g.Address ?? string.Empty);
            cmd.Parameters.AddWithValue("$dt", g.DiscountType ?? string.Empty);
            cmd.Parameters.AddWithValue("$dv", (double)g.DiscountValue);
            cmd.Parameters.AddWithValue("$bi", g.BreakfastInclusive ? 1 : 0);
            cmd.Parameters.AddWithValue("$vh", g.VipHost ?? string.Empty);
            var o = cmd.ExecuteScalar();
            return o == null || o == DBNull.Value ? 0L : Convert.ToInt64(o);
        }

        public void UpdateGuest(Guest g)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE guests SET FullName=$n, Phone=$p, Email=$e, Address=$a, DiscountType=$dt, DiscountValue=$dv, BreakfastInclusive=$bi, VipHost=$vh WHERE Id=$id";
            cmd.Parameters.AddWithValue("$n", g.FullName ?? string.Empty);
            cmd.Parameters.AddWithValue("$p", g.Phone ?? string.Empty);
            cmd.Parameters.AddWithValue("$e", g.Email ?? string.Empty);
            cmd.Parameters.AddWithValue("$a", g.Address ?? string.Empty);
            cmd.Parameters.AddWithValue("$dt", g.DiscountType ?? string.Empty);
            cmd.Parameters.AddWithValue("$dv", (double)g.DiscountValue);
            cmd.Parameters.AddWithValue("$bi", g.BreakfastInclusive ? 1 : 0);
            cmd.Parameters.AddWithValue("$vh", g.VipHost ?? string.Empty);
            cmd.Parameters.AddWithValue("$id", g.Id);
            cmd.ExecuteNonQuery();
        }

        public IEnumerable<Room> GetRooms()
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Number, CategoryId, Active FROM rooms WHERE Active=1";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                yield return new Room
                {
                    Id = r.GetInt64(0),
                    Number = r.GetString(1),
                    CategoryId = r.GetInt64(2),
                    Active = r.GetInt32(3) == 1
                };
            }
        }

        public IEnumerable<Reservation> GetReservations(long? roomId = null)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, BookingId, RoomId, GuestId, CheckIn, CheckOut, IsWalkIn, IsGuaranteed, Status, Notes, GuestType, PaymentMethod, BreakfastInclusive, DiscountType, DiscountValue, BaseRate, FinalRate, Staff, ReservedBy FROM reservations" + (roomId.HasValue ? " WHERE RoomId = $rid" : "");
            if (roomId.HasValue) cmd.Parameters.AddWithValue("$rid", roomId.Value);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                yield return new Reservation
                {
                    Id = r.GetInt64(0),
                    BookingId = r.IsDBNull(1) ? null : r.GetString(1),
                    RoomId = r.GetInt64(2),
                    GuestId = r.GetInt64(3),
                    CheckIn = DateTime.Parse(r.GetString(4)),
                    CheckOut = DateTime.Parse(r.GetString(5)),
                    IsWalkIn = r.GetInt32(6) == 1,
                    IsGuaranteed = r.GetInt32(7) == 1,
                    Status = (ReservationStatus)r.GetInt32(8),
                    Notes = r.IsDBNull(9) ? null : r.GetString(9),
                    GuestType = r.IsDBNull(10) ? null : r.GetString(10),
                    PaymentMethod = r.IsDBNull(11) ? null : r.GetString(11),
                    BreakfastInclusive = r.IsDBNull(12) ? false : r.GetInt32(12) == 1,
                    DiscountType = r.IsDBNull(13) ? null : r.GetString(13),
                    DiscountValue = r.IsDBNull(14) ? 0m : Convert.ToDecimal(r.GetDouble(14)),
                    BaseRate = r.IsDBNull(15) ? 0m : Convert.ToDecimal(r.GetDouble(15)),
                    FinalRate = r.IsDBNull(16) ? 0m : Convert.ToDecimal(r.GetDouble(16)),
                    Staff = r.IsDBNull(17) ? null : r.GetString(17),
                    ReservedBy = r.IsDBNull(18) ? null : r.GetString(18)
                };
            }
        }

        public IEnumerable<RoomCategory> GetRoomCategories()
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Code, Description, Price FROM room_categories";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                yield return new RoomCategory
                {
                    Id = r.GetInt64(0),
                    Code = r.IsDBNull(1) ? string.Empty : r.GetString(1),
                    Description = r.IsDBNull(2) ? string.Empty : r.GetString(2),
                    Price = r.IsDBNull(3) ? 0m : Convert.ToDecimal(r.GetDouble(3))
                };
            }
        }

        public RoomCategory? GetRoomCategory(long id)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Code, Description, Price FROM room_categories WHERE Id=$id";
            cmd.Parameters.AddWithValue("$id", id);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;
            return new RoomCategory
            {
                Id = r.GetInt64(0),
                Code = r.IsDBNull(1) ? string.Empty : r.GetString(1),
                Description = r.IsDBNull(2) ? string.Empty : r.GetString(2),
                Price = r.IsDBNull(3) ? 0m : Convert.ToDecimal(r.GetDouble(3))
            };
        }

        public Reservation? GetReservation(long id)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, BookingId, RoomId, GuestId, CheckIn, CheckOut, IsWalkIn, IsGuaranteed, Status, Notes, GuestType, PaymentMethod, BreakfastInclusive, DiscountType, DiscountValue, BaseRate, FinalRate, Staff, ReservedBy FROM reservations WHERE Id=$id";
            cmd.Parameters.AddWithValue("$id", id);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;
            return new Reservation
            {
                Id = r.GetInt64(0),
                BookingId = r.IsDBNull(1) ? null : r.GetString(1),
                RoomId = r.GetInt64(2),
                GuestId = r.GetInt64(3),
                CheckIn = DateTime.Parse(r.GetString(4)),
                CheckOut = DateTime.Parse(r.GetString(5)),
                IsWalkIn = r.GetInt32(6) == 1,
                IsGuaranteed = r.GetInt32(7) == 1,
                Status = (ReservationStatus)r.GetInt32(8),
                Notes = r.IsDBNull(9) ? null : r.GetString(9),
                GuestType = r.IsDBNull(10) ? null : r.GetString(10),
                PaymentMethod = r.IsDBNull(11) ? null : r.GetString(11),
                BreakfastInclusive = r.IsDBNull(12) ? false : r.GetInt32(12) == 1,
                DiscountType = r.IsDBNull(13) ? null : r.GetString(13),
                DiscountValue = r.IsDBNull(14) ? 0m : Convert.ToDecimal(r.GetDouble(14)),
                BaseRate = r.IsDBNull(15) ? 0m : Convert.ToDecimal(r.GetDouble(15)),
                FinalRate = r.IsDBNull(16) ? 0m : Convert.ToDecimal(r.GetDouble(16)),
                Staff = r.IsDBNull(17) ? null : r.GetString(17),
                ReservedBy = r.IsDBNull(18) ? null : r.GetString(18)
            };
        }

        public long CreateReservation(Reservation r)
        {
            // enforce clash detection
            if (HasClash(r)) throw new InvalidOperationException("Reservation clash detected for the room and dates.");

            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"INSERT INTO reservations (BookingId, RoomId, GuestId, CheckIn, CheckOut, IsWalkIn, IsGuaranteed, Status, Notes, GuestType, PaymentMethod, BreakfastInclusive, DiscountType, DiscountValue, BaseRate, FinalRate, Staff, ReservedBy)
VALUES ($booking, $room, $guest, $cin, $cout, $walkin, $guar, $status, $notes, $gtype, $pm, $bi, $dtype, $dval, $brate, $frate, $staff, $rby);
SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$booking", r.BookingId ?? string.Empty);
            cmd.Parameters.AddWithValue("$room", r.RoomId);
            cmd.Parameters.AddWithValue("$guest", r.GuestId);
            cmd.Parameters.AddWithValue("$cin", r.CheckIn.ToString("o"));
            cmd.Parameters.AddWithValue("$cout", r.CheckOut.ToString("o"));
            cmd.Parameters.AddWithValue("$walkin", r.IsWalkIn ? 1 : 0);
            cmd.Parameters.AddWithValue("$guar", r.IsGuaranteed ? 1 : 0);
            cmd.Parameters.AddWithValue("$status", (int)r.Status);
            cmd.Parameters.AddWithValue("$notes", r.Notes ?? string.Empty);
            cmd.Parameters.AddWithValue("$gtype", r.GuestType ?? string.Empty);
            cmd.Parameters.AddWithValue("$pm", r.PaymentMethod ?? string.Empty);
            cmd.Parameters.AddWithValue("$bi", r.BreakfastInclusive ? 1 : 0);
            cmd.Parameters.AddWithValue("$dtype", r.DiscountType ?? string.Empty);
            cmd.Parameters.AddWithValue("$dval", (double)r.DiscountValue);
            cmd.Parameters.AddWithValue("$brate", (double)r.BaseRate);
            cmd.Parameters.AddWithValue("$frate", (double)r.FinalRate);
            cmd.Parameters.AddWithValue("$staff", r.Staff ?? string.Empty);
            cmd.Parameters.AddWithValue("$rby", r.ReservedBy ?? string.Empty);
            var idObj = cmd.ExecuteScalar();
            var id = idObj == null || idObj == DBNull.Value ? 0L : Convert.ToInt64(idObj);
            try { ReservationsChanged?.Invoke(this, EventArgs.Empty); } catch { }
            return id;
        }

        public bool HasClash(Reservation r)
        {
            // Overlap rule: new.CheckIn < existing.CheckOut && existing.CheckIn < new.CheckOut
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"SELECT COUNT(1) FROM reservations
WHERE RoomId = $room
  AND Id != $id
  AND (datetime(CheckIn) < datetime($cout))
  AND (datetime(CheckOut) > datetime($cin))
  AND Status != $cancelled";
            cmd.Parameters.AddWithValue("$room", r.RoomId);
            cmd.Parameters.AddWithValue("$id", r.Id);
            cmd.Parameters.AddWithValue("$cin", r.CheckIn.ToString("o"));
            cmd.Parameters.AddWithValue("$cout", r.CheckOut.ToString("o"));
            cmd.Parameters.AddWithValue("$cancelled", (int)ReservationStatus.Cancelled);
            var cntObj = cmd.ExecuteScalar();
            var cnt = cntObj == null || cntObj == DBNull.Value ? 0L : Convert.ToInt64(cntObj);
            return cnt > 0;
        }

        public void AddAdvancePayment(long reservationId, decimal amount)
        {
            using var conn = GetConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO advance_payments (ReservationId, Amount, PaidOn) VALUES ($rid, $amt, $po)";
            cmd.Parameters.AddWithValue("$rid", reservationId);
            cmd.Parameters.AddWithValue("$amt", (double)amount);
            cmd.Parameters.AddWithValue("$po", DateTime.UtcNow.ToString("o"));
            cmd.ExecuteNonQuery();

            // As per PRD: advance payments update guarantee status. Simple rule: any payment -> guaranteed
            using var cmd2 = conn.CreateCommand();
            cmd2.Transaction = tx;
            cmd2.CommandText = "UPDATE reservations SET IsGuaranteed=1 WHERE Id=$rid";
            cmd2.Parameters.AddWithValue("$rid", reservationId);
            cmd2.ExecuteNonQuery();

            // Add to city ledger as credit/payment (include username for audit)
            var user = GetAppSetting("CurrentUser") ?? string.Empty;
            using var cmd3 = conn.CreateCommand();
            cmd3.Transaction = tx;
            cmd3.CommandText = "INSERT INTO city_ledger (Description, Amount, TransactionDate, ReservationId, Username) VALUES ($desc, $amt, $td, $rid, $user)";
            cmd3.Parameters.AddWithValue("$desc", "Advance payment");
            cmd3.Parameters.AddWithValue("$amt", (double)amount);
            cmd3.Parameters.AddWithValue("$td", DateTime.UtcNow.ToString("o"));
            cmd3.Parameters.AddWithValue("$rid", reservationId);
            cmd3.Parameters.AddWithValue("$user", user);
            cmd3.ExecuteNonQuery();

            // Add an audit entry for the payment
            try { AddAuditEntry(reservationId, $"Advance payment recorded: {amount}", DateTime.UtcNow, user); } catch { }

            tx.Commit();
        }

        public void AddCityLedgerEntry(long reservationId, string description, decimal amount, DateTime? transactionDate = null, long? guestId = null)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            var user = GetAppSetting("CurrentUser") ?? string.Empty;
            // include GuestId column when present
            if (guestId.HasValue)
            {
                cmd.CommandText = "INSERT INTO city_ledger (Description, Amount, TransactionDate, ReservationId, GuestId, Username) VALUES ($desc, $amt, $td, $rid, $gid, $user)";
                cmd.Parameters.AddWithValue("$desc", description ?? string.Empty);
                cmd.Parameters.AddWithValue("$amt", (double)amount);
                cmd.Parameters.AddWithValue("$td", (transactionDate ?? DateTime.UtcNow).ToString("o"));
                cmd.Parameters.AddWithValue("$rid", reservationId);
                cmd.Parameters.AddWithValue("$gid", guestId.Value);
                cmd.Parameters.AddWithValue("$user", user);
            }
            else
            {
                cmd.CommandText = "INSERT INTO city_ledger (Description, Amount, TransactionDate, ReservationId, Username) VALUES ($desc, $amt, $td, $rid, $user)";
                cmd.Parameters.AddWithValue("$desc", description ?? string.Empty);
                cmd.Parameters.AddWithValue("$amt", (double)amount);
                cmd.Parameters.AddWithValue("$td", (transactionDate ?? DateTime.UtcNow).ToString("o"));
                cmd.Parameters.AddWithValue("$rid", reservationId);
                cmd.Parameters.AddWithValue("$user", user);
            }
            cmd.ExecuteNonQuery();
            try { AddAuditEntry(reservationId, $"City ledger entry: {description} {amount}", transactionDate ?? DateTime.UtcNow, user); } catch { }
        }

        public void AddAuditEntry(long reservationId, string message, DateTime? createdOn = null, string? username = null)
        {
            using var conn = GetConnection();
            conn.Open();
            // ensure audit_log table exists (with Username)
            using (var cmdInit = conn.CreateCommand())
            {
                cmdInit.CommandText = @"CREATE TABLE IF NOT EXISTS audit_log (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ReservationId INTEGER,
    Message TEXT,
    CreatedOn TEXT,
    Username TEXT
);";
                cmdInit.ExecuteNonQuery();
            }

            using var cmd = conn.CreateCommand();
            var user = username ?? GetAppSetting("CurrentUser") ?? string.Empty;
            cmd.CommandText = "INSERT INTO audit_log (ReservationId, Message, CreatedOn, Username) VALUES ($rid, $msg, $co, $user)";
            cmd.Parameters.AddWithValue("$rid", reservationId);
            cmd.Parameters.AddWithValue("$msg", message ?? string.Empty);
            cmd.Parameters.AddWithValue("$co", (createdOn ?? DateTime.UtcNow).ToString("o"));
            cmd.Parameters.AddWithValue("$user", user);
            cmd.ExecuteNonQuery();
        }

        public decimal GetAdvancePaymentTotal(long reservationId)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT SUM(Amount) FROM advance_payments WHERE ReservationId=$rid";
            cmd.Parameters.AddWithValue("$rid", reservationId);
            var obj = cmd.ExecuteScalar();
            if (obj == null || obj == DBNull.Value) return 0m;
            return Convert.ToDecimal((double)obj);
        }

        public System.Collections.Generic.IEnumerable<Models.AdvancePayment> GetAdvancePayments()
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, ReservationId, Amount, PaidOn FROM advance_payments";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                yield return new Models.AdvancePayment
                {
                    Id = r.GetInt64(0),
                    ReservationId = r.GetInt64(1),
                    Amount = r.IsDBNull(2) ? 0m : Convert.ToDecimal(r.GetDouble(2)),
                    PaidOn = r.IsDBNull(3) ? DateTime.MinValue : DateTime.Parse(r.GetString(3))
                };
            }
        }

        public System.Collections.Generic.IEnumerable<Models.AuditEntry> GetAuditEntries(long reservationId)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmdInit = conn.CreateCommand();
            cmdInit.CommandText = @"CREATE TABLE IF NOT EXISTS audit_log (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ReservationId INTEGER,
    Message TEXT,
    CreatedOn TEXT,
    Username TEXT
);";
            cmdInit.ExecuteNonQuery();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, ReservationId, Message, CreatedOn, Username FROM audit_log WHERE ReservationId=$rid ORDER BY datetime(CreatedOn) DESC";
            cmd.Parameters.AddWithValue("$rid", reservationId);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                yield return new Models.AuditEntry
                {
                    Id = r.GetInt64(0),
                    ReservationId = r.GetInt64(1),
                    Message = r.IsDBNull(2) ? string.Empty : r.GetString(2),
                    CreatedOn = r.IsDBNull(3) ? DateTime.MinValue : DateTime.Parse(r.GetString(3)),
                    Username = r.IsDBNull(4) ? null : r.GetString(4)
                };
            }
        }

        public System.Collections.Generic.IEnumerable<Models.CityLedgerEntry> GetCityLedgerEntries(long reservationId)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Description, Amount, TransactionDate, ReservationId, Username FROM city_ledger WHERE ReservationId=$rid ORDER BY datetime(TransactionDate) DESC";
            cmd.Parameters.AddWithValue("$rid", reservationId);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                yield return new Models.CityLedgerEntry
                {
                    Id = r.GetInt64(0),
                    Description = r.IsDBNull(1) ? null : r.GetString(1),
                    Amount = r.IsDBNull(2) ? 0m : Convert.ToDecimal(r.GetDouble(2)),
                    TransactionDate = r.IsDBNull(3) ? DateTime.MinValue : DateTime.Parse(r.GetString(3)),
                    ReservationId = r.IsDBNull(4) ? 0L : r.GetInt64(4),
                    GuestId = null,
                    Username = r.IsDBNull(5) ? null : r.GetString(5)
                };
            }
        }

        public System.Collections.Generic.IEnumerable<Models.CityLedgerEntry> GetCityLedgerEntriesForGuest(long guestId)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Description, Amount, TransactionDate, ReservationId, GuestId, Username FROM city_ledger WHERE GuestId=$gid ORDER BY datetime(TransactionDate) DESC";
            cmd.Parameters.AddWithValue("$gid", guestId);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                yield return new Models.CityLedgerEntry
                {
                    Id = r.GetInt64(0),
                    Description = r.IsDBNull(1) ? null : r.GetString(1),
                    Amount = r.IsDBNull(2) ? 0m : Convert.ToDecimal(r.GetDouble(2)),
                    TransactionDate = r.IsDBNull(3) ? DateTime.MinValue : DateTime.Parse(r.GetString(3)),
                    ReservationId = r.IsDBNull(4) ? 0L : r.GetInt64(4),
                    GuestId = r.IsDBNull(5) ? null : (long?)r.GetInt64(5),
                    Username = r.IsDBNull(6) ? null : r.GetString(6)
                };
            }
        }

        public string? GetPropertyName()
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Name FROM properties LIMIT 1";
            var obj = cmd.ExecuteScalar();
            if (obj == null || obj == DBNull.Value) return null;
            return obj.ToString();
        }

        public string? GetAppSetting(string key)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Value FROM app_settings WHERE Key=$k LIMIT 1";
            cmd.Parameters.AddWithValue("$k", key);
            var obj = cmd.ExecuteScalar();
            if (obj == null || obj == DBNull.Value) return null;
            return obj.ToString();
        }

        public void SetAppSetting(string key, string? value)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT OR REPLACE INTO app_settings (Key, Value) VALUES ($k, $v)";
            cmd.Parameters.AddWithValue("$k", key);
            cmd.Parameters.AddWithValue("$v", value ?? string.Empty);
            cmd.ExecuteNonQuery();
        }

        public long AddRoomCategory(string code, string description, decimal price)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO room_categories (Code, Description, Price) VALUES ($c, $d, $p); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$c", code ?? string.Empty);
            cmd.Parameters.AddWithValue("$d", description ?? string.Empty);
            cmd.Parameters.AddWithValue("$p", (double)price);
            var idObj = cmd.ExecuteScalar();
            return idObj == null || idObj == DBNull.Value ? 0L : Convert.ToInt64(idObj);
        }

        public void AddRoomsToCategory(long categoryId, string[] roomNumbers)
        {
            if (roomNumbers == null || roomNumbers.Length == 0) return;
            using var conn = GetConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();
            foreach (var rn in roomNumbers)
            {
                var num = rn?.Trim();
                if (string.IsNullOrEmpty(num)) continue;
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = "INSERT INTO rooms (Number, CategoryId, Active) VALUES ($n, $cid, 1)";
                cmd.Parameters.AddWithValue("$n", num);
                cmd.Parameters.AddWithValue("$cid", categoryId);
                cmd.ExecuteNonQuery();
            }
            tx.Commit();
        }

        public void UpdatePropertyName(string name)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            // if properties table has a row, update first row; otherwise insert
            cmd.CommandText = "SELECT COUNT(1) FROM properties";
            var obj = cmd.ExecuteScalar();
            var cnt = obj == null || obj == DBNull.Value ? 0L : Convert.ToInt64(obj);
            if (cnt == 0)
            {
                using var ins = conn.CreateCommand();
                ins.CommandText = "INSERT INTO properties (Name) VALUES ($name)";
                ins.Parameters.AddWithValue("$name", name ?? string.Empty);
                ins.ExecuteNonQuery();
            }
            else
            {
                using var upd = conn.CreateCommand();
                upd.CommandText = "UPDATE properties SET Name=$name";
                upd.Parameters.AddWithValue("$name", name ?? string.Empty);
                upd.ExecuteNonQuery();
            }
        }

        public void UpdateRoomCategory(long categoryId, string code, string description, decimal price)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE room_categories SET Code=$code, Description=$desc, Price=$price WHERE Id=$id";
            cmd.Parameters.AddWithValue("$code", code ?? string.Empty);
            cmd.Parameters.AddWithValue("$desc", description ?? string.Empty);
            cmd.Parameters.AddWithValue("$price", (double)price);
            cmd.Parameters.AddWithValue("$id", categoryId);
            cmd.ExecuteNonQuery();
        }

        public void DeleteRoomCategory(long categoryId)
        {
            using var conn = GetConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();
            using var delRooms = conn.CreateCommand();
            delRooms.Transaction = tx;
            delRooms.CommandText = "DELETE FROM rooms WHERE CategoryId=$cid";
            delRooms.Parameters.AddWithValue("$cid", categoryId);
            delRooms.ExecuteNonQuery();

            using var delCat = conn.CreateCommand();
            delCat.Transaction = tx;
            delCat.CommandText = "DELETE FROM room_categories WHERE Id=$id";
            delCat.Parameters.AddWithValue("$id", categoryId);
            delCat.ExecuteNonQuery();

            tx.Commit();
        }

        public IEnumerable<Room> GetRoomsByCategory(long categoryId)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Number, CategoryId, Active FROM rooms WHERE CategoryId=$cid";
            cmd.Parameters.AddWithValue("$cid", categoryId);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                yield return new Room
                {
                    Id = r.GetInt64(0),
                    Number = r.GetString(1),
                    CategoryId = r.GetInt64(2),
                    Active = r.GetInt32(3) == 1
                };
            }
        }

        public void UpdateRoom(long roomId, string number, long? categoryId = null, bool? active = null)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE rooms SET Number=$num" + (categoryId.HasValue ? ", CategoryId=$cid" : "") + (active.HasValue ? ", Active=$act" : "") + " WHERE Id=$id";
            cmd.Parameters.AddWithValue("$num", number ?? string.Empty);
            if (categoryId.HasValue) cmd.Parameters.AddWithValue("$cid", categoryId.Value);
            if (active.HasValue) cmd.Parameters.AddWithValue("$act", active.Value ? 1 : 0);
            cmd.Parameters.AddWithValue("$id", roomId);
            cmd.ExecuteNonQuery();
        }

        public void DeleteRoom(long roomId)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM rooms WHERE Id=$id";
            cmd.Parameters.AddWithValue("$id", roomId);
            cmd.ExecuteNonQuery();
        }

        public string? AuthenticateUser(string username, string password)
        {
            if (string.IsNullOrEmpty(username)) return null;
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Role, PasswordHash FROM users WHERE Username=$u LIMIT 1";
            cmd.Parameters.AddWithValue("$u", username);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;
            var role = r.IsDBNull(0) ? null : r.GetString(0);
            var stored = r.IsDBNull(1) ? string.Empty : r.GetString(1);
            var hash = string.Empty;
            if (!string.IsNullOrEmpty(password))
            {
                using var sha = System.Security.Cryptography.SHA256.Create();
                var b = System.Text.Encoding.UTF8.GetBytes(password);
                var h = sha.ComputeHash(b);
                hash = BitConverter.ToString(h).Replace("-", string.Empty);
            }
            if (string.Equals(stored ?? string.Empty, hash ?? string.Empty, StringComparison.OrdinalIgnoreCase)) return role;
            return null;
        }

        public System.Collections.Generic.IEnumerable<Tara.App.Models.User> GetUsers()
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Username, Role FROM users";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                yield return new Tara.App.Models.User
                {
                    Id = r.GetInt64(0),
                    Username = r.IsDBNull(1) ? string.Empty : r.GetString(1),
                    Role = r.IsDBNull(2) ? null : r.GetString(2)
                };
            }
        }

        public long CreateUser(string username, string password, string? role = null)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            var hash = string.Empty;
            if (!string.IsNullOrEmpty(password))
            {
                using var sha = System.Security.Cryptography.SHA256.Create();
                var b = System.Text.Encoding.UTF8.GetBytes(password);
                var h = sha.ComputeHash(b);
                hash = BitConverter.ToString(h).Replace("-", string.Empty);
            }
            cmd.CommandText = "INSERT INTO users (Username, Role, PasswordHash) VALUES ($u, $r, $p); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$u", username ?? string.Empty);
            cmd.Parameters.AddWithValue("$r", role ?? string.Empty);
            cmd.Parameters.AddWithValue("$p", hash ?? string.Empty);
            var o = cmd.ExecuteScalar();
            return o == null || o == DBNull.Value ? 0L : Convert.ToInt64(o);
        }

        public void UpdateUserRole(long userId, string? role)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE users SET Role=$r WHERE Id=$id";
            cmd.Parameters.AddWithValue("$r", role ?? string.Empty);
            cmd.Parameters.AddWithValue("$id", userId);
            cmd.ExecuteNonQuery();
        }

        public void ResetUserPassword(long userId, string password)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            var hash = string.Empty;
            if (!string.IsNullOrEmpty(password))
            {
                using var sha = System.Security.Cryptography.SHA256.Create();
                var b = System.Text.Encoding.UTF8.GetBytes(password);
                var h = sha.ComputeHash(b);
                hash = BitConverter.ToString(h).Replace("-", string.Empty);
            }
            cmd.CommandText = "UPDATE users SET PasswordHash=$p WHERE Id=$id";
            cmd.Parameters.AddWithValue("$p", hash ?? string.Empty);
            cmd.Parameters.AddWithValue("$id", userId);
            cmd.ExecuteNonQuery();
        }

        public void DeleteUser(long userId)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM users WHERE Id=$id";
            cmd.Parameters.AddWithValue("$id", userId);
            cmd.ExecuteNonQuery();
        }

        public void ReplaceRoomsInCategory(long categoryId, string[] roomNumbers)
        {
            using var conn = GetConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();
            using var del = conn.CreateCommand();
            del.Transaction = tx;
            del.CommandText = "DELETE FROM rooms WHERE CategoryId=$cid";
            del.Parameters.AddWithValue("$cid", categoryId);
            del.ExecuteNonQuery();
            foreach (var rn in roomNumbers)
            {
                var num = rn?.Trim();
                if (string.IsNullOrEmpty(num)) continue;
                using var ins = conn.CreateCommand();
                ins.Transaction = tx;
                ins.CommandText = "INSERT INTO rooms (Number, CategoryId, Active) VALUES ($n, $cid, 1)";
                ins.Parameters.AddWithValue("$n", num);
                ins.Parameters.AddWithValue("$cid", categoryId);
                ins.ExecuteNonQuery();
            }
            tx.Commit();
        }

        public void UpdateReservation(Reservation r)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"UPDATE reservations SET BookingId=$booking, RoomId=$room, GuestId=$guest, CheckIn=$cin, CheckOut=$cout, IsWalkIn=$walkin, IsGuaranteed=$guar, Status=$status, Notes=$notes, GuestType=$gtype, PaymentMethod=$pm, BreakfastInclusive=$bi, DiscountType=$dtype, DiscountValue=$dval, BaseRate=$brate, FinalRate=$frate, Staff=$staff, ReservedBy=$rby WHERE Id=$id";
            cmd.Parameters.AddWithValue("$booking", r.BookingId ?? string.Empty);
            cmd.Parameters.AddWithValue("$gtype", r.GuestType ?? string.Empty);
            cmd.Parameters.AddWithValue("$pm", r.PaymentMethod ?? string.Empty);
            cmd.Parameters.AddWithValue("$bi", r.BreakfastInclusive ? 1 : 0);
            cmd.Parameters.AddWithValue("$dtype", r.DiscountType ?? string.Empty);
            cmd.Parameters.AddWithValue("$dval", (double)r.DiscountValue);
            cmd.Parameters.AddWithValue("$brate", (double)r.BaseRate);
            cmd.Parameters.AddWithValue("$frate", (double)r.FinalRate);
            cmd.Parameters.AddWithValue("$staff", r.Staff ?? string.Empty);
            cmd.Parameters.AddWithValue("$rby", r.ReservedBy ?? string.Empty);
            cmd.Parameters.AddWithValue("$room", r.RoomId);
            cmd.Parameters.AddWithValue("$guest", r.GuestId);
            cmd.Parameters.AddWithValue("$cin", r.CheckIn.ToString("o"));
            cmd.Parameters.AddWithValue("$cout", r.CheckOut.ToString("o"));
            cmd.Parameters.AddWithValue("$walkin", r.IsWalkIn ? 1 : 0);
            cmd.Parameters.AddWithValue("$guar", r.IsGuaranteed ? 1 : 0);
            cmd.Parameters.AddWithValue("$status", (int)r.Status);
            cmd.Parameters.AddWithValue("$notes", r.Notes ?? string.Empty);
            cmd.Parameters.AddWithValue("$id", r.Id);
            cmd.ExecuteNonQuery();
            try { ReservationsChanged?.Invoke(this, EventArgs.Empty); } catch { }
        }
    }
}
