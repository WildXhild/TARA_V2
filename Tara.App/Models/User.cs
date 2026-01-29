namespace Tara.App.Models
{
    public class User
    {
        public long Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? Role { get; set; }
    }
}
