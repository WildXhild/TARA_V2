namespace Tara.App.Models
{
    public class Room
    {
        public long Id { get; set; }
        public string Number { get; set; } = string.Empty;
        public long CategoryId { get; set; }
        public bool Active { get; set; } = true;
    }
}
