namespace Tara.App.Models
{
    public class Guest
    {
        public long Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? DiscountType { get; set; }
        public decimal DiscountValue { get; set; }
        public bool BreakfastInclusive { get; set; }
        public string? VipHost { get; set; }
    }
}
