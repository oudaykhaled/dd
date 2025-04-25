using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Domain.Models.Response
{
    public class SearchPostResponse
    {
        public long TotalCount { get; set; }
        public List<PostResponse> Posts { get; set; }
    }
}
