using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Domain.Models.Request
{
    public class ResetPasswordRequest : BaseRequest
    {
        public Guid Guid { get; set; }
        public string Password { get; set; }
    }
}
