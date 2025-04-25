using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Domain.Models
{
    [Flags]
    public enum OrderType : int
    {
        asc = 0,
        desc = 1
    }
}
