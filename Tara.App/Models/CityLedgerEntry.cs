using System;

namespace Tara.App.Models
{
    public class CityLedgerEntry
    {
        public long Id { get; set; }
        public string? Description { get; set; }
        public decimal Amount { get; set; }
        public DateTime TransactionDate { get; set; }
        public long ReservationId { get; set; }
        public long? GuestId { get; set; }
        public string? Username { get; set; }
    }
}
