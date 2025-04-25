using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Application.Services
{
    public interface IStorageService
    {
        string StorageDirectory { get; }
        string StorageName { get; }
    }
}
