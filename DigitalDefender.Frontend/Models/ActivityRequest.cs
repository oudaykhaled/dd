namespace DigitalDefender.Frontend.Models
{
    public class ActivityRequest
    {
        public string Link { get; set; }
        public int Type { get; set; }
        public int SocialType { get; set; }
        public System.Guid PostGuid { get; set; }
    }
}
