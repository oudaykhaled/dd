using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Domain.Models.Request
{
    public class PostRandomRequest : BaseRequest
    {
        public Guid UserGuid { get; set; }
        public int SocialType { get; set; }
        public int PostType { get; set; }
    }
}
