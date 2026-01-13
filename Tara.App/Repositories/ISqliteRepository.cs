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
        void AddCityLedgerEntry(long reservationId, string description, decimal amount, System.DateTime? transactionDate = null);
        decimal GetAdvancePaymentTotal(long reservationId);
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
        void ReplaceRoomsInCategory(long categoryId, string[] roomNumbers);
    }
}
