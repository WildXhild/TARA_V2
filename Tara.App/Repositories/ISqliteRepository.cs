using System;
using System.Collections.Generic;
using Tara.App.Models;

namespace Tara.App.Repositories
{
    public interface ISqliteRepository
    {
        event EventHandler? ReservationsChanged;
        IEnumerable<Room> GetRooms();
        Room? GetRoomById(long id);
        IEnumerable<RoomCategory> GetRoomCategories();
        RoomCategory? GetRoomCategory(long id);
        IEnumerable<Guest> GetGuests();
        Guest? GetGuest(long id);
        long CreateGuest(Guest g);
        void UpdateGuest(Guest g);
        IEnumerable<Reservation> GetReservations(long? roomId = null);
        Reservation? GetReservation(long id);
        long CreateReservation(Reservation r);
        bool HasClash(Reservation r);
        void AddAdvancePayment(long reservationId, decimal amount);
        void UpdateReservation(Reservation r);
        void AddCityLedgerEntry(long reservationId, string description, decimal amount, System.DateTime? transactionDate = null, long? guestId = null);
        void AddAuditEntry(long reservationId, string message, System.DateTime? createdOn = null, string? username = null);
        System.Collections.Generic.IEnumerable<Tara.App.Models.AuditEntry> GetAuditEntries(long reservationId);
        System.Collections.Generic.IEnumerable<Tara.App.Models.CityLedgerEntry> GetCityLedgerEntries(long reservationId);
        System.Collections.Generic.IEnumerable<Tara.App.Models.CityLedgerEntry> GetCityLedgerEntriesForGuest(long guestId);
        decimal GetAdvancePaymentTotal(long reservationId);
        System.Collections.Generic.IEnumerable<Tara.App.Models.AdvancePayment> GetAdvancePayments();
        string? GetPropertyName();
        string? GetAppSetting(string key);
        void SetAppSetting(string key, string? value);

        long AddRoomCategory(string code, string description, decimal price);
        void AddRoomsToCategory(long categoryId, string[] roomNumbers);
        void UpdatePropertyName(string name);
        void UpdateRoomCategory(long categoryId, string code, string description, decimal price);
        void DeleteRoomCategory(long categoryId);
        System.Collections.Generic.IEnumerable<Room> GetRoomsByCategory(long categoryId);
        void UpdateRoom(long roomId, string number, long? categoryId = null, bool? active = null);
        void DeleteRoom(long roomId);
        string? AuthenticateUser(string username, string password);
        System.Collections.Generic.IEnumerable<Tara.App.Models.User> GetUsers();
        long CreateUser(string username, string password, string? role = null);
        void UpdateUserRole(long userId, string? role);
        void ResetUserPassword(long userId, string password);
        void DeleteUser(long userId);
        void ReplaceRoomsInCategory(long categoryId, string[] roomNumbers);
    }
}
