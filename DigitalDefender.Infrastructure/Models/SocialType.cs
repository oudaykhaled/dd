using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Infrastructure.Models
{
    [Flags]
    public enum SocialType : int
    {
        Facebook = 0,
        Instagram = 1,
        TikTok = 2,
        Twitter = 3,
        /*LinkedIn = 4,
        Youtube = 5*/
    }
}
