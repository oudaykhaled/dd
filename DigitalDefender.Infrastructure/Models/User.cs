using DigitalDefender.Infrastructure.Core;
using System.Data;

namespace DigitalDefender.Infrastructure.Models
{
    public partial class User : Entity
    {
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public string Media { get; set; }
        public string Device { get; set; }
        public System.Guid UserGuid { get; set; }
        public string Role { get; set; }
    }
}
