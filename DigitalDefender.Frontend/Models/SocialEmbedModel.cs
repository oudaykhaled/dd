using DigitalDefender.Infrastructure.Models;

namespace DigitalDefender.Frontend.Models
{
    public class SocialEmbedModel
    {
        public string Link { get; set; }
        public string Content { get; set; }
        public SocialType SocialType { get; set; }
        public PostType PostType { get; set; }
        public string Embed { get; set; }
        public string Attachment { get; set; }
        public Guid Guid { get; set; }
    }
}
