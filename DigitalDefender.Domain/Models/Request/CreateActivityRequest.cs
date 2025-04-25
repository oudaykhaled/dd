using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Domain.Models.Request
{
    public class CreateActivityRequest : BaseRequest
    {
        public string Link { get; set; }
        public string Attachment { get; set; }
        public int Type { get; set; }
        public int SocialType { get; set; }
        public System.Guid UserGuid { get; set; }
        public System.Guid PostGuid { get; set; }
    }
}
