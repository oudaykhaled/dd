using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Application
{
    public interface ICache
    {
        bool TryGetValue<T>(string key, out T value);
        T Set<T>(string key, T value, double seconds);
        void Delete(string key);
    }
}
