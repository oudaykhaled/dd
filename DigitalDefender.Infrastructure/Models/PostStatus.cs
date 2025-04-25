using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Infrastructure.Models
{
    [Flags]
    public enum PostStatus : int
    {
        PENDING = 0,
        APPROVED = 1,
        REJECTED = 2
    }
}
