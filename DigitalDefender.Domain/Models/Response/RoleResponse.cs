using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Domain.Models.Response
{
    public class RoleResponse
    {
        public string Tag { get; set; }
        public string Name { get; set; }
        public int Level { get; set; }
        public int Type { get; set; }
    }
}
