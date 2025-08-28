using DigitalDefender.Infrastructure.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Infrastructure.Models
{
    public class Media : Entity
    {
        public string RelativeUrl { get; set; }
        public virtual MediaType MediaType { get; set; }
        public string Extension { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
        public int Day { get; set; }
        public bool IsDeleted { get; set; }
        public Guid CreatedBy { get; set; }
        public string Name { get; set; }
        public long? Size { get; set; }
        public Guid MediaGuid { get; set; }
        public bool IsS3Storage { get; set; }
        public string S3Key { get; set; }
    }
}
