using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Domain.Models.Request
{
    public class ActivateDeactivateUserRequest : BaseRequest
    {
        public Guid Guid { get; set; }
    }
}
