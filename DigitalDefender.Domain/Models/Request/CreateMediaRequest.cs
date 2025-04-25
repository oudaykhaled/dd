using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Domain.Models.Request
{
    public class CreateMediaRequest : BaseRequest
    {
        public string File { get; set; }
        public byte[] Data { get; set; }
        public System.Guid UserGuid { get; set; }
    }
}
