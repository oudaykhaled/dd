using Infrastructure.Context;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using DigitalDefender.Infrastructure.Core;

namespace DigitalDefender.Infrastructure
{
    public static class Extension
    {
        public static async Task<IHost> SeedData(this IHost host, Func<IServiceScope, string> storageCallback)
        {
            using (var scope = host.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                string storagePath = storageCallback.Invoke(scope);
                using (var context = (DigitalDefenderDBContext)scope.ServiceProvider.GetRequiredService<IMongoContext>())
                {
                    await DataSeeder.Seed(context, storagePath);
                }
            }
            return host;
        }
    }
}
