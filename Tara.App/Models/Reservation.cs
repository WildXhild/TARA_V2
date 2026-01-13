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
        public string? BookingId { get; set; }
        public long RoomId { get; set; }
        public long GuestId { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public int Nights => (int)(CheckOut.Date - CheckIn.Date).TotalDays;
        public string? GuestType { get; set; }
        public string? PaymentMethod { get; set; }
        public bool BreakfastInclusive { get; set; }
        public string? DiscountType { get; set; }
        public decimal DiscountValue { get; set; }
        public decimal BaseRate { get; set; }
        public decimal FinalRate { get; set; }
        public string? Staff { get; set; }
        public string? ReservedBy { get; set; }
        public bool IsWalkIn { get; set; }
        public bool IsGuaranteed { get; set; }
        public ReservationStatus Status { get; set; }
        public string? Notes { get; set; }
    }
}
