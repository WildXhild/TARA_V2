using System;

namespace Tara.App.Models
{
    public enum ReservationStatus
    {
        Booked,
        CheckedIn,
        CheckedOut,
        Cancelled
    }

    public class Reservation
    {
        public long Id { get; set; }
        public long RoomId { get; set; }
        public long GuestId { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public bool IsWalkIn { get; set; }
        public bool IsGuaranteed { get; set; }
        public ReservationStatus Status { get; set; }
        public string? Notes { get; set; }
    }
}
