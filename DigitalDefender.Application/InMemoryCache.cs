using Microsoft.Extensions.Caching.Memory;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Application
{
    public class InMemoryCache : ICache
    {
        public IMemoryCache _cache;

        public InMemoryCache(IMemoryCache cache)
        {
            _cache = cache;
        }

        public bool TryGetValue<T>(string key, out T? value)
        {
            return _cache.TryGetValue<T>(key, out value);
        }

        public T Set<T>(string key, T value, double seconds)
        {
            DateTimeOffset dateTimeOffset = DateTime.SpecifyKind(DateTime.UtcNow.AddSeconds(seconds), DateTimeKind.Utc);
            return _cache.Set<T>(key, value, dateTimeOffset);
        }

        public void Delete(string key)
        {
            _cache.Remove(key);
        }
    }
}
