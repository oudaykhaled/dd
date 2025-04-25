using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Domain.Models.Response
{
    public class ActivityResponse
    {
        public Guid Guid { get; set; }
        public string Link { get; set; }
        public string Attachment { get; set; }
        public string PostLink { get; set; }
        public string SocialType { get; set; }
        public int SocialTypeValue { get; set; }
        public string Type { get; set; }
        public int TypeValue { get; set; }
        public DateTime CreatedOn { get; set; }
        public PostResponse Post { get; set; }
        public UserResponse User { get; set; }
    }
}
