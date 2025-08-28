using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Domain.Models.Request
{
    public class SearchActivityRequest : BaseRequest
    {
        public SearchActivityRequest()
        {
            DateDir = OrderType.desc;
        }

        public string Search { get; set; }
        public int? Type { get; set; }
        public int? SocialType { get; set; }
        public Guid? PostGuid { get; set; }
        public int PageSize { get; set; }
        public int PageNumber { get; set; }
        public OrderType DateDir { get; set; }
    }
}
