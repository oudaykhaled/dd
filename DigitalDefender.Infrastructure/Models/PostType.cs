using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Infrastructure.Models
{
    [Flags]
    public enum PostType : int
    {
        Post = 0,
        Reply = 1,
        Report = 2
    }
}
