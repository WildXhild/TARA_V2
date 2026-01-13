namespace Tara.App.Models
{
    public class RoomCategory
    {
        public long Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; } = 0m;
    }
}
