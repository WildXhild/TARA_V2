using System;

namespace Tara.App.Models
{
    public class AuditEntry
    {
        public long Id { get; set; }
        public long ReservationId { get; set; }
        public string? Message { get; set; }
        public DateTime CreatedOn { get; set; }
        public string? Username { get; set; }
    }
}
