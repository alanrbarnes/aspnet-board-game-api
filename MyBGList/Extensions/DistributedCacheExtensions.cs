using Microsoft.Extensions.Caching.Distributed;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;

namespace MyBGList.Extensions
{
    public static class DistributedCacheExtensions
    {
        public static bool TryGetValue<T>(
            this IDistributedCache cache,
            string key,
            [NotNullWhen(true)] out T? value)
        {
            value = default;
            var val = cache.Get(key);                         // byte[] or null
            if (val == null) return false;
            value = JsonSerializer.Deserialize<T>(val);       // byte[] -> T
            return value != null;
        }

        public static void Set<T>(
            this IDistributedCache cache,
            string key,
            T value,
            TimeSpan absoluteExpirationRelativeToNow)
        {
            var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value)); // T -> JSON -> byte[]
            cache.Set(key, bytes, new DistributedCacheEntryOptions()
            {
                AbsoluteExpirationRelativeToNow = absoluteExpirationRelativeToNow
            });
        }
    }
}
