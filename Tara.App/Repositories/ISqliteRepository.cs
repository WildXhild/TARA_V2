using System.Collections.Generic;
using Tara.App.Models;

namespace Tara.App.Repositories
{
    public interface ISqliteRepository
    {
        IEnumerable<Room> GetRooms();
        Room? GetRoomById(long id);
        IEnumerable<Guest> GetGuests();
        Guest? GetGuest(long id);
        IEnumerable<Reservation> GetReservations(long? roomId = null);
        Reservation? GetReservation(long id);
        long CreateReservation(Reservation r);
        bool HasClash(Reservation r);
        void AddAdvancePayment(long reservationId, decimal amount);
        void UpdateReservation(Reservation r);
    }
}
