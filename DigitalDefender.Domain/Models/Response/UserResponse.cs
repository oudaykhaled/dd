using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Domain.Models.Response
{
    public class UserResponse
    {
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string Media { get; set; }
        public string Role { get; set; }
        public string Device { get; set; }
        public bool IsActive { get; set; }
        public Guid Guid { get; set; }

        public string GetName()
        {
            if(!string.IsNullOrWhiteSpace(Email))
                return Email;
            return "Anonymous";
        }
    }
}
