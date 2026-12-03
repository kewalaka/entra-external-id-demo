namespace Portal.Models
{
    public sealed class UserRecord
    {
        public string UserId { get; set; }
        public string Provider { get; set; }
        public string ProviderKey { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
    }
}
