using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Domain.Models.Response
{
    public class DeleteMediaResponse
    {
        public bool Success { get; set; }
        public Guid Guid { get; set; }
    }
}
