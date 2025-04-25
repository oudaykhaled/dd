using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Domain.Models.Response
{
    public class PostResponse
    {
        public Guid Guid { get; set; }
        public string Link { get; set; }
        public string Thumbnail { get; set; }
        public string SocialType { get; set; }
        public int SocialTypeValue { get; set; }
        public string Type { get; set; }
        public int TypeValue { get; set; }
        public bool IsActive { get; set; }
        public int StatusID { get; set; }
        public List<string> Comments { get; set; }
        public string Attachment { get; set; }
        public DateTime CreatedOn { get; set; }
    }
}
