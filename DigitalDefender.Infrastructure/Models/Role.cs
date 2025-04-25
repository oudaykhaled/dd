using DigitalDefender.Infrastructure.Core;

namespace DigitalDefender.Infrastructure.Models
{
    public class Role : Entity
    {
        public string Tag { get; set; }
        public string Name { get; set; }
        public int Level { get; set; }
        public int Type { get; set; }
        public bool IsDeleted { get; set; }
    }
}
