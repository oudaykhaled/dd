using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Domain.Models.Response
{
    public class MediaResponse
    {
        public string RelativeUrl { get; set; }
        public string Name { get; set; }
        public string FullPath { get; set; }
        public string Extension { get; set; }
        public long? Size { get; set; }
        public int Type { get; set; }
        public Guid Guid { get; set; }
        public bool IsS3Storage { get; set; }
        public string S3Key { get; set; }
    }
}
