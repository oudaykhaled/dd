using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Domain.Models.Request
{
    public class CreatePostRequest : BaseRequest
    {
        public string Link { get; set; }
        public int SocialType { get; set; }
        public int Type { get; set; }
        public string Attachment { get; set; }
        public List<string> Comments { get; set; }
        public Guid UserGuid { get; set; }
    }
}
