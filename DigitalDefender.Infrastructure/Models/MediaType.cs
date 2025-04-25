using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Infrastructure.Models
{
    [Flags]
    public enum MediaType : int
    {
        Other = 0,
        Video = 1,
        Image = 2,
        Audio = 3
    }
}
