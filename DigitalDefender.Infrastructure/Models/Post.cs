using DigitalDefender.Infrastructure.Core;

namespace DigitalDefender.Infrastructure.Models
{
    public partial class Post : Entity
    {
        public string OriginalLink { get; set; }
        public string Link { get; set; }
        public System.DateTime PublishedOn { get; set; }
        public System.DateTime? UnpublishedOn { get; set; }
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public int SocialType { get; set; }
        public int Type { get; set; }
        public int StatusID { get; set; }
        public string Thumbnail { get; set; }
        public List<string> Comments { get; set; }
        public string Attachment { get; set; }
        public System.Guid UserGuid { get; set; }
        public System.Guid PostGuid { get; set; }
    }
}
