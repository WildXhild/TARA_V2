using System;

namespace Tara.App.Models
{
    public class AdvancePayment
    {
        public long Id { get; set; }
        public long ReservationId { get; set; }
        public decimal Amount { get; set; }
        public DateTime PaidOn { get; set; }
    }
}
