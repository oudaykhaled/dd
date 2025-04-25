using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Domain.Models.Request
{
    public class EditPostLinkRequest
    {
        public Guid Guid { get; set; }
        public string Link { get; set; }
    }
}
