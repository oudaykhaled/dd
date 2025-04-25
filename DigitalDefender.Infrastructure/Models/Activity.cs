using DigitalDefender.Infrastructure.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Infrastructure.Models
{
    public class Activity : Entity
    {
        public string Link { get; set; }
        public string Attachment { get; set; }
        public int Type { get; set; }
        public string PostLink { get; set; }
        public int SocialType { get; set; }
        public bool IsDeleted { get; set; }
        public System.Guid UserGuid { get; set; }
        public System.Guid PostGuid { get; set; }
        public System.Guid ActivityGuid { get; set; }
    }
}
