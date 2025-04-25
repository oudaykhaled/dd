using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Domain.Models.Request
{
    public class GetAllActivityRequest : BaseRequest
    {
        public int PageSize { get; set; }
        public int PageNumber { get; set; }
    }
}
