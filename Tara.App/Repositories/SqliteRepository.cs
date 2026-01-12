using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using Tara.App.Models;

namespace Tara.App.Repositories
{
    public class SqliteRepository : ISqliteRepository
    {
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
            cmd.CommandText = "SELECT Id, FullName, Phone, Email FROM guests";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                yield return new Guest
                {
                    Id = r.GetInt64(0),
                    FullName = r.IsDBNull(1) ? string.Empty : r.GetString(1),
                    Phone = r.IsDBNull(2) ? null : r.GetString(2),
                    Email = r.IsDBNull(3) ? null : r.GetString(3)
                };
            }
        }

        public Guest? GetGuest(long id)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, FullName, Phone, Email FROM guests WHERE Id=$id";
            cmd.Parameters.AddWithValue("$id", id);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;
            return new Guest
            {
                Id = r.GetInt64(0),
                FullName = r.IsDBNull(1) ? string.Empty : r.GetString(1),
                Phone = r.IsDBNull(2) ? null : r.GetString(2),
                Email = r.IsDBNull(3) ? null : r.GetString(3)
            };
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
            cmd.CommandText = "SELECT Id, RoomId, GuestId, CheckIn, CheckOut, IsWalkIn, IsGuaranteed, Status, Notes FROM reservations" + (roomId.HasValue ? " WHERE RoomId = $rid" : "");
            if (roomId.HasValue) cmd.Parameters.AddWithValue("$rid", roomId.Value);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                yield return new Reservation
                {
                    Id = r.GetInt64(0),
                    RoomId = r.GetInt64(1),
                    GuestId = r.GetInt64(2),
                    CheckIn = DateTime.Parse(r.GetString(3)),
                    CheckOut = DateTime.Parse(r.GetString(4)),
                    IsWalkIn = r.GetInt32(5) == 1,
                    IsGuaranteed = r.GetInt32(6) == 1,
                    Status = (ReservationStatus)r.GetInt32(7),
                    Notes = r.IsDBNull(8) ? null : r.GetString(8)
                };
            }
        }

        public Reservation? GetReservation(long id)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, RoomId, GuestId, CheckIn, CheckOut, IsWalkIn, IsGuaranteed, Status, Notes FROM reservations WHERE Id=$id";
            cmd.Parameters.AddWithValue("$id", id);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;
            return new Reservation
            {
                Id = r.GetInt64(0),
                RoomId = r.GetInt64(1),
                GuestId = r.GetInt64(2),
                CheckIn = DateTime.Parse(r.GetString(3)),
                CheckOut = DateTime.Parse(r.GetString(4)),
                IsWalkIn = r.GetInt32(5) == 1,
                IsGuaranteed = r.GetInt32(6) == 1,
                Status = (ReservationStatus)r.GetInt32(7),
                Notes = r.IsDBNull(8) ? null : r.GetString(8)
            };
        }

        public long CreateReservation(Reservation r)
        {
            // enforce clash detection
            if (HasClash(r)) throw new InvalidOperationException("Reservation clash detected for the room and dates.");

            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"INSERT INTO reservations (RoomId, GuestId, CheckIn, CheckOut, IsWalkIn, IsGuaranteed, Status, Notes)
VALUES ($room, $guest, $cin, $cout, $walkin, $guar, $status, $notes);
SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$room", r.RoomId);
            cmd.Parameters.AddWithValue("$guest", r.GuestId);
            cmd.Parameters.AddWithValue("$cin", r.CheckIn.ToString("o"));
            cmd.Parameters.AddWithValue("$cout", r.CheckOut.ToString("o"));
            cmd.Parameters.AddWithValue("$walkin", r.IsWalkIn ? 1 : 0);
            cmd.Parameters.AddWithValue("$guar", r.IsGuaranteed ? 1 : 0);
            cmd.Parameters.AddWithValue("$status", (int)r.Status);
            cmd.Parameters.AddWithValue("$notes", r.Notes ?? string.Empty);
            var idObj = cmd.ExecuteScalar();
            var id = idObj == null || idObj == DBNull.Value ? 0L : Convert.ToInt64(idObj);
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

            tx.Commit();
        }

        public void UpdateReservation(Reservation r)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"UPDATE reservations SET RoomId=$room, GuestId=$guest, CheckIn=$cin, CheckOut=$cout, IsWalkIn=$walkin, IsGuaranteed=$guar, Status=$status, Notes=$notes WHERE Id=$id";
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
        }
    }
}
