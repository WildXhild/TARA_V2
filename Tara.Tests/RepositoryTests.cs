using System;
using System.IO;
using Tara.App.Data;
using Tara.App.Repositories;
using Tara.App.Models;
using Xunit;

namespace Tara.Tests
{
    public class RepositoryTests : IDisposable
    {
        private readonly string _dbPath;
        private readonly SqliteRepository _repo;

        public RepositoryTests()
        {
            _dbPath = Path.Combine(Path.GetTempPath(), $"tara_test_{Guid.NewGuid():N}.db");
            MigrationService.EnsureDatabase(_dbPath);
            _repo = new SqliteRepository(_dbPath);
        }

        [Fact]
        public void HasClash_WhenOverlap_ReturnsTrue()
        {
            var today = DateTime.Today;
            var r1 = new Reservation { RoomId = 1, GuestId = 1, CheckIn = today, CheckOut = today.AddDays(3), Status = ReservationStatus.Booked };
            var id1 = _repo.CreateReservation(r1);

            var r2 = new Reservation { RoomId = 1, GuestId = 2, CheckIn = today.AddDays(1), CheckOut = today.AddDays(4), Status = ReservationStatus.Booked };
            Assert.True(_repo.HasClash(r2));
        }

        [Fact]
        public void HasClash_WhenNoOverlap_ReturnsFalse()
        {
            var today = DateTime.Today;
            var r1 = new Reservation { RoomId = 2, GuestId = 1, CheckIn = today, CheckOut = today.AddDays(2), Status = ReservationStatus.Booked };
            var id1 = _repo.CreateReservation(r1);

            var r2 = new Reservation { RoomId = 2, GuestId = 2, CheckIn = today.AddDays(2), CheckOut = today.AddDays(4), Status = ReservationStatus.Booked };
            Assert.False(_repo.HasClash(r2));
        }

        [Fact]
        public void CreateReservation_PersistsAndCanBeRetrieved()
        {
            var today = DateTime.Today;
            var r = new Reservation { RoomId = 3, GuestId = 1, CheckIn = today, CheckOut = today.AddDays(1), Status = ReservationStatus.Booked };
            var id = _repo.CreateReservation(r);
            var got = _repo.GetReservation(id);
            Assert.NotNull(got);
            Assert.Equal(id, got.Id);
            Assert.Equal(r.RoomId, got.RoomId);
        }

        public void Dispose()
        {
            try { if (File.Exists(_dbPath)) File.Delete(_dbPath); } catch { }
        }
    }
}
