namespace Tara.App.Models
{
    public class Guest
    {
        public long Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Email { get; set; }
    }
}
