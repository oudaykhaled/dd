using Microsoft.AspNetCore.Hosting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Application.Services
{
    public class StorageService : IStorageService
    {
        private readonly IWebHostEnvironment _webHostEnvironment;
        private const string DefaultStorageDirectory = "Storage";

        public StorageService(IWebHostEnvironment webHostEnvironment)
        {
            _webHostEnvironment = webHostEnvironment;
        }

        public string StorageDirectory
        {
            get
            {
                string webRootPath = _webHostEnvironment.WebRootPath;

                return Path.Combine(webRootPath, DefaultStorageDirectory);
            }
        }

        public string StorageName
        {
            get
            {
                return DefaultStorageDirectory;
            }
        }
    }
}
